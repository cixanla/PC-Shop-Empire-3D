using System;
using System.IO;
using System.Security;
using PCShopEmpire3D.Core.Primitives;

namespace PCShopEmpire3D.Save
{
    /// <summary>
    /// Validated envelope storage, not a game session serializer. Recovery reads never promote files.
    /// The caller supplies a trusted local directory; all slot filenames derive from GUIDs.
    /// </summary>
    public sealed class AtomicSaveStore
    {
        private readonly string _directory;
        private readonly SaveContract _contract;
        private readonly ISaveFileSystem _files;

        public AtomicSaveStore(string directory, SaveContract contract)
            : this(directory, contract, new LocalSaveFileSystem()) { }

        internal AtomicSaveStore(string directory, SaveContract contract, ISaveFileSystem files)
        {
            if (string.IsNullOrEmpty(directory) || !Path.IsPathRooted(directory))
                throw new ArgumentException("An absolute trusted save directory is required.", nameof(directory));
            _directory = Path.GetFullPath(directory);
            _contract = contract ?? throw new ArgumentNullException(nameof(contract));
            _files = files ?? throw new ArgumentNullException(nameof(files));
        }

        public OperationResult<SaveReadReceipt> Read(Guid slotId)
        {
            if (slotId == Guid.Empty) return OperationResult<SaveReadReceipt>.Fail(SaveFailures.Conflict);
            string path = ActivePath(slotId);
            OperationResult<SaveReadReceipt> active = ReadFile(path, slotId, SaveReadSource.Active, Failure.None);
            if (active.IsSuccess || !CanRecover(active.Error)) return active;
            OperationResult<SaveReadReceipt> previous = ReadFile(path + ".previous", slotId,
                SaveReadSource.Previous, active.Error);
            if (previous.IsSuccess) return previous;
            // Preserve incompatible/inaccessible backup errors rather than calling the slot empty.
            if (previous.Error != SaveFailures.Missing) return previous;
            return active;
        }

        public SaveWriteResult Write(SaveSnapshot snapshot, SaveRevision expected)
        {
            OperationResult<byte[]> encoded = SaveSnapshotCodec.Encode(snapshot, _contract);
            if (encoded.IsFailure) return NotCommitted(encoded.Error);
            if ((!expected.IsEmpty && (expected.SlotId != snapshot.SlotId || expected.Sequence == long.MaxValue ||
                snapshot.Sequence != expected.Sequence + 1 || snapshot.SnapshotId == expected.SnapshotId)) ||
                (expected.IsEmpty && snapshot.Sequence != 1)) return NotCommitted(SaveFailures.Conflict);

            string active = ActivePath(snapshot.SlotId);
            string temporary = active + "." + Guid.NewGuid().ToString("N") + ".tmp";
            IDisposable lease;
            try { lease = _files.AcquireLock(active + ".lock"); }
            catch (Exception ex) when (IsFileError(ex)) { return NotCommitted(SaveFailures.SlotUnavailable); }
            using (lease)
            {
                bool publicationAttempted = false;
                try
                {
                    OperationResult current = CheckExpected(active, snapshot.SlotId, expected);
                    if (current.IsFailure) return NotCommitted(current.Error);
                    _files.WriteNewDurable(temporary, encoded.Value);
                    OperationResult<SaveReadReceipt> written = ReadFile(temporary, snapshot.SlotId, SaveReadSource.Active, Failure.None);
                    string candidateHash = SaveSnapshotCodec.ContentHash(encoded.Value);
                    if (written.IsFailure) return NotCommitted(written.Error);
                    if (written.Value.Revision.ContentHash != candidateHash) return NotCommitted(SaveFailures.Corrupt);
                    // Cooperating writers hold the slot lease; detect external changes before replacement too.
                    current = CheckExpected(active, snapshot.SlotId, expected);
                    if (current.IsFailure) return NotCommitted(current.Error);
                    publicationAttempted = true;
                    _files.Publish(temporary, active, active + ".previous", !expected.IsEmpty);
                    return ReconcilePublication(active, snapshot.SlotId, candidateHash, expected);
                }
                catch (Exception ex) when (IsFileError(ex))
                {
                    return publicationAttempted
                        ? ReconcilePublication(active, snapshot.SlotId, SaveSnapshotCodec.ContentHash(encoded.Value), expected)
                        : NotCommitted(SaveFailures.IoFailed);
                }
                finally
                {
                    // Only this invocation's uniquely named temporary is eligible for cleanup.
                    try { _files.DeleteTemporary(temporary); }
                    catch (Exception ex) when (IsFileError(ex)) { }
                }
            }
        }

        private SaveWriteResult ReconcilePublication(string active, Guid slotId, string candidateHash, SaveRevision expected)
        {
            OperationResult<SaveReadReceipt> observed = ReadFile(active, slotId, SaveReadSource.Active, Failure.None);
            if (observed.IsSuccess && observed.Value.Revision.ContentHash == candidateHash)
                return new SaveWriteResult(SaveCommitState.Committed, Failure.None, observed.Value);
            if ((observed.IsSuccess && observed.Value.Revision.Matches(expected)) ||
                (observed.Error == SaveFailures.Missing && expected.IsEmpty)) return NotCommitted(SaveFailures.IoFailed);
            return new SaveWriteResult(SaveCommitState.Unknown, SaveFailures.IoFailed);
        }

        private OperationResult CheckExpected(string active, Guid slotId, SaveRevision expected)
        {
            OperationResult<SaveReadReceipt> current = ReadFile(active, slotId, SaveReadSource.Active, Failure.None);
            if (current.IsSuccess)
                return current.Value.Revision.Matches(expected) ? OperationResult.Success() : OperationResult.Fail(SaveFailures.Conflict);
            if (current.Error == SaveFailures.Missing)
            {
                if (_files.Exists(active + ".previous")) return OperationResult.Fail(SaveFailures.RecoveryRequired);
                return expected.IsEmpty ? OperationResult.Success() : OperationResult.Fail(SaveFailures.Conflict);
            }
            return OperationResult.Fail(CanRecover(current.Error) ? SaveFailures.RecoveryRequired : current.Error);
        }

        private OperationResult<SaveReadReceipt> ReadFile(string path, Guid slotId, SaveReadSource source, Failure primaryFailure)
        {
            try
            {
                byte[] bytes = _files.ReadBounded(path, SaveSnapshotCodec.MaximumFileBytes);
                OperationResult<SaveSnapshot> decoded = SaveSnapshotCodec.Decode(bytes, _contract);
                if (decoded.IsFailure) return OperationResult<SaveReadReceipt>.Fail(decoded.Error);
                if (decoded.Value.SlotId != slotId) return OperationResult<SaveReadReceipt>.Fail(SaveFailures.Conflict);
                return OperationResult<SaveReadReceipt>.Success(new SaveReadReceipt(decoded.Value,
                    SaveSnapshotCodec.ContentHash(bytes), source, primaryFailure));
            }
            catch (FileNotFoundException) { return OperationResult<SaveReadReceipt>.Fail(SaveFailures.Missing); }
            catch (DirectoryNotFoundException) { return OperationResult<SaveReadReceipt>.Fail(SaveFailures.Missing); }
            catch (SaveFileTooLargeException) { return OperationResult<SaveReadReceipt>.Fail(SaveFailures.LimitExceeded); }
            catch (EndOfStreamException) { return OperationResult<SaveReadReceipt>.Fail(SaveFailures.Corrupt); }
            catch (Exception ex) when (IsFileError(ex)) { return OperationResult<SaveReadReceipt>.Fail(SaveFailures.IoFailed); }
        }

        private string ActivePath(Guid slotId) => Path.Combine(_directory, "slot-" + slotId.ToString("N") + ".pse-save");
        private static bool CanRecover(Failure failure) => failure == SaveFailures.Missing || failure == SaveFailures.Corrupt;
        private static SaveWriteResult NotCommitted(Failure error) => new SaveWriteResult(SaveCommitState.NotCommitted, error);
        private static bool IsFileError(Exception ex) => ex is IOException || ex is UnauthorizedAccessException ||
            ex is SecurityException || ex is NotSupportedException;
    }
}
