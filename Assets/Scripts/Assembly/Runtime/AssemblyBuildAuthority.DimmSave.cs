using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;

namespace PCShopEmpire3D.Assembly
{
    public sealed partial class AssemblyBuildAuthority
    {
        public const int MemorySlotSnapshotVersion = 1;

        private const int MemoryHistoryVersion = 3;

        public OperationResult<byte[]> CaptureMemoryAssemblyHistory() =>
            HasMemorySlot ? CaptureAssemblyHistory(MemoryHistoryVersion) :
                OperationResult<byte[]>.Fail(AssemblyFailures.InvalidMemorySlotDefinition);

        public OperationResult<AssemblyBuildAuthority> RestoreMemorySlotSnapshot(
            InventoryAuthority inventory, byte[] motherboard, byte[] processor, byte[] memory, byte[] history)
        {
            if (!HasMemorySlot)
                return OperationResult<AssemblyBuildAuthority>.Fail(AssemblyFailures.InvalidMemorySlotDefinition);
            if (memory == null || processor == null || history == null)
                return InvalidAssemblySave();
            return RestoreAssemblySnapshot(inventory, motherboard, processor, history, memory);
        }

        // MemorySlotState includes latch closure. An empty slot has no orientation
        // (encoded as zero) or active seat lineage, even after a removal.
        public OperationResult<byte[]> CaptureMemorySlotSnapshot()
        {
            var validation = ValidateInvariants();
            if (validation.IsFailure)
                return OperationResult<byte[]>.Fail(validation.Error);
            if (!HasMemorySlot)
                return OperationResult<byte[]>.Fail(AssemblyFailures.InvalidMemorySlotDefinition);

            var state = GetSnapshot();
            var seat = state.MemorySeatedByOperationId.IsEmpty
                ? null : _receipts[state.MemorySeatedByOperationId];
            using (var writer = new SnapshotSectionWriter())
            {
                writer.Int(MemorySlotSnapshotVersion);
                writer.Long(state.Revision);
                writer.Id(state.BuildId);
                writer.Id(state.ChassisId);
                writer.Id(state.MotherboardItemId);
                writer.Id(state.MotherboardProductId);
                writer.Id(state.InstalledByOperationId);
                writer.Id(state.SecuredByOperationId);
                writer.Id(state.MemorySlotId);
                writer.Id(state.MemoryRetentionId);
                writer.Id(state.MemorySlotContainerId);
                writer.Id(state.MemoryChannelId);
                writer.Id(state.MemoryBankId);
                writer.Int(state.MemoryPopulationPriority);
                writer.Int((int)state.SupportedDimmType);
                writer.Int((int)state.MemorySlotState);
                writer.Id(state.MemoryItemId);
                writer.Id(state.MemoryProductId);
                writer.Id(state.MemorySeatedByOperationId);
                writer.Id(state.MemoryRetainedByOperationId);
                writer.Int(seat == null ? 0 : (int)seat.DimmKeyOrientation);
                writer.Id(seat?.SourceAttachOperationId ?? default);
                writer.Id(seat?.SourceSecureOperationId ?? default);
                return OperationResult<byte[]>.Success(writer.Finish());
            }
        }
    }
}
