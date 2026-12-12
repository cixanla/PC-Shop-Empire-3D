using System.Linq;
using System.Text;
using NUnit.Framework;
using PCShopEmpire3D.Actors;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Core.Time;
using PCShopEmpire3D.Inventory;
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
    }
}
