using System.Collections;
using System.Reflection;
using NUnit.Framework;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Fulfillment;
using PCShopEmpire3D.Quality;
using PCShopEmpire3D.Retail;

namespace PCShopEmpire3D.Tests.EditMode.Orders
{
    public sealed partial class CustomPcBuildKitAuthorityTests
    {
        [Test]
        public void CustomPcDeliveryCommitsExactHeldPackageOnceWithoutUpstreamMutation()
        {
            QualityFixture fixture = PrepareQualityFixture();
            CustomPcQualityReleaseReceipt quality = Release(
                fixture,
                "issue141-delivery-exact");
            CustomPcPackageAuthority packages =
                CustomPcPackageAuthority.Create(fixture.Authority).Value;
            CustomPcPackageReceipt package = packages.TrySealPackage(
                PackageId("issue141-exact"),
                PackageSealOperationId("issue141-exact"),
                quality,
                packages.Revision).Value;
            Transfer(
                packages,
                package,
                CustomPcPackageCustody.PackagingWorkbench,
                CustomPcPackageCustody.ActorHands,
                "issue141-exact-pickup");
            StageAndCollectForDelivery(packages, package, "exact");
            CustomPcDeliveryAuthority deliveries =
                CustomPcDeliveryAuthority.Create(packages).Value;
            StableId<CustomPcDeliveryIdScope> deliveryId =
                DeliveryId("exact");
            StableId<CustomPcDeliveryOperationIdScope> operationId =
                DeliveryOperationId("exact");
            StableId<CustomPcPackageCustodyOperationIdScope> custodyOperationId =
                PackageCustodyOperationId("issue141-exact-handover");
            long packageRevision = packages.Revision;
            long inventoryRevision = fixture.Session.Inventory.Revision;
            long workOrderRevision = fixture.Session.CustomPcWorkOrders.Revision;
            long assemblyRevision = fixture.Session.AssemblyBuild.Revision;
            long qualityRevision = fixture.Authority.Revision;

            Assert.That(packages.ValidateCustodyTransfer(
                    package,
                    CustomPcPackageCustody.ActorHands,
                    CustomPcPackageCustody.CustomerHandover,
                    packageRevision).Error,
                Is.EqualTo(CustomPcPackageFailures.CustodyTransitionInvalid));
            Assert.That(deliveries.ValidateDelivery(
                    deliveryId,
                    operationId,
                    custodyOperationId,
                    package,
                    package.CustomerBindingId,
                    deliveries.Revision,
                    packageRevision).IsSuccess,
                Is.True);
            Assert.That(deliveries.Revision, Is.Zero);
            Assert.That(packages.Revision, Is.EqualTo(packageRevision));

            OperationResult<CustomPcDeliveryReceipt> delivered =
                deliveries.TryDeliverToCustomer(
                    deliveryId,
                    operationId,
                    custodyOperationId,
                    package,
                    package.CustomerBindingId,
                    0,
                    packageRevision);
            OperationResult<CustomPcDeliveryReceipt> replay =
                deliveries.TryDeliverToCustomer(
                    deliveryId,
                    operationId,
                    custodyOperationId,
                    package,
                    package.CustomerBindingId,
                    0,
                    packageRevision);
            OperationResult<CustomPcDeliveryReceipt> conflict =
                deliveries.TryDeliverToCustomer(
                    DeliveryId("conflict"),
                    operationId,
                    custodyOperationId,
                    package,
                    package.CustomerBindingId,
                    deliveries.Revision,
                    packages.Revision);

            Assert.That(delivered.IsSuccess, Is.True, delivered.Error.Code);
            Assert.That(replay.Value, Is.SameAs(delivered.Value));
            Assert.That(conflict.Error,
                Is.EqualTo(CustomPcDeliveryFailures.OperationConflict));
            Assert.That(delivered.Value.State,
                Is.EqualTo(CustomPcDeliveryState.DeliveredToCustomer));
            Assert.That(delivered.Value.Package, Is.SameAs(package));
            Assert.That(delivered.Value.CustomerBindingId,
                Is.EqualTo(quality.CustomerBindingId));
            Assert.That(delivered.Value.WorkOrderId,
                Is.EqualTo(quality.WorkOrderId));
            Assert.That(delivered.Value.WorkTicketId,
                Is.EqualTo(quality.WorkTicketId));
            Assert.That(delivered.Value.InventoryClaimId,
                Is.EqualTo(quality.InventoryClaimId));
            Assert.That(delivered.Value.BuildId, Is.EqualTo(quality.BuildId));
            Assert.That(delivered.Value.ChassisId,
                Is.EqualTo(quality.ChassisId));
            Assert.That(delivered.Value.ExpectedDeliveryRevision, Is.Zero);
            Assert.That(delivered.Value.Revision, Is.EqualTo(1));
            Assert.That(delivered.Value.ExpectedPackageRevision,
                Is.EqualTo(packageRevision));
            Assert.That(delivered.Value.PackageRevision,
                Is.EqualTo(packageRevision + 1L));
            Assert.That(deliveries.EvaluateCurrentDelivery(deliveryId).Value,
                Is.SameAs(delivered.Value));
            Assert.That(deliveries.TryGetDeliveryForPackage(
                package,
                out CustomPcDeliveryReceipt mapped), Is.True);
            Assert.That(mapped, Is.SameAs(delivered.Value));
            Assert.That(packages.TryGetCurrentCustody(
                package,
                out CustomPcPackageCustody custody), Is.True);
            Assert.That(custody,
                Is.EqualTo(CustomPcPackageCustody.CustomerHandover));
            Assert.That(deliveries.DeliveryCount, Is.EqualTo(1));
            Assert.That(deliveries.Revision, Is.EqualTo(1));
            Assert.That(packages.Revision, Is.EqualTo(packageRevision + 1L));
            Assert.That(fixture.Session.Inventory.Revision,
                Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Session.CustomPcWorkOrders.Revision,
                Is.EqualTo(workOrderRevision));
            Assert.That(fixture.Session.AssemblyBuild.Revision,
                Is.EqualTo(assemblyRevision));
            Assert.That(fixture.Authority.Revision,
                Is.EqualTo(qualityRevision));
            Assert.That(deliveries.ValidateReceiptHistory().IsSuccess, Is.True);
            Assert.That(packages.ValidateReceiptHistory().IsSuccess, Is.True);
        }

        [Test]
        public void CustomPcDeliveryRejectsWrongCustomerStaleRevisionsAndGenericHandover()
        {
            QualityFixture fixture = PrepareQualityFixture();
            CustomPcQualityReleaseReceipt quality = Release(
                fixture,
                "issue141-delivery-invalid");
            CustomPcPackageAuthority packages =
                CustomPcPackageAuthority.Create(fixture.Authority).Value;
            CustomPcPackageReceipt package = packages.TrySealPackage(
                PackageId("issue141-invalid"),
                PackageSealOperationId("issue141-invalid"),
                quality,
                packages.Revision).Value;
            CustomPcDeliveryAuthority deliveries =
                CustomPcDeliveryAuthority.Create(packages).Value;
            StableId<CustomPcDeliveryIdScope> deliveryId =
                DeliveryId("invalid");
            StableId<CustomPcDeliveryOperationIdScope> operationId =
                DeliveryOperationId("invalid");
            StableId<CustomPcPackageCustodyOperationIdScope> custodyOperationId =
                PackageCustodyOperationId("issue141-invalid-handover");

            Assert.That(CustomPcDeliveryAuthority.Create(packages).Error,
                Is.EqualTo(
                    CustomPcDeliveryFailures.AuthorityAlreadyRegistered));
            Assert.That(deliveries.ValidateDelivery(
                    deliveryId,
                    operationId,
                    custodyOperationId,
                    package,
                    package.CustomerBindingId,
                    0,
                    packages.Revision).Error,
                Is.EqualTo(CustomPcDeliveryFailures.PackageNotInActorHands));

            Transfer(
                packages,
                package,
                CustomPcPackageCustody.PackagingWorkbench,
                CustomPcPackageCustody.ActorHands,
                "issue141-invalid-pickup");
            var wrongCustomer = StableId<CustomerRetailIdentityBindingIdScope>
                .Parse("retail.customer-binding.issue141.wrong");

            Assert.That(deliveries.ValidateDelivery(
                    deliveryId,
                    operationId,
                    custodyOperationId,
                    package,
                    wrongCustomer,
                    0,
                    packages.Revision).Error,
                Is.EqualTo(CustomPcDeliveryFailures.CustomerMismatch));
            Assert.That(deliveries.ValidateDelivery(
                    deliveryId,
                    operationId,
                    custodyOperationId,
                    package,
                    package.CustomerBindingId,
                    1,
                    packages.Revision).Error,
                Is.EqualTo(CustomPcDeliveryFailures.RevisionMismatch));
            Assert.That(deliveries.ValidateDelivery(
                    deliveryId,
                    operationId,
                    custodyOperationId,
                    package,
                    package.CustomerBindingId,
                    0,
                    packages.Revision - 1L).Error,
                Is.EqualTo(CustomPcDeliveryFailures.PackageRevisionMismatch));
            Assert.That(packages.TryTransferCustody(
                    custodyOperationId,
                    package,
                    CustomPcPackageCustody.ActorHands,
                    CustomPcPackageCustody.CustomerHandover,
                    packages.Revision).Error,
                Is.EqualTo(CustomPcPackageFailures.CustodyTransitionInvalid));
            Assert.That(deliveries.Revision, Is.Zero);
            Assert.That(deliveries.DeliveryCount, Is.Zero);
            Assert.That(packages.TryGetCurrentCustody(
                package,
                out CustomPcPackageCustody custody), Is.True);
            Assert.That(custody, Is.EqualTo(CustomPcPackageCustody.ActorHands));
            Assert.That(deliveries.ValidateReceiptHistory().IsSuccess, Is.True);
        }

        [Test]
        public void CustomPcDeliveryIsTerminalAndRejectsSecondDeliveryForPackage()
        {
            QualityFixture fixture = PrepareQualityFixture();
            CustomPcQualityReleaseReceipt quality = Release(
                fixture,
                "issue141-delivery-terminal");
            CustomPcPackageAuthority packages =
                CustomPcPackageAuthority.Create(fixture.Authority).Value;
            CustomPcPackageReceipt package = packages.TrySealPackage(
                PackageId("issue141-terminal"),
                PackageSealOperationId("issue141-terminal"),
                quality,
                packages.Revision).Value;
            Transfer(
                packages,
                package,
                CustomPcPackageCustody.PackagingWorkbench,
                CustomPcPackageCustody.ActorHands,
                "issue141-terminal-pickup");
            StageAndCollectForDelivery(packages, package, "terminal");
            CustomPcDeliveryAuthority deliveries =
                CustomPcDeliveryAuthority.Create(packages).Value;
            long packageRevision = packages.Revision;

            CustomPcDeliveryReceipt first = deliveries.TryDeliverToCustomer(
                DeliveryId("terminal"),
                DeliveryOperationId("terminal"),
                PackageCustodyOperationId("issue141-terminal-handover"),
                package,
                package.CustomerBindingId,
                0,
                packageRevision).Value;

            Assert.That(deliveries.TryDeliverToCustomer(
                    DeliveryId("terminal"),
                    DeliveryOperationId("same-delivery-new-operation"),
                    PackageCustodyOperationId(
                        "issue141-same-delivery-new-operation"),
                    package,
                    package.CustomerBindingId,
                    deliveries.Revision,
                    packages.Revision).Error,
                Is.EqualTo(CustomPcDeliveryFailures.DeliveryAlreadyExists));
            Assert.That(deliveries.TryDeliverToCustomer(
                    DeliveryId("same-package"),
                    DeliveryOperationId("same-package"),
                    PackageCustodyOperationId("issue141-same-package"),
                    package,
                    package.CustomerBindingId,
                    deliveries.Revision,
                    packages.Revision).Error,
                Is.EqualTo(CustomPcDeliveryFailures.PackageAlreadyDelivered));
            Assert.That(packages.ValidateCustodyTransfer(
                    package,
                    CustomPcPackageCustody.CustomerHandover,
                    CustomPcPackageCustody.ActorHands,
                    packages.Revision).Error,
                Is.EqualTo(CustomPcPackageFailures.CustodyTransitionInvalid));
            Assert.That(deliveries.EvaluateCurrentDelivery(first.DeliveryId).Value,
                Is.SameAs(first));
            Assert.That(deliveries.ValidateReceiptHistory().IsSuccess, Is.True);
        }

        [Test]
        public void CustomPcDeliveryHistoryTamperFailsClosedBeforeReplay()
        {
            QualityFixture fixture = PrepareQualityFixture();
            CustomPcQualityReleaseReceipt quality = Release(
                fixture,
                "issue141-delivery-history");
            CustomPcPackageAuthority packages =
                CustomPcPackageAuthority.Create(fixture.Authority).Value;
            CustomPcPackageReceipt package = packages.TrySealPackage(
                PackageId("issue141-history"),
                PackageSealOperationId("issue141-history"),
                quality,
                packages.Revision).Value;
            Transfer(
                packages,
                package,
                CustomPcPackageCustody.PackagingWorkbench,
                CustomPcPackageCustody.ActorHands,
                "issue141-history-pickup");
            StageAndCollectForDelivery(packages, package, "history");
            CustomPcDeliveryAuthority deliveries =
                CustomPcDeliveryAuthority.Create(packages).Value;
            long packageRevision = packages.Revision;
            StableId<CustomPcDeliveryIdScope> deliveryId =
                DeliveryId("history");
            StableId<CustomPcDeliveryOperationIdScope> operationId =
                DeliveryOperationId("history");
            StableId<CustomPcPackageCustodyOperationIdScope> custodyOperationId =
                PackageCustodyOperationId("issue141-history-handover");
            CustomPcDeliveryReceipt receipt = deliveries.TryDeliverToCustomer(
                deliveryId,
                operationId,
                custodyOperationId,
                package,
                package.CustomerBindingId,
                0,
                packageRevision).Value;
            FieldInfo historyField = typeof(CustomPcDeliveryAuthority).GetField(
                "_history",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(historyField, Is.Not.Null);
            var history = (IList)historyField.GetValue(deliveries);
            object removed = history[history.Count - 1];
            history.RemoveAt(history.Count - 1);

            Assert.That(deliveries.ValidateReceiptHistory().Error,
                Is.EqualTo(CustomPcDeliveryFailures.ReceiptHistoryInvalid));
            Assert.That(deliveries.TryDeliverToCustomer(
                    deliveryId,
                    operationId,
                    custodyOperationId,
                    package,
                    package.CustomerBindingId,
                    receipt.ExpectedDeliveryRevision,
                    receipt.ExpectedPackageRevision).Error,
                Is.EqualTo(CustomPcDeliveryFailures.ReceiptHistoryInvalid));

            history.Add(removed);
            Assert.That(deliveries.ValidateReceiptHistory().IsSuccess, Is.True);
        }

        [Test]
        public void CustomPcDeliveryRejectsMissingDispatchAndReusedCustodyOperationBeforeMutation()
        {
            QualityFixture fixture = PrepareQualityFixture();
            var quality = Release(fixture, "issue141-dispatch-required");
            var packages = CustomPcPackageAuthority.Create(fixture.Authority).Value;
            var package = packages.TrySealPackage(
                PackageId("issue141-dispatch"), PackageSealOperationId("issue141-dispatch"),
                quality, packages.Revision).Value;
            Transfer(packages, package, CustomPcPackageCustody.PackagingWorkbench,
                CustomPcPackageCustody.ActorHands, "issue141-dispatch-pickup");
            var deliveries = CustomPcDeliveryAuthority.Create(packages).Value;
            var deliveryId = DeliveryId("dispatch");
            var operationId = DeliveryOperationId("dispatch");
            var custodyId = PackageCustodyOperationId("issue141-dispatch-handover");
            long before = packages.Revision;

            Assert.That(deliveries.ValidateDelivery(deliveryId, operationId, custodyId,
                package, package.CustomerBindingId, 0, before).Error,
                Is.EqualTo(CustomPcDeliveryFailures.DispatchRequired));
            Assert.That(deliveries.TryDeliverToCustomer(deliveryId, operationId, custodyId,
                package, package.CustomerBindingId, 0, before).Error,
                Is.EqualTo(CustomPcDeliveryFailures.DispatchRequired));
            Assert.That(packages.Revision, Is.EqualTo(before));
            Assert.That(deliveries.Revision, Is.Zero);

            StageAndCollectForDelivery(packages, package, "dispatch");
            var reused = PackageCustodyOperationId("issue141-dispatch-pickup");
            before = packages.Revision;
            Assert.That(deliveries.ValidateDelivery(deliveryId, operationId, reused,
                package, package.CustomerBindingId, 0, before).Error,
                Is.EqualTo(CustomPcPackageFailures.OperationConflict));
            Assert.That(deliveries.TryDeliverToCustomer(deliveryId, operationId, reused,
                package, package.CustomerBindingId, 0, before).Error,
                Is.EqualTo(CustomPcPackageFailures.OperationConflict));
            Assert.That(packages.Revision, Is.EqualTo(before));
            Assert.That(deliveries.DeliveryCount, Is.Zero);
            Assert.That(deliveries.ValidateReceiptHistory().IsSuccess, Is.True);
        }

        private static void StageAndCollectForDelivery(
            CustomPcPackageAuthority packages, CustomPcPackageReceipt package, string suffix)
        {
            Transfer(packages, package, CustomPcPackageCustody.ActorHands,
                CustomPcPackageCustody.DispatchStaging, "issue141-stage-" + suffix);
            Transfer(packages, package, CustomPcPackageCustody.DispatchStaging,
                CustomPcPackageCustody.ActorHands, "issue141-collect-" + suffix);
        }

        private static StableId<CustomPcDeliveryIdScope> DeliveryId(
            string suffix)
        {
            return StableId<CustomPcDeliveryIdScope>.Parse(
                "fulfillment.custom-pc-delivery.issue141." + suffix);
        }

        private static StableId<CustomPcDeliveryOperationIdScope>
            DeliveryOperationId(string suffix)
        {
            return StableId<CustomPcDeliveryOperationIdScope>.Parse(
                "fulfillment.custom-pc-delivery-operation.issue141." + suffix);
        }
    }
}
