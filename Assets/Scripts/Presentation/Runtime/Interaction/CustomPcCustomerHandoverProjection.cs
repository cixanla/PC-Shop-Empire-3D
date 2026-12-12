using System;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Fulfillment;
using PCShopEmpire3D.Presentation.Input;
using PCShopEmpire3D.Presentation.Player;
using UnityEngine;

namespace PCShopEmpire3D.Presentation.Interaction
{
    public static class CustomPcCustomerHandoverFailures
    {
        public static readonly Failure ConfigurationMissing = Failure.FromCode(
            "fulfillment.custom-pc-customer-handover.configuration-missing");
        public static readonly Failure Paused = Failure.FromCode(
            "fulfillment.custom-pc-customer-handover.paused");
        public static readonly Failure PackageNotHeld = Failure.FromCode(
            "fulfillment.custom-pc-customer-handover.package-not-held");
        public static readonly Failure ReviewNotCurrent = Failure.FromCode(
            "fulfillment.custom-pc-customer-handover.review-not-current");
        public static readonly Failure AlreadyDelivered = Failure.FromCode(
            "fulfillment.custom-pc-customer-handover.already-delivered");
        public static readonly Failure InputReplay = Failure.FromCode(
            "fulfillment.custom-pc-customer-handover.input-replay");
    }

    /// <summary>
    /// Two-step physical customer boundary. The first interaction reviews the exact
    /// held package and customer lineage; the second performs the atomic physical
    /// handover and immutable delivery commit.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(71)]
    public sealed partial class CustomPcCustomerHandoverProjection : MonoBehaviour
    {
        public const float DefaultInteractionRange = 2.45f;
        public const float DefaultFocusDegrees = 28f;

        [SerializeField] private GarageStockFlowRuntime stockFlow;
        [SerializeField] private PlayerInputAdapter playerInput;
        [SerializeField] private FirstPersonMotor playerMotor;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private PlayerCarryController playerCarry;
        [SerializeField] private CustomPcPackagePhysicalBinding packageBinding;
        [SerializeField] private Collider interactionCollider;
        [SerializeField] private Transform handoverAnchor;
        [SerializeField] private TextMesh statusText;
        [SerializeField, Min(0.1f)] private float interactionRange =
            DefaultInteractionRange;
        [SerializeField, Range(1f, 80f)] private float focusDegrees =
            DefaultFocusDegrees;

        private bool _isReviewing;
        private long _reviewedDeliveryRevision = -1L;
        private long _reviewedPackageRevision = -1L;
        private int _lastSuccessfulOperationFrame = -1;

        public GarageStockFlowRuntime StockFlow => stockFlow;
        public PlayerInputAdapter PlayerInput => playerInput;
        public FirstPersonMotor PlayerMotor => playerMotor;
        public Camera PlayerCamera => playerCamera;
        public PlayerCarryController PlayerCarry => playerCarry;
        public CustomPcPackagePhysicalBinding PackageBinding => packageBinding;
        public Collider InteractionCollider => interactionCollider;
        public Transform HandoverAnchor => handoverAnchor;
        public TextMesh StatusText => statusText;
        public bool IsFocused { get; private set; }
        public bool IsReviewing => _isReviewing;
        public string LastFailureCode { get; private set; } = string.Empty;

        public bool IsDelivered
        {
            get
            {
                GarageStockFlowSession session = ResolveSession();
                return session != null &&
                       session.TryGetPrototypeCustomPcDelivery(out _);
            }
        }

        public Pose HandoverPose => handoverAnchor != null
            ? new Pose(handoverAnchor.position, handoverAnchor.rotation)
            : default;

        public string PromptText
        {
            get
            {
                RefreshFocusState();
                if (!IsFocused || playerMotor == null || playerMotor.IsPaused)
                {
                    return string.Empty;
                }

                if (IsDelivered)
                {
                    return PaymentPrompt(playerInput != null ? playerInput.InteractBindingPrompt : "E / A");
                }

                if (!IsPackageHeld())
                {
                    if (playerCarry.FocusedItem != null || playerCarry.IsCarrying)
                        return string.Empty;
                    return "MÜŞTERİ TESLİM NOKTASI • DOĞRU MÜHÜRLÜ PAKETİ GETİR";
                }

                string interact = playerInput != null
                    ? playerInput.InteractBindingPrompt
                    : "E / A";
                return _isReviewing
                    ? $"PAKET VE MÜŞTERİ DOĞRULANDI • {interact}: TESLİM ET"
                    : $"{interact}: PAKET VE MÜŞTERİ DOSYASINI İNCELE";
            }
        }

        public void Configure(
            GarageStockFlowRuntime garageStockFlow,
            PlayerInputAdapter input,
            FirstPersonMotor motor,
            Camera camera,
            PlayerCarryController carry,
            CustomPcPackagePhysicalBinding physicalPackageBinding,
            Collider focusCollider,
            Transform physicalHandoverAnchor,
            TextMesh stationStatusText)
        {
            stockFlow = garageStockFlow != null
                ? garageStockFlow
                : throw new ArgumentNullException(nameof(garageStockFlow));
            playerInput = input != null
                ? input
                : throw new ArgumentNullException(nameof(input));
            playerMotor = motor != null
                ? motor
                : throw new ArgumentNullException(nameof(motor));
            playerCamera = camera != null
                ? camera
                : throw new ArgumentNullException(nameof(camera));
            playerCarry = carry != null
                ? carry
                : throw new ArgumentNullException(nameof(carry));
            packageBinding = physicalPackageBinding != null
                ? physicalPackageBinding
                : throw new ArgumentNullException(
                    nameof(physicalPackageBinding));
            interactionCollider = focusCollider != null
                ? focusCollider
                : throw new ArgumentNullException(nameof(focusCollider));
            handoverAnchor = physicalHandoverAnchor != null
                ? physicalHandoverAnchor
                : throw new ArgumentNullException(
                    nameof(physicalHandoverAnchor));
            statusText = stationStatusText != null
                ? stationStatusText
                : throw new ArgumentNullException(nameof(stationStatusText));
            ResetReview();
            RefreshPresentation();
        }

        public void ProcessInputFrame()
        {
            RefreshFocusState();
            ResetReviewIfContextChanged();
            if (playerInput == null || playerMotor == null ||
                playerMotor.IsPaused || playerInput.PausePressedThisFrame ||
                !IsFocused || (IsDelivered ? playerCarry.IsCarrying || IsPaid : !IsPackageHeld()) ||
                !playerInput.TryConsumeInteractPressThisFrame())
            {
                return;
            }

            Remember(TryReviewOrHandoverAuthorized());
            RefreshPresentation();
        }

        public OperationResult TryReviewOrHandoverForTests()
        {
            OperationResult result = TryReviewOrHandoverAuthorized();
            Remember(result);
            RefreshPresentation();
            return result;
        }

        public void RefreshPresentation()
        {
            if (statusText == null)
            {
                return;
            }

            GarageStockFlowSession session = ResolveSession();
            if (session != null &&
                session.TryGetPrototypeCustomPcDelivery(
                    out CustomPcDeliveryReceipt delivery))
            {
                statusText.text =
                    "MÜŞTERİ TESLİMATI\n" +
                    PaymentAmountText() + "\n" +
                    (IsPaid ? "NAKİT ALINDI • SATIŞ TAMAMLANDI" :
                        (_isReviewingPayment ? "TUTAR DOĞRULANDI • TAHSİLATI ONAYLA" : "PAKET TESLİM EDİLDİ • TAHSİLAT BEKLİYOR"));
                return;
            }

            statusText.text = _isReviewing
                ? "TESLİMAT DOSYASI DOĞRULANDI\nAYNI PC • AYNI MÜŞTERİ\nTESLİMİ ONAYLA"
                : "MÜŞTERİ TESLİM NOKTASI\nMÜHÜRLÜ CUSTOM PC BEKLENİYOR";
        }

        private void Update()
        {
            ProcessInputFrame();
            RefreshPresentation();
        }

        private OperationResult TryReviewOrHandoverAuthorized()
        {
            if (_lastSuccessfulOperationFrame == Time.frameCount)
            {
                return OperationResult.Fail(
                    CustomPcCustomerHandoverFailures.InputReplay);
            }

            OperationResult gate = ValidateInteractionGate(requireFocus: false);
            if (gate.IsFailure)
            {
                return gate;
            }

            if (IsDelivered)
            {
                return TryReviewOrCollectPayment();
            }

            if (!IsPackageHeld())
            {
                ResetReview();
                return OperationResult.Fail(
                    CustomPcCustomerHandoverFailures.PackageNotHeld);
            }

            OperationResult preflight = packageBinding.PrepareCustomerHandover(
                out long deliveryRevision,
                out long packageRevision);
            if (preflight.IsFailure)
            {
                ResetReview();
                return preflight;
            }

            if (!_isReviewing)
            {
                _isReviewing = true;
                _reviewedDeliveryRevision = deliveryRevision;
                _reviewedPackageRevision = packageRevision;
                _lastSuccessfulOperationFrame = Time.frameCount;
                return OperationResult.Success();
            }

            if (_reviewedDeliveryRevision != deliveryRevision ||
                _reviewedPackageRevision != packageRevision)
            {
                ResetReview();
                return OperationResult.Fail(
                    CustomPcCustomerHandoverFailures.ReviewNotCurrent);
            }

            OperationResult handover = playerCarry
                .TryHandoverHeldCustomPcPackage(this);
            if (handover.IsSuccess)
            {
                ResetReview();
                _lastSuccessfulOperationFrame = Time.frameCount;
            }

            return handover;
        }

        internal OperationResult ValidateReviewedHandover(
            PlayerCarryController carry,
            out long deliveryRevision,
            out long packageRevision)
        {
            deliveryRevision = -1L;
            packageRevision = -1L;
            OperationResult gate = ValidateInteractionGate(requireFocus: true);
            if (gate.IsFailure)
            {
                return gate;
            }

            if (carry != playerCarry || !_isReviewing || !IsPackageHeld() ||
                _lastSuccessfulOperationFrame == Time.frameCount)
            {
                return OperationResult.Fail(CustomPcCustomerHandoverFailures.ReviewNotCurrent);
            }

            OperationResult current = packageBinding.PrepareCustomerHandover(
                out deliveryRevision, out packageRevision);
            if (current.IsFailure)
            {
                return current;
            }

            return deliveryRevision == _reviewedDeliveryRevision &&
                   packageRevision == _reviewedPackageRevision
                ? OperationResult.Success()
                : OperationResult.Fail(CustomPcCustomerHandoverFailures.ReviewNotCurrent);
        }

        private OperationResult ValidateInteractionGate(bool requireFocus)
        {
            if (stockFlow == null || playerInput == null ||
                playerMotor == null || playerCamera == null ||
                playerCarry == null || packageBinding == null ||
                interactionCollider == null || handoverAnchor == null)
            {
                return OperationResult.Fail(
                    CustomPcCustomerHandoverFailures.ConfigurationMissing);
            }

            if (playerMotor.IsPaused || playerInput.PausePressedThisFrame)
            {
                return OperationResult.Fail(
                    CustomPcCustomerHandoverFailures.Paused);
            }

            if (!requireFocus)
            {
                return OperationResult.Success();
            }

            return WorldInteractionFocusGate.Evaluate(
                playerCamera,
                interactionCollider,
                interactionRange,
                focusDegrees,
                playerMotor.transform);
        }

        private void RefreshFocusState()
        {
            IsFocused = ValidateInteractionGate(requireFocus: true).IsSuccess;
        }

        private void ResetReviewIfContextChanged()
        {
            if (_isReviewingPayment)
            {
                if (ValidateInteractionGate(requireFocus: true).IsFailure || !PaymentReviewIsCurrent())
                    ResetReview();
                return;
            }
            if (!_isReviewing)
            {
                return;
            }

            if (playerMotor == null || playerMotor.IsPaused ||
                playerInput == null || playerInput.PausePressedThisFrame ||
                !IsFocused || IsDelivered || !IsPackageHeld())
            {
                ResetReview();
                return;
            }

            OperationResult current = packageBinding.PrepareCustomerHandover(
                out long deliveryRevision,
                out long packageRevision);
            if (current.IsFailure ||
                deliveryRevision != _reviewedDeliveryRevision ||
                packageRevision != _reviewedPackageRevision)
            {
                ResetReview();
            }
        }

        private bool IsPackageHeld()
        {
            return playerCarry != null && packageBinding != null && packageBinding.PackageItem != null &&
                   playerCarry.HeldItem == packageBinding.PackageItem;
        }

        private GarageStockFlowSession ResolveSession()
        {
            return stockFlow != null ? stockFlow.EnsureInitialized() : null;
        }

        private void ResetReview()
        {
            _isReviewing = false;
            _isReviewingPayment = false;
            _reviewedPaymentDelivery = null;
            _reviewedEconomyRevision = -1;
            _reviewedInventoryRevision = -1;
            _reviewedPaymentTime = default;
            _reviewedDeliveryRevision = -1L;
            _reviewedPackageRevision = -1L;
        }

        private OperationResult Remember(OperationResult result)
        {
            LastFailureCode = result.IsSuccess ? string.Empty : result.Error.Code;
            return result;
        }
    }
}
