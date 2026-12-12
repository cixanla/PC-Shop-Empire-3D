using System;
using System.IO;
using System.Security.Cryptography;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Retail;

namespace PCShopEmpire3D.Economy
{
    public sealed partial class CheckoutSettlementAuthority : ICashCheckoutHistory
    {
        RetailCheckoutAuthority ICashCheckoutHistory.ValidatedCheckouts =>
            CaptureSnapshot().IsSuccess ? _checkouts : null;

        public const int SnapshotVersion = 1;
        private static readonly Failure InvalidSnapshot = Failure.FromCode("economy.cash.snapshot-invalid");
        private static readonly Failure UnsupportedCustomPc = Failure.FromCode("economy.cash.custom-pc-unsupported");

        // The stock digest covers the checkout, completion, timestamp, currency,
        // customer and frozen prices/costs. Bind the independent cash identities and order.
        private static string PaymentDigest(string stock, EconomyLedgerTransactionRecord transaction)
        {
            using var w = new SnapshotSectionWriter();
            w.Text("retail.cash.v1");
            w.Text(stock);
            w.Id(transaction.SettlementId);
            w.Id(transaction.Id);
            w.Long(transaction.AppliedRevision);
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(w.Finish())).Replace("-", "");
        }

        public OperationResult<byte[]> CaptureSnapshot()
        {
            if (CustomPcSettlementCount != 0 || _checkouts.Inventory.HasTerminalWorkOrders)
                return OperationResult<byte[]>.Fail(UnsupportedCustomPc);
            if (Revision > 50000 || ValidateInvariants().IsFailure ||
                _checkouts.CaptureSnapshot().IsFailure || SettlementCount != _checkouts.CompletionCount)
                return OperationResult<byte[]>.Fail(InvalidSnapshot);
            try
            {
                using var w = new SnapshotSectionWriter();
                w.Int(SnapshotVersion);
                w.Long(_checkouts.Inventory.Revision);
                w.Long(_checkouts.Revision);
                w.Int(_postingOrder.Count);
                foreach (var tx in _postingOrder)
                {
                    w.Id(tx.SettlementId);
                    w.Id(tx.Id);
                    w.Id(_settlements[tx.SettlementId].CompletionId);
                }
                return OperationResult<byte[]>.Success(w.Finish());
            }
            catch (SnapshotSectionLimitException) { return OperationResult<byte[]>.Fail(InvalidSnapshot); }
        }

        public static OperationResult<CheckoutSettlementAuthority> RestoreSnapshot(
            RetailCheckoutAuthority checkouts, byte[] payload)
        {
            var invalid = OperationResult<CheckoutSettlementAuthority>.Fail(InvalidSnapshot);
            if (checkouts == null) return invalid;
            var inventory = checkouts.Inventory;
            if (inventory.HasTerminalWorkOrders)
                return OperationResult<CheckoutSettlementAuthority>.Fail(UnsupportedCustomPc);
            if (inventory.SettlementOwner != null)
                return OperationResult<CheckoutSettlementAuthority>.Fail(CheckoutSettlementFailures.OwnerAlreadyBound);
            if (!inventory.IsSnapshotCandidate || !inventory.RequiresSettlementOwnerRebind ||
                payload == null || payload.Length > SnapshotSectionWriter.MaximumBytes ||
                checkouts.CaptureSnapshot().IsFailure) return invalid;
            try
            {
                using var r = new SnapshotSectionReader((byte[])payload.Clone());
                if (r.Int() != SnapshotVersion || r.Long() != inventory.Revision ||
                    r.Long() != checkouts.Revision) return invalid;
                int count = r.Count();
                if (count != checkouts.CompletionCount) return invalid;
                var candidate = new CheckoutSettlementAuthority(checkouts);
                for (int i = 0; i < count; i++)
                {
                    var sale = r.Id<EconomyCheckoutSettlementIdScope>();
                    var id = r.Id<EconomyLedgerTransactionIdScope>();
                    if (!checkouts.TryGetCompletion(r.Id<RetailCheckoutCompletionIdScope>(), out var done) ||
                        !checkouts.TryGetCheckout(done.CheckoutId, out var c) ||
                        !candidate.TryCalculateCostOfGoodsSold(c, out long cost).IsNone) return invalid;

                    var tx = new EconomyLedgerTransactionRecord(id, sale, done.CompletedAt,
                        CreateEntries(c.Currency, c.TotalMinorUnits, cost), i + 1L);
                    var stock = RetailCheckoutAuthority.Receipt(c, done);
                    if (!inventory.MatchesPayment(stock, PaymentDigest(stock, tx))) return invalid;
                    candidate.Post(tx, new CheckoutSettlementReceipt(sale, id, done.Id, c.Id, c.CustomerId,
                        CheckoutPaymentMethod.Cash, done.CompletedAt, c.Currency, c.TotalMinorUnits, cost));
                }
                r.Finish();
                if (candidate.ValidateLedger().IsFailure || !inventory.TryBindSettlementOwner(candidate))
                    return invalid;
                return OperationResult<CheckoutSettlementAuthority>.Success(candidate);
            }
            catch (InvalidDataException) { return invalid; }
            catch (IOException) { return invalid; }
            catch (ArgumentException) { return invalid; }
        }
    }
}
