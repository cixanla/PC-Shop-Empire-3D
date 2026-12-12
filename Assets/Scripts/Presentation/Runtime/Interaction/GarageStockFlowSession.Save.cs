using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PCShopEmpire3D.Actors;
using PCShopEmpire3D.Assembly;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Economy;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Orders;
using PCShopEmpire3D.Retail;
using PCShopEmpire3D.Save;

namespace PCShopEmpire3D.Presentation.Interaction
{
    public sealed partial class GarageStockFlowSession
    {
        private readonly struct StarterPart
        {
            public StarterPart(string item, string product, long cost)
            {
                Item = StableId<ItemInstanceIdScope>.Parse(item);
                Product = StableId<ProductDefinitionIdScope>.Parse(product);
                Cost = cost;
            }

            public readonly StableId<ItemInstanceIdScope> Item;
            public readonly StableId<ProductDefinitionIdScope> Product;
            public readonly long Cost;
        }

        // The layout is also the allowlist for a first-sale save. Never receive these on load.
        private static readonly StarterPart[] StarterParts =
        {
            new StarterPart(MotherboardItemInstanceIdValue, MotherboardProductIdValue,
                MotherboardUnitCostMinorUnits),
            new StarterPart(ProcessorItemInstanceIdValue, ProcessorProductIdValue,
                ProcessorUnitCostMinorUnits),
            new StarterPart(MemoryItemInstanceIdValue, MemoryProductIdValue,
                MemoryUnitCostMinorUnits),
            new StarterPart(StorageItemInstanceIdValue, StorageProductIdValue,
                StorageUnitCostMinorUnits),
            new StarterPart(ProcessorCoolerItemInstanceIdValue, ProcessorCoolerProductIdValue,
                ProcessorCoolerUnitCostMinorUnits),
            new StarterPart(GraphicsCardAssemblyItemInstanceIdValue, ProductIdValue,
                GraphicsCardAssemblyUnitCostMinorUnits),
            new StarterPart(PowerSupplyItemInstanceIdValue, PowerSupplyProductIdValue,
                PowerSupplyUnitCostMinorUnits),
            new StarterPart(Atx24PowerCableItemInstanceIdValue, Atx24PowerCableProductIdValue,
                Atx24PowerCableUnitCostMinorUnits),
            new StarterPart(Eps12vPowerCableItemInstanceIdValue, Eps12vPowerCableProductIdValue,
                Eps12vPowerCableUnitCostMinorUnits),
            new StarterPart(PcieGpuPowerCableItemInstanceIdValue, PcieGpuPowerCableProductIdValue,
                PcieGpuPowerCableUnitCostMinorUnits),
        };

        internal static readonly Guid GarageSlotId = new Guid("3e499706-139f-405f-b855-8857dcf2d753");
        internal static readonly Failure OutsideSaveStage = Failure.FromCode("garage.save-stage-unsupported");

        private static readonly SaveSectionSchema[] GarageSections =
        {
            new SaveSectionSchema("stock", InventorySnapshot.SchemaVersion),
            new SaveSectionSchema("purchases", PurchaseOrderAuthority.SnapshotVersion),
            new SaveSectionSchema("offers", ShelfOfferAuthority.SnapshotVersion),
            new SaveSectionSchema("baskets", RetailBasketAuthority.SnapshotVersion),
            new SaveSectionSchema("checkout", RetailCheckoutAuthority.SnapshotVersion),
            new SaveSectionSchema("cash", CheckoutSettlementAuthority.SnapshotVersion),
            new SaveSectionSchema("visits", CustomerVisitAuthority.SnapshotVersion),
            new SaveSectionSchema("decisions", CustomerOfferDecisionActionAuthority.SnapshotVersion),
            new SaveSectionSchema("quotes", CustomPcQuoteAuthority.SnapshotVersion),
            new SaveSectionSchema("work-orders", CustomPcWorkOrderAuthority.SnapshotVersion),
            new SaveSectionSchema("kit", CustomPcBuildKitAuthority.SnapshotVersion),
            new SaveSectionSchema("assembly", AssemblyBuildAuthority.MotherboardSnapshotVersion)
        };

        internal static readonly SaveContract GarageContract = CreateGarageContract();

        private static SaveContract CreateGarageContract()
        {
            var catalog = new StringBuilder(PrototypeCurrencyCode);
            catalog.Append('|').Append(ProductIdValue).Append('|').Append(ItemInstanceIdValue)
                .Append('|').Append(PrototypeUnitCostMinorUnits.ToString(CultureInfo.InvariantCulture))
                .Append('|').Append(PrototypePriceMinorUnits.ToString(CultureInfo.InvariantCulture));
            foreach (var part in StarterParts)
                catalog.Append('|').Append(part.Item.Value).Append('|').Append(part.Product.Value)
                    .Append('|').Append(part.Cost.ToString(CultureInfo.InvariantCulture));
            return new SaveContract(1, Hash("garage-first-retail-sale-v1"), Hash(catalog.ToString()), GarageSections);
        }

        private static string Hash(string value)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value)))
                .Replace("-", string.Empty).ToLowerInvariant();
        }

        internal bool CanSavePaidGarage()
        {
            if (CustomPcBuildKit == null || CustomPcBuildKit.Revision != 0 ||
                AssemblyBuild.Revision != 0 || CustomPcQuotes.RequestCount != 0 ||
                CustomPcQuotes.QuoteCount != 0 || CustomPcWorkOrders.WorkOrderCount != 0 ||
                Orders.Count != 1 || !Orders.TryGetOrder(OrderId, out var order) ||
                order.Status != PurchaseOrderStatus.Accepted || order.SupplierId.Value != SupplierIdValue ||
                order.ReceivingContainerId != ReceivingContainerId || order.DeliveryId.Value != DeliveryIdValue ||
                order.PlacedAt != Time(1) || order.ConfirmedAt != Time(2) ||
                order.EtaStart != Time(3) || order.EtaEnd != Time(5) || order.DispatchedAt != Time(3) ||
                order.ArrivedAt != Time(4) || order.AcceptedAt != Time(5) ||
                order.Manifest.Intake.SerializedItems.Count != 1 || order.Manifest.Intake.Batches.Count != 0 ||
                order.Manifest.Intake.SerializedItems[0].ItemId != ItemId ||
                order.Manifest.Intake.SerializedItems[0].ProductId != ProductId ||
                order.Manifest.Intake.SerializedItems[0].Condition != InventoryCondition.New ||
                order.Manifest.Intake.SerializedItems[0].UnitCost.MinorUnits != PrototypeUnitCostMinorUnits ||
                order.Manifest.Intake.SerializedItems[0].UnitCost.CurrencyCode != PrototypeCurrencyCode ||
                CustomerVisits.Count != 1 || CustomerOfferActions.Count != 1 ||
                !TryGetPrototypeCustomerVisit(out var visit) || visit.State != CustomerVisitState.Exited ||
                visit.ExitReason != CustomerVisitExitReason.Fulfilled || visit.Intent.Id != PrototypeCustomerIntentId ||
                visit.Intent.CustomerId != PrototypeActorCustomerId || visit.Intent.ProductId != ProductId ||
                RetailOffers.Count != 1 || RetailBaskets.Count != 0 || RetailCheckouts.Count != 1 ||
                CheckoutSettlements.SettlementCount != 1 || CheckoutSettlements.TransactionCount != 1 ||
                !TryGetPrototypeCheckoutSettlement(out _) || TryGetItem(out _) ||
                Inventory.SerializedItemCount != StarterParts.Length || Inventory.BatchCount != 0 ||
                Inventory.ReservationCount != 0)
                return false;

            foreach (var part in StarterParts)
            {
                if (!Inventory.TryGetSerializedItem(part.Item, out var item) || item.ProductId != part.Product ||
                    item.ContainerId != WorldFloorContainerId || item.Condition != InventoryCondition.New ||
                    item.StateFlags != InventorySerializedItemStateFlags.None ||
                    item.UnitCost.MinorUnits != part.Cost || item.UnitCost.CurrencyCode != PrototypeCurrencyCode)
                    return false;
            }
            return true;
        }

        internal OperationResult<SaveSnapshot> CapturePaidGarage(long sequence)
        {
            if (sequence <= 0 || !CanSavePaidGarage() || ValidateInvariants().IsFailure)
                return OperationResult<SaveSnapshot>.Fail(OutsideSaveStage);

            var sections = new List<SaveSection>(GarageSections.Length);
            if (!Inventory.CaptureSnapshot().TryGetValue(out var stock))
                return OperationResult<SaveSnapshot>.Fail(InventorySnapshotFailures.Invalid);

            foreach (var schema in GarageSections)
            {
                var result = schema.Id switch
                {
                    "stock" => OperationResult<byte[]>.Success(stock.CopyBytes()),
                    "purchases" => Orders.CaptureSnapshot(),
                    "offers" => RetailOffers.CaptureSnapshot(),
                    "baskets" => RetailBaskets.CaptureSnapshot(),
                    "checkout" => RetailCheckouts.CaptureSnapshot(),
                    "cash" => CheckoutSettlements.CaptureSnapshot(),
                    "visits" => CustomerVisits.CaptureSnapshot(),
                    "decisions" => CustomerOfferActions.CaptureSnapshot(),
                    "quotes" => CustomPcQuotes.CaptureSnapshot(),
                    "work-orders" => CustomPcWorkOrders.CaptureSnapshot(),
                    "kit" => CustomPcBuildKit.CaptureSnapshot(),
                    "assembly" => AssemblyBuild.CaptureMotherboardSnapshot(),
                    _ => OperationResult<byte[]>.Fail(SaveFailures.SectionMismatch)
                };
                if (result.IsFailure) return OperationResult<SaveSnapshot>.Fail(result.Error);
                sections.Add(new SaveSection(schema.Id, schema.Version, result.Value));
            }

            return OperationResult<SaveSnapshot>.Success(new SaveSnapshot(
                GarageSlotId, Guid.NewGuid(), sequence, GarageContract.SchemaVersion,
                GarageContract.BuildFingerprint, GarageContract.CatalogFingerprint, sections));
        }

        internal static OperationResult<GarageStockFlowSession> RestorePaidGarage(SaveSnapshot snapshot)
        {
            var validated = GarageContract.Validate(snapshot);
            if (validated.IsFailure) return OperationResult<GarageStockFlowSession>.Fail(validated.Error);
            if (snapshot.SlotId != GarageSlotId)
                return OperationResult<GarageStockFlowSession>.Fail(SaveFailures.Conflict);
            return CreateConfigured(true, snapshot);
        }

        private static OperationResult<GarageStockFlowSession> RestorePaidGarage(
            SaveSnapshot snapshot, ProductCatalog catalog, PcComponentCatalog components,
            InventoryAuthority layout, AssemblyBuildAuthority emptyBench, CustomerRetailIdentityBinding binding)
        {
            var bytes = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (var section in snapshot.Sections)
                bytes.Add(section.Schema.Id, section.CopyPayload());

            var invalid = OperationResult<GarageStockFlowSession>.Fail(SaveFailures.ContentMismatch);
            if (!InventoryAuthority.RestoreSnapshot(catalog, new InventorySnapshot(bytes["stock"]))
                    .TryGetValue(out var inventory) || inventory.ContainerCount != layout.ContainerCount)
                return invalid;
            foreach (var expected in layout.GetContainers())
                if (!inventory.TryGetContainer(expected.Id, out var actual) ||
                    actual.Kind != expected.Kind || actual.UnitCapacity != expected.UnitCapacity)
                    return invalid;

            if (!PurchaseOrderAuthority.RestoreSnapshot(catalog, inventory, bytes["purchases"])
                    .TryGetValue(out var orders) ||
                !RetailBasketAuthority.RestoreSnapshot(catalog, inventory, bytes["offers"], bytes["baskets"])
                    .TryGetValue(out var baskets) ||
                !RetailCheckoutAuthority.RestoreSnapshot(baskets, bytes["checkout"]).TryGetValue(out var checkout) ||
                !CheckoutSettlementAuthority.RestoreSnapshot(checkout, bytes["cash"]).TryGetValue(out var cash) ||
                !CustomerVisitAuthority.RestoreSnapshot(catalog, bytes["visits"]).TryGetValue(out var visits) ||
                !CustomerOfferDecisionActionAuthority.RestoreSnapshot(catalog, baskets, visits, bytes["decisions"])
                    .TryGetValue(out var decisions) ||
                !CustomPcQuoteAuthority.RestoreSnapshot(catalog, components, inventory, visits.Consultations,
                    bytes["quotes"]).TryGetValue(out var quotes) ||
                !CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { bytes["work-orders"] })
                    .TryGetValue(out var benches) ||
                !benches.TryGetValue(emptyBench.WorkbenchContainerId, out var bench) ||
                !RestoreBuildKit(bench.Authority, bytes["kit"]).TryGetValue(out var kit) ||
                !emptyBench.RestoreMotherboardSnapshot(inventory, bytes["assembly"], null)
                    .TryGetValue(out var assembly))
                return invalid;

            var session = new GarageStockFlowSession(catalog, components, inventory, assembly,
                CreatePrototypePowerBudget(components, assembly), CreatePrototypePerformanceCatalog(components),
                CreatePrototypeValidationProfile(), orders, baskets.OfferAuthority, baskets, checkout, cash,
                visits, visits.Consultations, quotes, bench.Authority, kit, bench.IssueAccess, decisions, binding);
            return session.CanSavePaidGarage() && session.ValidateInvariants().IsSuccess
                ? OperationResult<GarageStockFlowSession>.Success(session)
                : invalid;
        }
    }
}
