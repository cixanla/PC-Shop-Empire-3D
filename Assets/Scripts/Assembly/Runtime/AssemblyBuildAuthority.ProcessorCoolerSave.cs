using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;

namespace PCShopEmpire3D.Assembly
{
    public sealed partial class AssemblyBuildAuthority
    {
        public const int ProcessorCoolerSlotSnapshotVersion = 1;
        public const int ProcessorCoolerHistoryVersion = 5;

        public bool HasOnlyOperationsThroughProcessorCooler() =>
            HasOperationsThrough(AssemblyOperationKind.UnretainProcessorCooler);

        // A removed cooler is still spent. Do not infer this from the current socket state.
        public bool HasProcessorCoolerSeatHistory(StableId<ItemInstanceIdScope> item)
        {
            foreach (var receipt in _receipts.Values)
                if (receipt.OperationKind == AssemblyOperationKind.SeatProcessorCooler && receipt.ItemId == item)
                    return true;
            return false;
        }

        public OperationResult<byte[]> CaptureProcessorCoolerAssemblyHistory() =>
            HasProcessorCoolerSlot ? CaptureAssemblyHistory(ProcessorCoolerHistoryVersion) :
                OperationResult<byte[]>.Fail(AssemblyFailures.InvalidProcessorCoolerSlotDefinition);

        public OperationResult<AssemblyBuildAuthority> RestoreProcessorCoolerSlotSnapshot(
            InventoryAuthority inventory, byte[] motherboard, byte[] processor, byte[] memory,
            byte[] storage, byte[] cooler, byte[] history)
        {
            if (!HasProcessorCoolerSlot)
                return OperationResult<AssemblyBuildAuthority>.Fail(AssemblyFailures.InvalidProcessorCoolerSlotDefinition);
            if (processor == null || memory == null || storage == null || cooler == null || history == null)
                return InvalidAssemblySave();
            return RestoreAssemblySnapshot(inventory, motherboard, processor, history, memory, storage, cooler);
        }

        public OperationResult<byte[]> CaptureProcessorCoolerSlotSnapshot()
        {
            var validation = ValidateInvariants();
            if (validation.IsFailure) return OperationResult<byte[]>.Fail(validation.Error);
            if (!HasProcessorCoolerSlot)
                return OperationResult<byte[]>.Fail(AssemblyFailures.InvalidProcessorCoolerSlotDefinition);

            using (var writer = new SnapshotSectionWriter())
            {
                writer.Int(ProcessorCoolerSlotSnapshotVersion);
                writer.Long(Revision);
                writer.Id(BuildId);
                writer.Id(ChassisId);
                writer.Id(MotherboardItemId);
                writer.Id(MotherboardProductId);
                writer.Id(InstalledByOperationId);
                writer.Id(SecuredByOperationId);
                writer.Id(ProcessorItemId);
                writer.Id(ProcessorProductId);
                writer.Id(ProcessorSeatedByOperationId);
                writer.Id(ProcessorRetainedByOperationId);
                writer.Id(ProcessorCoolerSlotId);
                writer.Id(ProcessorCoolerBracketId);
                writer.Id(ProcessorCoolerSlotContainerId);
                foreach (var point in ProcessorCoolerRetentionTopology.PhysicalOrder)
                    writer.Id(point);
                writer.Int((int)SupportedProcessorCoolerType);
                writer.Int((int)ProcessorCoolerSlotDefinition.SupportedSocketFamily);
                writer.Int((int)ProcessorCoolerSlotState);
                writer.Id(ProcessorCoolerItemId);
                writer.Id(ProcessorCoolerProductId);
                writer.Id(ProcessorCoolerSeatedByOperationId);
                writer.Id(ProcessorCoolerRetainedByOperationId);
                writer.Int((int)ProcessorCoolerMountOrientation);
                writer.Int((int)ProcessorCoolerTimState);
                return OperationResult<byte[]>.Success(writer.Finish());
            }
        }

        private bool ReadProcessorCoolerReceipt(SnapshotSectionReader reader, AssemblyOperationKind kind,
            StableId<AssemblyOperationIdScope> operation, StableId<ItemInstanceIdScope> item,
            StableId<ProductDefinitionIdScope> product, StableId<AssemblyOperationIdScope> attach,
            StableId<AssemblyOperationIdScope> secure, long inventoryRevision, PcComponentSpecification specification)
        {
            var cpuSeat = reader.Id<AssemblyOperationIdScope>();
            var cpuLatch = reader.Id<AssemblyOperationIdScope>();
            var seat = reader.Id<AssemblyOperationIdScope>();
            var retention = reader.Id<AssemblyOperationIdScope>();
            var orientation = (ProcessorCoolerMountOrientation)reader.Int();
            var before = (ProcessorCoolerTimState)reader.Int();
            var after = (ProcessorCoolerTimState)reader.Int();
            var previous = _processorCoolerSlotState;
            StableId<ContainerIdScope> source = default, target = default;
            switch (kind)
            {
                case AssemblyOperationKind.SeatProcessorCooler:
                    // Stock already includes the transfer. Replaying a seat must never consume TIM again.
                    if (!HasConsumedProcessorCoolerTim(item) ||
                        !_componentCatalog.TryGet(_motherboardProductId, out var board) ||
                        !_componentCatalog.TryGet(_processorProductId, out var cpu) ||
                        !AssemblyCompatibilityEvaluator.EvaluateProcessorCoolerSeat(specification, board, cpu,
                            SupportedProcessorCoolerType, ProcessorCoolerSlotDefinition.SupportedSocketFamily,
                            orientation).IsCompatible)
                        return false;
                    source = HandsContainerId;
                    target = ProcessorCoolerSlotContainerId;
                    _processorCoolerSlotState = ProcessorCoolerSlotState.CoolerSeatedUnsecured;
                    _processorCoolerItemId = item;
                    _processorCoolerProductId = product;
                    _processorCoolerSeatedByOperationId = operation;
                    _processorCoolerMountOrientation = orientation;
                    break;
                case AssemblyOperationKind.RetainProcessorCooler:
                    _processorCoolerSlotState = ProcessorCoolerSlotState.CoolerRetained;
                    _processorCoolerRetainedByOperationId = operation;
                    break;
                case AssemblyOperationKind.UnretainProcessorCooler:
                    _processorCoolerSlotState = ProcessorCoolerSlotState.CoolerSeatedUnsecured;
                    _processorCoolerRetainedByOperationId = default;
                    break;
                case AssemblyOperationKind.RemoveProcessorCooler:
                    source = ProcessorCoolerSlotContainerId;
                    target = HandsContainerId;
                    _processorCoolerSlotState = ProcessorCoolerSlotState.EmptyOpen;
                    _processorCoolerItemId = default;
                    _processorCoolerProductId = default;
                    _processorCoolerSeatedByOperationId = default;
                    _processorCoolerMountOrientation = default;
                    break;
                default:
                    return false;
            }

            _processorCoolerTimState = after;
            var receipt = new AssemblyOperationReceipt(operation, kind, BuildId, ChassisId, ProcessorCoolerSlotId,
                item, product, source, target, attach, secure, default, default, cpuSeat, cpuLatch,
                source.IsEmpty ? 0 : -1, Revision, _motherboardSeatState, _motherboardSeatState,
                _processorSocketState, _processorSocketState, Revision + 1, inventoryRevision,
                _memorySlotState, _memorySlotState, default, default, default,
                _storageSlotState, _storageSlotState, default, default, default,
                previous, _processorCoolerSlotState, seat, retention, orientation, before, after,
                _processorCoolerSlotDefinition);
            _receipts.Add(operation, receipt);
            Revision++;
            return true;
        }
    }
}
