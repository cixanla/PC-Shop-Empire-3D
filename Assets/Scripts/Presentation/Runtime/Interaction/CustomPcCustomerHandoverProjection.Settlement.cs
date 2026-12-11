using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Core.Time;
using PCShopEmpire3D.Fulfillment;
using UnityEngine;

namespace PCShopEmpire3D.Presentation.Interaction
{
    public sealed partial class CustomPcCustomerHandoverProjection
    {
        private bool _isReviewingPayment;
        private CustomPcDeliveryReceipt _reviewedPaymentDelivery;
        private long _reviewedEconomyRevision = -1;
        private long _reviewedInventoryRevision = -1;
        private SimulationTimestamp _reviewedPaymentTime;

        public bool IsReviewingPayment => _isReviewingPayment;
        public bool IsPaid => ResolveSession()?.TryGetPrototypeCustomPcSettlement(out _) == true;

        private string PaymentPrompt(string interact)
        {
            if (IsPaid) return "TESLİMAT VE TAHSİLAT TAMAMLANDI";
            if (playerCarry.IsCarrying) return "TAHSİLAT İÇİN ELLERİNİ BOŞALT";
            return _isReviewingPayment
                ? $"{PaymentAmountText()} • {interact}: NAKİT TAHSİL ET"
                : $"{interact}: TAHSİLAT TUTARINI İNCELE";
        }

        private string PaymentAmountText()
        {
            var session = ResolveSession();
            if (session == null || !session.TryGetPrototypeCustomPcDelivery(out var delivery)) return string.Empty;
            var amount = delivery.Package.SourceQualityReleaseReceipt.WorkOrder.SourceQuote.TotalPrice;
            return GarageStockFlowRuntime.FormatMoney(amount.Currency, amount.MinorUnits);
        }

        private OperationResult TryReviewOrCollectPayment()
        {
            var gate = ValidateInteractionGate(requireFocus: true);
            if (gate.IsFailure) { ResetReview(); return gate; }
            if (playerCarry.IsCarrying || IsPaid)
            {
                ResetReview();
                return OperationResult.Fail(CustomPcCustomerHandoverFailures.ReviewNotCurrent);
            }
            var session = ResolveSession();
            if (stockFlow.CustomerFlow == null ||
                !session.TryGetPrototypeCustomPcDelivery(out var delivery) ||
                !session.TryGetCustomPcDeliveryAuthority(out var deliveries) ||
                deliveries.EvaluateCurrentDelivery(delivery.DeliveryId).IsFailure ||
                session.CheckoutSettlements.ValidateInvariants().IsFailure)
            {
                ResetReview();
                return OperationResult.Fail(CustomPcCustomerHandoverFailures.ReviewNotCurrent);
            }
            if (!_isReviewingPayment)
            {
                _isReviewingPayment = true;
                _reviewedPaymentDelivery = delivery;
                _reviewedEconomyRevision = session.CheckoutSettlements.Revision;
                _reviewedInventoryRevision = session.Inventory.Revision;
                // Prototype work can already have a later canonical timestamp than the
                // running visit clock. Preserve both monotonic coordinates without wall time.
                var now = stockFlow.CustomerFlow.CurrentConsultationTime;
                var issued = delivery.Package.SourceQualityReleaseReceipt.WorkOrder.IssuedAt;
                _reviewedPaymentTime = SimulationTimestamp.Create(
                    System.Math.Max(now.Tick, issued.Tick),
                    System.Math.Max(now.ElapsedMilliseconds, issued.ElapsedMilliseconds));
                _lastSuccessfulOperationFrame = Time.frameCount;
                return OperationResult.Success();
            }
            if (!PaymentReviewIsCurrent())
            {
                ResetReview();
                return OperationResult.Fail(CustomPcCustomerHandoverFailures.ReviewNotCurrent);
            }
            var result = session.SettlePrototypeCustomPcCash(_reviewedEconomyRevision, _reviewedPaymentTime);
            ResetReview();
            if (result.IsFailure) return OperationResult.Fail(result.Error);
            _lastSuccessfulOperationFrame = Time.frameCount;
            stockFlow.RefreshPresentation();
            return OperationResult.Success();
        }

        private bool PaymentReviewIsCurrent()
        {
            var session = ResolveSession();
            return _isReviewingPayment && session != null &&
                   playerCarry != null && !playerCarry.IsCarrying && !IsPaid &&
                   session.TryGetPrototypeCustomPcDelivery(out var delivery) &&
                   ReferenceEquals(delivery, _reviewedPaymentDelivery) &&
                   session.Inventory.Revision == _reviewedInventoryRevision &&
                   session.CheckoutSettlements.Revision == _reviewedEconomyRevision;
        }
    }
}
