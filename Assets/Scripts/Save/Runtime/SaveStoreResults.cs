using System;
using PCShopEmpire3D.Core.Primitives;

namespace PCShopEmpire3D.Save
{
    public enum SaveReadSource { Active, Previous }
    public enum SaveCommitState { NotCommitted, Committed, Unknown }

    /// <summary>Optimistic concurrency token issued only for a fully validated file.</summary>
    public readonly struct SaveRevision
    {
        internal SaveRevision(SaveSnapshot snapshot, string hash)
        {
            SlotId = snapshot.SlotId;
            SnapshotId = snapshot.SnapshotId;
            Sequence = snapshot.Sequence;
            ContentHash = hash;
        }
        public Guid SlotId { get; }
        public Guid SnapshotId { get; }
        public long Sequence { get; }
        public string ContentHash { get; }
        public bool IsEmpty => SnapshotId == Guid.Empty;
        internal bool Matches(SaveRevision other) => SlotId == other.SlotId && SnapshotId == other.SnapshotId &&
            Sequence == other.Sequence && string.Equals(ContentHash, other.ContentHash, StringComparison.Ordinal);
    }

    public sealed class SaveReadReceipt
    {
        internal SaveReadReceipt(SaveSnapshot snapshot, string hash, SaveReadSource source, Failure primaryFailure)
        {
            Snapshot = snapshot;
            Revision = new SaveRevision(snapshot, hash);
            Source = source;
            PrimaryFailure = primaryFailure;
        }
        public SaveSnapshot Snapshot { get; }
        public SaveRevision Revision { get; }
        public SaveReadSource Source { get; }
        public Failure PrimaryFailure { get; }
        public bool RequiresRecovery => Source == SaveReadSource.Previous;
    }

    /// <summary>Unknown publication must be reconciled by reading; it never means 'safe to overwrite'.</summary>
    public sealed class SaveWriteResult
    {
        internal SaveWriteResult(SaveCommitState state, Failure error, SaveReadReceipt receipt = null)
        {
            State = state;
            Error = error;
            Receipt = receipt;
        }
        public SaveCommitState State { get; }
        public Failure Error { get; }
        public SaveReadReceipt Receipt { get; }
        public bool IsSuccess => State == SaveCommitState.Committed;
    }
}
