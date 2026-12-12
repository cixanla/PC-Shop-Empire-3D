using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Save;

namespace PCShopEmpire3D.Presentation.Interaction
{
    // One instance per scene. A recovered or rejected file is never silently replaced.
    internal sealed class GarageSaveSlot
    {
        private readonly AtomicSaveStore _store;
        private SaveRevision _revision;
        private Failure _writeBlock;
        private bool _inspected;

        internal GarageSaveSlot(string directory)
        {
            _store = new AtomicSaveStore(directory, GarageStockFlowSession.GarageContract);
        }

        internal bool CanWrite => _inspected && _writeBlock == Failure.None && _revision.Sequence < long.MaxValue;
        internal bool Recovered { get; private set; }
        internal string ReadHash => _revision.ContentHash;

        internal OperationResult<GarageStockFlowSession> Read()
        {
            var result = _store.Read(GarageStockFlowSession.GarageSlotId);
            if (result.IsFailure)
            {
                if (result.Error != SaveFailures.Missing || _inspected)
                    _writeBlock = result.Error;
                _inspected = true;
                return OperationResult<GarageStockFlowSession>.Fail(result.Error);
            }

            var loaded = GarageStockFlowSession.RestorePaidGarage(result.Value.Snapshot);
            _inspected = true;
            if (loaded.IsFailure)
            {
                _writeBlock = loaded.Error;
                return loaded;
            }

            _revision = result.Value.Revision;
            Recovered = result.Value.RequiresRecovery;
            _writeBlock = Recovered ? SaveFailures.RecoveryRequired : Failure.None;
            return loaded;
        }

        internal OperationResult Write(GarageStockFlowSession session)
        {
            if (!CanWrite || session == null) return OperationResult.Fail(SaveFailures.SlotUnavailable);
            var captured = session.CapturePaidGarage(_revision.Sequence + 1);
            if (captured.IsFailure) return OperationResult.Fail(captured.Error);
            // Validate the full owner graph before publication, including all cross-section links.
            var candidate = GarageStockFlowSession.RestorePaidGarage(captured.Value);
            if (candidate.IsFailure) return OperationResult.Fail(candidate.Error);

            var written = _store.Write(captured.Value, _revision);
            if (!written.IsSuccess)
            {
                if (written.State == SaveCommitState.Unknown || written.Error == SaveFailures.Conflict)
                    _writeBlock = written.Error;
                return OperationResult.Fail(written.Error);
            }
            _revision = written.Receipt.Revision;
            return OperationResult.Success();
        }
    }
}
