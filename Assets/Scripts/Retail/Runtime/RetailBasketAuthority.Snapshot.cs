using System;
using System.Collections.Generic;
using System.IO;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;

namespace PCShopEmpire3D.Retail
{
    public sealed partial class RetailBasketAuthority
    {
        public const int SnapshotVersion = 1;
        private static readonly Failure InvalidSnapshot = Failure.FromCode("retail.basket.snapshot-invalid");

        public OperationResult<byte[]> CaptureSnapshot()
        {
            if (Count > 50000 || !HasValidSnapshotState())
                return OperationResult<byte[]>.Fail(InvalidSnapshot);
            try
            {
                using var writer = new SnapshotSectionWriter();
                writer.Int(SnapshotVersion);
                writer.Long(Revision);
                writer.Long(_inventory.Revision);
                writer.Long(_offers.Revision);
                writer.Int(Count);
                foreach (var line in GetLines())
                {
                    writer.Id(line.Id);
                    writer.Id(line.BasketId);
                    writer.Id(line.CustomerId);
                    writer.Id(line.OfferId);
                    writer.Id(line.ItemId);
                    writer.Id(line.InventoryReservationId);
                    writer.Id(line.InventoryClaimId);
                    writer.Id(line.OwnerActionId);
                }
                return OperationResult<byte[]>.Success(writer.Finish());
            }
            catch (SnapshotSectionLimitException) { return OperationResult<byte[]>.Fail(InvalidSnapshot); }
        }

        // Load both authorities against one inventory. Callers must reuse OfferAuthority.
        public static OperationResult<RetailBasketAuthority> RestoreSnapshot(
            ProductCatalog catalog,
            InventoryAuthority inventory,
            byte[] shelfOffers,
            byte[] payload)
        {
            var invalid = OperationResult<RetailBasketAuthority>.Fail(InvalidSnapshot);
            if (payload == null || payload.Length > SnapshotSectionWriter.MaximumBytes ||
                !ShelfOfferAuthority.RestoreSnapshot(catalog, inventory, shelfOffers).TryGetValue(out var offers))
                return invalid;

            try
            {
                using var reader = new SnapshotSectionReader((byte[])payload.Clone());
                if (reader.Int() != SnapshotVersion) return invalid;
                var candidate = new RetailBasketAuthority(offers, inventory) { Revision = reader.Long() };
                if (reader.Long() != inventory.Revision || reader.Long() != offers.Revision) return invalid;
                int count = reader.Count();
                string previous = null;
                for (int i = 0; i < count; i++)
                {
                    var id = reader.Id<RetailBasketLineIdScope>();
                    if (string.CompareOrdinal(previous, id.Value) >= 0) return invalid;
                    previous = id.Value;
                    var line = new RetailBasketLineRecord(
                        id,
                        reader.Id<RetailBasketIdScope>(),
                        reader.Id<RetailCustomerIdScope>(),
                        reader.Id<ShelfOfferIdScope>(),
                        reader.Id<ItemInstanceIdScope>(),
                        reader.Id<ReservationIdScope>(),
                        reader.Id<InventoryClaimIdScope>(),
                        reader.Id<CustomerOfferDecisionActionIdScope>());
                    candidate._lines.Add(id, line);
                }
                reader.Finish();
                return candidate.HasValidSnapshotState()
                    ? OperationResult<RetailBasketAuthority>.Success(candidate) : invalid;
            }
            catch (InvalidDataException) { return invalid; }
            catch (IOException) { return invalid; }
            catch (ArgumentException) { return invalid; }
        }

        private bool HasValidSnapshotState()
        {
            // A release removes one line. A checkout removes one or more in one revision.
            if (!ReferenceEquals(_offers.Inventory, _inventory) ||
                Revision < Count || Revision - Count == 1 || Revision > _inventory.Revision ||
                ValidateInvariants().IsFailure) return false;

            var managed = _inventory.GetLiveManagedReservationRevisions();
            var actions = new HashSet<StableId<CustomerOfferDecisionActionIdScope>>();
            foreach (var line in _lines.Values)
            {
                if (managed.ContainsKey(line.ItemId) ||
                    !_inventory.TryGetReservation(line.InventoryReservationId, out var reservation) ||
                    reservation.ReleasePolicy != (line.IsActionOwned
                        ? InventoryReservationReleasePolicy.ConsumeOnly : InventoryReservationReleasePolicy.Releasable) ||
                    (line.IsActionOwned && !actions.Add(line.OwnerActionId))) return false;
            }

            // Only action-owned basket lines create consume-only reservations.
            int outstanding = 0;
            foreach (var reservation in _inventory.GetReservations())
                if (reservation.ReleasePolicy == InventoryReservationReleasePolicy.ConsumeOnly) outstanding++;
            return outstanding == actions.Count;
        }
    }
}
