using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Core.Time;
using PCShopEmpire3D.Economy;

namespace PCShopEmpire3D.Presentation.Interaction
{
    public sealed partial class GarageStockFlowSession
    {
        public bool TryGetPrototypeCustomPcSettlement(out CustomPcSettlementReceipt receipt) =>
            CheckoutSettlements.TryGetCustomPcSettlementForDelivery(PrototypeCustomPcDeliveryId, out receipt);

        public OperationResult<CustomPcSettlementReceipt> SettlePrototypeCustomPcCash(
            long expectedEconomyRevision, SimulationTimestamp paidAt)
        {
            if (!TryGetPrototypeCustomPcDelivery(out var delivery) || _customPcDeliveries == null)
                return OperationResult<CustomPcSettlementReceipt>.Fail(CheckoutSettlementFailures.InvalidInput);
            var quote = delivery.Package.SourceQualityReleaseReceipt.WorkOrder.SourceQuote;
            return CheckoutSettlements.SettleCashCustomPc(
                StableId<EconomyCustomPcSettlementIdScope>.Parse("economy.custom-pc.prototype-001"),
                StableId<EconomyCustomPcSettlementOperationIdScope>.Parse("economy.custom-pc-payment.prototype-001"),
                StableId<EconomyLedgerTransactionIdScope>.Parse("economy.custom-pc-transaction.prototype-001"),
                _customPcDeliveries, delivery, delivery.CustomerBindingId, quote.TotalPrice.Currency.Value,
                quote.TotalPrice.MinorUnits, paidAt, expectedEconomyRevision);
        }
    }
}
