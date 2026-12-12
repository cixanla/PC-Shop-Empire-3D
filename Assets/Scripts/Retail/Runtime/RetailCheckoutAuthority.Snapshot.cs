using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Core.Time;
using PCShopEmpire3D.Inventory;

namespace PCShopEmpire3D.Retail
{
    public sealed partial class RetailCheckoutAuthority
    {
        public const int SnapshotVersion = 2;
        private static readonly Failure InvalidSnapshot = Failure.FromCode("retail.checkout.snapshot-invalid");

        // This encoding is also the immutable v1 inventory commitment. Keep it stable.
        private static void WriteRecord(SnapshotSectionWriter w, RetailCheckoutRecord c,
            RetailCheckoutCompletionRecord completion, int version = SnapshotVersion)
        {
            w.Id(c.Id);
            w.Id(c.BasketId);
            w.Id(c.CustomerId);
            w.Long(c.StartedAt.Tick);
            w.Long(c.StartedAt.ElapsedMilliseconds);
            w.Text(c.Currency.Value);
            w.Long(c.TotalMinorUnits);
            w.Int(c.Lines.Count);
            foreach (var line in c.Lines)
            {
                // Empty line id escapes to the v2 decision commitment. Manual receipts stay byte-identical.
                if (version >= 2 && line.DecisionHash.Length != 0)
                {
                    w.Text("");
                    w.Text(line.DecisionHash);
                }
                w.Id(line.BasketLineId);
                w.Id(line.OfferId);
                w.Id(line.ItemId);
                w.Id(line.InventoryReservationId);
                w.Id(line.InventoryClaimId);
                w.Id(line.ProductId);
                w.Id(line.ShelfContainerId);
                w.Long(line.UnitCost.MinorUnits);
                w.Long(line.UnitPrice.MinorUnits);
                w.Long(line.SourceOfferRevision);
            }
            w.Flag(completion != null);
            if (completion == null) return;
            w.Id(completion.Id);
            w.Long(completion.CompletedAt.Tick);
            w.Long(completion.CompletedAt.ElapsedMilliseconds);
        }

        internal static string Receipt(RetailCheckoutRecord c, RetailCheckoutCompletionRecord completion)
        {
            using var sha = SHA256.Create();
            using var sink = new CryptoStream(Stream.Null, sha, CryptoStreamMode.Write);
            using (var w = new SnapshotSectionWriter(sink)) WriteRecord(w, c, completion);
            sink.FlushFinalBlock();
            return BitConverter.ToString(sha.Hash).Replace("-", "");
        }

        public OperationResult<byte[]> CaptureSnapshot() => CaptureSnapshot(SnapshotVersion);

        private OperationResult<byte[]> CaptureSnapshot(int version)
        {
            var invalid = OperationResult<byte[]>.Fail(InvalidSnapshot);
            if (Count > 50000 || Revision != (long)Count + CompletionCount ||
                !ReferenceEquals(_baskets.OfferAuthority, _offers) ||
                !ReferenceEquals(_inventory, _baskets.Inventory) ||
                !ReferenceEquals(_inventory, _offers.Inventory) ||
                _inventory.CheckoutReceiptCount != CompletionCount ||
                _baskets.ValidateInvariants().IsFailure || ValidateInvariants().IsFailure) return invalid;

            try
            {
                using var w = new SnapshotSectionWriter();
                w.Int(version);
                w.Long(Revision);
                w.Long(_inventory.Revision);
                w.Long(_offers.Revision);
                w.Long(_baskets.Revision);
                w.Int(Count);
                var fulfilled = _completions.Values.ToDictionary(x => x.CheckoutId);
                long remaining = _baskets.Revision - _baskets.Count - CompletionCount;
                foreach (var c in GetCheckouts())
                {
                    if (fulfilled.TryGetValue(c.Id, out var completion))
                    {
                        if (!_inventory.HasCheckoutReceipt(Receipt(c, completion))) return invalid;
                        remaining -= c.Lines.Count;
                    }
                    foreach (var line in c.Lines)
                    {
                        if (!_offers.TryGetOffer(line.OfferId, out var offer) ||
                            (offer.OfferRevision == line.SourceOfferRevision && offer.Price != line.UnitPrice))
                            return invalid;
                    }
                    WriteRecord(w, c, completion, version);
                }
                // Every other removed line required both reserve and release.
                if (remaining < 0 || remaining % 2 != 0) return invalid;
                return OperationResult<byte[]>.Success(w.Finish());
            }
            catch (SnapshotSectionLimitException) { return invalid; }
        }

        public static OperationResult<RetailCheckoutAuthority> RestoreSnapshot(
            RetailBasketAuthority baskets, byte[] payload)
        {
            var invalid = OperationResult<RetailCheckoutAuthority>.Fail(InvalidSnapshot);
            if (baskets == null || !baskets.Inventory.IsSnapshotCandidate ||
                payload == null || payload.Length > SnapshotSectionWriter.MaximumBytes)
                return invalid;
            try
            {
                var bytes = (byte[])payload.Clone();
                using var r = new SnapshotSectionReader(bytes);
                int version = r.Int();
                if (version != 1 && version != SnapshotVersion) return invalid;
                var candidate = new RetailCheckoutAuthority(baskets.OfferAuthority, baskets, baskets.Inventory)
                    { Revision = r.Long() };
                if (r.Long() != candidate.Inventory.Revision || r.Long() != candidate._offers.Revision ||
                    r.Long() != baskets.Revision) return invalid;

                int count = r.Count();
                for (int i = 0; i < count; i++) candidate.ReadRecord(r, version);
                r.Finish();
                return candidate.CaptureSnapshot(version).TryGetValue(out var canonical) && canonical.SequenceEqual(bytes)
                    ? OperationResult<RetailCheckoutAuthority>.Success(candidate) : invalid;
            }
            catch (InvalidDataException) { return invalid; }
            catch (IOException) { return invalid; }
            catch (ArgumentException) { return invalid; }
        }

        private void ReadRecord(SnapshotSectionReader r, int version)
        {
            var id = r.Id<RetailCheckoutIdScope>();
            var basket = r.Id<RetailBasketIdScope>();
            var customer = r.Id<RetailCustomerIdScope>();
            var start = SimulationTimestamp.Create(r.Long(), r.Long());
            if (!CurrencyCode.Create(r.Text()).TryGetValue(out var currency)) throw new InvalidDataException();
            long total = r.Long();
            var lines = new RetailCheckoutLineSnapshot[r.Count()];
            for (int i = 0; i < lines.Length; i++)
            {
                var line = r.Id<RetailBasketLineIdScope>();
                string hash = "";
                if (line.IsEmpty && version == 2)
                {
                    hash = r.Text();
                    if (!CustomerOfferDecisionActionAuthority.ValidHash(hash)) throw new InvalidDataException();
                    line = r.Id<RetailBasketLineIdScope>();
                }
                var offer = r.Id<ShelfOfferIdScope>();
                var item = r.Id<ItemInstanceIdScope>();
                var reservation = r.Id<ReservationIdScope>();
                var claim = r.Id<InventoryClaimIdScope>();
                var product = r.Id<ProductDefinitionIdScope>();
                var shelf = r.Id<ContainerIdScope>();
                if (!InventoryUnitCost.Create(currency.Value, r.Long()).TryGetValue(out var cost) ||
                    !ShelfPrice.Create(currency.Value, r.Long()).TryGetValue(out var price))
                    throw new InvalidDataException();
                lines[i] = new RetailCheckoutLineSnapshot(line, offer, item, reservation, claim,
                    product, shelf, cost, price, r.Long(), hash);
            }
            bool completed = r.Flag();
            if (version == 1 && !completed)
            {
                // A v1 active checkout requires restoring its decision history first.
                for (int i = 0; i < lines.Length; i++)
                {
                    var x = lines[i];
                    if (!_baskets.TryGetLine(x.BasketLineId, out var live) || !live.IsActionOwned) continue;
                    if (live.DecisionHash.Length == 0) throw new InvalidDataException();
                    lines[i] = new RetailCheckoutLineSnapshot(x.BasketLineId, x.OfferId, x.ItemId,
                        x.InventoryReservationId, x.InventoryClaimId, x.ProductId, x.ShelfContainerId,
                        x.UnitCost, x.UnitPrice, x.SourceOfferRevision, live.DecisionHash);
                }
            }
            var frozen = Array.AsReadOnly(lines);
            _checkouts.Add(id, new RetailCheckoutRecord(id, basket, customer, start, currency, total, frozen));
            if (!completed) return;
            var completion = r.Id<RetailCheckoutCompletionIdScope>();
            var end = SimulationTimestamp.Create(r.Long(), r.Long());
            _completions.Add(completion, new RetailCheckoutCompletionRecord(completion, id, basket,
                customer, end, currency, total, frozen));
        }
    }
}
