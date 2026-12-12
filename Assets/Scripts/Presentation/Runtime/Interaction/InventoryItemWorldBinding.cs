using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Economy;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Orders;
using PCShopEmpire3D.Retail;
using PCShopEmpire3D.World.Interaction;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("PCShopEmpire3D.EditModeTests")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("PCShopEmpire3D.PlayModeTests")]

namespace PCShopEmpire3D.Presentation.Interaction
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PhysicalItemProjection))]
    public sealed class InventoryItemWorldBinding : MonoBehaviour
    {
        [SerializeField] private GarageStockFlowRuntime runtime;
        [SerializeField] private PhysicalItemProjection projection;
        [SerializeField] private DeliveryParcelProjection parcel;
        [SerializeField] private string inventoryItemId = GarageStockFlowSession.ItemInstanceIdValue;

        private bool _hasPreparedTransfer;
        private StableId<ContainerIdScope> _preparedSource;
        private StableId<ContainerIdScope> _preparedTarget;
        private StableId<ContainerIdScope> _lastWorldContainer;

        public GarageStockFlowRuntime Runtime => runtime;

        public PhysicalItemProjection Projection => projection;

        public DeliveryParcelProjection Parcel => parcel;

        public StableId<ItemInstanceIdScope> InventoryItemId =>
            StableId<ItemInstanceIdScope>.Parse(inventoryItemId);

        public bool HasPreparedTransfer => _hasPreparedTransfer;

        public bool RequiresAcceptance
        {
            get
            {
                GarageStockFlowSession session = Session;
                return session != null &&
                       session.Order.Status == PurchaseOrderStatus.Arrived &&
                       !session.TryGetItem(out _);
            }
        }

        public bool RequiresUnpacking
        {
            get
            {
                GarageStockFlowSession session = Session;
                return session != null &&
                       parcel != null &&
                       parcel.IsSealed &&
                       session.Order.Status == PurchaseOrderStatus.Accepted &&
                       session.TryGetItem(out InventoryItemRecord item) &&
                       item.ContainerId == session.ReceivingContainerId;
            }
        }

        public bool RequiresShelfOffer
        {
            get
            {
                GarageStockFlowSession session = Session;
                return session != null &&
                       session.TryGetItem(out InventoryItemRecord item) &&
                       item.Id == InventoryItemId &&
                       item.ProductId == session.ProductId &&
                       item.ContainerId == session.ShelfContainerId &&
                       !session.TryGetShelfOffer(out _);
            }
        }

        public bool RequiresCustomerReservation
        {
            get
            {
                GarageStockFlowSession session = Session;
                return session != null &&
                       session.TryGetItem(out InventoryItemRecord item) &&
                       item.Id == InventoryItemId &&
                       item.ProductId == session.ProductId &&
                       item.ContainerId == session.ShelfContainerId &&
                       session.TryGetShelfOffer(out _) &&
                       CurrentDisplayedBuyDecision != null &&
                       !IsCustomerReserved;
            }
        }

        public bool RequiresCustomerDeparture
        {
            get
            {
                GarageStockFlowSession session = Session;
                CustomerOfferDecision decision = CurrentDisplayedOfferDecision;
                return session != null &&
                       session.TryGetItem(out InventoryItemRecord item) &&
                       item.Id == InventoryItemId &&
                       item.ProductId == session.ProductId &&
                       item.ContainerId == session.ShelfContainerId &&
                       session.TryGetShelfOffer(out _) &&
                       decision != null &&
                       decision.DecisionKind == CustomerOfferDecisionKind.Leave &&
                       !IsCustomerReserved;
            }
        }

        public bool RequiresCustomerDecisionAction =>
            RequiresCustomerReservation || RequiresCustomerDeparture;

        public bool IsCustomerReserved
        {
            get
            {
                GarageStockFlowSession session = Session;
                return session != null &&
                       session.RetailBaskets.TryGetLineForItem(InventoryItemId, out _);
            }
        }

        public bool IsCustomerReservationActionOwned
        {
            get
            {
                GarageStockFlowSession session = Session;
                return session != null &&
                       session.TryGetPrototypeBasketLine(out RetailBasketLineRecord line) &&
                       line.IsActionOwned &&
                       session.TryGetPrototypeCustomerBuyAction(
                           out CustomerOfferDecisionActionRecord action) &&
                       line.OwnerActionId == action.Id;
            }
        }

        public bool IsCheckoutStarted
        {
            get
            {
                GarageStockFlowSession session = Session;
                return session != null && session.TryGetPrototypeCheckout(out _);
            }
        }

        public bool IsCheckoutCompleted
        {
            get
            {
                GarageStockFlowSession session = Session;
                return session != null &&
                       session.TryGetPrototypeCheckoutCompletion(out _);
            }
        }

        public bool IsCheckoutSettled
        {
            get
            {
                GarageStockFlowSession session = Session;
                return session != null &&
                       session.TryGetPrototypeCheckoutSettlement(out _);
            }
        }

        public bool RequiresCheckoutStart => IsCustomerReserved && !IsCheckoutStarted;

        public bool RequiresCheckoutCompletion =>
            IsCustomerReserved && IsCheckoutStarted && !IsCheckoutSettled;

        public string LocationLabel
        {
            get
            {
                GarageStockFlowSession session = Session;
                if (session == null)
                {
                    return "AUTHORITY EKSİK";
                }

                if (!session.TryGetItem(out InventoryItemRecord item))
                {
                    if (IsCheckoutSettled)
                    {
                        return "MÜŞTERİYE TESLİM EDİLDİ • STOK 0";
                    }

                    return session.Order.Status == PurchaseOrderStatus.Arrived
                        ? "KABUL BEKLİYOR • STOK 0"
                        : "STOK KAYDI YOK";
                }

                if (!session.Inventory.TryGetContainer(
                        item.ContainerId,
                        out InventoryContainerDefinition container))
                {
                    return "KONUM HATASI";
                }

                if (container.Kind == InventoryContainerKind.Receiving && parcel != null)
                {
                    return parcel.IsOpened
                        ? "KABUL ALANI • ÜRÜN HAZIR • STOK 1"
                        : "KABUL ALANI • KOLİ KAPALI • STOK 1";
                }

                if (container.Kind == InventoryContainerKind.Shelf && IsCustomerReserved)
                {
                    if (IsCustomerReservationActionOwned && !IsCheckoutStarted)
                    {
                        return "RAF A • SATIN ALMA ONAYLANDI • KİLİTLİ • STOK 1";
                    }

                    return IsCheckoutStarted
                        ? "RAF A • KASA FİYATI DONDURULDU • STOK 1"
                        : "RAF A • MÜŞTERİ İÇİN AYRILDI • STOK 1";
                }

                return ContainerLabel(container.Kind);
            }
        }

        private GarageStockFlowSession Session => runtime != null
            ? runtime.EnsureInitialized()
            : null;

        private GarageCustomerFlowRuntime CustomerFlow =>
            runtime != null ? runtime.CustomerFlow : null;

        private CustomerOfferDecision CurrentDisplayedOfferDecision =>
            CustomerFlow?.CurrentOfferDecision;

        private CustomerOfferDecision CurrentDisplayedBuyDecision
        {
            get
            {
                CustomerOfferDecision decision = CurrentDisplayedOfferDecision;
                return decision != null &&
                       decision.DecisionKind == CustomerOfferDecisionKind.Buy
                    ? decision
                    : null;
            }
        }

        public void Configure(
            GarageStockFlowRuntime stockFlowRuntime,
            PhysicalItemProjection itemProjection,
            string stableInventoryItemId)
        {
            runtime = stockFlowRuntime != null
                ? stockFlowRuntime
                : throw new System.ArgumentNullException(nameof(stockFlowRuntime));
            projection = itemProjection != null
                ? itemProjection
                : throw new System.ArgumentNullException(nameof(itemProjection));
            parcel = GetComponent<DeliveryParcelProjection>();
            inventoryItemId = StableId<ItemInstanceIdScope>.Parse(stableInventoryItemId).Value;
        }

        public OperationResult TryAcceptDelivery()
        {
            OperationResult contract = ValidateContract();
            if (contract.IsFailure)
            {
                return contract;
            }

            GarageStockFlowSession session = Session;
            if (!RequiresAcceptance)
            {
                return OperationResult.Fail(StockProjectionFailures.AcceptanceUnavailable);
            }

            OperationResult result = session.AcceptArrivedDelivery();
            if (result.IsSuccess)
            {
                _lastWorldContainer = session.ReceivingContainerId;
                runtime.RefreshPresentation();
            }

            return result;
        }

        public OperationResult TryOpenParcel()
        {
            OperationResult contract = ValidateContract();
            if (contract.IsFailure)
            {
                return contract;
            }

            if (parcel.IsOpened)
            {
                return OperationResult.Success();
            }

            GarageStockFlowSession session = Session;
            if (session.Order.Status != PurchaseOrderStatus.Accepted)
            {
                return OperationResult.Fail(StockProjectionFailures.ParcelNotAccepted);
            }

            if (!session.TryGetItem(out InventoryItemRecord item))
            {
                return OperationResult.Fail(StockProjectionFailures.ItemNotAccepted);
            }

            if (item.ContainerId != session.ReceivingContainerId)
            {
                return OperationResult.Fail(StockProjectionFailures.ParcelLocationMismatch);
            }

            if (session.Order.Manifest == null ||
                session.Order.Manifest.Intake.SerializedItems.Count != 1 ||
                session.Order.Manifest.Intake.Batches.Count != 0)
            {
                return OperationResult.Fail(StockProjectionFailures.ParcelManifestMismatch);
            }

            InventorySerializedIntake manifestItem =
                session.Order.Manifest.Intake.SerializedItems[0];
            if (manifestItem.ItemId != InventoryItemId ||
                manifestItem.ProductId != session.ProductId ||
                item.Id != InventoryItemId ||
                item.ProductId != manifestItem.ProductId)
            {
                return OperationResult.Fail(StockProjectionFailures.ParcelManifestMismatch);
            }

            OperationResult result = parcel.TryOpen();
            if (result.IsSuccess)
            {
                projection.RecordSafePose();
                runtime.RefreshPresentation();
            }

            return result;
        }

        public OperationResult TryPublishShelfOffer()
        {
            OperationResult contract = ValidateContract();
            if (contract.IsFailure)
            {
                return contract;
            }

            GarageStockFlowSession session = Session;
            if (!session.TryGetItem(out InventoryItemRecord item))
            {
                return OperationResult.Fail(StockProjectionFailures.ItemNotAccepted);
            }

            if (item.Id != InventoryItemId || item.ProductId != session.ProductId)
            {
                return OperationResult.Fail(StockProjectionFailures.IdentityMismatch);
            }

            if (item.ContainerId != session.ShelfContainerId)
            {
                return OperationResult.Fail(StockProjectionFailures.ShelfOfferLocationMismatch);
            }

            OperationResult result = session.PublishShelfOffer();
            if (result.IsSuccess)
            {
                runtime.RefreshPresentation();
            }

            return result;
        }

        public OperationResult TryReserveForCustomer()
        {
            OperationResult contract = ValidateContract();
            if (contract.IsFailure)
            {
                return contract;
            }

            GarageStockFlowSession session = Session;
            if (!session.TryGetItem(out InventoryItemRecord item))
            {
                return OperationResult.Fail(StockProjectionFailures.ItemNotAccepted);
            }

            if (item.Id != InventoryItemId || item.ProductId != session.ProductId)
            {
                return OperationResult.Fail(StockProjectionFailures.IdentityMismatch);
            }

            if (item.ContainerId != session.ShelfContainerId)
            {
                return OperationResult.Fail(
                    StockProjectionFailures.CustomerReservationLocationMismatch);
            }

            if (!session.TryGetShelfOffer(out _))
            {
                return OperationResult.Fail(StockProjectionFailures.ShelfOfferRequired);
            }

            CustomerOfferDecision decision = CurrentDisplayedBuyDecision;
            if (decision == null || CustomerFlow == null)
            {
                return OperationResult.Fail(
                    CustomerOfferDecisionActionFailures.InputInvalid);
            }

            OperationResult result = session.ApplyPrototypeCustomerBuy(
                decision,
                CustomerFlow.CurrentOfferActionTime);
            CustomerFlow.RecordOfferActionResult(result);
            runtime.RefreshPresentation();

            return result;
        }

        public OperationResult TryApplyCurrentCustomerDecision()
        {
            OperationResult contract = ValidateContract();
            if (contract.IsFailure)
            {
                return contract;
            }

            GarageStockFlowSession session = Session;
            if (!session.TryGetItem(out InventoryItemRecord item))
            {
                return OperationResult.Fail(StockProjectionFailures.ItemNotAccepted);
            }

            if (item.Id != InventoryItemId || item.ProductId != session.ProductId)
            {
                return OperationResult.Fail(StockProjectionFailures.IdentityMismatch);
            }

            if (item.ContainerId != session.ShelfContainerId)
            {
                return OperationResult.Fail(
                    StockProjectionFailures.CustomerReservationLocationMismatch);
            }

            if (!session.TryGetShelfOffer(out _))
            {
                return OperationResult.Fail(StockProjectionFailures.ShelfOfferRequired);
            }

            CustomerOfferDecision decision = CurrentDisplayedOfferDecision;
            GarageCustomerFlowRuntime customerFlow = CustomerFlow;
            if (decision == null || customerFlow == null)
            {
                return OperationResult.Fail(
                    CustomerOfferDecisionActionFailures.InputInvalid);
            }

            OperationResult result;
            switch (decision.DecisionKind)
            {
                case CustomerOfferDecisionKind.Buy:
                    result = session.ApplyPrototypeCustomerBuy(
                        decision,
                        customerFlow.CurrentOfferActionTime);
                    break;
                case CustomerOfferDecisionKind.Leave:
                    result = session.ApplyPrototypeCustomerLeave(
                        decision,
                        customerFlow.CurrentOfferActionTime);
                    break;
                default:
                    result = OperationResult.Fail(
                        CustomerOfferDecisionActionFailures.InputInvalid);
                    break;
            }

            customerFlow.RecordOfferActionResult(result);
            runtime.RefreshPresentation();
            return result;
        }

        public OperationResult TryReleaseCustomerReservation()
        {
            OperationResult contract = ValidateContract();
            if (contract.IsFailure)
            {
                return contract;
            }

            GarageStockFlowSession session = Session;
            if (IsCheckoutStarted)
            {
                return OperationResult.Fail(StockProjectionFailures.CheckoutActive);
            }

            if (IsCustomerReservationActionOwned)
            {
                return OperationResult.Fail(
                    StockProjectionFailures.CustomerReservationActionOwned);
            }

            if (!session.TryGetPrototypeBasketLine(out _))
            {
                return OperationResult.Fail(
                    StockProjectionFailures.CustomerReservationMissing);
            }

            OperationResult result = session.ReleasePrototypeCustomerBasket();
            if (result.IsSuccess)
            {
                runtime.RefreshPresentation();
            }

            return result;
        }

        internal OperationResult TryBeginCheckout()
        {
            OperationResult contract = ValidateContract();
            if (contract.IsFailure)
            {
                return contract;
            }

            GarageStockFlowSession session = Session;
            if (!session.TryGetPrototypeBasketLine(out _))
            {
                return OperationResult.Fail(
                    StockProjectionFailures.CustomerReservationMissing);
            }

            if (!session.TryGetItem(out InventoryItemRecord item) ||
                item.Id != InventoryItemId ||
                item.ContainerId != session.ShelfContainerId)
            {
                return OperationResult.Fail(
                    StockProjectionFailures.CheckoutUnavailable);
            }

            OperationResult result = session.BeginPrototypeCustomerCheckout();
            if (result.IsSuccess)
            {
                runtime.RefreshPresentation();
            }

            return result;
        }

        internal OperationResult TryCompleteCheckout()
        {
            return TrySettleCashCheckout();
        }

        internal OperationResult TrySettleCashCheckout()
        {
            OperationResult contract = ValidateContract();
            if (contract.IsFailure)
            {
                return contract;
            }

            GarageStockFlowSession session = Session;
            if (IsCheckoutSettled)
            {
                OperationResult repeated = session.SettlePrototypeCashCheckout();
                if (repeated.IsSuccess)
                {
                    runtime.RefreshPresentation();
                    projection.gameObject.SetActive(false);
                }

                return repeated;
            }

            if (!session.TryGetPrototypeCheckout(out _) ||
                !session.TryGetPrototypeBasketLine(out _) ||
                !session.TryGetItem(out InventoryItemRecord item) ||
                item.Id != InventoryItemId ||
                item.ProductId != session.ProductId ||
                item.ContainerId != session.ShelfContainerId)
            {
                return OperationResult.Fail(
                    StockProjectionFailures.CheckoutCompletionUnavailable);
            }

            OperationResult result = session.SettlePrototypeCashCheckout();
            if (result.IsSuccess)
            {
                if (!session.TryGetPrototypeCheckoutCompletion(out _) ||
                    !session.TryGetPrototypeCheckoutSettlement(out CheckoutSettlementReceipt receipt) ||
                    receipt.CheckoutId != session.PrototypeCheckoutId ||
                    receipt.CompletionId != session.PrototypeCheckoutCompletionId)
                {
                    return OperationResult.Fail(
                        CheckoutSettlementFailures.InvariantViolation);
                }

                runtime.RefreshPresentation();
                projection.gameObject.SetActive(false);
                Physics.SyncTransforms();
            }

            return result;
        }

        public OperationResult TryPreparePickupTransfer()
        {
            OperationResult contract = ValidateContract();
            if (contract.IsFailure)
            {
                return contract;
            }

            GarageStockFlowSession session = Session;
            if (!session.TryGetItem(out InventoryItemRecord item))
            {
                return OperationResult.Fail(StockProjectionFailures.ItemNotAccepted);
            }

            if (parcel.IsSealed)
            {
                return OperationResult.Fail(StockProjectionFailures.ParcelSealed);
            }

            if (IsCustomerReserved)
            {
                return OperationResult.Fail(StockProjectionFailures.CustomerReserved);
            }

            _lastWorldContainer = item.ContainerId;
            return TryPrepareTransfer(session.HandsContainerId);
        }

        internal static bool TryResolveShelf(PlacementSurface surface, out InventoryPlacementZone zone)
        {
            zone = surface != null ? surface.GetComponent<InventoryPlacementZone>() : null;
            return zone != null && zone.ContainerKind == InventoryContainerKind.Shelf &&
                   zone.PlacementSurface == surface;
        }

        public OperationResult TryPreparePlacementTransfer(PlacementSurface surface)
        {
            if (!TryResolveShelf(surface, out var zone))
            {
                return OperationResult.Fail(StockProjectionFailures.PlacementZoneMissing);
            }

            return TryPrepareTransfer(zone.ContainerId);
        }

        public OperationResult TryPrepareDropTransfer()
        {
            GarageStockFlowSession session = Session;
            return session == null
                ? OperationResult.Fail(StockProjectionFailures.RuntimeMissing)
                : TryPrepareTransfer(session.WorldFloorContainerId);
        }

        public OperationResult TryPrepareRecoveryTransfer()
        {
            if (_lastWorldContainer.IsEmpty)
            {
                return OperationResult.Fail(StockProjectionFailures.RecoveryContainerMissing);
            }

            return TryPrepareTransfer(_lastWorldContainer);
        }

        public OperationResult CommitPreparedTransfer(bool targetIsWorld)
        {
            if (!_hasPreparedTransfer)
            {
                return OperationResult.Fail(StockProjectionFailures.TransactionMissing);
            }

            if (targetIsWorld)
            {
                _lastWorldContainer = _preparedTarget;
            }

            ClearPreparedTransfer();
            runtime.RefreshPresentation();
            return OperationResult.Success();
        }

        public OperationResult RollbackPreparedTransfer()
        {
            if (!_hasPreparedTransfer)
            {
                return OperationResult.Fail(StockProjectionFailures.TransactionMissing);
            }

            GarageStockFlowSession session = Session;
            OperationResult rollback = session.TransferItem(_preparedSource);
            if (rollback.IsFailure)
            {
                return OperationResult.Fail(StockProjectionFailures.RollbackFailed);
            }

            ClearPreparedTransfer();
            runtime.RefreshPresentation();
            return OperationResult.Success();
        }

        private OperationResult TryPrepareTransfer(StableId<ContainerIdScope> targetContainer)
        {
            OperationResult contract = ValidateContract();
            if (contract.IsFailure)
            {
                return contract;
            }

            if (_hasPreparedTransfer)
            {
                return OperationResult.Fail(StockProjectionFailures.TransactionPending);
            }

            GarageStockFlowSession session = Session;
            if (!session.TryGetItem(out InventoryItemRecord item))
            {
                return OperationResult.Fail(StockProjectionFailures.ItemNotAccepted);
            }

            OperationResult transfer = session.TransferItem(targetContainer);
            if (transfer.IsFailure)
            {
                return transfer;
            }

            _preparedSource = item.ContainerId;
            _preparedTarget = targetContainer;
            _hasPreparedTransfer = true;
            return OperationResult.Success();
        }

        private OperationResult ValidateContract()
        {
            if (runtime == null || Session == null)
            {
                return OperationResult.Fail(StockProjectionFailures.RuntimeMissing);
            }

            projection ??= GetComponent<PhysicalItemProjection>();
            if (projection == null)
            {
                return OperationResult.Fail(StockProjectionFailures.ProjectionMissing);
            }

            parcel ??= GetComponent<DeliveryParcelProjection>();
            if (parcel == null)
            {
                return OperationResult.Fail(StockProjectionFailures.ParcelMissing);
            }

            OperationResult parcelContract = parcel.ValidateContract();
            if (parcelContract.IsFailure)
            {
                return parcelContract;
            }

            if (parcel.ItemProjection != projection)
            {
                return OperationResult.Fail(StockProjectionFailures.IdentityMismatch);
            }

            return projection.ItemIdValue == InventoryItemId.Value &&
                   InventoryItemId == Session.ItemId
                ? OperationResult.Success()
                : OperationResult.Fail(StockProjectionFailures.IdentityMismatch);
        }

        private void ClearPreparedTransfer()
        {
            _hasPreparedTransfer = false;
            _preparedSource = default;
            _preparedTarget = default;
        }

        private void Awake()
        {
            projection ??= GetComponent<PhysicalItemProjection>();
            parcel ??= GetComponent<DeliveryParcelProjection>();
            _ = InventoryItemId;
        }

        private static string ContainerLabel(InventoryContainerKind kind)
        {
            return kind switch
            {
                InventoryContainerKind.Receiving => "KABUL ALANI • STOK 1",
                InventoryContainerKind.ActorHands => "OYUNCU ELİNDE • STOK 1",
                InventoryContainerKind.Shelf => "RAF A • STOK 1",
                InventoryContainerKind.WorldFloor => "GÜVENLİ ZEMİN • STOK 1",
                _ => $"{kind.ToString().ToUpperInvariant()} • STOK 1"
            };
        }
    }

    public static class StockProjectionFailures
    {
        public static readonly Failure RuntimeMissing = Failure.FromCode("stock-projection.runtime-missing");
        public static readonly Failure ProjectionMissing = Failure.FromCode("stock-projection.item-missing");
        public static readonly Failure IdentityMismatch = Failure.FromCode("stock-projection.identity-mismatch");
        public static readonly Failure ItemNotAccepted = Failure.FromCode("stock-projection.item-not-accepted");
        public static readonly Failure AcceptanceUnavailable = Failure.FromCode("stock-projection.acceptance-unavailable");
        public static readonly Failure ParcelMissing = Failure.FromCode("stock-projection.parcel-missing");
        public static readonly Failure ParcelNotAccepted = Failure.FromCode("stock-projection.parcel-not-accepted");
        public static readonly Failure ParcelSealed = Failure.FromCode("stock-projection.parcel-sealed");
        public static readonly Failure ParcelManifestMismatch = Failure.FromCode("stock-projection.parcel-manifest-mismatch");
        public static readonly Failure ParcelLocationMismatch = Failure.FromCode("stock-projection.parcel-location-mismatch");
        public static readonly Failure ShelfOfferLocationMismatch = Failure.FromCode("stock-projection.shelf-offer-location-mismatch");
        public static readonly Failure ShelfOfferRequired = Failure.FromCode("stock-projection.shelf-offer-required");
        public static readonly Failure CustomerReservationLocationMismatch = Failure.FromCode("stock-projection.customer-reservation-location-mismatch");
        public static readonly Failure CustomerReservationMissing = Failure.FromCode("stock-projection.customer-reservation-missing");
        public static readonly Failure CustomerReservationActionOwned =
            Failure.FromCode("stock-projection.customer-reservation-action-owned");
        public static readonly Failure CustomerReserved = Failure.FromCode("stock-projection.customer-reserved");
        public static readonly Failure CheckoutUnavailable = Failure.FromCode("stock-projection.checkout-unavailable");
        public static readonly Failure CheckoutProvenanceMismatch =
            Failure.FromCode("stock-projection.checkout-provenance-mismatch");
        public static readonly Failure CheckoutActive = Failure.FromCode("stock-projection.checkout-active");
        public static readonly Failure CheckoutCompletionUnavailable = Failure.FromCode("stock-projection.checkout-completion-unavailable");
        public static readonly Failure PlacementZoneMissing = Failure.FromCode("stock-projection.placement-zone-missing");
        public static readonly Failure RecoveryContainerMissing = Failure.FromCode("stock-projection.recovery-container-missing");
        public static readonly Failure TransactionPending = Failure.FromCode("stock-projection.transaction-pending");
        public static readonly Failure TransactionMissing = Failure.FromCode("stock-projection.transaction-missing");
        public static readonly Failure RollbackFailed = Failure.FromCode("stock-projection.rollback-failed");
    }
}
