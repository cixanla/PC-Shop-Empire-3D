using System;
using System.Collections.Generic;
using PCShopEmpire3D.Assembly;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Core.Time;
using PCShopEmpire3D.Fulfillment;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Retail;

namespace PCShopEmpire3D.Economy
{
    public sealed class EconomyCustomPcSettlementIdScope : IStableIdScope { }
    public sealed class EconomyCustomPcSettlementOperationIdScope : IStableIdScope { }

    public sealed class CustomPcSettlementReceipt
    {
        internal CustomPcSettlementReceipt(CheckoutSettlementAuthority owner,
            StableId<EconomyCustomPcSettlementIdScope> id,
            StableId<EconomyCustomPcSettlementOperationIdScope> operationId,
            StableId<EconomyLedgerTransactionIdScope> transactionId, CustomPcDeliveryAuthority deliveries,
            CustomPcDeliveryReceipt delivery, SimulationTimestamp paidAt, CurrencyCode currency,
            long gross, long cost, long expectedRevision, AssemblyTerminalClosurePlan closure)
        {
            Owner = owner; Id = id; OperationId = operationId; TransactionId = transactionId;
            Deliveries = deliveries; Delivery = delivery; PaidAt = paidAt; Currency = currency;
            GrossMinorUnits = gross; CostOfGoodsSoldMinorUnits = cost;
            ExpectedEconomyRevision = expectedRevision; Closure = closure;
        }
        internal CheckoutSettlementAuthority Owner { get; }
        internal CustomPcDeliveryAuthority Deliveries { get; }
        internal AssemblyTerminalClosurePlan Closure { get; }
        public StableId<EconomyCustomPcSettlementIdScope> Id { get; }
        public StableId<EconomyCustomPcSettlementOperationIdScope> OperationId { get; }
        public StableId<EconomyLedgerTransactionIdScope> TransactionId { get; }
        public CustomPcDeliveryReceipt Delivery { get; }
        public SimulationTimestamp PaidAt { get; }
        public CurrencyCode Currency { get; }
        public long GrossMinorUnits { get; }
        public long CostOfGoodsSoldMinorUnits { get; }
        public long GrossMarginMinorUnits => GrossMinorUnits - CostOfGoodsSoldMinorUnits;
        public long ExpectedEconomyRevision { get; }
        public long InventoryAppliedRevision => Closure.InventoryPlan.Receipt.AppliedRevision;
    }

    public sealed partial class CheckoutSettlementAuthority
    {
        private readonly Dictionary<StableId<EconomyCustomPcSettlementIdScope>, CustomPcSettlementReceipt>
            _customPcSettlements = new Dictionary<StableId<EconomyCustomPcSettlementIdScope>, CustomPcSettlementReceipt>();
        private readonly Dictionary<StableId<EconomyCustomPcSettlementOperationIdScope>, CustomPcSettlementReceipt>
            _customPcSettlementsByOperation = new Dictionary<StableId<EconomyCustomPcSettlementOperationIdScope>, CustomPcSettlementReceipt>();
        private readonly Dictionary<StableId<CustomPcDeliveryIdScope>, CustomPcSettlementReceipt>
            _customPcSettlementsByDelivery = new Dictionary<StableId<CustomPcDeliveryIdScope>, CustomPcSettlementReceipt>();

        public int CustomPcSettlementCount => _customPcSettlements.Count;
        public long TotalSettlementCount => (long)_settlements.Count + _customPcSettlements.Count;

        public bool TryGetCustomPcSettlement(StableId<EconomyCustomPcSettlementIdScope> id,
            out CustomPcSettlementReceipt receipt) => _customPcSettlements.TryGetValue(id, out receipt);

        public bool TryGetCustomPcSettlementForDelivery(StableId<CustomPcDeliveryIdScope> id,
            out CustomPcSettlementReceipt receipt) => _customPcSettlementsByDelivery.TryGetValue(id, out receipt);

        public OperationResult<CustomPcSettlementReceipt> SettleCashCustomPc(
            StableId<EconomyCustomPcSettlementIdScope> settlementId,
            StableId<EconomyCustomPcSettlementOperationIdScope> operationId,
            StableId<EconomyLedgerTransactionIdScope> transactionId,
            CustomPcDeliveryAuthority deliveries, CustomPcDeliveryReceipt delivery,
            StableId<CustomerRetailIdentityBindingIdScope> customerBindingId,
            string tenderCurrencyCode, long tenderedMinorUnits, SimulationTimestamp paidAt,
            long expectedEconomyRevision)
        {
            if (settlementId.IsEmpty || operationId.IsEmpty || transactionId.IsEmpty || delivery == null ||
                customerBindingId.IsEmpty || deliveries == null)
                return CustomPcFailure(CheckoutSettlementFailures.InvalidInput);
            if (!ValidateOwnedDelivery(deliveries, delivery) || ValidateInvariants().IsFailure)
                return CustomPcFailure(CheckoutSettlementFailures.InvariantViolation);

            var quote = delivery.Package.SourceQualityReleaseReceipt.WorkOrder.SourceQuote;
            if (customerBindingId != delivery.CustomerBindingId ||
                customerBindingId != quote.Request.CustomerBinding.Id)
                return CustomPcFailure(CheckoutSettlementFailures.InvalidInput);
            var currency = CurrencyCode.Create(tenderCurrencyCode);
            if (currency.IsFailure || currency.Value != quote.TotalPrice.Currency ||
                tenderedMinorUnits != quote.TotalPrice.MinorUnits)
                return CustomPcFailure(CheckoutSettlementFailures.PaymentMismatch);

            if (_customPcSettlementsByOperation.TryGetValue(operationId, out var replay))
            {
                return replay.Id == settlementId && replay.TransactionId == transactionId &&
                       ReferenceEquals(replay.Deliveries, deliveries) && ReferenceEquals(replay.Delivery, delivery) &&
                       replay.Currency == currency.Value && replay.GrossMinorUnits == tenderedMinorUnits &&
                       replay.PaidAt == paidAt && replay.ExpectedEconomyRevision == expectedEconomyRevision &&
                       ValidateCustomPcReceipt(replay)
                    ? OperationResult<CustomPcSettlementReceipt>.Success(replay)
                    : CustomPcFailure(CheckoutSettlementFailures.SettlementIdentityConflict);
            }
            if (_customPcSettlements.ContainsKey(settlementId))
                return CustomPcFailure(CheckoutSettlementFailures.SettlementIdentityConflict);
            if (_transactions.ContainsKey(transactionId))
                return CustomPcFailure(CheckoutSettlementFailures.TransactionIdentityConflict);
            if (_customPcSettlementsByDelivery.ContainsKey(delivery.DeliveryId))
                return CustomPcFailure(CustomPcSettlementFailures.DeliveryAlreadySettled);
            if (expectedEconomyRevision != Revision)
                return CustomPcFailure(CheckoutSettlementFailures.PlanStale);
            if (Revision == long.MaxValue)
                return CustomPcFailure(CheckoutSettlementFailures.RevisionOverflow);
            var workOrder = delivery.Package.SourceQualityReleaseReceipt.WorkOrder;
            if (!paidAt.IsAtOrAfter(workOrder.IssuedAt))
                return CustomPcFailure(CheckoutSettlementFailures.BeforeCheckout);
            if (!TryCalculateCustomPcCost(quote, out long cost))
                return CustomPcFailure(CheckoutSettlementFailures.CostBasisInvalid);

            var orders = deliveries.Packages.Quality.WorkOrders;
            if (!orders.TryGetOwnedInventoryAllocation(workOrder, out var allocation))
                return CustomPcFailure(CheckoutSettlementFailures.PlanInvalid);
            var inventoryPlan = orders.Inventory.PrepareWorkOrderConsumption(
                StableId<InventoryWorkOrderConsumptionIdScope>.Parse(operationId.Value), allocation);
            if (inventoryPlan.IsFailure || inventoryPlan.Value.IsReplay)
                return CustomPcFailure(CheckoutSettlementFailures.PlanInvalid);
            AssemblyBuildAuthority assembly = deliveries.Packages.Quality.Validation.AssemblyBuild;
            var closure = assembly.PrepareTerminalClosure(inventoryPlan.Value);
            if (closure.IsFailure) return CustomPcFailure(closure.Error);

            var transaction = new EconomyLedgerTransactionRecord(transactionId, settlementId, paidAt,
                CreateEntries(currency.Value, tenderedMinorUnits, cost), Revision + 1);
            var receipt = new CustomPcSettlementReceipt(this, settlementId, operationId, transactionId,
                deliveries, delivery, paidAt, currency.Value, tenderedMinorUnits, cost, Revision, closure.Value);
            if (!ValidateTransaction(transaction).IsNone ||
                expectedEconomyRevision != Revision ||
                assembly.ValidatePreparedTerminalClosure(closure.Value).IsFailure ||
                !ValidateOwnedDelivery(deliveries, delivery))
                return CustomPcFailure(CheckoutSettlementFailures.PlanInvalid);

            // All authorities are preflighted. No await/callback or expected domain failure
            // follows the Inventory+Assembly commit; these indexes own the same ledger.
            var consumed = assembly.CommitPreparedTerminalClosure(closure.Value);
            if (consumed.IsFailure) return CustomPcFailure(consumed.Error);
            _transactions.Add(transaction.Id, transaction);
            _postingOrder.Add(transaction);
            _customPcSettlements.Add(receipt.Id, receipt);
            _customPcSettlementsByOperation.Add(receipt.OperationId, receipt);
            _customPcSettlementsByDelivery.Add(delivery.DeliveryId, receipt);
            Revision++;
            return OperationResult<CustomPcSettlementReceipt>.Success(receipt);
        }

        private bool ValidateOwnedDelivery(CustomPcDeliveryAuthority deliveries, CustomPcDeliveryReceipt delivery)
        {
            if (deliveries == null || delivery == null ||
                !ReferenceEquals(_checkouts.Inventory, deliveries.Packages.Quality.WorkOrders.Inventory)) return false;
            var current = deliveries.EvaluateCurrentDelivery(delivery.DeliveryId);
            return current.IsSuccess && ReferenceEquals(current.Value, delivery);
        }

        private static bool TryCalculateCustomPcCost(CustomPcQuoteRecord quote, out long cost)
        {
            cost = 0;
            if (quote?.Lines == null || quote.Lines.Count != CustomPcQuoteAuthority.GraphicsFirstGamingLineCount)
                return false;
            foreach (var line in quote.Lines)
            {
                if (line == null || !line.UnitCost.IsValid ||
                    !string.Equals(line.UnitCost.CurrencyCode, quote.TotalPrice.Currency.Value, StringComparison.Ordinal) ||
                    cost > long.MaxValue - line.UnitCost.MinorUnits) return false;
                cost += line.UnitCost.MinorUnits;
            }
            return cost > 0 && quote.TotalPrice.MinorUnits > 0 &&
                   quote.TotalPrice.MinorUnits <= long.MaxValue - cost;
        }

        private bool ValidateCustomPcReceipt(CustomPcSettlementReceipt receipt)
        {
            if (receipt == null || !ReferenceEquals(receipt.Owner, this) || receipt.Id.IsEmpty ||
                receipt.OperationId.IsEmpty || receipt.ExpectedEconomyRevision < 0 ||
                receipt.ExpectedEconomyRevision >= Revision ||
                !ValidateOwnedDelivery(receipt.Deliveries, receipt.Delivery) || receipt.Closure?.Owner == null ||
                receipt.Closure.InventoryPlan?.Receipt == null ||
                !receipt.Closure.Owner.OwnsTerminalConsumption(receipt.Closure.InventoryPlan.Receipt) ||
                !ReferenceEquals(receipt.Closure.Owner, receipt.Deliveries.Packages.Quality.Validation.AssemblyBuild) ||
                !_transactions.TryGetValue(receipt.TransactionId, out var transaction) ||
                transaction.CustomPcSettlementId != receipt.Id || !transaction.SettlementId.IsEmpty ||
                transaction.AppliedRevision - 1 != receipt.ExpectedEconomyRevision ||
                transaction.PostedAt != receipt.PaidAt || !ValidateTransaction(transaction).IsNone) return false;
            var order = receipt.Delivery.Package.SourceQualityReleaseReceipt.WorkOrder;
            var quote = order.SourceQuote;
            if (!receipt.PaidAt.IsAtOrAfter(order.IssuedAt) ||
                !TryCalculateCustomPcCost(quote, out long cost) ||
                receipt.GrossMinorUnits != quote.TotalPrice.MinorUnits || receipt.Currency != quote.TotalPrice.Currency ||
                receipt.CostOfGoodsSoldMinorUnits != cost) return false;
            for (int i = 0; i < 4; i++)
                if (transaction.Entries[i].Currency != receipt.Currency ||
                    transaction.Entries[i].MinorUnits != (i < 2 ? receipt.GrossMinorUnits : cost)) return false;
            return true;
        }

        private bool ValidateCustomPcSettlementHistory(HashSet<StableId<EconomyLedgerTransactionIdScope>> transactionIds)
        {
            if (_customPcSettlements.Count != _customPcSettlementsByOperation.Count ||
                _customPcSettlements.Count != _customPcSettlementsByDelivery.Count) return false;
            var revisions = new HashSet<long>();
            foreach (var entry in _customPcSettlements)
            {
                var receipt = entry.Value;
                if (receipt == null || entry.Key != receipt.Id || !ValidateCustomPcReceipt(receipt) ||
                    !revisions.Add(receipt.ExpectedEconomyRevision) || !transactionIds.Add(receipt.TransactionId) ||
                    !_customPcSettlementsByOperation.TryGetValue(receipt.OperationId, out var byOperation) ||
                    !_customPcSettlementsByDelivery.TryGetValue(receipt.Delivery.DeliveryId, out var byDelivery) ||
                    !ReferenceEquals(receipt, byOperation) || !ReferenceEquals(receipt, byDelivery)) return false;
            }
            return true;
        }

        private static OperationResult<CustomPcSettlementReceipt> CustomPcFailure(Failure failure) =>
            OperationResult<CustomPcSettlementReceipt>.Fail(failure);
    }

    public static class CustomPcSettlementFailures
    {
        public static readonly Failure DeliveryAlreadySettled = Failure.FromCode("economy.custom-pc.delivery-already-settled");
    }
}
