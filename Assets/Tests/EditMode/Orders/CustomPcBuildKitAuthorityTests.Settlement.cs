using System.Reflection;
using NUnit.Framework;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Core.Time;
using PCShopEmpire3D.Economy;
using PCShopEmpire3D.Fulfillment;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Presentation.Interaction;
using PCShopEmpire3D.Retail;

namespace PCShopEmpire3D.Tests.EditMode.Orders
{
    public sealed partial class CustomPcBuildKitAuthorityTests
    {
        [Test]
        public void CustomPcCashSettlementClosesDeliveredStockAndPostsToTheExistingLedgerOnce()
        {
            var fixture = CreateSettlementFixture();
            var session = fixture.Quality.Session;
            long stock = session.Inventory.Revision;
            int count = session.Inventory.SerializedItemCount;
            long cost = 0;
            foreach (var line in fixture.Quality.WorkOrder.SourceQuote.Lines) cost += line.UnitCost.MinorUnits;
            var paid = PayCustomPc(fixture);
            Assert.That(paid.IsSuccess, Is.True, paid.Error.Code);
            Assert.That(session.Inventory.Revision, Is.EqualTo(stock + 1));
            Assert.That(session.Inventory.SerializedItemCount, Is.EqualTo(count - 10));
            Assert.That(session.CheckoutSettlements.CaptureSnapshot().Error.Code,
                Is.EqualTo("economy.cash.custom-pc-unsupported"));
            Assert.That(session.CheckoutSettlements.CustomPcSettlementCount, Is.EqualTo(1));
            Assert.That(session.CheckoutSettlements.SettlementCount, Is.Zero);
            Assert.That(session.CheckoutSettlements.TransactionCount, Is.EqualTo(1));
            Assert.That(session.CheckoutSettlements.TotalSettlementCount, Is.EqualTo(1));
            Assert.That(paid.Value.GrossMinorUnits, Is.EqualTo(fixture.Quality.WorkOrder.SourceQuote.TotalPrice.MinorUnits));
            Assert.That(paid.Value.CostOfGoodsSoldMinorUnits, Is.EqualTo(cost));
            Assert.That(session.CheckoutSettlements.TryGetTransaction(paid.Value.TransactionId, out var transaction), Is.True);
            Assert.That(transaction.SettlementId.IsEmpty, Is.True);
            Assert.That(transaction.CustomPcSettlementId, Is.EqualTo(paid.Value.Id));
            Assert.That(transaction.Entries.Count, Is.EqualTo(4));
            Assert.That(transaction.Entries[0].MinorUnits, Is.EqualTo(paid.Value.GrossMinorUnits));
            Assert.That(transaction.Entries[1].MinorUnits, Is.EqualTo(paid.Value.GrossMinorUnits));
            Assert.That(transaction.Entries[2].MinorUnits, Is.EqualTo(cost));
            Assert.That(transaction.Entries[3].MinorUnits, Is.EqualTo(cost));
            Assert.That(PayCustomPc(fixture).Value, Is.SameAs(paid.Value));
            Assert.That(session.CheckoutSettlements.Revision, Is.EqualTo(1));
            Assert.That(session.Inventory.Revision, Is.EqualTo(stock + 1));
            Assert.That(session.CheckoutSettlements.ValidateInvariants().IsSuccess, Is.True);
            AssertTerminalHistories(fixture.Quality);
            Assert.That(fixture.Deliveries.ValidateReceiptHistory().IsSuccess, Is.True);
            Assert.That(session.ValidateInvariants().IsSuccess, Is.True);
        }

        [TestCase("amount")]
        [TestCase("currency")]
        [TestCase("customer")]
        [TestCase("revision")]
        [TestCase("time")]
        public void CustomPcCashSettlementRejectsBadTenderOrContextWithoutPartialClosure(string invalid)
        {
            var fixture = CreateSettlementFixture();
            var session = fixture.Quality.Session;
            long revision = session.Inventory.Revision;
            int items = session.Inventory.SerializedItemCount;
            int reservations = session.Inventory.ReservationCount;
            var quote = fixture.Quality.WorkOrder.SourceQuote;
            var result = session.CheckoutSettlements.SettleCashCustomPc(
                SettlementIdentity("sale"), PaymentOperation("sale"), LedgerIdentity("sale"),
                fixture.Deliveries, fixture.Delivery,
                invalid == "customer" ? StableId<CustomerRetailIdentityBindingIdScope>.Parse("customer.wrong") : fixture.Delivery.CustomerBindingId,
                invalid == "currency" ? "USD" : quote.TotalPrice.Currency.Value,
                quote.TotalPrice.MinorUnits + (invalid == "amount" ? 1 : 0),
                invalid == "time" ? default : SettlementTime,
                invalid == "revision" ? 1 : 0);
            Assert.That(result.IsFailure, Is.True, invalid);
            Assert.That(session.Inventory.Revision, Is.EqualTo(revision));
            Assert.That(session.Inventory.SerializedItemCount, Is.EqualTo(items));
            Assert.That(session.Inventory.ReservationCount, Is.EqualTo(reservations));
            Assert.That(session.AssemblyBuild.IsTerminalClosed, Is.False);
            Assert.That(session.CheckoutSettlements.TransactionCount, Is.Zero);
            Assert.That(session.CheckoutSettlements.Revision, Is.Zero);
            Assert.That(session.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void CustomPcCashSettlementRejectsForeignLedgerAndRepeatedDelivery()
        {
            var fixture = CreateSettlementFixture();
            var foreign = GarageStockFlowSession.CreateArrived();
            var quote = fixture.Quality.WorkOrder.SourceQuote;
            Assert.That(foreign.CheckoutSettlements.SettleCashCustomPc(SettlementIdentity("foreign"),
                PaymentOperation("foreign"), LedgerIdentity("foreign"), fixture.Deliveries, fixture.Delivery,
                fixture.Delivery.CustomerBindingId, quote.TotalPrice.Currency.Value, quote.TotalPrice.MinorUnits,
                SettlementTime, 0).IsFailure, Is.True);
            var paid = PayCustomPc(fixture);
            Assert.That(paid.IsSuccess, Is.True, paid.Error.Code);
            long stock = fixture.Quality.Session.Inventory.Revision;
            Assert.That(PayCustomPc(fixture, "second", expected: 1).Error,
                Is.EqualTo(CustomPcSettlementFailures.DeliveryAlreadySettled));
            Assert.That(PayCustomPc(fixture, transaction: LedgerIdentity("changed")).Error,
                Is.EqualTo(CheckoutSettlementFailures.SettlementIdentityConflict));
            Assert.That(fixture.Quality.Session.Inventory.Revision, Is.EqualTo(stock));
            Assert.That(fixture.Quality.Session.CheckoutSettlements.TransactionCount, Is.EqualTo(1));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CustomPcCashSettlementSharesTransactionIdentityWithRetailInBothDirections(bool retailFirst)
        {
            var fixture = CreateSettlementFixture();
            var session = fixture.Quality.Session;
            Assert.That(session.AcceptArrivedDelivery().IsSuccess, Is.True);
            Assert.That(session.TransferItem(session.ShelfContainerId).IsSuccess, Is.True);
            Assert.That(session.PublishShelfOffer().IsSuccess, Is.True);
            Assert.That(session.ReservePrototypeCustomerBasket().IsSuccess, Is.True);
            Assert.That(session.BeginPrototypeCheckout().IsSuccess, Is.True);
            if (retailFirst)
                Assert.That(session.SettlePrototypeCashCheckout().IsSuccess, Is.True);
            else
                Assert.That(PayCustomPc(fixture, transaction: session.PrototypeLedgerTransactionId).IsSuccess, Is.True);
            long revision = session.Inventory.Revision;
            int stock = session.Inventory.SerializedItemCount;
            var failure = retailFirst
                ? PayCustomPc(fixture, transaction: session.PrototypeLedgerTransactionId, expected: 1).Error
                : session.SettlePrototypeCashCheckout().Error;
            Assert.That(failure, Is.EqualTo(CheckoutSettlementFailures.TransactionIdentityConflict));
            Assert.That(session.Inventory.Revision, Is.EqualTo(revision));
            Assert.That(session.Inventory.SerializedItemCount, Is.EqualTo(stock));
            Assert.That(session.CheckoutSettlements.TransactionCount, Is.EqualTo(1));
            if (retailFirst)
                Assert.That(PayCustomPc(fixture, expected: 1).IsSuccess, Is.True);
            else
                Assert.That(session.CheckoutSettlements.SettleCashCheckout(session.PrototypeCheckoutSettlementId,
                    LedgerIdentity("retail-other"), session.PrototypeCheckoutCompletionId, session.PrototypeCheckoutId,
                    GarageStockFlowSession.PrototypeCurrencyCode, GarageStockFlowSession.PrototypePriceMinorUnits,
                    SimulationTimestamp.Create(7, 7000)).IsSuccess, Is.True);
            Assert.That(session.CheckoutSettlements.TransactionCount, Is.EqualTo(2));
            Assert.That(session.CheckoutSettlements.Revision, Is.EqualTo(2));
            Assert.That(session.CheckoutSettlements.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void CustomPcCashSettlementRejectsFrozenCostTamperOnReplay()
        {
            var fixture = CreateSettlementFixture();
            Assert.That(PayCustomPc(fixture).IsSuccess, Is.True);
            var quote = fixture.Quality.WorkOrder.SourceQuote;
            var line = quote.Lines[0];
            typeof(CustomPcQuoteLineSnapshot).GetField("<UnitCost>k__BackingField",
                BindingFlags.NonPublic | BindingFlags.Instance).SetValue(line,
                InventoryUnitCost.Create(line.UnitCost.CurrencyCode, line.UnitCost.MinorUnits + 1).Value);
            Assert.That(fixture.Quality.Session.CustomPcQuotes.ValidateInvariants().IsFailure, Is.True);
            Assert.That(fixture.Quality.Session.CreatePrototypeCustomPcQuote(quote.QuotedAt).IsFailure, Is.True);
            Assert.That(PayCustomPc(fixture).IsFailure, Is.True);
            Assert.That(fixture.Quality.Session.CheckoutSettlements.ValidateInvariants().IsFailure, Is.True);
            Assert.That(fixture.Quality.Session.CheckoutSettlements.TransactionCount, Is.EqualTo(1));
        }

        [Test]
        public void CustomPcCashSettlementCannotCreateASecondLedgerForTheSameInventory()
        {
            var fixture = CreateSettlementFixture();
            var session = fixture.Quality.Session;
            var recreated = CheckoutSettlementAuthority.Create(session.RetailCheckouts);
            Assert.That(recreated.IsSuccess, Is.True);
            Assert.That(recreated.Value, Is.SameAs(session.CheckoutSettlements));
            var alternateCheckouts = RetailCheckoutAuthority.Create(session.RetailOffers,
                session.RetailBaskets, session.Inventory).Value;
            Assert.That(CheckoutSettlementAuthority.Create(alternateCheckouts).Error,
                Is.EqualTo(CheckoutSettlementFailures.OwnerAlreadyBound));
            Assert.That(PayCustomPc(fixture).IsSuccess, Is.True);
            Assert.That(recreated.Value.TransactionCount, Is.EqualTo(1));
            Assert.That(session.CheckoutSettlements.TransactionCount, Is.EqualTo(1));
        }

        [TestCase("receipt")]
        [TestCase("transaction")]
        public void CustomPcCashSettlementRejectsMixedLedgerRevisionTamper(string target)
        {
            var fixture = CreateSettlementFixture();
            var session = fixture.Quality.Session;
            PrepareRetailSettlement(session);
            Assert.That(session.SettlePrototypeCashCheckout().IsSuccess, Is.True);
            var paid = PayCustomPc(fixture, expected: 1).Value;
            Assert.That(session.CheckoutSettlements.TryGetTransaction(paid.TransactionId, out var transaction), Is.True);
            object record = target == "receipt" ? (object)paid : transaction;
            string property = target == "receipt" ? "ExpectedEconomyRevision" : "AppliedRevision";
            record.GetType().GetField("<" + property + ">k__BackingField",
                BindingFlags.NonPublic | BindingFlags.Instance).SetValue(record, target == "receipt" ? 0L : 1L);
            long stock = session.Inventory.Revision;
            Assert.That(session.CheckoutSettlements.ValidateInvariants().IsFailure, Is.True);
            Assert.That(PayCustomPc(fixture, expected: 0).IsFailure, Is.True);
            Assert.That(PayCustomPc(fixture, expected: 1).IsFailure, Is.True);
            Assert.That(session.Inventory.Revision, Is.EqualTo(stock));
            Assert.That(session.CheckoutSettlements.TransactionCount, Is.EqualTo(2));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CustomPcCashSettlementCorruptHistoryBlocksRetailWriteAndReplay(bool replay)
        {
            var fixture = CreateSettlementFixture();
            var session = fixture.Quality.Session;
            var paid = PayCustomPc(fixture).Value;
            PrepareRetailSettlement(session);
            if (replay) Assert.That(session.SettlePrototypeCashCheckout().IsSuccess, Is.True);
            long stock = session.Inventory.Revision;
            long revision = session.CheckoutSettlements.Revision;
            int count = session.Inventory.SerializedItemCount;
            typeof(CustomPcSettlementReceipt).GetField("<CostOfGoodsSoldMinorUnits>k__BackingField",
                BindingFlags.NonPublic | BindingFlags.Instance).SetValue(paid, paid.CostOfGoodsSoldMinorUnits + 1);
            Assert.That(session.CheckoutSettlements.ValidateInvariants().IsFailure, Is.True);
            Assert.That(session.SettlePrototypeCashCheckout().Error,
                Is.EqualTo(CheckoutSettlementFailures.InvariantViolation));
            Assert.That(session.Inventory.Revision, Is.EqualTo(stock));
            Assert.That(session.Inventory.SerializedItemCount, Is.EqualTo(count));
            Assert.That(session.CheckoutSettlements.Revision, Is.EqualTo(revision));
        }

        private static void PrepareRetailSettlement(GarageStockFlowSession session)
        {
            Assert.That(session.AcceptArrivedDelivery().IsSuccess, Is.True);
            Assert.That(session.TransferItem(session.ShelfContainerId).IsSuccess, Is.True);
            Assert.That(session.PublishShelfOffer().IsSuccess, Is.True);
            Assert.That(session.ReservePrototypeCustomerBasket().IsSuccess, Is.True);
            Assert.That(session.BeginPrototypeCheckout().IsSuccess, Is.True);
        }

        private static readonly SimulationTimestamp SettlementTime = SimulationTimestamp.Create(100, 100000);
        private static StableId<EconomyCustomPcSettlementIdScope> SettlementIdentity(string id) =>
            StableId<EconomyCustomPcSettlementIdScope>.Parse("custom-pc." + id);
        private static StableId<EconomyCustomPcSettlementOperationIdScope> PaymentOperation(string id) =>
            StableId<EconomyCustomPcSettlementOperationIdScope>.Parse("custom-pc." + id);
        private static StableId<EconomyLedgerTransactionIdScope> LedgerIdentity(string id) =>
            StableId<EconomyLedgerTransactionIdScope>.Parse("custom-pc." + id);

        private static OperationResult<CustomPcSettlementReceipt> PayCustomPc(SettlementFixture fixture,
            string id = "sale", StableId<EconomyLedgerTransactionIdScope> transaction = default, long expected = 0)
        {
            var quote = fixture.Quality.WorkOrder.SourceQuote;
            return fixture.Quality.Session.CheckoutSettlements.SettleCashCustomPc(SettlementIdentity(id),
                PaymentOperation(id), transaction.IsEmpty ? LedgerIdentity(id) : transaction, fixture.Deliveries,
                fixture.Delivery, fixture.Delivery.CustomerBindingId, quote.TotalPrice.Currency.Value,
                quote.TotalPrice.MinorUnits, SettlementTime, expected);
        }

        private static SettlementFixture CreateSettlementFixture()
        {
            var quality = PrepareQualityFixture();
            var release = Release(quality, "cash");
            var packages = CustomPcPackageAuthority.Create(quality.Authority).Value;
            var package = packages.TrySealPackage(PackageId("cash"), PackageSealOperationId("cash"), release,
                packages.Revision).Value;
            Transfer(packages, package, CustomPcPackageCustody.PackagingWorkbench, CustomPcPackageCustody.ActorHands, "cash-pickup");
            StageAndCollectForDelivery(packages, package, "cash");
            var deliveries = CustomPcDeliveryAuthority.Create(packages).Value;
            var delivered = deliveries.TryDeliverToCustomer(DeliveryId("cash"), DeliveryOperationId("cash"),
                PackageCustodyOperationId("cash"), package, package.CustomerBindingId, deliveries.Revision, packages.Revision);
            Assert.That(delivered.IsSuccess, Is.True, delivered.Error.Code);
            return new SettlementFixture { Quality = quality, Deliveries = deliveries, Delivery = delivered.Value };
        }

        private sealed class SettlementFixture
        {
            internal QualityFixture Quality;
            internal CustomPcDeliveryAuthority Deliveries;
            internal CustomPcDeliveryReceipt Delivery;
        }
    }
}
