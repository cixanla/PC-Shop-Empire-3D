using System;
using System.Buffers.Binary;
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

        private const int GarageAssemblyVersion = 6;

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
            new SaveSectionSchema("assembly", GarageAssemblyVersion)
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
            return new SaveContract(1, Hash("garage-first-retail-sale-v1"), Hash(catalog.ToString()),
                GarageSections, new SaveSectionSchema("assembly", 5),
                new SaveSectionSchema("assembly", 4), new SaveSectionSchema("assembly", 3),
                new SaveSectionSchema("assembly", 2), new SaveSectionSchema("assembly", 1));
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
                AssemblyBuild == null || CustomPcQuotes.RequestCount != 0 ||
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

            bool mounted = AssemblyBuild.MotherboardSeatState != AssemblySeatState.Empty;
            if (mounted)
            {
                if ((AssemblyBuild.MotherboardSeatState != AssemblySeatState.SeatedUnsecured &&
                     AssemblyBuild.MotherboardSeatState != AssemblySeatState.SeatedSecured) ||
                    AssemblyBuild.MotherboardItemId != MotherboardItemId ||
                    AssemblyBuild.MotherboardProductId != MotherboardProductId ||
                    !AssemblyBuild.HasOnlyOperationsThroughProcessorCooler())
                    return false;
            }
            else if (AssemblyBuild.Revision != 0) return false;

            var socket = AssemblyBuild.ProcessorSocketState;
            bool seated = socket == ProcessorSocketState.ProcessorSeatedOpen ||
                          socket == ProcessorSocketState.ProcessorRetained;
            if (seated)
            {
                if (!mounted || AssemblyBuild.ProcessorItemId != ProcessorItemId ||
                    AssemblyBuild.ProcessorProductId != ProcessorProductId ||
                    AssemblyBuild.ProcessorSocketContainerId != ProcessorSocketContainerId)
                    return false;
            }
            else if (socket != ProcessorSocketState.EmptyOpen) return false;

            var memory = AssemblyBuild.MemorySlotState;
            bool installed = memory == MemorySlotState.MemoryModuleSeatedOpen ||
                             memory == MemorySlotState.MemoryModuleRetained;
            if (installed)
            {
                if (!mounted || AssemblyBuild.MemoryItemId != MemoryItemId ||
                    AssemblyBuild.MemoryProductId != MemoryProductId ||
                    AssemblyBuild.MemorySlotContainerId != MemorySlotContainerId)
                    return false;
            }
            else if (memory != MemorySlotState.EmptyOpen) return false;

            var storage = AssemblyBuild.StorageSlotState;
            bool inserted = storage == StorageSlotState.StorageDeviceSeatedUnsecured ||
                            storage == StorageSlotState.StorageDeviceSecured;
            if (inserted)
            {
                if (!mounted || AssemblyBuild.StorageItemId != StorageItemId ||
                    AssemblyBuild.StorageProductId != StorageProductId ||
                    AssemblyBuild.StorageSlotContainerId != StorageSlotContainerId)
                    return false;
            }
            else if (storage != StorageSlotState.EmptyOpen) return false;

            var cooler = AssemblyBuild.ProcessorCoolerSlotState;
            bool cooling = cooler == ProcessorCoolerSlotState.CoolerSeatedUnsecured ||
                           cooler == ProcessorCoolerSlotState.CoolerRetained;
            if (cooling)
            {
                if (!mounted || socket != ProcessorSocketState.ProcessorRetained ||
                    AssemblyBuild.ProcessorCoolerItemId != ProcessorCoolerItemId ||
                    AssemblyBuild.ProcessorCoolerProductId != ProcessorCoolerProductId ||
                    AssemblyBuild.ProcessorCoolerSlotContainerId != ProcessorCoolerSlotContainerId ||
                    AssemblyBuild.ProcessorCoolerTimState != ProcessorCoolerTimState.AppliedConsumed)
                    return false;
            }
            else if (cooler != ProcessorCoolerSlotState.EmptyOpen) return false;

            // This garage starts with exactly one unused cooler. A spent flag and a seat
            // operation on the same serial must agree even after removal.
            bool consumed = AssemblyBuild.HasProcessorCoolerSeatHistory(ProcessorCoolerItemId);
            foreach (var part in StarterParts)
            {
                var location = mounted && part.Item == MotherboardItemId ? WorkbenchContainerId :
                    seated && part.Item == ProcessorItemId ? ProcessorSocketContainerId :
                    installed && part.Item == MemoryItemId ? MemorySlotContainerId :
                    inserted && part.Item == StorageItemId ? StorageSlotContainerId :
                    cooling && part.Item == ProcessorCoolerItemId ? ProcessorCoolerSlotContainerId : WorldFloorContainerId;
                var flags = consumed && part.Item == ProcessorCoolerItemId
                    ? InventorySerializedItemStateFlags.PreAppliedConsumableConsumed
                    : InventorySerializedItemStateFlags.None;
                if (!Inventory.TryGetSerializedItem(part.Item, out var item) || item.ProductId != part.Product ||
                    item.ContainerId != location || item.Condition != InventoryCondition.New ||
                    item.StateFlags != flags ||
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
                    "assembly" => CaptureGarageAssembly(),
                    _ => OperationResult<byte[]>.Fail(SaveFailures.SectionMismatch)
                };
                if (result.IsFailure) return OperationResult<SaveSnapshot>.Fail(result.Error);
                sections.Add(new SaveSection(schema.Id, schema.Version, result.Value));
            }

            return OperationResult<SaveSnapshot>.Success(new SaveSnapshot(
                GarageSlotId, Guid.NewGuid(), sequence, GarageContract.SchemaVersion,
                GarageContract.BuildFingerprint, GarageContract.CatalogFingerprint, sections));
        }

        // A loose starter part has no reservation journal. Bind the projections and the shared
        // assembly journal to this stock revision even after a part has returned to the bench.
        private OperationResult<byte[]> CaptureGarageAssembly()
        {
            var board = AssemblyBuild.CaptureMotherboardSnapshot();
            if (board.IsFailure) return board;
            var socket = AssemblyBuild.CaptureProcessorSocketSnapshot();
            if (socket.IsFailure) return socket;
            var memory = AssemblyBuild.CaptureMemorySlotSnapshot();
            if (memory.IsFailure) return memory;
            var storage = AssemblyBuild.CaptureStorageSlotSnapshot();
            if (storage.IsFailure) return storage;
            var cooler = AssemblyBuild.CaptureProcessorCoolerSlotSnapshot();
            if (cooler.IsFailure) return cooler;
            var history = AssemblyBuild.CaptureProcessorCoolerAssemblyHistory();
            if (history.IsFailure) return history;
            int length = sizeof(long) + 5 * sizeof(int) + board.Value.Length + socket.Value.Length +
                         memory.Value.Length + storage.Value.Length + cooler.Value.Length + history.Value.Length;
            if (length > SaveSnapshotCodec.MaximumSectionBytes)
                return OperationResult<byte[]>.Fail(SaveFailures.LimitExceeded);

            var frame = new byte[length];
            BinaryPrimitives.WriteInt64LittleEndian(frame, Inventory.Revision);
            int offset = sizeof(long);
            foreach (var projection in new[] { board.Value, socket.Value, memory.Value, storage.Value, cooler.Value })
            {
                BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(offset), projection.Length);
                projection.CopyTo(frame, offset + sizeof(int));
                offset += sizeof(int) + projection.Length;
            }
            history.Value.CopyTo(frame, offset);
            return OperationResult<byte[]>.Success(frame);
        }

        private static bool TakeProjection(ref ReadOnlySpan<byte> remaining, out byte[] projection)
        {
            projection = null;
            if (remaining.Length <= sizeof(int)) return false;
            int length = BinaryPrimitives.ReadInt32LittleEndian(remaining);
            remaining = remaining.Slice(sizeof(int));
            if (length <= 0 || length >= remaining.Length) return false;
            projection = remaining.Slice(0, length).ToArray();
            remaining = remaining.Slice(length);
            return true;
        }

        private static OperationResult<AssemblyBuildAuthority> RestoreGarageAssembly(
            AssemblyBuildAuthority bench, InventoryAuthority inventory, SaveSection section)
        {
            var frame = section.CopyPayload();
            // The original garage only admitted a pristine bench. No receipts may be inferred.
            if (section.Schema.Version == 1)
                return bench.RestoreMotherboardSnapshot(inventory, frame, null);

            var invalid = OperationResult<AssemblyBuildAuthority>.Fail(SaveFailures.Corrupt);
            ReadOnlySpan<byte> remaining = frame;
            if (section.Schema.Version == 2)
                return TakeProjection(ref remaining, out var previousBoard)
                    ? bench.RestoreMotherboardSnapshot(inventory, previousBoard, remaining.ToArray())
                    : invalid;

            if (remaining.Length <= sizeof(long) ||
                BinaryPrimitives.ReadInt64LittleEndian(remaining) != inventory.Revision) return invalid;
            remaining = remaining.Slice(sizeof(long));
            if (!TakeProjection(ref remaining, out var board) || !TakeProjection(ref remaining, out var socket))
                return invalid;
            if (section.Schema.Version == 3)
                return remaining.Length >= sizeof(int) &&
                       BinaryPrimitives.ReadInt32LittleEndian(remaining) == AssemblyBuildAuthority.ProcessorHistoryVersion
                    ? bench.RestoreProcessorSocketSnapshot(inventory, board, socket, remaining.ToArray())
                    : invalid;

            if (!TakeProjection(ref remaining, out var memory)) return invalid;
            if (section.Schema.Version == 4)
                return remaining.Length >= sizeof(int) &&
                       BinaryPrimitives.ReadInt32LittleEndian(remaining) == AssemblyBuildAuthority.MemoryHistoryVersion
                    ? bench.RestoreMemorySlotSnapshot(inventory, board, socket, memory, remaining.ToArray())
                    : invalid;

            if (!TakeProjection(ref remaining, out var storage)) return invalid;
            if (section.Schema.Version == 5)
                return remaining.Length >= sizeof(int) &&
                       BinaryPrimitives.ReadInt32LittleEndian(remaining) == AssemblyBuildAuthority.StorageHistoryVersion
                    ? bench.RestoreStorageSlotSnapshot(inventory, board, socket, memory, storage, remaining.ToArray())
                    : invalid;

            if (section.Schema.Version != GarageAssemblyVersion || !TakeProjection(ref remaining, out var cooler) ||
                remaining.Length < sizeof(int) ||
                BinaryPrimitives.ReadInt32LittleEndian(remaining) != AssemblyBuildAuthority.ProcessorCoolerHistoryVersion)
                return invalid;
            return bench.RestoreProcessorCoolerSlotSnapshot(inventory, board, socket, memory, storage, cooler,
                remaining.ToArray());
        }

        internal static OperationResult<GarageStockFlowSession> RestorePaidGarage(SaveSnapshot snapshot)
        {
            var validated = GarageContract.ValidateForRead(snapshot);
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
            SaveSection board = null;
            foreach (var section in snapshot.Sections)
            {
                if (section.Schema.Id == "assembly") board = section;
                else bytes.Add(section.Schema.Id, section.CopyPayload());
            }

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
                board == null || !RestoreGarageAssembly(emptyBench, inventory, board).TryGetValue(out var assembly))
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
