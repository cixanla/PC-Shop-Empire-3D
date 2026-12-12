using System;
using System.IO;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;

namespace PCShopEmpire3D.Retail
{
    public sealed partial class ShelfOfferAuthority
    {
        public const int SnapshotVersion = 1;
        private static readonly Failure InvalidSnapshot = Failure.FromCode("retail.shelf-offers.snapshot-invalid");

        public OperationResult<byte[]> CaptureSnapshot()
        {
            if (Count > 50000 || !IsValidSnapshotState())
                return OperationResult<byte[]>.Fail(InvalidSnapshot);

            try
            {
                using var writer = new SnapshotSectionWriter();
                writer.Int(SnapshotVersion);
                writer.Long(Revision);
                writer.Int(Count);
                foreach (var offer in GetOffers())
                {
                    writer.Id(offer.Id);
                    writer.Id(offer.ProductId);
                    writer.Id(offer.ShelfContainerId);
                    writer.Text(offer.Price.Currency.Value);
                    writer.Long(offer.Price.MinorUnits);
                    writer.Long(offer.OfferRevision);
                }
                return OperationResult<byte[]>.Success(writer.Finish());
            }
            catch (SnapshotSectionLimitException) { return OperationResult<byte[]>.Fail(InvalidSnapshot); }
        }

        public static OperationResult<ShelfOfferAuthority> RestoreSnapshot(
            ProductCatalog catalog, InventoryAuthority inventory, byte[] payload)
        {
            var invalid = OperationResult<ShelfOfferAuthority>.Fail(InvalidSnapshot);
            if (inventory == null || !inventory.IsSnapshotCandidate || !inventory.UsesCatalog(catalog) ||
                payload == null || payload.Length > SnapshotSectionWriter.MaximumBytes ||
                !Create(catalog, inventory).TryGetValue(out var candidate))
                return invalid;

            try
            {
                using var reader = new SnapshotSectionReader((byte[])payload.Clone());
                if (reader.Int() != SnapshotVersion) return invalid;
                candidate.Revision = reader.Long();
                int count = reader.Count();
                string previous = null;
                for (int i = 0; i < count; i++)
                {
                    var id = reader.Id<ShelfOfferIdScope>();
                    var product = reader.Id<ProductDefinitionIdScope>();
                    var shelf = reader.Id<ContainerIdScope>();
                    if (string.CompareOrdinal(previous, id.Value) >= 0 ||
                        !ShelfPrice.Create(reader.Text(), reader.Long()).TryGetValue(out var price))
                        return invalid;
                    candidate._offers.Add(id, new ShelfOfferRecord(id, product, shelf, price, reader.Long()));
                    previous = id.Value;
                }
                reader.Finish();
                return candidate.IsValidSnapshotState()
                    ? OperationResult<ShelfOfferAuthority>.Success(candidate) : invalid;
            }
            catch (InvalidDataException) { return invalid; }
            catch (IOException) { return invalid; }
            catch (ArgumentException) { return invalid; }
        }

        private bool IsValidSnapshotState()
        {
            if (!_inventory.UsesCatalog(_catalog) || ValidateInvariants().IsFailure) return false;

            // Each effective SetOffer advances exactly one offer and the authority together.
            long remaining = Revision;
            foreach (var offer in _offers.Values)
            {
                if (offer.OfferRevision > remaining) return false;
                remaining -= offer.OfferRevision;
            }
            return remaining == 0;
        }
    }
}
