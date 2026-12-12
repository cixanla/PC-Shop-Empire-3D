using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using PCShopEmpire3D.Actors;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Core.Time;
using PCShopEmpire3D.Economy;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Orders;
using PCShopEmpire3D.Retail;
using PCShopEmpire3D.Save;
using PCShopEmpire3D.Tests.EditMode.Assembly;

namespace PCShopEmpire3D.Tests.EditMode.Retail
{
    public sealed class CustomerOfferDecisionActionSnapshotTests
    {
        private static StableId<T> Id<T>(string text) where T : IStableIdScope => StableId<T>.Parse(text);
        private static SimulationTimestamp At(int t) => SimulationTimestamp.Create(t, t * 10);
        private static void Ok(OperationResult result) => Assert.That(result.IsSuccess, Is.True, result.Error.Code);

        [TestCase(true)]
        [TestCase(false)]
        public void DiskHistoryRejectsBrokenLinksThenRestoresOriginalDecision(bool buy)
        {
            var gpu = Id<ProductDefinitionIdScope>("gpu");
            var product = ProductDefinition.Create(gpu, Id<ProductCategoryIdScope>("hardware"), "GPU",
                ProductTrackingPolicy.SerializedInstance, 365).Value;
            var catalog = ProductCatalog.Create(new[] { product }).Value;
            var stock = InventoryAuthority.Create(catalog).Value;
            var shelf = Id<ContainerIdScope>("shelf");
            var item = Id<ItemInstanceIdScope>("item");
            Ok(stock.RegisterContainer(InventoryContainerDefinition.Create(shelf, InventoryContainerKind.Shelf, 8).Value));
            Ok(stock.ReceiveSerializedItem(item, gpu, shelf, InventoryCondition.New, InventoryUnitCost.Create("EUR", 50).Value));
            var offers = ShelfOfferAuthority.Create(catalog, stock).Value;
            var offer = Id<ShelfOfferIdScope>("offer");
            Ok(offers.SetOffer(offer, gpu, shelf, "EUR", 100));
            var baskets = RetailBasketAuthority.Create(offers, stock).Value;
            var visits = CustomerVisitAuthority.Create(catalog, SimulationDuration.FromMilliseconds(500), 2).Value;
            var meetings = CustomerConsultationAuthority.Create(visits).Value;
            var actions = CustomerOfferDecisionActionAuthority.Create(offers, baskets, visits, meetings).Value;
            var empty = actions.CaptureSnapshot().Value;
            var visit = Id<CustomerVisitIdScope>("visit");
            var actor = Id<CustomerIdScope>("actor");
            Ok(visits.StartVisit(visit, Id<CustomerIntentIdScope>("intent"), actor, gpu, CustomerNeedKind.GraphicsUpgrade, At(1)));
            Ok(visits.MarkBrowseArrival(visit, At(2)));
            var browsing = visits.GetVisits().Single();
            Ok(meetings.RecordConsultation(Id<CustomerConsultationIdScope>("meeting"), browsing, At(3)));
            var owner = CustomerRetailIdentityBinding.Create(Id<CustomerRetailIdentityBindingIdScope>("binding"),
                actor, Id<RetailCustomerIdScope>("retail")).Value;
            var decision = CustomerOfferDecisionEvaluator.Evaluate(browsing, meetings.GetConsultations().Single(),
                offers.GetOffers().Single(), ShelfPrice.Create("EUR", buy ? 100 : 90).Value).Value;
            var id = Id<CustomerOfferDecisionActionIdScope>("action");
            OperationResult Apply(CustomerOfferDecisionActionAuthority target, CustomerOfferDecision source) => buy
                ? target.ApplyBuy(id, owner, source, Id<RetailBasketLineIdScope>("line"), Id<RetailBasketIdScope>("basket"),
                    item, Id<ReservationIdScope>("reservation"), Id<InventoryClaimIdScope>("claim"), At(4))
                : target.ApplyLeave(id, owner, source, At(4));
            Ok(Apply(actions, decision));
            Ok(offers.SetOffer(offer, gpu, shelf, "EUR", buy ? 120 : 80));
            var active = visits.CaptureSnapshot().Value;
            var history = actions.CaptureSnapshot().Value;
            var stale = (byte[])history.Clone();
            // The old price cannot claim the new offer revision.
            int offset = Encoding.ASCII.GetString(stale).IndexOf("offer", System.StringComparison.Ordinal);
            stale[offset + "offer".Length] = 2;
            if (buy)
            {
                Ok(visits.MarkCheckoutArrival(visit, At(5)));
                Ok(visits.BeginExit(visit, CustomerVisitExitReason.Fulfilled, At(6)));
                Ok(visits.MarkExitArrival(visit, At(7)));
                Assert.That(actions.CaptureSnapshot().IsFailure, Is.True);
            }
            var data = AssemblyBuildAuthorityTests.ReadFromSaveFile(new[] {
                new SaveSection("inventory", InventorySnapshot.SchemaVersion, stock.CaptureSnapshot().Value.CopyBytes()),
                new SaveSection("offers", ShelfOfferAuthority.SnapshotVersion, offers.CaptureSnapshot().Value),
                new SaveSection("basket", RetailBasketAuthority.SnapshotVersion, baskets.CaptureSnapshot().Value),
                new SaveSection("actors", CustomerVisitAuthority.SnapshotVersion, active),
                new SaveSection("later", CustomerVisitAuthority.SnapshotVersion, visits.CaptureSnapshot().Value),
                new SaveSection("stale", CustomerOfferDecisionActionAuthority.SnapshotVersion, stale),
                new SaveSection("actions", CustomerOfferDecisionActionAuthority.SnapshotVersion, history),
                new SaveSection("empty", CustomerOfferDecisionActionAuthority.SnapshotVersion, empty)
            });
            var inventory = InventoryAuthority.RestoreSnapshot(catalog, new InventorySnapshot(data["inventory"])).Value;
            var cart = RetailBasketAuthority.RestoreSnapshot(catalog, inventory, data["offers"], data["basket"]).Value;
            var people = CustomerVisitAuthority.RestoreSnapshot(catalog, data["actors"]).Value;
            OperationResult<CustomerOfferDecisionActionAuthority> Load(byte[] bytes) =>
                CustomerOfferDecisionActionAuthority.RestoreSnapshot(catalog, cart, people, bytes);
            var good = data["actions"];
            Assert.That(Load(data["empty"]).IsFailure, Is.True);
            Assert.That(Load(good.Take(good.Length - 1).ToArray()).IsFailure, Is.True);
            Assert.That(Load(data["stale"]).IsFailure, Is.True);
            var text = Encoding.ASCII.GetString(good);
            Assert.That(Load(Encoding.ASCII.GetBytes(text.Replace("meeting", "missing"))).IsFailure, Is.True);
            if (buy)
            {
                var ended = CustomerVisitAuthority.RestoreSnapshot(catalog, data["later"]).Value;
                Assert.That(CustomerOfferDecisionActionAuthority.RestoreSnapshot(catalog, cart, ended, good).IsFailure, Is.True);
                Assert.That(Load(Encoding.ASCII.GetBytes(text.Replace("action", "wrongx"))).IsFailure, Is.True);
                Assert.That(Load(Encoding.ASCII.GetBytes(text.Replace("retail", "others"))).IsFailure, Is.True);
            }

            var loaded = Load(good).Value;
            Assert.That(loaded.TryGetActionForVisit(visit, out var record), Is.True);
            Assert.That(record.SourceDecision, Is.EqualTo(decision));
            Assert.That(record.SourceDecision.Consultation, Is.SameAs(people.Consultations.GetConsultations().Single()));
            Assert.That(record.CustomerBinding, Is.EqualTo(owner));
            Assert.That(record.HasReservation, Is.EqualTo(buy));
            Ok(Apply(loaded, record.SourceDecision));
            Assert.That(loaded.CaptureSnapshot().Value, Is.EqualTo(good));
            Assert.That(cart.CaptureSnapshot().Value, Is.EqualTo(data["basket"]));
            Assert.That(people.CaptureSnapshot().Value, Is.EqualTo(data["actors"]));
            Assert.That(inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(data["inventory"]));
        }

        [Test]
        public void LegacyActionBasketRequiresValidatedHistoryBeforePaymentAndCanThenSaveAgain()
        {
            var gpu = Id<ProductDefinitionIdScope>("gpu");
            var product = ProductDefinition.Create(gpu, Id<ProductCategoryIdScope>("hardware"), "GPU",
                ProductTrackingPolicy.SerializedInstance, 365).Value;
            var catalog = ProductCatalog.Create(new[] { product }).Value;
            var stock = InventoryAuthority.Create(catalog).Value;
            var shelf = Id<ContainerIdScope>("shelf");
            Ok(stock.RegisterContainer(InventoryContainerDefinition.Create(shelf, InventoryContainerKind.Shelf, 8).Value));
            Ok(stock.ReceiveSerializedItem(Id<ItemInstanceIdScope>("a60"), gpu, shelf,
                InventoryCondition.New, InventoryUnitCost.Create("EUR", 42000).Value));
            var offers = ShelfOfferAuthority.Create(catalog, stock).Value;
            var offer = Id<ShelfOfferIdScope>("offer");
            Ok(offers.SetOffer(offer, gpu, shelf, "EUR", 54999));
            var basket = RetailBasketAuthority.Create(offers, stock).Value;
            var visits = CustomerVisitAuthority.Create(catalog, SimulationDuration.FromMilliseconds(60000), 2).Value;
            var meetings = CustomerConsultationAuthority.Create(visits).Value;
            var actor = Id<CustomerIdScope>("actor");
            var visit = Id<CustomerVisitIdScope>("visit");
            Ok(visits.StartVisit(visit, Id<CustomerIntentIdScope>("intent"), actor, gpu,
                CustomerNeedKind.GraphicsUpgrade, Time(10)));
            Ok(visits.MarkBrowseArrival(visit, Time(11)));
            var browsing = visits.GetVisits().Single();
            Ok(meetings.RecordConsultation(Id<CustomerConsultationIdScope>("meeting"), browsing, Time(12)));
            var owner = CustomerRetailIdentityBinding.Create(Id<CustomerRetailIdentityBindingIdScope>("owner"),
                actor, Id<RetailCustomerIdScope>("retail")).Value;
            var actions = CustomerOfferDecisionActionAuthority.Create(offers, basket, visits, meetings).Value;
            var decision = CustomerOfferDecisionEvaluator.Evaluate(browsing, meetings.GetConsultations().Single(),
                offers.GetOffers().Single(), ShelfPrice.Create("EUR", 60000).Value).Value;
            Ok(Request(actions, owner, decision));
            Ok(visits.MarkCheckoutArrival(visit, Time(14)));
            var stock2 = InventoryAuthority.RestoreSnapshot(catalog, stock.CaptureSnapshot().Value).Value;
            var people = CustomerVisitAuthority.RestoreSnapshot(catalog, visits.CaptureSnapshot().Value).Value;

            // V1 ends after the owner id. V2 additionally stores hash, currency, price and revision.
            var modern = basket.CaptureSnapshot().Value;
            int extra = 4 + 64 + 4 + 3 + 8 + 8;
            var missing = modern.Take(modern.Length - extra).Concat(new byte[4]).ToArray();
            Assert.That(RetailBasketAuthority.RestoreSnapshot(catalog, stock2,
                offers.CaptureSnapshot().Value, missing).IsFailure, Is.True);
            var legacy = modern.Take(modern.Length - extra).ToArray();
            legacy[0] = 1;
            var cart = RetailBasketAuthority.RestoreSnapshot(catalog, stock2,
                offers.CaptureSnapshot().Value, legacy).Value;
            var till = RetailCheckoutAuthority.Create(cart.OfferAuthority, cart, stock2).Value;
            Assert.That(Begin(till, owner).IsFailure, Is.True);
            Assert.That(cart.CaptureSnapshot().IsFailure, Is.True);
            var history = actions.CaptureSnapshot().Value;
            Assert.That(CustomerOfferDecisionActionAuthority.RestoreSnapshot(catalog, cart, people,
                history.Take(history.Length - 1).ToArray()).IsFailure, Is.True);
            Assert.That(Begin(till, owner).IsFailure, Is.True);
            var restored = CustomerOfferDecisionActionAuthority.RestoreSnapshot(catalog, cart, people, history).Value;
            Assert.That(cart.CaptureSnapshot().Value, Is.EqualTo(modern));
            Ok(cart.OfferAuthority.SetOffer(offer, gpu, shelf, "EUR", 65000));
            Ok(Begin(till, owner));
            // The original open checkout encoded the line id directly, without the
            // v2 empty-id marker and the 64-byte decision hash.
            var open = till.CaptureSnapshot().Value;
            int lineStart = Encoding.ASCII.GetString(open).IndexOf("line", StringComparison.Ordinal) - 4;
            int prefix = 4 + 4 + 64;
            var oldCheckout = open.Take(lineStart - prefix).Concat(open.Skip(lineStart)).ToArray();
            oldCheckout[0] = 1;
            till = RetailCheckoutAuthority.RestoreSnapshot(cart, oldCheckout).Value;
            Assert.That(till.CaptureSnapshot().Value, Is.EqualTo(open));
            var cash = CheckoutSettlementAuthority.Create(till).Value;
            Ok(Pay(cash));
            Ok(people.BeginExit(visit, CustomerVisitExitReason.Fulfilled, Time(15)));
            Ok(people.MarkExitArrival(visit, Time(16)));
            var saved = restored.CaptureSnapshot().Value;
            var stock3 = InventoryAuthority.RestoreSnapshot(catalog, stock2.CaptureSnapshot().Value).Value;
            var finalCart = RetailBasketAuthority.RestoreSnapshot(catalog, stock3,
                cart.OfferAuthority.CaptureSnapshot().Value, cart.CaptureSnapshot().Value).Value;
            var paid = RetailCheckoutAuthority.RestoreSnapshot(finalCart, till.CaptureSnapshot().Value).Value;
            var ledger = CheckoutSettlementAuthority.RestoreSnapshot(paid, cash.CaptureSnapshot().Value).Value;
            var finalVisits = CustomerVisitAuthority.RestoreSnapshot(catalog, people.CaptureSnapshot().Value).Value;
            Assert.That(CustomerOfferDecisionActionAuthority.RestoreSnapshot(catalog, finalCart,
                finalVisits, saved).IsSuccess, Is.True);
            Ok(Pay(ledger));
            Assert.That(ledger.TransactionCount, Is.EqualTo(1));
        }

        private static SimulationTimestamp Time(int tick) => SimulationTimestamp.Create(tick, tick * 1000L);
        private static readonly StableId<RetailCheckoutIdScope> Checkout = Id<RetailCheckoutIdScope>("checkout");
        private static readonly StableId<CustomerOfferDecisionActionIdScope> Buy = Id<CustomerOfferDecisionActionIdScope>("buy");

        private static OperationResult Begin(RetailCheckoutAuthority till, CustomerRetailIdentityBinding owner) =>
            till.BeginCheckout(Checkout, Id<RetailBasketIdScope>("basket"), owner.RetailCustomerId, Time(6));

        private static OperationResult Pay(CheckoutSettlementAuthority cash) => cash.SettleCashCheckout(
            Id<EconomyCheckoutSettlementIdScope>("cash"), Id<EconomyLedgerTransactionIdScope>("ledger"),
            Id<RetailCheckoutCompletionIdScope>("completion"), Checkout, "EUR", 54999, Time(7));

        private static OperationResult Request(CustomerOfferDecisionActionAuthority actions,
            CustomerRetailIdentityBinding owner, CustomerOfferDecision decision) =>
            actions.ApplyBuy(Buy, owner, decision, Id<RetailBasketLineIdScope>("line"), Id<RetailBasketIdScope>("basket"),
                Id<ItemInstanceIdScope>("a60"), Id<ReservationIdScope>("reservation"), Id<InventoryClaimIdScope>("claim"), Time(13));

        private static SaveSection[] GarageSale(ProductCatalog catalog, string customer, string binding,
            out CustomerOfferDecision decision, out CustomerRetailIdentityBinding owner)
        {
            var gpu = Id<ProductDefinitionIdScope>("gpu");
            var item = Id<ItemInstanceIdScope>("a60");
            var receiving = Id<ContainerIdScope>("receiving");
            var shelf = Id<ContainerIdScope>("shelf");
            var stock = InventoryAuthority.Create(catalog).Value;
            Ok(stock.RegisterContainer(InventoryContainerDefinition.Create(receiving, InventoryContainerKind.Receiving, 8).Value));
            Ok(stock.RegisterContainer(InventoryContainerDefinition.Create(shelf, InventoryContainerKind.Shelf, 8).Value));
            var orders = PurchaseOrderAuthority.Create(catalog).Value;
            var order = Id<PurchaseOrderIdScope>("order");
            var delivery = Id<DeliveryIdScope>("delivery");
            var cost = InventoryUnitCost.Create("EUR", 42000).Value;
            var intake = InventorySerializedIntake.Create(item, gpu, InventoryCondition.New, cost).Value;
            var manifest = DeliveryManifest.Create(delivery,
                InventoryIntake.Create(new[] { intake }, Array.Empty<InventoryBatchIntake>()).Value).Value;
            Ok(orders.PlaceOrder(order, Id<SupplierIdScope>("supplier"),
                new[] { PurchaseOrderLine.Create(gpu, 1, cost).Value }, Time(1)));
            Ok(orders.ConfirmOrder(order, delivery, Time(2), Time(3), Time(5)));
            Ok(orders.DispatchOrder(order, Time(3)));
            Ok(orders.RegisterArrival(order, manifest, Time(4)));
            Ok(orders.AcceptDelivery(order, receiving, stock, Time(5)));
            Ok(stock.TransferSerializedItem(item, shelf));

            var offers = ShelfOfferAuthority.Create(catalog, stock).Value;
            var offer = Id<ShelfOfferIdScope>("offer");
            Ok(offers.SetOffer(offer, gpu, shelf, "EUR", 54999));
            var cart = RetailBasketAuthority.Create(offers, stock).Value;
            var till = RetailCheckoutAuthority.Create(offers, cart, stock).Value;
            var cash = CheckoutSettlementAuthority.Create(till).Value;
            var visits = CustomerVisitAuthority.Create(catalog, SimulationDuration.FromMilliseconds(60000), 2).Value;
            var meetings = CustomerConsultationAuthority.Create(visits).Value;
            var actions = CustomerOfferDecisionActionAuthority.Create(offers, cart, visits, meetings).Value;
            var empty = actions.CaptureSnapshot().Value;
            var visit = Id<CustomerVisitIdScope>("visit");
            var actor = Id<CustomerIdScope>("actor");
            Ok(visits.StartVisit(visit, Id<CustomerIntentIdScope>("intent"), actor, gpu, CustomerNeedKind.GraphicsUpgrade, Time(10)));
            Ok(visits.MarkBrowseArrival(visit, Time(11)));
            var browsing = visits.GetVisits().Single();
            Ok(meetings.RecordConsultation(Id<CustomerConsultationIdScope>("meeting"), browsing, Time(12)));
            owner = CustomerRetailIdentityBinding.Create(Id<CustomerRetailIdentityBindingIdScope>(binding),
                actor, Id<RetailCustomerIdScope>(customer)).Value;
            decision = CustomerOfferDecisionEvaluator.Evaluate(browsing, meetings.GetConsultations().Single(),
                offers.GetOffers().Single(), ShelfPrice.Create("EUR", 60000).Value).Value;
            Ok(Request(actions, owner, decision));
            var navigating = visits.CaptureSnapshot().Value;
            Ok(visits.MarkCheckoutArrival(visit, Time(14)));
            Ok(offers.SetOffer(offer, gpu, shelf, "EUR", 64000));
            Ok(Begin(till, owner));
            Assert.That(till.GetCheckouts().Single().TotalMinorUnits, Is.EqualTo(54999));
            Ok(Pay(cash));
            var sold = actions.CaptureSnapshot().Value;
            Ok(visits.BeginExit(visit, CustomerVisitExitReason.Fulfilled, Time(15)));
            Assert.That(actions.CaptureSnapshot().Value, Is.EqualTo(sold));
            Ok(visits.MarkExitArrival(visit, Time(16)));
            Ok(offers.SetOffer(offer, gpu, shelf, "EUR", 65000));
            return new[] {
                new SaveSection("inventory", InventorySnapshot.SchemaVersion, stock.CaptureSnapshot().Value.CopyBytes()),
                new SaveSection("orders", PurchaseOrderAuthority.SnapshotVersion, orders.CaptureSnapshot().Value),
                new SaveSection("offers", ShelfOfferAuthority.SnapshotVersion, offers.CaptureSnapshot().Value),
                new SaveSection("basket", RetailBasketAuthority.SnapshotVersion, cart.CaptureSnapshot().Value),
                new SaveSection("checkout", RetailCheckoutAuthority.SnapshotVersion, till.CaptureSnapshot().Value),
                new SaveSection("cash", CheckoutSettlementAuthority.SnapshotVersion, cash.CaptureSnapshot().Value),
                new SaveSection("actors", CustomerVisitAuthority.SnapshotVersion, visits.CaptureSnapshot().Value),
                new SaveSection("actions", CustomerOfferDecisionActionAuthority.SnapshotVersion, actions.CaptureSnapshot().Value),
                new SaveSection("early", CustomerVisitAuthority.SnapshotVersion, navigating),
                new SaveSection("empty", CustomerOfferDecisionActionAuthority.SnapshotVersion, empty)
            };
        }

        [Test]
        public void PaidGarageVisitOpensTwiceWithoutDuplicatingBuyOrCash()
        {
            var product = ProductDefinition.Create(Id<ProductDefinitionIdScope>("gpu"), Id<ProductCategoryIdScope>("hardware"),
                "Northstar A60", ProductTrackingPolicy.SerializedInstance, 365).Value;
            var catalog = ProductCatalog.Create(new[] { product }).Value;
            var parts = GarageSale(catalog, "retail", "binding", out var decision, out var owner);
            var foreign = AssemblyBuildAuthorityTests.ReadFromSaveFile(GarageSale(catalog, "other", "binding", out _, out _));
            var rebound = AssemblyBuildAuthorityTests.ReadFromSaveFile(GarageSale(catalog, "retail", "changed", out _, out _));
            var contract = new SaveContract(1, new string('a', 64), new string('b', 64), parts.Select(x => x.Schema).ToArray());
            var slot = Guid.NewGuid();
            var dir = Path.Combine(Path.GetTempPath(), slot.ToString("N"));
            try
            {
                var save = new SaveSnapshot(slot, Guid.NewGuid(), 1, 1, contract.BuildFingerprint, contract.CatalogFingerprint, parts);
                Assert.That(new AtomicSaveStore(dir, contract).Write(save, default).IsSuccess, Is.True);
                for (int i = 0; i < 2; i++)
                {
                    var bytes = new AtomicSaveStore(dir, contract).Read(slot).Value.Snapshot.Sections
                        .ToDictionary(x => x.Schema.Id, x => x.CopyPayload());
                    VerifySale(catalog, bytes, foreign, rebound, owner, decision);
                }
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        private static void VerifySale(ProductCatalog catalog, Dictionary<string, byte[]> bytes,
            Dictionary<string, byte[]> foreign, Dictionary<string, byte[]> rebound,
            CustomerRetailIdentityBinding owner, CustomerOfferDecision decision)
        {
            var stock = InventoryAuthority.RestoreSnapshot(catalog, new InventorySnapshot(bytes["inventory"])).Value;
            var orders = PurchaseOrderAuthority.RestoreSnapshot(catalog, stock, bytes["orders"]).Value;
            RetailBasketAuthority Cart() => RetailBasketAuthority.RestoreSnapshot(catalog, stock, bytes["offers"], bytes["basket"]).Value;
            var cart = Cart();
            var visits = CustomerVisitAuthority.RestoreSnapshot(catalog, bytes["actors"]).Value;
            OperationResult<CustomerOfferDecisionActionAuthority> Load(byte[] payload) =>
                CustomerOfferDecisionActionAuthority.RestoreSnapshot(catalog, cart, visits, payload);
            Assert.That(RetailCheckoutAuthority.RestoreSnapshot(cart, foreign["checkout"]).IsFailure, Is.True);
            Assert.That(RetailCheckoutAuthority.RestoreSnapshot(cart, rebound["checkout"]).IsFailure, Is.True);
            var till = RetailCheckoutAuthority.RestoreSnapshot(cart, bytes["checkout"]).Value;
            Assert.That(Load(bytes["actions"]).IsFailure, Is.True);
            var cash = CheckoutSettlementAuthority.RestoreSnapshot(till, bytes["cash"]).Value;
            Assert.That(CustomerOfferDecisionActionAuthority.RestoreSnapshot(catalog, Cart(), visits, bytes["actions"]).IsFailure, Is.True);
            var early = CustomerVisitAuthority.RestoreSnapshot(catalog, bytes["early"]).Value;
            Assert.That(CustomerOfferDecisionActionAuthority.RestoreSnapshot(catalog, cart, early, bytes["actions"]).IsFailure, Is.True);
            Assert.That(Load(bytes["empty"]).IsFailure, Is.True);
            Assert.That(Load(foreign["actions"]).IsFailure, Is.True);
            Assert.That(Load(rebound["actions"]).IsFailure, Is.True);

            var actions = Load(bytes["actions"]).Value;
            Assert.That(actions.TryGetAction(Buy, out var original), Is.True);
            Assert.That(original.SourceDecision, Is.EqualTo(decision));
            Assert.That(original.SourceDecision.Consultation, Is.SameAs(visits.Consultations.GetConsultations().Single()));
            Assert.That(visits.GetVisits().Single().State, Is.EqualTo(CustomerVisitState.Exited));
            Ok(Request(actions, owner, decision));
            Ok(Begin(till, owner));
            Ok(Pay(cash));
            Assert.That(actions.Count, Is.EqualTo(1));
            Assert.That(stock.ReservationCount, Is.Zero);
            Assert.That(stock.SerializedItemCount, Is.Zero);
            Assert.That(cart.Count, Is.Zero);
            Assert.That(cash.TransactionCount, Is.EqualTo(1));
            Assert.That(cash.SettlementCount, Is.EqualTo(1));
            Assert.That(actions.CaptureSnapshot().Value, Is.EqualTo(bytes["actions"]));
            Assert.That(till.CaptureSnapshot().Value, Is.EqualTo(bytes["checkout"]));
            Assert.That(cash.CaptureSnapshot().Value, Is.EqualTo(bytes["cash"]));
            Assert.That(visits.CaptureSnapshot().Value, Is.EqualTo(bytes["actors"]));
            Assert.That(orders.CaptureSnapshot().Value, Is.EqualTo(bytes["orders"]));
            Assert.That(stock.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(bytes["inventory"]));
        }
    }
}
