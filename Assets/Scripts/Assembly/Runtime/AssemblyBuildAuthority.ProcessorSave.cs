using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;

namespace PCShopEmpire3D.Assembly
{
    public sealed partial class AssemblyBuildAuthority
    {
        public const int ProcessorSocketSnapshotVersion = 1;

        /// <summary>
        /// Unsupported layouts return ProcessorSocketUnavailable. Empty IDs denote
        /// absent parts or inactive operations, including a loosened board fastener.
        /// Only ProcessorRetained confirms both seating and latch closure after
        /// invariant validation. This section alone cannot restore custody or replay.
        /// </summary>
        public OperationResult<byte[]> CaptureProcessorSocketSnapshot()
        {
            OperationResult validation = ValidateInvariants();
            if (validation.IsFailure)
                return OperationResult<byte[]>.Fail(validation.Error);
            if (!HasProcessorSocket)
                return OperationResult<byte[]>.Fail(AssemblyFailures.ProcessorSocketUnavailable);

            AssemblyBuildSnapshot state = GetSnapshot();
            using (var writer = new SnapshotSectionWriter())
            {
                writer.Int(ProcessorSocketSnapshotVersion);
                writer.Long(state.Revision);
                writer.Id(state.BuildId);
                writer.Id(state.ChassisId);
                writer.Id(state.MotherboardItemId);
                writer.Id(state.MotherboardProductId);
                writer.Id(state.InstalledByOperationId);
                writer.Id(state.SecuredByOperationId);
                writer.Id(state.ProcessorSlotId);
                writer.Id(state.ProcessorRetentionId);
                writer.Id(state.ProcessorSocketContainerId);
                writer.Int((int)state.SupportedCpuSocketFamily);
                writer.Int((int)state.ProcessorSocketState);
                writer.Id(state.ProcessorItemId);
                writer.Id(state.ProcessorProductId);
                writer.Id(state.ProcessorSeatedByOperationId);
                writer.Id(state.ProcessorRetainedByOperationId);
                return OperationResult<byte[]>.Success(writer.Finish());
            }
        }

        private const int ProcessorHistoryVersion = 2;

        public OperationResult<byte[]> CaptureProcessorAssemblyHistory() =>
            HasProcessorSocket ? CaptureAssemblyHistory(ProcessorHistoryVersion) :
                OperationResult<byte[]>.Fail(AssemblyFailures.ProcessorSocketUnavailable);

        public OperationResult<AssemblyBuildAuthority> RestoreProcessorSocketSnapshot(
            InventoryAuthority inventory, byte[] motherboard, byte[] processor, byte[] history)
        {
            if (!HasProcessorSocket)
                return OperationResult<AssemblyBuildAuthority>.Fail(AssemblyFailures.ProcessorSocketUnavailable);
            if (processor == null || history == null)
                return InvalidAssemblySave();
            return RestoreAssemblySnapshot(inventory, motherboard, processor, history);
        }

        private bool ReadSocketReceipt(SnapshotSectionReader reader, AssemblyOperationKind kind,
            StableId<AssemblyOperationIdScope> operation, StableId<ItemInstanceIdScope> item,
            StableId<ProductDefinitionIdScope> product, StableId<AssemblyOperationIdScope> attach,
            StableId<AssemblyOperationIdScope> secure, long inventoryRevision)
        {
            var seat = reader.Id<AssemblyOperationIdScope>();
            var retention = reader.Id<AssemblyOperationIdScope>();
            bool memory = IsMemoryOperation(kind);
            var orientation = memory ? (DimmKeyOrientation)reader.Int() : default;
            var previousMemory = _memorySlotState;
            var previous = _processorSocketState;
            StableId<ContainerIdScope> source = default, target = default;
            switch (kind)
            {
                case AssemblyOperationKind.SeatProcessor:
                    source = HandsContainerId;
                    target = ProcessorSocketContainerId;
                    _processorSocketState = ProcessorSocketState.ProcessorSeatedOpen;
                    _processorItemId = item;
                    _processorProductId = product;
                    _processorSeatedByOperationId = operation;
                    break;
                case AssemblyOperationKind.CloseProcessorRetention:
                    _processorSocketState = ProcessorSocketState.ProcessorRetained;
                    _processorRetainedByOperationId = operation;
                    break;
                case AssemblyOperationKind.OpenProcessorRetention:
                    _processorSocketState = ProcessorSocketState.ProcessorSeatedOpen;
                    _processorRetainedByOperationId = default;
                    break;
                case AssemblyOperationKind.RemoveProcessor:
                    source = ProcessorSocketContainerId;
                    target = HandsContainerId;
                    _processorSocketState = ProcessorSocketState.EmptyOpen;
                    _processorItemId = default;
                    _processorProductId = default;
                    _processorSeatedByOperationId = default;
                    break;
                case AssemblyOperationKind.SeatMemoryModule:
                    source = HandsContainerId;
                    target = MemorySlotContainerId;
                    _memorySlotState = MemorySlotState.MemoryModuleSeatedOpen;
                    _memoryItemId = item;
                    _memoryProductId = product;
                    _memorySeatedByOperationId = operation;
                    break;
                case AssemblyOperationKind.CloseMemoryRetention:
                    _memorySlotState = MemorySlotState.MemoryModuleRetained;
                    _memoryRetainedByOperationId = operation;
                    break;
                case AssemblyOperationKind.OpenMemoryRetention:
                    _memorySlotState = MemorySlotState.MemoryModuleSeatedOpen;
                    _memoryRetainedByOperationId = default;
                    break;
                case AssemblyOperationKind.RemoveMemoryModule:
                    source = MemorySlotContainerId;
                    target = HandsContainerId;
                    _memorySlotState = MemorySlotState.EmptyOpen;
                    _memoryItemId = default;
                    _memoryProductId = default;
                    _memorySeatedByOperationId = default;
                    break;
                default:
                    return false;
            }

            var slot = memory ? MemorySlotId : ProcessorSlotId;
            var latch = memory ? MemoryRetentionId : ProcessorRetentionId;
            var receipt = new AssemblyOperationReceipt(operation, kind, BuildId, ChassisId, slot, item,
                product, source, target, attach, secure, default, source.IsEmpty ? latch : default,
                memory ? default : seat, memory ? default : retention, source.IsEmpty ? 0 : -1,
                Revision, _motherboardSeatState, _motherboardSeatState, previous, _processorSocketState,
                Revision + 1, inventoryRevision, previousMemory, _memorySlotState,
                memory ? seat : default, memory ? retention : default, orientation,
                previousStorageSlotState: _storageSlotState, resultingStorageSlotState: _storageSlotState,
                previousProcessorCoolerSlotState: _processorCoolerSlotState, resultingProcessorCoolerSlotState: _processorCoolerSlotState,
                previousProcessorCoolerTimState: _processorCoolerTimState, resultingProcessorCoolerTimState: _processorCoolerTimState);
            _receipts.Add(operation, receipt);
            Revision++;
            return true;
        }
    }
}
