using System;
using System.Linq;
using System.Text;
using NUnit.Framework;
using PCShopEmpire3D.Actors;
using PCShopEmpire3D.Core.Time;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Retail;
using PCShopEmpire3D.Save;
using PCShopEmpire3D.Tests.EditMode.Assembly;

namespace PCShopEmpire3D.Tests.EditMode.Retail
{
    public sealed class ShelfOfferAuthorityTests
    {
        private static readonly StableId<ProductDefinitionIdScope> ProductId =
            StableId<ProductDefinitionIdScope>.Parse("catalog.gpu.tests-a60");
        private static readonly StableId<ProductDefinitionIdScope> SecondProductId =
            StableId<ProductDefinitionIdScope>.Parse("catalog.gpu.tests-b70");
        private static readonly StableId<ContainerIdScope> ShelfId =
            StableId<ContainerIdScope>.Parse("inventory.container.tests-shelf-a");
        private static readonly StableId<ContainerIdScope> SecondShelfId =
            StableId<ContainerIdScope>.Parse("inventory.container.tests-shelf-b");
        private static readonly StableId<ContainerIdScope> ReceivingId =
            StableId<ContainerIdScope>.Parse("inventory.container.tests-receiving");
        private static readonly StableId<ShelfOfferIdScope> OfferId =
            StableId<ShelfOfferIdScope>.Parse("retail.offer.tests-a60-shelf-a");

        private static readonly StableId<ShelfOfferIdScope> SecondOfferId =
            StableId<ShelfOfferIdScope>.Parse("retail.offer.tests-a60-shelf-b");

        [Test]
        public void EmptyOffersResumeOnTheRestoredInventory()
        {
            var f = CreateFixture();
            var catalog = CreateFixture().Catalog;
            var (stock, bytes) = ReadFromDisk(f, catalog);
            var loaded = ShelfOfferAuthority.RestoreSnapshot(catalog, stock, bytes).Value;
            Assert.That(loaded.Count, Is.Zero);
            Assert.That(loaded.Revision, Is.Zero);
            Assert.That(loaded.CaptureSnapshot().Value, Is.EqualTo(bytes));
            var added = StableId<ContainerIdScope>.Parse("shelf.after-load");
            RegisterContainer(stock, added, InventoryContainerKind.Shelf);
            Assert.That(loaded.SetOffer(OfferId, ProductId, added, "EUR", 100).IsSuccess, Is.True);
            Assert.That(f.Offers.SetOffer(OfferId, ProductId, added, "EUR", 100).Error,
                Is.EqualTo(RetailFailures.UnknownShelfContainer));
        }

        [Test]
        public void TwoRepricedShelvesKeepTheirLabelsAndRevisionsAfterConsumption()
        {
            var f = CreateFixture();
            var item = StableId<ItemInstanceIdScope>.Parse("item.gpu");
            var reservation = StableId<ReservationIdScope>.Parse("reservation.gpu");
            Assert.That(f.Inventory.ReceiveSerializedItem(item, ProductId, ShelfId, InventoryCondition.New,
                InventoryUnitCost.Create("EUR", 42000).Value).IsSuccess, Is.True);
            Assert.That(f.Offers.SetOffer(SecondOfferId, ProductId, SecondShelfId, "USD", 50000).IsSuccess, Is.True);
            Assert.That(PublishDefault(f).IsSuccess, Is.True);
            Assert.That(f.Offers.SetOffer(OfferId, ProductId, ShelfId, "EUR", 52000).IsSuccess, Is.True);
            Assert.That(f.Offers.SetOffer(SecondOfferId, ProductId, SecondShelfId, "USD", 49000).IsSuccess, Is.True);
            Assert.That(f.Inventory.ReserveSerializedItem(reservation,
                StableId<InventoryClaimIdScope>.Parse("claim.gpu"), item).IsSuccess, Is.True);
            Assert.That(f.Inventory.ConsumeReservation(reservation).IsSuccess, Is.True);

            var (stock, bytes) = ReadFromDisk(f);
            var loaded = ShelfOfferAuthority.RestoreSnapshot(f.Catalog, stock, bytes).Value;
            Assert.That(loaded.GetOffers().Select(o => o.Id), Is.EqualTo(new[] { OfferId, SecondOfferId }));
            Assert.That(loaded.TryGetOfferForShelfProduct(ShelfId, ProductId, out var first), Is.True);
            Assert.That(first.Price, Is.EqualTo(ShelfPrice.Create("EUR", 52000).Value));
            Assert.That(first.OfferRevision, Is.EqualTo(2));
            Assert.That(loaded.SetOffer(OfferId, ProductId, ShelfId, "EUR", 52000).IsSuccess, Is.True);
            Assert.That(loaded.SetOffer(OfferId, SecondProductId, ShelfId, "EUR", 1).Error,
                Is.EqualTo(RetailFailures.OfferIdentityConflict));
            Assert.That(loaded.SetOffer(StableId<ShelfOfferIdScope>.Parse("third"), ProductId, ShelfId, "EUR", 1).Error,
                Is.EqualTo(RetailFailures.DuplicateShelfProduct));
            Assert.That(loaded.CaptureSnapshot().Value, Is.EqualTo(bytes));
            Assert.That(loaded.Revision, Is.EqualTo(4));
            Assert.That(loaded.SetOffer(OfferId, ProductId, ShelfId, "EUR", 51000).IsSuccess, Is.True);
            Assert.That(loaded.Revision, Is.EqualTo(5));
            Assert.That(loaded.GetOffers().Select(o => o.OfferRevision), Is.EqualTo(new long[] { 3, 2 }));
            Assert.That(loaded.GetOffers()[1].Price, Is.EqualTo(ShelfPrice.Create("USD", 49000).Value));
            Assert.That(stock.GetTotalQuantity(ProductId).Value, Is.Zero);
            Assert.That(stock.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(f.Inventory.CaptureSnapshot().Value.CopyBytes()));
        }

        [Test]
        public void ReturningToTheSamePriceDoesNotReviveAnOldDecisionAfterLoad()
        {
            var f = CreateFixture();
            Assert.That(PublishDefault(f).IsSuccess, Is.True);
            Assert.That(f.Offers.TryGetOffer(OfferId, out var old), Is.True);
            Assert.That(f.Offers.SetOffer(OfferId, ProductId, ShelfId, "EUR", 51000).IsSuccess, Is.True);
            Assert.That(PublishDefault(f).IsSuccess, Is.True);
            var (stock, bytes) = ReadFromDisk(f);
            var loaded = ShelfOfferAuthority.RestoreSnapshot(f.Catalog, stock, bytes).Value;
            Assert.That(loaded.TryGetOffer(OfferId, out var current), Is.True);
            Assert.That(current.Price, Is.EqualTo(old.Price));
            Assert.That(current.OfferRevision, Is.EqualTo(3));

            var visits = CustomerVisitAuthority.Create(f.Catalog, SimulationDuration.FromMilliseconds(60000),
                CustomerVisitAuthority.RequiredRouteAttemptLimit).Value;
            var meetings = CustomerConsultationAuthority.Create(visits).Value;
            var customer = StableId<CustomerIdScope>.Parse("customer");
            var visit = StableId<CustomerVisitIdScope>.Parse("visit");
            var meeting = StableId<CustomerConsultationIdScope>.Parse("meeting");
            SimulationTimestamp At(int tick) => SimulationTimestamp.Create(tick, tick * 1000L);
            Assert.That(visits.StartVisit(visit, StableId<CustomerIntentIdScope>.Parse("intent"), customer,
                ProductId, CustomerNeedKind.GraphicsUpgrade, At(1)).IsSuccess, Is.True);
            Assert.That(visits.MarkBrowseArrival(visit, At(2)).IsSuccess, Is.True);
            Assert.That(visits.TryGetVisit(visit, out var browsing), Is.True);
            Assert.That(meetings.RecordConsultation(meeting, browsing, At(3)).IsSuccess, Is.True);
            Assert.That(meetings.TryGetConsultation(meeting, out var consultation), Is.True);
            var binding = CustomerRetailIdentityBinding.Create(StableId<CustomerRetailIdentityBindingIdScope>.Parse("binding"),
                customer, StableId<RetailCustomerIdScope>.Parse("retail.customer")).Value;
            var actions = CustomerOfferDecisionActionAuthority.Create(loaded,
                RetailBasketAuthority.Create(loaded, stock).Value, visits, meetings).Value;
            OperationResult Decline(ShelfOfferRecord offer) => actions.ApplyLeave(
                StableId<CustomerOfferDecisionActionIdScope>.Parse("decline"), binding,
                CustomerOfferDecisionEvaluator.Evaluate(browsing, consultation, offer,
                    ShelfPrice.Create("EUR", 50000).Value).Value, At(4));

            Assert.That(Decline(old).Error, Is.EqualTo(CustomerOfferDecisionActionFailures.DecisionStale));
            Assert.That(actions.Revision, Is.Zero);
            Assert.That(loaded.CaptureSnapshot().Value, Is.EqualTo(bytes));
            Assert.That(Decline(current).IsSuccess, Is.True);
        }

        [Test]
        public void ConflictingOrCorruptRowsAllowCleanRetryOnTheSameStock()
        {
            var f = CreateFixture();
            Assert.That(PublishDefault(f).IsSuccess, Is.True);
            Assert.That(f.Offers.SetOffer(SecondOfferId, ProductId, SecondShelfId, "EUR", 51000).IsSuccess, Is.True);
            var (stock, bytes) = ReadFromDisk(f);
            bool Load(byte[] data) => ShelfOfferAuthority.RestoreSnapshot(f.Catalog, stock, data).IsSuccess;
            Assert.That(ShelfOfferAuthority.RestoreSnapshot(CreateFixture().Catalog, stock, bytes).IsFailure, Is.True);
            Assert.That(ShelfOfferAuthority.RestoreSnapshot(f.Catalog, f.Inventory, bytes).IsFailure, Is.True);
            Assert.That(Load(bytes.Take(bytes.Length - 1).ToArray()), Is.False);
            Assert.That(Load(bytes.Concat(new byte[] { 0 }).ToArray()), Is.False);
            void Reject(int offset, byte value)
            {
                var invalid = (byte[])bytes.Clone();
                invalid[offset] = value;
                Assert.That(Load(invalid), Is.False);
            }
            Reject(0, 2); // Unsupported version
            Reject(4, 3); // Revision disagrees with the offer revisions
            Reject(bytes.Length - 8, 0); // Zero offer revision
            Reject(bytes.Length - 9, 1); // Price exceeds the limit
            var text = Encoding.ASCII.GetString(bytes);
            int LastByte(string key) => text.LastIndexOf(key, StringComparison.Ordinal) + key.Length - 1;
            Reject(LastByte("EUR"), (byte)'r');
            Reject(LastByte(ProductId.Value), (byte)'x');
            Reject(LastByte(SecondOfferId.Value), (byte)'a'); // Duplicate offer ID
            Reject(LastByte(SecondShelfId.Value), (byte)'a'); // Duplicate shelf/product
            Reject(LastByte(SecondShelfId.Value), (byte)'x'); // Unknown shelf
            Assert.That(Load(bytes), Is.True);
            Assert.That(stock.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(f.Inventory.CaptureSnapshot().Value.CopyBytes()));
        }

        private static (InventoryAuthority Stock, byte[] Offers) ReadFromDisk(Fixture f, ProductCatalog catalog = null)
        {
            var bytes = f.Offers.CaptureSnapshot().Value;
            var sections = AssemblyBuildAuthorityTests.ReadFromSaveFile(new[]
            {
                new SaveSection("inventory", InventorySnapshot.SchemaVersion, f.Inventory.CaptureSnapshot().Value.CopyBytes()),
                new SaveSection("shelf-offers", ShelfOfferAuthority.SnapshotVersion, bytes)
            });
            Assert.That(sections["shelf-offers"], Is.EqualTo(f.Offers.CaptureSnapshot().Value));
            var stock = InventoryAuthority.RestoreSnapshot(catalog ?? f.Catalog, new InventorySnapshot(sections["inventory"])).Value;
            return (stock, sections["shelf-offers"]);
        }

        [Test]
        public void CreateRequiresCatalogAndInventory()
        {
            Fixture fixture = CreateFixture();

            Assert.That(ShelfOfferAuthority.Create(null, fixture.Inventory).Error,
                Is.EqualTo(RetailFailures.MissingCatalog));
            Assert.That(ShelfOfferAuthority.Create(fixture.Catalog, null).Error,
                Is.EqualTo(RetailFailures.MissingInventory));
        }

        [Test]
        public void ValidOfferPublishesStableIdentityAndIntegerMinorUnits()
        {
            Fixture fixture = CreateFixture();

            OperationResult result = fixture.Offers.SetOffer(
                OfferId,
                ProductId,
                ShelfId,
                "EUR",
                54_999);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(fixture.Offers.Revision, Is.EqualTo(1));
            Assert.That(fixture.Offers.Count, Is.EqualTo(1));
            Assert.That(fixture.Offers.TryGetOffer(OfferId, out ShelfOfferRecord offer), Is.True);
            Assert.That(offer.ProductId, Is.EqualTo(ProductId));
            Assert.That(offer.ShelfContainerId, Is.EqualTo(ShelfId));
            Assert.That(offer.Price.Currency.Value, Is.EqualTo("EUR"));
            Assert.That(offer.Price.MinorUnits, Is.EqualTo(54_999));
            Assert.That(offer.OfferRevision, Is.EqualTo(1));
            Assert.That(fixture.Offers.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void RepeatingExactCommandIsIdempotent()
        {
            Fixture fixture = CreateFixture();
            Assert.That(PublishDefault(fixture).IsSuccess, Is.True);
            long revision = fixture.Offers.Revision;

            OperationResult repeated = PublishDefault(fixture);

            Assert.That(repeated.IsSuccess, Is.True);
            Assert.That(fixture.Offers.Revision, Is.EqualTo(revision));
            Assert.That(fixture.Offers.Count, Is.EqualTo(1));
            Assert.That(fixture.Offers.TryGetOffer(OfferId, out ShelfOfferRecord offer), Is.True);
            Assert.That(offer.OfferRevision, Is.EqualTo(1));
        }

        [Test]
        public void ManualPriceUpdateChangesOnlyOneOfferAndOneRevision()
        {
            Fixture fixture = CreateFixture();
            Assert.That(PublishDefault(fixture).IsSuccess, Is.True);

            OperationResult update = fixture.Offers.SetOffer(
                OfferId,
                ProductId,
                ShelfId,
                "EUR",
                52_499);

            Assert.That(update.IsSuccess, Is.True);
            Assert.That(fixture.Offers.Revision, Is.EqualTo(2));
            Assert.That(fixture.Offers.Count, Is.EqualTo(1));
            Assert.That(fixture.Offers.TryGetOffer(OfferId, out ShelfOfferRecord offer), Is.True);
            Assert.That(offer.Price.MinorUnits, Is.EqualTo(52_499));
            Assert.That(offer.OfferRevision, Is.EqualTo(2));
        }

        [TestCase(null, 54999, "retail.currency.invalid")]
        [TestCase("eur", 54999, "retail.currency.invalid")]
        [TestCase("EURO", 54999, "retail.currency.invalid")]
        [TestCase("EUR", 0, "retail.price.invalid")]
        [TestCase("EUR", -1, "retail.price.invalid")]
        [TestCase("EUR", ShelfPrice.MaximumMinorUnits + 1, "retail.price.limit")]
        public void InvalidMoneyNeverMutatesAuthority(
            string currency,
            long minorUnits,
            string expectedFailure)
        {
            Fixture fixture = CreateFixture();

            OperationResult result = fixture.Offers.SetOffer(
                OfferId,
                ProductId,
                ShelfId,
                currency,
                minorUnits);

            Assert.That(result.Error.Code, Is.EqualTo(expectedFailure));
            Assert.That(fixture.Offers.Revision, Is.Zero);
            Assert.That(fixture.Offers.Count, Is.Zero);
        }

        [Test]
        public void UnknownOrNonShelfDependenciesNeverMutateAuthority()
        {
            Fixture fixture = CreateFixture();
            StableId<ProductDefinitionIdScope> unknownProduct =
                StableId<ProductDefinitionIdScope>.Parse("catalog.gpu.unknown");
            StableId<ContainerIdScope> unknownShelf =
                StableId<ContainerIdScope>.Parse("inventory.container.unknown-shelf");

            AssertNoMutation(
                fixture,
                fixture.Offers.SetOffer(OfferId, unknownProduct, ShelfId, "EUR", 54_999),
                RetailFailures.UnknownProduct);
            AssertNoMutation(
                fixture,
                fixture.Offers.SetOffer(OfferId, ProductId, unknownShelf, "EUR", 54_999),
                RetailFailures.UnknownShelfContainer);
            AssertNoMutation(
                fixture,
                fixture.Offers.SetOffer(OfferId, ProductId, ReceivingId, "EUR", 54_999),
                RetailFailures.ContainerIsNotShelf);
        }

        [Test]
        public void OfferIdentityConflictAndDuplicateShelfProductNeverMutatePublishedState()
        {
            Fixture fixture = CreateFixture();
            Assert.That(PublishDefault(fixture).IsSuccess, Is.True);
            long revision = fixture.Offers.Revision;
            StableId<ShelfOfferIdScope> duplicateId =
                StableId<ShelfOfferIdScope>.Parse("retail.offer.tests-duplicate");

            OperationResult identityConflict = fixture.Offers.SetOffer(
                OfferId,
                SecondProductId,
                SecondShelfId,
                "EUR",
                44_999);
            OperationResult duplicatePosition = fixture.Offers.SetOffer(
                duplicateId,
                ProductId,
                ShelfId,
                "EUR",
                44_999);

            Assert.That(identityConflict.Error, Is.EqualTo(RetailFailures.OfferIdentityConflict));
            Assert.That(duplicatePosition.Error, Is.EqualTo(RetailFailures.DuplicateShelfProduct));
            Assert.That(fixture.Offers.Revision, Is.EqualTo(revision));
            Assert.That(fixture.Offers.Count, Is.EqualTo(1));
            Assert.That(fixture.Offers.TryGetOffer(OfferId, out ShelfOfferRecord offer), Is.True);
            Assert.That(offer.Price.MinorUnits, Is.EqualTo(54_999));
        }

        [Test]
        public void QueriesAreDeterministicAndResolveShelfProductIdentity()
        {
            Fixture fixture = CreateFixture();
            StableId<ShelfOfferIdScope> laterId =
                StableId<ShelfOfferIdScope>.Parse("retail.offer.z-second");
            Assert.That(fixture.Offers.SetOffer(
                laterId,
                SecondProductId,
                SecondShelfId,
                "EUR",
                42_999).IsSuccess, Is.True);
            Assert.That(PublishDefault(fixture).IsSuccess, Is.True);

            Assert.That(fixture.Offers.GetOffers()[0].Id, Is.EqualTo(OfferId));
            Assert.That(fixture.Offers.GetOffers()[1].Id, Is.EqualTo(laterId));
            Assert.That(fixture.Offers.TryGetOfferForShelfProduct(
                ShelfId,
                ProductId,
                out ShelfOfferRecord resolved), Is.True);
            Assert.That(resolved.Id, Is.EqualTo(OfferId));
        }

        private static OperationResult PublishDefault(Fixture fixture)
        {
            return fixture.Offers.SetOffer(OfferId, ProductId, ShelfId, "EUR", 54_999);
        }

        private static void AssertNoMutation(
            Fixture fixture,
            OperationResult result,
            Failure expectedFailure)
        {
            Assert.That(result.Error, Is.EqualTo(expectedFailure));
            Assert.That(fixture.Offers.Revision, Is.Zero);
            Assert.That(fixture.Offers.Count, Is.Zero);
        }

        private static Fixture CreateFixture()
        {
            ProductDefinition first = CreateProduct(ProductId, "Test A60");
            ProductDefinition second = CreateProduct(SecondProductId, "Test B70");
            ProductCatalog catalog = ProductCatalog.Create(new[] { first, second }).Value;
            InventoryAuthority inventory = InventoryAuthority.Create(catalog).Value;
            RegisterContainer(inventory, ShelfId, InventoryContainerKind.Shelf);
            RegisterContainer(inventory, SecondShelfId, InventoryContainerKind.Shelf);
            RegisterContainer(inventory, ReceivingId, InventoryContainerKind.Receiving);
            ShelfOfferAuthority offers = ShelfOfferAuthority.Create(catalog, inventory).Value;
            return new Fixture(catalog, inventory, offers);
        }

        private static ProductDefinition CreateProduct(
            StableId<ProductDefinitionIdScope> productId,
            string name)
        {
            return ProductDefinition.Create(
                productId,
                StableId<ProductCategoryIdScope>.Parse("catalog.category.graphics-cards"),
                name,
                ProductTrackingPolicy.SerializedInstance,
                1095).Value;
        }

        private static void RegisterContainer(
            InventoryAuthority inventory,
            StableId<ContainerIdScope> containerId,
            InventoryContainerKind kind)
        {
            Assert.That(inventory.RegisterContainer(
                InventoryContainerDefinition.Create(containerId, kind, 8).Value).IsSuccess,
                Is.True);
        }

        private readonly struct Fixture
        {
            public Fixture(
                ProductCatalog catalog,
                InventoryAuthority inventory,
                ShelfOfferAuthority offers)
            {
                Catalog = catalog;
                Inventory = inventory;
                Offers = offers;
            }

            public ProductCatalog Catalog { get; }

            public InventoryAuthority Inventory { get; }

            public ShelfOfferAuthority Offers { get; }
        }
    }
}
