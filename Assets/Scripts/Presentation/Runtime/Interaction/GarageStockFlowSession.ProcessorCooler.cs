using PCShopEmpire3D.Assembly;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Orders;

namespace PCShopEmpire3D.Presentation.Interaction
{
    public sealed partial class GarageStockFlowSession
    {
        public const string ProcessorCoolerProductIdValue =
            "catalog.cooler.northstar-topdown-lga1700";
        public const string ProcessorCoolerCategoryIdValue =
            "catalog.category.processor-coolers";
        public const string ProcessorCoolerItemInstanceIdValue =
            "inventory.item.northstar-topdown-lga1700-001";
        public const string ProcessorCoolerSlotContainerIdValue =
            "inventory.container.assembly-processor-cooler";
        public const string ProcessorCoolerSlotIdValue =
            "assembly.slot.processor-cooler-main";
        public const string ProcessorCoolerBracketIdValue =
            "assembly.bracket.processor-cooler-lga1700";
        public const string ProcessorCoolerRetentionPoint1IdValue =
            "assembly.retention.processor-cooler-point-1";
        public const string ProcessorCoolerRetentionPoint2IdValue =
            "assembly.retention.processor-cooler-point-2";
        public const string ProcessorCoolerRetentionPoint3IdValue =
            "assembly.retention.processor-cooler-point-3";
        public const string ProcessorCoolerRetentionPoint4IdValue =
            "assembly.retention.processor-cooler-point-4";
        public const string ProcessorCoolerDisplayName =
            "Northstar T-90 LGA1700 Hava Soğutucu";
        public const long ProcessorCoolerUnitCostMinorUnits = 6_900;

        public StableId<ProductDefinitionIdScope> ProcessorCoolerProductId =>
            StableId<ProductDefinitionIdScope>.Parse(ProcessorCoolerProductIdValue);

        public StableId<ItemInstanceIdScope> ProcessorCoolerItemId =>
            StableId<ItemInstanceIdScope>.Parse(ProcessorCoolerItemInstanceIdValue);

        public StableId<ContainerIdScope> ProcessorCoolerSlotContainerId =>
            StableId<ContainerIdScope>.Parse(ProcessorCoolerSlotContainerIdValue);

        public StableId<AssemblySlotIdScope> ProcessorCoolerSlotId =>
            StableId<AssemblySlotIdScope>.Parse(ProcessorCoolerSlotIdValue);

        public StableId<AssemblyProcessorCoolerBracketIdScope> ProcessorCoolerBracketId =>
            StableId<AssemblyProcessorCoolerBracketIdScope>.Parse(
                ProcessorCoolerBracketIdValue);

        public bool TryGetProcessorCoolerItem(out InventoryItemRecord item)
        {
            return Inventory.TryGetSerializedItem(ProcessorCoolerItemId, out item);
        }

        internal bool ProcessorCoolerPasteConsumed =>
            TryGetProcessorCoolerItem(out var cooler) &&
            (cooler.StateFlags & InventorySerializedItemStateFlags.PreAppliedConsumableConsumed) != 0;

        public OperationResult PickupLooseProcessorCoolerToHands()
        {
            if (CustomPcBuildKit != null &&
                TryGetPrototypeCustomPcBuildOrder(out CustomPcBuildOrderRecord workOrder))
            {
                OperationResult<CustomPcBuildKitReceipt> pickup =
                    CustomPcBuildKit.PickupCanonicalProcessorCooler(
                        PrototypeProcessorCoolerBuildKitOperationId,
                        workOrder);
                return pickup.IsSuccess
                    ? OperationResult.Success()
                    : OperationResult.Fail(pickup.Error);
            }

            if (!AssemblyBuild.HasProcessorCoolerSlot ||
                AssemblyBuild.ProcessorCoolerSlotState !=
                    ProcessorCoolerSlotState.EmptyOpen ||
                !TryGetProcessorCoolerItem(out InventoryItemRecord item) ||
                item.ContainerId != WorldFloorContainerId)
            {
                return OperationResult.Fail(
                    Failure.FromCode("assembly-cooler.loose-pickup-invalid"));
            }

            return Inventory.TransferSerializedItem(
                ProcessorCoolerItemId,
                HandsContainerId);
        }

        public OperationResult<CustomPcBuildKitReceipt>
            PlaceHeldProcessorCoolerInCustomPcBuildKit()
        {
            return PlaceHeldProcessorCoolerInCustomPcBuildKit(
                CustomPcBuildKit?.Revision ?? -1L,
                Inventory.Revision);
        }

        public OperationResult<CustomPcBuildKitReceipt>
            PlaceHeldProcessorCoolerInCustomPcBuildKit(
                long expectedBuildKitRevision,
                long expectedInventoryRevision)
        {
            if (CustomPcBuildKit == null ||
                !CustomPcBuildKit.TryGetReceipt(
                    PrototypeProcessorCoolerBuildKitOperationId,
                    out CustomPcBuildKitReceipt pickup) ||
                pickup.Stage != CustomPcBuildKitStage.ProcessorCoolerInHands)
            {
                return OperationResult<CustomPcBuildKitReceipt>.Fail(
                    CustomPcWorkOrderFailures.BuildKitStageInvalid);
            }

            return CustomPcBuildKit.PlaceCanonicalProcessorCooler(
                pickup,
                expectedBuildKitRevision,
                expectedInventoryRevision);
        }

        public OperationResult<CustomPcBuildKitAssemblyHandoffReceipt>
            PickupStagedProcessorCoolerForAssembly()
        {
            return PickupStagedProcessorCoolerForAssembly(
                CustomPcBuildKit?.Revision ?? -1L,
                Inventory.Revision,
                AssemblyBuild.Revision);
        }

        public OperationResult<CustomPcBuildKitAssemblyHandoffReceipt>
            PickupStagedProcessorCoolerForAssembly(
                long expectedBuildKitRevision,
                long expectedInventoryRevision,
                long expectedAssemblyRevision)
        {
            AssemblyBuildSnapshot snapshot = AssemblyBuild.GetSnapshot();
            if (CustomPcBuildKit == null ||
                snapshot.Revision != expectedAssemblyRevision ||
                snapshot.MotherboardSeatState != AssemblySeatState.SeatedSecured ||
                snapshot.ProcessorSocketState != ProcessorSocketState.ProcessorRetained ||
                snapshot.MemorySlotState != MemorySlotState.MemoryModuleRetained ||
                snapshot.StorageSlotState != StorageSlotState.StorageDeviceSecured ||
                snapshot.ProcessorCoolerSlotState != ProcessorCoolerSlotState.EmptyOpen ||
                snapshot.ProcessorCoolerTimState != ProcessorCoolerTimState.Unsupported ||
                snapshot.MotherboardItemId != MotherboardItemId ||
                snapshot.ProcessorItemId != ProcessorItemId ||
                snapshot.MemoryItemId != MemoryItemId ||
                snapshot.StorageItemId != StorageItemId ||
                snapshot.InstalledByOperationId.IsEmpty ||
                snapshot.SecuredByOperationId.IsEmpty ||
                snapshot.ProcessorSeatedByOperationId.IsEmpty ||
                snapshot.ProcessorRetainedByOperationId.IsEmpty ||
                snapshot.MemorySeatedByOperationId.IsEmpty ||
                snapshot.MemoryRetainedByOperationId.IsEmpty ||
                snapshot.StorageSeatedByOperationId.IsEmpty ||
                snapshot.StorageSecuredByOperationId.IsEmpty ||
                !TryGetMotherboardItem(out InventoryItemRecord motherboard) ||
                motherboard.ContainerId != WorkbenchContainerId ||
                !TryGetProcessorItem(out InventoryItemRecord processor) ||
                processor.ContainerId != ProcessorSocketContainerId ||
                !TryGetMemoryItem(out InventoryItemRecord memoryModule) ||
                memoryModule.ContainerId != MemorySlotContainerId ||
                !TryGetStorageItem(out InventoryItemRecord storage) ||
                storage.ContainerId != StorageSlotContainerId ||
                !TryGetProcessorCoolerItem(out InventoryItemRecord processorCooler) ||
                processorCooler.Id != ProcessorCoolerItemId ||
                (processorCooler.StateFlags &
                 InventorySerializedItemStateFlags.PreAppliedConsumableConsumed) != 0 ||
                !TryGetPrototypeCustomPcBuildOrder(
                    out CustomPcBuildOrderRecord workOrder) ||
                !HasLiveSecuredMotherboardAssemblyPrerequisite(
                    snapshot,
                    workOrder,
                    requireCurrentRevision: false) ||
                !HasLiveRetainedProcessorAssemblyPrerequisite(
                    snapshot,
                    workOrder,
                    requireCurrentRevision: false) ||
                !HasLiveRetainedMemoryModuleAssemblyPrerequisite(
                    snapshot,
                    workOrder,
                    requireCurrentRevision: false) ||
                !HasLiveSecuredStorageAssemblyPrerequisite(snapshot, workOrder))
            {
                return OperationResult<CustomPcBuildKitAssemblyHandoffReceipt>.Fail(
                    CustomPcWorkOrderFailures.BuildKitAssemblyStageInvalid);
            }

            return CustomPcBuildKit.ReleaseCanonicalProcessorCoolerForAssembly(
                PrototypeProcessorCoolerAssemblyHandoffOperationId,
                workOrder,
                ProcessorCoolerSlotContainerId,
                expectedBuildKitRevision,
                expectedInventoryRevision);
        }

        public OperationResult DropHeldProcessorCoolerToWorld()
        {
            if (!AssemblyBuild.HasProcessorCoolerSlot ||
                AssemblyBuild.ProcessorCoolerSlotState !=
                    ProcessorCoolerSlotState.EmptyOpen ||
                !TryGetProcessorCoolerItem(out InventoryItemRecord item) ||
                item.ContainerId != HandsContainerId)
            {
                return OperationResult.Fail(
                    Failure.FromCode("assembly-cooler.world-drop-invalid"));
            }

            return Inventory.TransferSerializedItem(
                ProcessorCoolerItemId,
                WorldFloorContainerId);
        }

        public OperationResult<AssemblyOperationReceipt> SeatProcessorCooler(
            StableId<AssemblyOperationIdScope> operationId,
            ProcessorCoolerMountOrientation orientation,
            StableId<AssemblyOperationIdScope> sourceMotherboardAttachOperationId,
            StableId<AssemblyOperationIdScope> sourceMotherboardSecureOperationId,
            StableId<AssemblyOperationIdScope> sourceProcessorSeatOperationId,
            StableId<AssemblyOperationIdScope> sourceProcessorRetentionOperationId,
            long expectedAssemblyRevision)
        {
            return AssemblyBuild.SeatProcessorCooler(
                operationId,
                ProcessorCoolerItemId,
                ProcessorCoolerSlotId,
                orientation,
                sourceMotherboardAttachOperationId,
                sourceMotherboardSecureOperationId,
                sourceProcessorSeatOperationId,
                sourceProcessorRetentionOperationId,
                expectedAssemblyRevision);
        }

        public OperationResult<AssemblyOperationReceipt> RetainProcessorCooler(
            StableId<AssemblyOperationIdScope> operationId,
            StableId<AssemblyOperationIdScope> sourceProcessorCoolerSeatOperationId,
            long expectedAssemblyRevision)
        {
            return AssemblyBuild.RetainProcessorCooler(
                operationId,
                ProcessorCoolerItemId,
                ProcessorCoolerSlotId,
                ProcessorCoolerBracketId,
                sourceProcessorCoolerSeatOperationId,
                expectedAssemblyRevision);
        }

        public OperationResult<AssemblyOperationReceipt> UnretainProcessorCooler(
            StableId<AssemblyOperationIdScope> operationId,
            StableId<AssemblyOperationIdScope> sourceProcessorCoolerSeatOperationId,
            StableId<AssemblyOperationIdScope> sourceProcessorCoolerRetentionOperationId,
            long expectedAssemblyRevision)
        {
            return AssemblyBuild.UnretainProcessorCooler(
                operationId,
                ProcessorCoolerItemId,
                ProcessorCoolerSlotId,
                ProcessorCoolerBracketId,
                sourceProcessorCoolerSeatOperationId,
                sourceProcessorCoolerRetentionOperationId,
                expectedAssemblyRevision);
        }

        public OperationResult<AssemblyOperationReceipt> RemoveProcessorCooler(
            StableId<AssemblyOperationIdScope> operationId,
            StableId<AssemblyOperationIdScope> sourceProcessorCoolerSeatOperationId,
            long expectedAssemblyRevision)
        {
            return AssemblyBuild.RemoveProcessorCooler(
                operationId,
                ProcessorCoolerItemId,
                ProcessorCoolerSlotId,
                sourceProcessorCoolerSeatOperationId,
                expectedAssemblyRevision);
        }

        private bool HasLiveSecuredStorageAssemblyPrerequisite(
            AssemblyBuildSnapshot snapshot,
            CustomPcBuildOrderRecord workOrder,
            bool requireCurrentRevision = true)
        {
            if (workOrder == null ||
                snapshot.BuildId != AssemblyBuild.BuildId ||
                !AssemblyBuild.TryGetReceipt(
                    snapshot.StorageSeatedByOperationId,
                    out AssemblyOperationReceipt seat) ||
                !AssemblyBuild.TryGetReceipt(
                    snapshot.StorageSecuredByOperationId,
                    out AssemblyOperationReceipt secure))
            {
                return false;
            }

            CustomPcBuildOrderLineSnapshot canonicalStorage = null;
            foreach (CustomPcBuildOrderLineSnapshot line in workOrder.Lines)
            {
                if (line.ComponentKind == PcComponentKind.StorageDevice)
                {
                    if (canonicalStorage != null)
                    {
                        return false;
                    }

                    canonicalStorage = line;
                }
            }

            return canonicalStorage != null &&
                   canonicalStorage.ItemId == snapshot.StorageItemId &&
                   canonicalStorage.ProductId == snapshot.StorageProductId &&
                   seat.OperationId == snapshot.StorageSeatedByOperationId &&
                   seat.OperationKind == AssemblyOperationKind.SeatStorageDevice &&
                   seat.BuildId == snapshot.BuildId &&
                   seat.ChassisId == snapshot.ChassisId &&
                   seat.SlotId == snapshot.StorageSlotId &&
                   seat.ItemId == snapshot.StorageItemId &&
                   seat.ProductId == snapshot.StorageProductId &&
                   seat.SourceContainerId == HandsContainerId &&
                   seat.TargetContainerId == StorageSlotContainerId &&
                   seat.SourceAttachOperationId == snapshot.InstalledByOperationId &&
                   seat.SourceSecureOperationId == snapshot.SecuredByOperationId &&
                   seat.PreviousStorageSlotState == StorageSlotState.EmptyOpen &&
                   seat.ResultingStorageSlotState ==
                       StorageSlotState.StorageDeviceSeatedUnsecured &&
                   secure.OperationId == snapshot.StorageSecuredByOperationId &&
                   secure.OperationKind == AssemblyOperationKind.SecureStorageDevice &&
                   secure.BuildId == snapshot.BuildId &&
                   secure.ChassisId == snapshot.ChassisId &&
                   secure.SlotId == snapshot.StorageSlotId &&
                   secure.ItemId == snapshot.StorageItemId &&
                   secure.ProductId == snapshot.StorageProductId &&
                   secure.RetentionId == AssemblyBuild.StorageCaptiveScrewId &&
                   secure.SourceStorageSeatOperationId == seat.OperationId &&
                   secure.PreviousStorageSlotState ==
                       StorageSlotState.StorageDeviceSeatedUnsecured &&
                   secure.ResultingStorageSlotState ==
                       StorageSlotState.StorageDeviceSecured &&
                   (requireCurrentRevision
                       ? secure.AssemblyRevision == snapshot.Revision
                       : secure.AssemblyRevision > 0 &&
                         secure.AssemblyRevision < snapshot.Revision);
        }
    }
}
