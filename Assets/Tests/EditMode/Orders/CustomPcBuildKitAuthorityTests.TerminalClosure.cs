using System.Reflection;
using NUnit.Framework;
using PCShopEmpire3D.Assembly;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Fulfillment;
using PCShopEmpire3D.Inventory;

namespace PCShopEmpire3D.Tests.EditMode.Orders
{
    public sealed partial class CustomPcBuildKitAuthorityTests
    {
        [Test]
        public void TerminalClosurePreservesFullDeliveredPcHistoryAndBlocksNewWork()
        {
            var fixture = PrepareQualityFixture();
            var quality = Release(fixture, "terminal");
            var packages = CustomPcPackageAuthority.Create(fixture.Authority).Value;
            var package = packages.TrySealPackage(PackageId("terminal"), PackageSealOperationId("terminal"),
                quality, packages.Revision).Value;
            Transfer(packages, package, CustomPcPackageCustody.PackagingWorkbench,
                CustomPcPackageCustody.ActorHands, "terminal-pickup");
            StageAndCollectForDelivery(packages, package, "terminal");
            var deliveries = CustomPcDeliveryAuthority.Create(packages).Value;
            var delivery = deliveries.TryDeliverToCustomer(DeliveryId("terminal"), DeliveryOperationId("terminal"),
                PackageCustodyOperationId("terminal-handover"), package, package.CustomerBindingId,
                deliveries.Revision, packages.Revision);
            Assert.That(delivery.IsSuccess, Is.True, delivery.Error.Code);
            var session = fixture.Session;
            long stockRevision = session.Inventory.Revision;
            int items = session.Inventory.SerializedItemCount;
            int reservations = session.Inventory.ReservationCount;
            long assemblyRevision = session.AssemblyBuild.Revision;
            long workOrderRevision = session.CustomPcWorkOrders.Revision;
            var plan = PrepareTerminal(fixture, "terminal");
            var closed = session.AssemblyBuild.CommitPreparedTerminalClosure(plan);
            Assert.That(closed.IsSuccess, Is.True, closed.Error.Code);
            Assert.That(session.Inventory.Revision, Is.EqualTo(stockRevision + 1));
            Assert.That(session.Inventory.SerializedItemCount, Is.EqualTo(items - 10));
            Assert.That(session.Inventory.ReservationCount, Is.EqualTo(reservations - 10));
            Assert.That(session.AssemblyBuild.Revision, Is.EqualTo(assemblyRevision));
            Assert.That(session.CustomPcWorkOrders.Revision, Is.EqualTo(workOrderRevision));
            Assert.That(session.AssemblyBuild.IsTerminalClosed, Is.True);
            AssertTerminalHistories(fixture);
            Assert.That(packages.ValidateReceiptHistory().IsSuccess, Is.True);
            Assert.That(deliveries.ValidateReceiptHistory().IsSuccess, Is.True);
            Assert.That(deliveries.EvaluateCurrentDelivery(delivery.Value.DeliveryId).Value, Is.SameAs(delivery.Value));
            Assert.That(session.CreatePrototypeCustomPcQuote(fixture.WorkOrder.SourceQuote.QuotedAt).IsSuccess, Is.True);
            Assert.That(session.ReplayIssuedPrototypeCustomPcWorkOrderForVerification(fixture.WorkOrder.IssuedAt).IsSuccess, Is.True);
            Assert.That(session.CustomPcBuildKit.PickupCanonicalMotherboard(
                session.PrototypeCustomPcBuildKitOperationId, fixture.WorkOrder).IsSuccess, Is.True);
            Assert.That(session.Inventory.Revision, Is.EqualTo(stockRevision + 1));
            Assert.That(session.AssemblyBuild.EvaluateElectricalReadiness().Error, Is.EqualTo(AssemblyFailures.TerminalClosed));
            var snapshot = session.AssemblyBuild.GetSnapshot();
            Assert.That(session.AssemblyBuild.DetachMotherboard(
                StableId<AssemblyOperationIdScope>.Parse("terminal.new-detach"), snapshot.MotherboardItemId,
                snapshot.MotherboardSlotId).Error, Is.EqualTo(AssemblyFailures.TerminalClosed));
            Assert.That(session.AssemblyBuild.CommitPreparedTerminalClosure(plan).IsFailure, Is.True);
            Assert.That(fixture.Authority.EvaluateCurrentRelease().IsFailure, Is.True);
        }

        [Test]
        public void TerminalClosureRejectsStaleAndForeignPlansBeforeConsumingStock()
        {
            var fixture = PrepareQualityFixture();
            var foreign = PrepareQualityFixture();
            var plan = PrepareTerminal(fixture, "stale");
            Assert.That(foreign.Session.AssemblyBuild.CommitPreparedTerminalClosure(plan).IsFailure, Is.True);
            var inventory = fixture.Session.Inventory;
            Assert.That(inventory.RegisterContainer(InventoryContainerDefinition.Create(
                StableId<ContainerIdScope>.Parse("terminal.unrelated-container"), InventoryContainerKind.WorldFloor, 1).Value).IsSuccess, Is.True);
            long revision = inventory.Revision;
            int items = inventory.SerializedItemCount;
            Assert.That(fixture.Session.AssemblyBuild.CommitPreparedTerminalClosure(plan).IsFailure, Is.True);
            Assert.That(inventory.Revision, Is.EqualTo(revision));
            Assert.That(inventory.SerializedItemCount, Is.EqualTo(items));
            Assert.That(fixture.Session.AssemblyBuild.IsTerminalClosed, Is.False);
            Assert.That(fixture.Session.AssemblyBuild.ValidateInvariants().IsSuccess, Is.True);
        }

        [TestCase("snapshot")]
        [TestCase("electrical")]
        [TestCase("inventory")]
        public void CorruptTerminalProofInvalidatesHistoryAndDoesNotReviveStock(string part)
        {
            var fixture = PrepareQualityFixture();
            Release(fixture, "tamper-terminal");
            var plan = PrepareTerminal(fixture, "tamper-terminal");
            Assert.That(fixture.Session.AssemblyBuild.CommitPreparedTerminalClosure(plan).IsSuccess, Is.True);
            object target = part == "snapshot" ? (object)plan.Assembly : part == "electrical" ?
                plan.Electrical : plan.InventoryPlan.Receipt.Lines[0].Item;
            string field = part == "snapshot" ? "<Revision>k__BackingField" : part == "electrical" ?
                "<AssemblyRevision>k__BackingField" : "<ProductId>k__BackingField";
            FieldInfo property = target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(property, Is.Not.Null);
            object value = part == "inventory" ? (object)StableId<PCShopEmpire3D.Catalog.ProductDefinitionIdScope>.Parse("tampered.product") : -1L;
            property.SetValue(target, value);
            Assert.That(fixture.Session.AssemblyBuild.ValidateInvariants().IsFailure, Is.True);
            Assert.That(fixture.Authority.ValidateReceiptHistory().IsFailure, Is.True);
            Assert.That(fixture.Session.AssemblyBuild.PrepareTerminalClosure(plan.InventoryPlan).IsFailure, Is.True);
        }

        private static AssemblyTerminalClosurePlan PrepareTerminal(QualityFixture fixture, string suffix)
        {
            var session = fixture.Session;
            Assert.That(session.CustomPcWorkOrders.TryGetOwnedInventoryAllocation(fixture.WorkOrder, out var allocation), Is.True);
            var inventoryPlan = session.Inventory.PrepareWorkOrderConsumption(
                StableId<InventoryWorkOrderConsumptionIdScope>.Parse("terminal." + suffix), allocation);
            Assert.That(inventoryPlan.IsSuccess, Is.True, inventoryPlan.Error.Code);
            var closure = session.AssemblyBuild.PrepareTerminalClosure(inventoryPlan.Value);
            Assert.That(closure.IsSuccess, Is.True, closure.Error.Code);
            return closure.Value;
        }

        private static void AssertTerminalHistories(QualityFixture fixture)
        {
            var session = fixture.Session;
            Assert.That(session.Inventory.ValidateInvariants().IsSuccess, Is.True, "inventory");
            Assert.That(session.CustomPcQuotes.ValidateInvariants().IsSuccess, Is.True, "quotes");
            Assert.That(session.CustomPcWorkOrders.ValidateInvariants().IsSuccess, Is.True, "work orders");
            Assert.That(session.CustomPcBuildKit.ValidateInvariants().IsSuccess, Is.True, "build kit");
            string diagnostics = "assembly";
            foreach (var method in typeof(AssemblyBuildAuthority).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic))
                if (method.Name.StartsWith("Validate") && method.ReturnType == typeof(bool) && method.GetParameters().Length == 0)
                    diagnostics += " " + method.Name + "=" + method.Invoke(session.AssemblyBuild, null);
            Assert.That(session.AssemblyBuild.ValidateInvariants().IsSuccess, Is.True, diagnostics);
            Assert.That(session.PowerState.ValidateReceiptHistory().IsSuccess, Is.True, "power");
            Assert.That(session.Validation.ValidateReceiptHistory().IsSuccess, Is.True, "validation");
            Assert.That(fixture.Authority.ValidateReceiptHistory().IsSuccess, Is.True, "quality");
        }
    }
}
