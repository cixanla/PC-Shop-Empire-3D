using PCShopEmpire3D.Core.Primitives;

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
    }
}
