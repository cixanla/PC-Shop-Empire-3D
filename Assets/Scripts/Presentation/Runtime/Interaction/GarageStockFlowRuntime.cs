using PCShopEmpire3D.Economy;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Orders;
using PCShopEmpire3D.Retail;
using UnityEngine;

namespace PCShopEmpire3D.Presentation.Interaction
{
    [DisallowMultipleComponent]
    public sealed partial class GarageStockFlowRuntime : MonoBehaviour
    {
        [SerializeField] private InventoryItemWorldBinding itemBinding;
        [SerializeField] private TextMesh worldStatusText;
        [SerializeField] private TextMesh shelfOfferText;
        [SerializeField] private Renderer statusIndicator;
        [SerializeField] private Material arrivedMaterial;
        [SerializeField] private Material acceptedMaterial;
        [SerializeField] private Material shelvedMaterial;
        [SerializeField] private bool includeAssemblyPrototype;

        public GarageStockFlowSession Session { get; private set; }

        public InventoryItemWorldBinding ItemBinding => itemBinding;

        public GarageCustomerFlowRuntime CustomerFlow =>
            GetComponent<GarageCustomerFlowRuntime>();

        public DeliveryParcelProjection Parcel => itemBinding != null ? itemBinding.Parcel : null;

        public TextMesh ShelfOfferText => shelfOfferText;

        public string ShelfOfferPriceText
        {
            get
            {
                GarageStockFlowSession session = EnsureInitialized();
                return session.TryGetShelfOffer(out ShelfOfferRecord offer)
                    ? FormatPrice(offer.Price)
                    : "FİYAT YOK";
            }
        }

        public string CustomerBasketStatusText
        {
            get
            {
                GarageStockFlowSession session = EnsureInitialized();
                if (session.TryGetPrototypeCheckoutSettlement(out _))
                {
                    return "TESLİM EDİLDİ";
                }

                return session.TryGetPrototypeBasketLine(out _)
                    ? "1 ÜRÜN • AYRILDI"
                    : "BOŞ";
            }
        }

        public string CheckoutStatusText
        {
            get
            {
                GarageStockFlowSession session = EnsureInitialized();
                if (session.TryGetPrototypeCheckoutSettlement(
                        out CheckoutSettlementReceipt settlement))
                {
                    return $"{FormatMoney(settlement.Currency, settlement.GrossMinorUnits)} • NAKİT ALINDI";
                }

                if (session.TryGetPrototypeCheckoutCompletion(
                        out RetailCheckoutCompletionRecord completion))
                {
                    return $"{FormatMoney(completion.Currency, completion.TotalMinorUnits)} • ÖDEME EKSİK";
                }

                return session.TryGetPrototypeCheckout(out RetailCheckoutRecord checkout)
                    ? $"{FormatMoney(checkout.Currency, checkout.TotalMinorUnits)} • ÖDEME BEKLİYOR"
                    : "BEKLİYOR";
            }
        }

        public string EconomyStatusText
        {
            get
            {
                GarageStockFlowSession session = EnsureInitialized();
                if (session.CheckoutSettlements.TotalSettlementCount == 0) return "HAREKET YOK";
                var currency = CurrencyCode.Create(GarageStockFlowSession.PrototypeCurrencyCode).Value;
                var cash = session.CheckoutSettlements.GetAccountDelta(EconomyAccountKind.Cash, currency);
                var revenue = session.CheckoutSettlements.GetAccountDelta(EconomyAccountKind.SalesRevenue, currency);
                var cost = session.CheckoutSettlements.GetAccountDelta(EconomyAccountKind.CostOfGoodsSold, currency);
                if (cash.IsFailure || revenue.IsFailure || cost.IsFailure) return "MUHASEBE KAYDI DOĞRULANAMADI";
                return $"NAKİT +{FormatMoney(currency, cash.Value)} • " +
                       $"GELİR +{FormatMoney(currency, revenue.Value)} • " +
                       $"COGS {FormatMoney(currency, cost.Value)}";
            }
        }

        public string ShelfOfferLabelText =>
            $"RAF A • {ShelfOfferPriceText}\nSEPET: {CustomerBasketStatusText}\n" +
            $"KASA: {CheckoutStatusText}";

        public static string PrototypePriceText => FormatPrice(
            ShelfPrice.Create(
                GarageStockFlowSession.PrototypeCurrencyCode,
                GarageStockFlowSession.PrototypePriceMinorUnits).Value);

        public const string AwaitingIntake = "MAL KABUL\nA60   /   KOLİ GELDİ";

        // The receiving sign reports the manifest. Receipt and account details belong at checkout.
        internal string ReceivingSignText
        {
            get
            {
                var session = EnsureInitialized();
                if (session.Order.Status == PurchaseOrderStatus.Arrived) return AwaitingIntake;
                if (session.TryGetPrototypeCheckoutSettlement(out _))
                    return "MAL KABUL\nA60   /   SATILDI";
                if (session.TryGetItem(out var item) && item.ContainerId == session.ReceivingContainerId)
                    return Parcel != null && Parcel.IsOpened
                        ? "MAL KABUL\nA60   /   KOLİ AÇIK"
                        : "MAL KABUL\nA60   /   TESLİM ALINDI";
                return "MAL KABUL\nA60   /   ÇIKIŞ YAPILDI";
            }
        }

        public string StatusText
        {
            get
            {
                GarageStockFlowSession session = EnsureInitialized();
                string order = session.Order.Status == PurchaseOrderStatus.Arrived
                    ? "GELDİ • KABUL BEKLİYOR"
                    : "KABUL EDİLDİ";
                string parcel = Parcel != null ? Parcel.StateLabel : "PROJECTION EKSİK";
                return $"SİPARİŞ: {order}\nKOLİ: {parcel}\n" +
                       $"ÜRÜN: {itemBinding?.LocationLabel ?? "PROJECTION EKSİK"}\n" +
                       $"FİYAT: {ShelfOfferPriceText}\n" +
                       $"SEPET: {CustomerBasketStatusText}\n" +
                       $"KASA: {CheckoutStatusText}\n" +
                       $"MUHASEBE: {EconomyStatusText}";
            }
        }

        public void Configure(
            InventoryItemWorldBinding binding,
            TextMesh statusTextMesh,
            TextMesh shelfOfferTextMesh,
            Renderer indicator,
            Material waitingMaterial,
            Material receivingMaterial,
            Material shelfMaterial,
            bool seedAssemblyPrototype = false)
        {
            itemBinding = binding != null
                ? binding
                : throw new System.ArgumentNullException(nameof(binding));
            worldStatusText = statusTextMesh;
            shelfOfferText = shelfOfferTextMesh;
            statusIndicator = indicator;
            arrivedMaterial = waitingMaterial;
            acceptedMaterial = receivingMaterial;
            shelvedMaterial = shelfMaterial;
            includeAssemblyPrototype = seedAssemblyPrototype;
            Session = null;
            ResetSaveState();
            itemBinding.Configure(
                this,
                itemBinding.GetComponent<PCShopEmpire3D.World.Interaction.PhysicalItemProjection>(),
                GarageStockFlowSession.ItemInstanceIdValue);
        }

        public GarageStockFlowSession EnsureInitialized()
        {
            if (Session == null)
                InitializeGarage();
            return Session;
        }

        public bool TryGetInitializedSession(out GarageStockFlowSession session)
        {
            session = Session;
            return session != null;
        }

        public void RefreshPresentation()
        {
            GarageStockFlowSession session = EnsureInitialized();
            if (worldStatusText != null)
            {
                worldStatusText.text = ReceivingSignText;
            }

            if (shelfOfferText != null)
            {
                shelfOfferText.text = ShelfOfferLabelText;
            }

            if (statusIndicator == null)
            {
                return;
            }

            Material target = arrivedMaterial;
            if (session.TryGetPrototypeCheckoutSettlement(out _))
            {
                target = shelvedMaterial;
            }
            else if (session.TryGetItem(out InventoryItemRecord item) &&
                session.Inventory.TryGetContainer(
                    item.ContainerId,
                    out InventoryContainerDefinition container))
            {
                target = container.Kind == InventoryContainerKind.Shelf
                    ? shelvedMaterial
                    : acceptedMaterial;
            }

            if (target != null)
            {
                statusIndicator.sharedMaterial = target;
            }
        }

        private void Awake()
        {
            EnsureInitialized();
            RefreshPresentation();
        }

        public static string FormatPrice(ShelfPrice price)
        {
            return FormatMoney(price.Currency, price.MinorUnits);
        }

        public static string FormatMoney(CurrencyCode currency, long minorUnitAmount)
        {
            long majorUnits = minorUnitAmount / 100;
            long minorUnits = minorUnitAmount % 100;
            return $"{majorUnits},{minorUnits:00} {currency.Value}";
        }
    }
}
