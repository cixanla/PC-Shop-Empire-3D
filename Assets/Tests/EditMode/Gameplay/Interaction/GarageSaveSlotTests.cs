using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PCShopEmpire3D.Actors;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Core.Time;
using PCShopEmpire3D.Economy;
using PCShopEmpire3D.Orders;
using PCShopEmpire3D.Presentation.Interaction;
using PCShopEmpire3D.Save;

namespace PCShopEmpire3D.Tests.EditMode.Gameplay.Interaction
{
    public sealed class GarageSaveSlotTests
    {
        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "pse-garage-slot-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
        }

        [Test]
        public void PaidGarageResumesTwiceWithOneSaleAndTenUsableParts()
        {
            var slot = EmptySlot();
            var source = PaidGarage();
            Ok(slot.Write(source));
            for (int pass = 0; pass < 2; pass++)
            {
                var coldSlot = new GarageSaveSlot(_directory);
                var read = coldSlot.Read();
                Assert.That(read.IsSuccess, Is.True, read.IsFailure ? read.Error.Code : string.Empty);
                var session = read.Value;
                Assert.That(session.Inventory, Is.Not.SameAs(source.Inventory));
                Assert.That(session.Order.Id, Is.EqualTo(source.Order.Id));
                Assert.That(session.Order.DeliveryId, Is.EqualTo(source.Order.DeliveryId));
                Assert.That(session.Order.AcceptedAt, Is.EqualTo(source.Order.AcceptedAt));
                Assert.That(session.Order.Status, Is.EqualTo(PurchaseOrderStatus.Accepted));
                Assert.That(session.TryGetPrototypeCustomerVisit(out var visit), Is.True);
                Assert.That(visit.State, Is.EqualTo(CustomerVisitState.Exited));
                Assert.That(visit.ExitReason, Is.EqualTo(CustomerVisitExitReason.Fulfilled));
                Assert.That(session.TryGetPrototypeCustomerBuyAction(out _), Is.True);
                Assert.That(session.TryGetPrototypeCheckoutSettlement(out var receipt), Is.True);
                Assert.That(session.TryGetItem(out _), Is.False);
                Assert.That(session.Inventory.SerializedItemCount, Is.EqualTo(10));
                Assert.That(session.Inventory.ReservationCount, Is.Zero);
                Assert.That(session.Inventory.Revision, Is.EqualTo(source.Inventory.Revision));
                Assert.That(session.Inventory.CaptureSnapshot().Value.CopyBytes(),
                    Is.EqualTo(source.Inventory.CaptureSnapshot().Value.CopyBytes()));
                Assert.That(session.RetailBaskets.Count, Is.Zero);
                Assert.That(session.CustomerVisits.Revision, Is.EqualTo(source.CustomerVisits.Revision));
                Ok(session.SettlePrototypeCashCheckout());
                Assert.That(session.CheckoutSettlements.GetAccountDelta(
                    EconomyAccountKind.Cash, receipt.Currency).Value,
                    Is.EqualTo(GarageStockFlowSession.PrototypePriceMinorUnits));
                Assert.That(session.CheckoutSettlements.TransactionCount, Is.EqualTo(1));
                Assert.That(session.CheckoutSettlements.Revision, Is.EqualTo(source.CheckoutSettlements.Revision));
                Assert.That(session.TransferItem(session.HandsContainerId).IsFailure, Is.True);
                Assert.That(session.TryGetGraphicsCardAssemblyItem(out var remaining), Is.True);
                Assert.That(remaining.Id, Is.Not.EqualTo(session.ItemId));
                Assert.That(remaining.ProductId, Is.EqualTo(session.ProductId));
                Ok(session.Inventory.TransferSerializedItem(remaining.Id, session.HandsContainerId));
                Assert.That(session.TryGetGraphicsCardAssemblyItem(out var moved), Is.True);
                Assert.That(moved.ContainerId, Is.EqualTo(session.HandsContainerId));
                Assert.That(coldSlot.Write(session).IsFailure, Is.True);
                Ok(session.ValidateInvariants());
            }
        }

        [Test]
        public void UnfinishedSaleAndStaleWritersCannotOverwriteTheGoodFile()
        {
            var slot = EmptySlot();
            Assert.That(slot.Write(GarageStockFlowSession.CreateArrived(true)).IsFailure, Is.True);
            var paid = PaidGarage(false);
            Assert.That(slot.Write(paid).IsFailure, Is.True);
            Assert.That(Directory.Exists(_directory), Is.False);
            Ok(paid.MarkPrototypeCustomerExitArrival(Time(16)));
            Ok(slot.Write(paid));
            var other = new GarageSaveSlot(_directory);
            var prior = other.Read().Value;
            Ok(slot.Write(paid));
            Assert.That(other.Write(prior).Error, Is.EqualTo(SaveFailures.Conflict));
            Assert.That(other.CanWrite, Is.False);
            Assert.That(ReadRaw().Revision.Sequence, Is.EqualTo(2));
        }

        [Test]
        public void CorruptPrimaryRecoversPreviousWithoutOverwritingEitherFile()
        {
            var slot = EmptySlot();
            var paid = PaidGarage();
            Ok(slot.Write(paid));
            Ok(slot.Write(paid));
            string path = Directory.GetFiles(_directory, "*.pse-save").Single();
            File.WriteAllBytes(path, new byte[] { 1, 2, 3 });
            var after = new GarageSaveSlot(_directory);
            var loaded = after.Read();
            Assert.That(loaded.IsSuccess && after.Recovered, Is.True);
            Assert.That(after.Write(loaded.Value).IsFailure, Is.True);
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(new byte[] { 1, 2, 3 }));
            Assert.That(ReadRaw().Revision.Sequence, Is.EqualTo(1));
        }

        [Test]
        public void EveryBrokenSectionIsRejectedBeforeReplacingTheLiveGarage()
        {
            var live = PaidGarage();
            var good = live.CapturePaidGarage(1).Value;
            var original = live.Inventory.CaptureSnapshot().Value.CopyBytes();
            foreach (var broken in good.Sections)
            {
                var parts = good.Sections.Select(part => part != broken ? part :
                    new SaveSection(part.Schema.Id, part.Schema.Version, new byte[] { 1 })).ToArray();
                var other = new SaveSnapshot(good.SlotId, Guid.NewGuid(), 1, good.SchemaVersion,
                    good.BuildFingerprint, good.CatalogFingerprint, parts);
                Assert.That(GarageStockFlowSession.RestorePaidGarage(other).IsFailure, Is.True, broken.Schema.Id);
            }
            Assert.That(live.Inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(original));
            Assert.That(live.CheckoutSettlements.TransactionCount, Is.EqualTo(1));
            Ok(live.ValidateInvariants());
        }

        private SaveReadReceipt ReadRaw() =>
            new AtomicSaveStore(_directory, GarageStockFlowSession.GarageContract)
                .Read(GarageStockFlowSession.GarageSlotId).Value;

        private GarageSaveSlot EmptySlot()
        {
            var slot = new GarageSaveSlot(_directory);
            Assert.That(slot.Read().Error, Is.EqualTo(SaveFailures.Missing));
            return slot;
        }

        private static GarageStockFlowSession PaidGarage(bool exited = true)
        {
            var s = GarageStockFlowSession.CreateArrived(true);
            Ok(s.AcceptArrivedDelivery());
            Ok(s.TransferItem(s.HandsContainerId));
            Ok(s.TransferItem(s.ShelfContainerId));
            Ok(s.PublishShelfOffer());
            Ok(s.StartPrototypeCustomerVisit(Time(10)));
            Ok(s.MarkPrototypeCustomerBrowseArrival(Time(11)));
            Ok(s.ConsultPrototypeCustomer(Time(12)));
            Ok(s.ApplyPrototypeCustomerBuy(s.EvaluatePrototypeCustomerOffer().Value, Time(13)));
            Ok(s.MarkPrototypeCustomerCheckoutArrival(Time(14)));
            Ok(s.BeginPrototypeCheckout());
            Ok(s.SettlePrototypeCashCheckout());
            Ok(s.BeginPrototypeCustomerExit(CustomerVisitExitReason.Fulfilled, Time(15)));
            if (exited) Ok(s.MarkPrototypeCustomerExitArrival(Time(16)));
            Ok(s.ValidateInvariants());
            return s;
        }

        private static SimulationTimestamp Time(long tick) => SimulationTimestamp.Create(tick, tick * 1000);

        private static void Ok(OperationResult result) =>
            Assert.That(result.IsSuccess, Is.True, result.IsFailure ? result.Error.Code : string.Empty);
    }
}
