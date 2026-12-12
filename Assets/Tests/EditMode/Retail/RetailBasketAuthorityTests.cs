using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using PCShopEmpire3D.Actors;
using PCShopEmpire3D.Core.Time;
using PCShopEmpire3D.Economy;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Retail;
using PCShopEmpire3D.Save;
using PCShopEmpire3D.Tests.EditMode.Assembly;

namespace PCShopEmpire3D.Tests.EditMode.Retail
{
    public sealed class RetailBasketAuthorityTests
    {
        private static readonly StableId<ProductDefinitionIdScope> ProductId =
            StableId<ProductDefinitionIdScope>.Parse("catalog.gpu.basket-a60");
        private static readonly StableId<ProductDefinitionIdScope> OtherProductId =
            StableId<ProductDefinitionIdScope>.Parse("catalog.gpu.basket-b70");
        private static readonly StableId<ContainerIdScope> ShelfId =
            StableId<ContainerIdScope>.Parse("inventory.container.basket-shelf-a");
        private static readonly StableId<ContainerIdScope> ReceivingId =
            StableId<ContainerIdScope>.Parse("inventory.container.basket-receiving");
        private static readonly StableId<ItemInstanceIdScope> ItemId =
            StableId<ItemInstanceIdScope>.Parse("inventory.item.basket-a60-001");

        private static readonly StableId<ShelfOfferIdScope> OfferId =
            StableId<ShelfOfferIdScope>.Parse("retail.offer.basket-a60");
        private static readonly StableId<RetailBasketLineIdScope> LineId =
            StableId<RetailBasketLineIdScope>.Parse("retail.basket-line.a60-001");
        private static readonly StableId<RetailBasketIdScope> BasketId =
            StableId<RetailBasketIdScope>.Parse("retail.basket.customer-001");
        private static readonly StableId<RetailCustomerIdScope> CustomerId =
            StableId<RetailCustomerIdScope>.Parse("retail.customer.walk-in-001");
        private static readonly StableId<ReservationIdScope> ReservationId =
            StableId<ReservationIdScope>.Parse("inventory.reservation.basket-a60-001");
        private static readonly StableId<InventoryClaimIdScope> ClaimId =
            StableId<InventoryClaimIdScope>.Parse("inventory.claim.basket-customer-001");

        [Test]
        public void RestoredSelectionReplaysAndReleasesWithoutReservingTwice()
        {
            var f = RoundTrip(CreateFixture());
            Assert.That(ReserveDefault(f).IsSuccess, Is.True);
            var loaded = RoundTrip(f);
            long revision = loaded.Inventory.Revision;
            Assert.That(ReserveDefault(loaded).IsSuccess, Is.True);
            Assert.That(loaded.Inventory.Revision, Is.EqualTo(revision));
            Assert.That(loaded.Baskets.Revision, Is.EqualTo(1));
            Assert.That(loaded.Baskets.ReleaseLine(LineId).IsSuccess, Is.True);
            Assert.That(loaded.Inventory.Revision, Is.EqualTo(revision + 1));
            Assert.That(f.Inventory.ReservationCount, Is.EqualTo(1));

            var released = RoundTrip(loaded);
            Assert.That(released.Baskets.Count, Is.Zero);
            Assert.That(released.Baskets.Revision, Is.EqualTo(2));
            Assert.That(released.Inventory.GetAvailableQuantity(ProductId).Value, Is.EqualTo(1));
            Assert.That(released.Baskets.ReleaseLine(LineId).Error, Is.EqualTo(RetailBasketFailures.UnknownLine));
            Assert.That(ReserveDefault(released).IsSuccess, Is.True);
        }

        [Test]
        public void CashConsumptionRemovesTwoLinesInOneRevisionAndLeavesHistoryOnTheCompletion()
        {
            var f = CreateFixture(true);
            Assert.That(ReserveDefault(f).IsSuccess, Is.True);
            Assert.That(f.Baskets.ReserveSerializedOffer(StableId<RetailBasketLineIdScope>.Parse("line.b"),
                BasketId, CustomerId, StableId<ShelfOfferIdScope>.Parse("retail.offer.basket-b70"),
                StableId<ItemInstanceIdScope>.Parse("inventory.item.basket-b70-001"),
                StableId<ReservationIdScope>.Parse("reservation.b"), ClaimId).IsSuccess, Is.True);
            f = RoundTrip(f);
            var checkout = RetailCheckoutAuthority.Create(f.Offers, f.Baskets, f.Inventory).Value;
            var cash = CheckoutSettlementAuthority.Create(checkout).Value;
            var id = StableId<RetailCheckoutIdScope>.Parse("checkout");
            var completion = StableId<RetailCheckoutCompletionIdScope>.Parse("completion");
            Assert.That(checkout.BeginCheckout(id, BasketId, CustomerId, At(5)).IsSuccess, Is.True);
            var settlement = StableId<EconomyCheckoutSettlementIdScope>.Parse("sale");
            var transaction = StableId<EconomyLedgerTransactionIdScope>.Parse("ledger");
            OperationResult Pay() => cash.SettleCashCheckout(
                settlement, transaction, completion, id, "EUR", 119_998, At(6));

            Assert.That(Pay().IsSuccess, Is.True);
            long stockAfterSale = f.Inventory.Revision;
            Assert.That(Pay().IsSuccess, Is.True);
            Assert.That(f.Inventory.Revision, Is.EqualTo(stockAfterSale));
            Assert.That(cash.SettlementCount, Is.EqualTo(1));
            Assert.That(cash.TransactionCount, Is.EqualTo(1));
            Assert.That(cash.GetAccountDelta(EconomyAccountKind.Cash, CurrencyCode.Create("EUR").Value).Value,
                Is.EqualTo(119_998));
            Assert.That(checkout.TryGetCompletion(completion, out var receipt), Is.True);
            Assert.That(receipt.Lines.Count, Is.EqualTo(2));
            Assert.That(receipt.Lines.Single(x => x.BasketLineId == LineId).InventoryReservationId, Is.EqualTo(ReservationId));

            var paid = RoundTrip(f);
            Assert.That(paid.Baskets.Count, Is.Zero);
            Assert.That(paid.Baskets.Revision, Is.EqualTo(3));
            Assert.That(paid.Inventory.ReservationCount, Is.Zero);
            Assert.That(paid.Inventory.SerializedItemCount, Is.Zero);
            Assert.That(paid.Inventory.RequiresSettlementOwnerRebind, Is.True);
            Assert.That(ReserveDefault(paid).Error, Is.EqualTo(RetailBasketFailures.UnknownItem));
        }

        [Test]
        public void BuyActionOwnershipSurvivesLoadAndCannotBeDowngradedToAReleasableLine()
        {
            var f = CreateFixture();
            var visits = CustomerVisitAuthority.Create(f.Catalog, SimulationDuration.FromMilliseconds(60000),
                CustomerVisitAuthority.RequiredRouteAttemptLimit).Value;
            var meetings = CustomerConsultationAuthority.Create(visits).Value;
            var customer = StableId<CustomerIdScope>.Parse("customer");
            var visit = StableId<CustomerVisitIdScope>.Parse("visit");
            var meeting = StableId<CustomerConsultationIdScope>.Parse("meeting");
            Assert.That(visits.StartVisit(visit, StableId<CustomerIntentIdScope>.Parse("intent"), customer,
                ProductId, CustomerNeedKind.GraphicsUpgrade, At(1)).IsSuccess, Is.True);
            Assert.That(visits.MarkBrowseArrival(visit, At(2)).IsSuccess, Is.True);
            Assert.That(visits.TryGetVisit(visit, out var browsing), Is.True);
            Assert.That(meetings.RecordConsultation(meeting, browsing, At(3)).IsSuccess, Is.True);
            Assert.That(meetings.TryGetConsultation(meeting, out var consultation), Is.True);
            var binding = CustomerRetailIdentityBinding.Create(StableId<CustomerRetailIdentityBindingIdScope>.Parse("binding"),
                customer, CustomerId).Value;
            var actions = CustomerOfferDecisionActionAuthority.Create(f.Offers, f.Baskets, visits, meetings).Value;
            var action = StableId<CustomerOfferDecisionActionIdScope>.Parse("buy");
            var decision = CustomerOfferDecisionEvaluator.Evaluate(browsing, consultation,
                f.Offers.GetOffers().Single(), ShelfPrice.Create("EUR", 60000).Value).Value;
            Assert.That(actions.ApplyBuy(action, binding, decision, LineId, BasketId, ItemId,
                ReservationId, ClaimId, At(4)).IsSuccess, Is.True);

            var manual = CreateFixture();
            Assert.That(ReserveDefault(manual).IsSuccess, Is.True);
            var bytes = ReadFromDisk(f);
            var stock = InventoryAuthority.RestoreSnapshot(f.Catalog, new InventorySnapshot(bytes["inventory"])).Value;
            Assert.That(RetailBasketAuthority.RestoreSnapshot(f.Catalog, stock, bytes["offers"],
                manual.Baskets.CaptureSnapshot().Value).IsFailure, Is.True);
            var loaded = RetailBasketAuthority.RestoreSnapshot(f.Catalog, stock, bytes["offers"], bytes["basket"]).Value;
            Assert.That(loaded.TryGetLine(LineId, out var line), Is.True);
            Assert.That(line.OwnerActionId, Is.EqualTo(action));
            Assert.That(loaded.ReleaseLine(LineId).Error, Is.EqualTo(RetailBasketFailures.ActionOwnedLine));
            Assert.That(stock.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(bytes["inventory"]));
        }

        [Test]
        public void BasketCannotSaveOffersFromAnotherInventoryWithIdenticalStock()
        {
            var first = CreateFixture();
            var second = CreateFixture();
            var mixed = RetailBasketAuthority.Create(first.Offers, second.Inventory).Value;
            Assert.That(mixed.CaptureSnapshot().IsFailure, Is.True);
            Assert.That(first.Baskets.CaptureSnapshot().IsSuccess, Is.True);
            Assert.That(second.Baskets.CaptureSnapshot().IsSuccess, Is.True);
        }

        [Test]
        public void MismatchedClaimsAndManagedReservationsFailBeforeCleanRetry()
        {
            var f = CreateFixture();
            Assert.That(ReserveDefault(f).IsSuccess, Is.True);
            var bytes = ReadFromDisk(f);
            var stock = InventoryAuthority.RestoreSnapshot(f.Catalog, new InventorySnapshot(bytes["inventory"])).Value;
            var rows = bytes["basket"];
            bool Load(byte[] data) => RetailBasketAuthority.RestoreSnapshot(f.Catalog, stock, bytes["offers"], data).IsSuccess;
            foreach (var key in new[] { ClaimId.Value, ReservationId.Value, ItemId.Value, OfferId.Value })
            {
                var wrong = (byte[])rows.Clone();
                int offset = Encoding.ASCII.GetString(wrong).IndexOf(key, System.StringComparison.Ordinal);
                wrong[offset] = (byte)'x';
                Assert.That(Load(wrong), Is.False, key);
            }
            Assert.That(Load(rows.Take(rows.Length - 1).ToArray()), Is.False);
            Assert.That(Load(rows.Concat(new byte[] { 0 }).ToArray()), Is.False);
            foreach (int offset in new[] { 0, 4, 12, 20 }) // Schema, basket, inventory and offer revisions
            {
                var invalid = (byte[])rows.Clone();
                invalid[offset]++;
                Assert.That(Load(invalid), Is.False);
            }
            Assert.That(Load(rows), Is.True);
            Assert.That(stock.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(bytes["inventory"]));

            var other = CreateFixture();
            Assert.That(other.Inventory.ReserveManagedSerializedItems(
                StableId<InventorySerializedReservationSetOperationIdScope>.Parse("managed"),
                new[] { InventorySerializedReservationRequest.Create(ReservationId, ClaimId, ItemId).Value }).IsSuccess, Is.True);
            var managed = InventoryAuthority.RestoreSnapshot(f.Catalog, other.Inventory.CaptureSnapshot().Value).Value;
            Assert.That(managed.Revision, Is.EqualTo(stock.Revision));
            Assert.That(RetailBasketAuthority.RestoreSnapshot(f.Catalog, managed, bytes["offers"], rows).IsFailure, Is.True);
        }

        private static SimulationTimestamp At(int tick) => SimulationTimestamp.Create(tick, tick * 1000L);

        private static Dictionary<string, byte[]> ReadFromDisk(Fixture f) =>
            AssemblyBuildAuthorityTests.ReadFromSaveFile(new[]
            {
                new SaveSection("inventory", InventorySnapshot.SchemaVersion, f.Inventory.CaptureSnapshot().Value.CopyBytes()),
                new SaveSection("offers", ShelfOfferAuthority.SnapshotVersion, f.Offers.CaptureSnapshot().Value),
                new SaveSection("basket", RetailBasketAuthority.SnapshotVersion, f.Baskets.CaptureSnapshot().Value)
            });

        private static Fixture RoundTrip(Fixture f)
        {
            var bytes = ReadFromDisk(f);
            var stock = InventoryAuthority.RestoreSnapshot(f.Catalog, new InventorySnapshot(bytes["inventory"])).Value;
            var loaded = RetailBasketAuthority.RestoreSnapshot(f.Catalog, stock, bytes["offers"], bytes["basket"]).Value;
            Assert.That(loaded.CaptureSnapshot().Value, Is.EqualTo(bytes["basket"]));
            Assert.That(loaded.OfferAuthority.CaptureSnapshot().Value, Is.EqualTo(bytes["offers"]));
            Assert.That(stock.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(bytes["inventory"]));
            return new Fixture(f.Catalog, stock, loaded.OfferAuthority, loaded);
        }

        [Test]
        public void ActionOwnershipPreparationIsNotPublic()
        {
            System.Reflection.MethodInfo publicPrepare =
                typeof(RetailBasketAuthority).GetMethod(
                    "PrepareActionOwnedSerializedOfferReservation",
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.Public);

            Assert.That(publicPrepare, Is.Null);
            Assert.That(typeof(RetailBasketAuthority).GetMethod(
                "PrepareSerializedOfferReservation").GetParameters().Length,
                Is.EqualTo(7));
        }

        [Test]
        public void CreateRequiresOfferAndInventoryAuthorities()
        {
            Fixture fixture = CreateFixture();

            Assert.That(RetailBasketAuthority.Create(null, fixture.Inventory).Error,
                Is.EqualTo(RetailBasketFailures.MissingOfferAuthority));
            Assert.That(RetailBasketAuthority.Create(fixture.Offers, null).Error,
                Is.EqualTo(RetailBasketFailures.MissingInventory));
        }

        [Test]
        public void ReservingExactShelfItemMutatesBothAuthoritiesExactlyOnce()
        {
            Fixture fixture = CreateFixture();
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult result = ReserveDefault(fixture);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(fixture.Baskets.Revision, Is.EqualTo(1));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision + 1));
            Assert.That(fixture.Baskets.Count, Is.EqualTo(1));
            Assert.That(fixture.Inventory.GetAvailableQuantity(ProductId).Value, Is.Zero);
            Assert.That(fixture.Inventory.GetTotalQuantity(ProductId).Value, Is.EqualTo(1));
            Assert.That(fixture.Baskets.TryGetLine(LineId, out RetailBasketLineRecord line), Is.True);
            Assert.That(line.BasketId, Is.EqualTo(BasketId));
            Assert.That(line.CustomerId, Is.EqualTo(CustomerId));
            Assert.That(line.OfferId, Is.EqualTo(OfferId));
            Assert.That(line.ItemId, Is.EqualTo(ItemId));
            Assert.That(fixture.Inventory.TryGetReservation(
                ReservationId,
                out InventoryReservation reservation), Is.True);
            Assert.That(reservation.ItemId, Is.EqualTo(ItemId));
            Assert.That(reservation.ClaimId, Is.EqualTo(ClaimId));
            Assert.That(fixture.Baskets.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void RepeatingExactSelectionIsIdempotentAcrossBothAuthorities()
        {
            Fixture fixture = CreateFixture();
            Assert.That(ReserveDefault(fixture).IsSuccess, Is.True);
            long basketRevision = fixture.Baskets.Revision;
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult repeated = ReserveDefault(fixture);

            Assert.That(repeated.IsSuccess, Is.True);
            Assert.That(fixture.Baskets.Revision, Is.EqualTo(basketRevision));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Baskets.Count, Is.EqualTo(1));
            Assert.That(fixture.Inventory.ReservationCount, Is.EqualTo(1));
        }

        [Test]
        public void SecondBasketCannotReserveSameSerializedItem()
        {
            Fixture fixture = CreateFixture();
            Assert.That(ReserveDefault(fixture).IsSuccess, Is.True);
            long basketRevision = fixture.Baskets.Revision;
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult duplicate = fixture.Baskets.ReserveSerializedOffer(
                StableId<RetailBasketLineIdScope>.Parse("retail.basket-line.a60-duplicate"),
                StableId<RetailBasketIdScope>.Parse("retail.basket.customer-002"),
                StableId<RetailCustomerIdScope>.Parse("retail.customer.walk-in-002"),
                OfferId,
                ItemId,
                StableId<ReservationIdScope>.Parse("inventory.reservation.basket-a60-002"),
                StableId<InventoryClaimIdScope>.Parse("inventory.claim.basket-customer-002"));

            Assert.That(duplicate.Error, Is.EqualTo(RetailBasketFailures.ItemAlreadyInBasket));
            Assert.That(fixture.Baskets.Revision, Is.EqualTo(basketRevision));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Baskets.Count, Is.EqualTo(1));
            Assert.That(fixture.Inventory.ReservationCount, Is.EqualTo(1));
        }

        [Test]
        public void UnknownOfferOrItemLeavesBothAuthoritiesUntouched()
        {
            Fixture fixture = CreateFixture();
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult unknownOffer = fixture.Baskets.ReserveSerializedOffer(
                LineId,
                BasketId,
                CustomerId,
                StableId<ShelfOfferIdScope>.Parse("retail.offer.unknown"),
                ItemId,
                ReservationId,
                ClaimId);
            OperationResult unknownItem = fixture.Baskets.ReserveSerializedOffer(
                LineId,
                BasketId,
                CustomerId,
                OfferId,
                StableId<ItemInstanceIdScope>.Parse("inventory.item.unknown"),
                ReservationId,
                ClaimId);

            Assert.That(unknownOffer.Error, Is.EqualTo(RetailBasketFailures.UnknownOffer));
            Assert.That(unknownItem.Error, Is.EqualTo(RetailBasketFailures.UnknownItem));
            AssertNoMutation(fixture, inventoryRevision);
        }

        [Test]
        public void ItemMustMatchOfferProductAndShelf()
        {
            Fixture fixture = CreateFixture(includeOtherProductItem: true);
            long inventoryRevision = fixture.Inventory.Revision;
            StableId<ItemInstanceIdScope> otherItemId =
                StableId<ItemInstanceIdScope>.Parse("inventory.item.basket-b70-001");

            OperationResult productMismatch = fixture.Baskets.ReserveSerializedOffer(
                LineId,
                BasketId,
                CustomerId,
                OfferId,
                otherItemId,
                ReservationId,
                ClaimId);
            Assert.That(productMismatch.Error,
                Is.EqualTo(RetailBasketFailures.OfferProductMismatch));
            AssertNoMutation(fixture, inventoryRevision);

            Assert.That(fixture.Inventory.TransferSerializedItem(ItemId, ReceivingId).IsSuccess,
                Is.True);
            inventoryRevision = fixture.Inventory.Revision;
            OperationResult shelfMismatch = ReserveDefault(fixture);
            Assert.That(shelfMismatch.Error,
                Is.EqualTo(RetailBasketFailures.ItemNotOnOfferShelf));
            AssertNoMutation(fixture, inventoryRevision);
        }

        [Test]
        public void ExistingInventoryReservationFailureDoesNotCreateBasketLine()
        {
            Fixture fixture = CreateFixture();
            StableId<ReservationIdScope> externalReservation =
                StableId<ReservationIdScope>.Parse("inventory.reservation.external-a60");
            Assert.That(fixture.Inventory.ReserveSerializedItem(
                externalReservation,
                StableId<InventoryClaimIdScope>.Parse("inventory.claim.external-a60"),
                ItemId).IsSuccess, Is.True);
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult result = ReserveDefault(fixture);

            Assert.That(result.Error, Is.EqualTo(InventoryFailures.ItemAlreadyReserved));
            Assert.That(fixture.Baskets.Revision, Is.Zero);
            Assert.That(fixture.Baskets.Count, Is.Zero);
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Inventory.ReservationCount, Is.EqualTo(1));
        }

        [Test]
        public void ReleaseRestoresAvailabilityAndAdvancesBothAuthoritiesOnce()
        {
            Fixture fixture = CreateFixture();
            Assert.That(ReserveDefault(fixture).IsSuccess, Is.True);
            long basketRevision = fixture.Baskets.Revision;
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult release = fixture.Baskets.ReleaseLine(LineId);

            Assert.That(release.IsSuccess, Is.True);
            Assert.That(fixture.Baskets.Revision, Is.EqualTo(basketRevision + 1));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision + 1));
            Assert.That(fixture.Baskets.Count, Is.Zero);
            Assert.That(fixture.Inventory.ReservationCount, Is.Zero);
            Assert.That(fixture.Inventory.GetAvailableQuantity(ProductId).Value, Is.EqualTo(1));
            Assert.That(fixture.Inventory.GetTotalQuantity(ProductId).Value, Is.EqualTo(1));
            Assert.That(fixture.Baskets.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void ReservationDriftMakesReleaseFailWithoutFurtherMutation()
        {
            Fixture fixture = CreateFixture();
            Assert.That(ReserveDefault(fixture).IsSuccess, Is.True);
            Assert.That(fixture.Inventory.ReleaseReservation(ReservationId).IsSuccess, Is.True);
            long basketRevision = fixture.Baskets.Revision;
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult release = fixture.Baskets.ReleaseLine(LineId);

            Assert.That(release.Error,
                Is.EqualTo(RetailBasketFailures.InventoryReservationDrift));
            Assert.That(fixture.Baskets.Revision, Is.EqualTo(basketRevision));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Baskets.Count, Is.EqualTo(1));
            Assert.That(fixture.Baskets.ValidateInvariants().Error,
                Is.EqualTo(RetailBasketFailures.InvariantViolation));
        }

        [Test]
        public void IdempotentRepeatDetectsCrossAuthorityDrift()
        {
            Fixture fixture = CreateFixture();
            Assert.That(ReserveDefault(fixture).IsSuccess, Is.True);
            Assert.That(fixture.Inventory.ReleaseReservation(ReservationId).IsSuccess, Is.True);
            long basketRevision = fixture.Baskets.Revision;
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult repeated = ReserveDefault(fixture);

            Assert.That(repeated.Error,
                Is.EqualTo(RetailBasketFailures.InventoryReservationDrift));
            Assert.That(fixture.Baskets.Revision, Is.EqualTo(basketRevision));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Baskets.Count, Is.EqualTo(1));
        }

        [Test]
        public void OneBasketIdentityCannotBelongToTwoCustomers()
        {
            Fixture fixture = CreateFixture(includeOtherProductItem: true);
            Assert.That(ReserveDefault(fixture).IsSuccess, Is.True);
            long basketRevision = fixture.Baskets.Revision;
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult result = fixture.Baskets.ReserveSerializedOffer(
                StableId<RetailBasketLineIdScope>.Parse("retail.basket-line.b70-001"),
                BasketId,
                StableId<RetailCustomerIdScope>.Parse("retail.customer.walk-in-002"),
                StableId<ShelfOfferIdScope>.Parse("retail.offer.basket-b70"),
                StableId<ItemInstanceIdScope>.Parse("inventory.item.basket-b70-001"),
                StableId<ReservationIdScope>.Parse("inventory.reservation.basket-b70-001"),
                StableId<InventoryClaimIdScope>.Parse("inventory.claim.basket-customer-002"));

            Assert.That(result.Error,
                Is.EqualTo(RetailBasketFailures.BasketCustomerConflict));
            Assert.That(fixture.Baskets.Revision, Is.EqualTo(basketRevision));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Baskets.Count, Is.EqualTo(1));
            Assert.That(fixture.Inventory.ReservationCount, Is.EqualTo(1));
        }

        [Test]
        public void PreparedReservationIsNoMutationAndCommitIsIdempotent()
        {
            Fixture fixture = CreateFixture();
            long inventoryRevision = fixture.Inventory.Revision;
            long offerRevision = fixture.Offers.Revision;

            OperationResult<RetailBasketReservationPlan> prepared =
                fixture.Baskets.PrepareSerializedOfferReservation(
                    LineId,
                    BasketId,
                    CustomerId,
                    OfferId,
                    ItemId,
                    ReservationId,
                    ClaimId);

            Assert.That(prepared.IsSuccess, Is.True);
            Assert.That(fixture.Baskets.Revision, Is.Zero);
            Assert.That(fixture.Baskets.Count, Is.Zero);
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Inventory.ReservationCount, Is.Zero);
            Assert.That(fixture.Offers.Revision, Is.EqualTo(offerRevision));

            Assert.That(fixture.Baskets.CommitPreparedSerializedOfferReservation(
                prepared.Value).IsSuccess, Is.True);
            Assert.That(fixture.Baskets.Revision, Is.EqualTo(1));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision + 1));
            Assert.That(fixture.Baskets.CommitPreparedSerializedOfferReservation(
                prepared.Value).IsSuccess, Is.True);
            Assert.That(fixture.Baskets.Revision, Is.EqualTo(1));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision + 1));
            Assert.That(fixture.Baskets.Count, Is.EqualTo(1));
            Assert.That(fixture.Inventory.ReservationCount, Is.EqualTo(1));
        }

        [Test]
        public void PreparedReservationRejectsExactOfferDriftWithoutInventoryMutation()
        {
            Fixture fixture = CreateFixture();
            OperationResult<RetailBasketReservationPlan> prepared =
                fixture.Baskets.PrepareSerializedOfferReservation(
                    LineId,
                    BasketId,
                    CustomerId,
                    OfferId,
                    ItemId,
                    ReservationId,
                    ClaimId);
            Assert.That(prepared.IsSuccess, Is.True);
            Assert.That(fixture.Offers.SetOffer(
                OfferId,
                ProductId,
                ShelfId,
                "EUR",
                55_999).IsSuccess, Is.True);
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult commit = fixture.Baskets
                .CommitPreparedSerializedOfferReservation(prepared.Value);

            Assert.That(commit.Error,
                Is.EqualTo(RetailBasketFailures.ReservationPlanStale));
            Assert.That(fixture.Baskets.Revision, Is.Zero);
            Assert.That(fixture.Baskets.Count, Is.Zero);
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Inventory.ReservationCount, Is.Zero);
        }

        private static OperationResult ReserveDefault(Fixture fixture)
        {
            return fixture.Baskets.ReserveSerializedOffer(
                LineId,
                BasketId,
                CustomerId,
                OfferId,
                ItemId,
                ReservationId,
                ClaimId);
        }

        private static void AssertNoMutation(Fixture fixture, long expectedInventoryRevision)
        {
            Assert.That(fixture.Baskets.Revision, Is.Zero);
            Assert.That(fixture.Baskets.Count, Is.Zero);
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(expectedInventoryRevision));
            Assert.That(fixture.Inventory.ReservationCount, Is.Zero);
        }

        private static Fixture CreateFixture(bool includeOtherProductItem = false)
        {
            ProductDefinition product = CreateProduct(ProductId, "Basket A60");
            ProductDefinition otherProduct = CreateProduct(OtherProductId, "Basket B70");
            ProductCatalog catalog = ProductCatalog.Create(new[] { product, otherProduct }).Value;
            InventoryAuthority inventory = InventoryAuthority.Create(catalog).Value;
            RegisterContainer(inventory, ShelfId, InventoryContainerKind.Shelf);
            RegisterContainer(inventory, ReceivingId, InventoryContainerKind.Receiving);
            Assert.That(inventory.ReceiveSerializedItem(
                ItemId,
                ProductId,
                ShelfId,
                InventoryCondition.New,
                InventoryUnitCost.Create("EUR", 42_000).Value).IsSuccess, Is.True);
            if (includeOtherProductItem)
            {
                Assert.That(inventory.ReceiveSerializedItem(
                    StableId<ItemInstanceIdScope>.Parse("inventory.item.basket-b70-001"),
                    OtherProductId,
                    ShelfId,
                    InventoryCondition.New,
                    InventoryUnitCost.Create("EUR", 48_000).Value).IsSuccess, Is.True);
            }

            ShelfOfferAuthority offers = ShelfOfferAuthority.Create(catalog, inventory).Value;
            Assert.That(offers.SetOffer(OfferId, ProductId, ShelfId, "EUR", 54_999).IsSuccess,
                Is.True);
            if (includeOtherProductItem)
            {
                Assert.That(offers.SetOffer(
                    StableId<ShelfOfferIdScope>.Parse("retail.offer.basket-b70"),
                    OtherProductId,
                    ShelfId,
                    "EUR",
                    64_999).IsSuccess,
                    Is.True);
            }
            RetailBasketAuthority baskets = RetailBasketAuthority.Create(offers, inventory).Value;
            return new Fixture(catalog, inventory, offers, baskets);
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
                ShelfOfferAuthority offers,
                RetailBasketAuthority baskets)
            {
                Catalog = catalog;
                Inventory = inventory;
                Offers = offers;
                Baskets = baskets;
            }

            public ProductCatalog Catalog { get; }

            public InventoryAuthority Inventory { get; }

            public ShelfOfferAuthority Offers { get; }

            public RetailBasketAuthority Baskets { get; }
        }
    }
}
