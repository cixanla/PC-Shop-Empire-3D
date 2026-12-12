using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using PCShopEmpire3D.Core.Primitives;

namespace PCShopEmpire3D.Save
{
    public static class SaveFailures
    {
        public static readonly Failure Corrupt = Failure.FromCode("save.corrupt");
        public static readonly Failure LimitExceeded = Failure.FromCode("save.limit-exceeded");
        public static readonly Failure UnsupportedFormat = Failure.FromCode("save.unsupported-format");
        public static readonly Failure UnsupportedSchema = Failure.FromCode("save.unsupported-schema");
        public static readonly Failure ContentMismatch = Failure.FromCode("save.content-mismatch");
        public static readonly Failure SectionMismatch = Failure.FromCode("save.section-mismatch");
        public static readonly Failure Missing = Failure.FromCode("save.missing");
        public static readonly Failure IoFailed = Failure.FromCode("save.io-failed");
        public static readonly Failure SlotUnavailable = Failure.FromCode("save.slot-unavailable");
        public static readonly Failure Conflict = Failure.FromCode("save.conflict");
        public static readonly Failure RecoveryRequired = Failure.FromCode("save.recovery-required");
    }

    public sealed class SaveSectionSchema
    {
        public SaveSectionSchema(string id, int version)
        {
            if (!IsValidId(id) || version < 1)
                throw new ArgumentException("A section needs a stable ASCII id and positive version.");
            Id = id;
            Version = version;
        }

        public string Id { get; }
        public int Version { get; }

        internal static bool IsValidId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 64) return false;
            for (int i = 0; i < id.Length; i++)
                if (!(id[i] >= 'a' && id[i] <= 'z') && !(id[i] >= '0' && id[i] <= '9') &&
                    id[i] != '-' && id[i] != '.') return false;
            return true;
        }
    }

    /// <summary>Owned immutable bytes; the section's domain codec must separately validate its records.</summary>
    public sealed class SaveSection
    {
        private readonly byte[] _payload;

        public SaveSection(string id, int version, byte[] payload)
        {
            Schema = new SaveSectionSchema(id, version);
            if (payload == null || payload.Length == 0 || payload.Length > SaveSnapshotCodec.MaximumSectionBytes)
                throw new ArgumentException("Section payload is missing or exceeds its bound.", nameof(payload));
            _payload = (byte[])payload.Clone();
        }

        public SaveSectionSchema Schema { get; }
        public int Length => _payload.Length;
        public byte[] CopyPayload() => (byte[])_payload.Clone();
        internal void WritePayload(System.IO.BinaryWriter writer) => writer.Write(_payload);
    }

    /// <summary>No live authority, engine object, file path, or lazily evaluated state is retained.</summary>
    public sealed class SaveSnapshot
    {
        public SaveSnapshot(Guid slotId, Guid snapshotId, long sequence, int schemaVersion,
            string buildFingerprint, string catalogFingerprint, IReadOnlyList<SaveSection> sections)
        {
            if (slotId == Guid.Empty || snapshotId == Guid.Empty || sequence < 1 || schemaVersion < 1)
                throw new ArgumentException("Snapshot identity, sequence and schema must be initialized.");
            if (!IsFingerprint(buildFingerprint) || !IsFingerprint(catalogFingerprint))
                throw new ArgumentException("Fingerprints must be lowercase SHA-256 hex strings.");
            if (sections == null || sections.Count < 1 || sections.Count > SaveSnapshotCodec.MaximumSections)
                throw new ArgumentException("Invalid section count.", nameof(sections));
            var owned = new List<SaveSection>(sections.Count);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            long total = 0;
            foreach (SaveSection section in sections)
            {
                if (section == null || !ids.Add(section.Schema.Id))
                    throw new ArgumentException("Duplicate or missing section.", nameof(sections));
                total += section.Length;
                if (total > SaveSnapshotCodec.MaximumFileBytes - SaveSnapshotCodec.MaximumHeaderBytes)
                    throw new ArgumentException("Snapshot exceeds the aggregate payload bound.", nameof(sections));
                owned.Add(section);
            }
            owned.Sort((a, b) => StringComparer.Ordinal.Compare(a.Schema.Id, b.Schema.Id));
            SlotId = slotId;
            SnapshotId = snapshotId;
            Sequence = sequence;
            SchemaVersion = schemaVersion;
            BuildFingerprint = buildFingerprint;
            CatalogFingerprint = catalogFingerprint;
            Sections = new ReadOnlyCollection<SaveSection>(owned);
        }

        public Guid SlotId { get; }
        public Guid SnapshotId { get; }
        public long Sequence { get; }
        public int SchemaVersion { get; }
        public string BuildFingerprint { get; }
        public string CatalogFingerprint { get; }
        public IReadOnlyList<SaveSection> Sections { get; }

        internal static bool IsFingerprint(string value)
        {
            if (value == null || value.Length != 64) return false;
            foreach (char c in value)
                if (!(c >= '0' && c <= '9') && !(c >= 'a' && c <= 'f')) return false;
            return true;
        }
    }

    /// <summary>Explicit supported schema; absent/extra sections require a versioned migration, never defaults.</summary>
    public sealed class SaveContract
    {
        private readonly Dictionary<string, int> _sections = new Dictionary<string, int>(StringComparer.Ordinal);

        private readonly SaveSectionSchema _oldestReadable;

        public SaveContract(int schemaVersion, string buildFingerprint, string catalogFingerprint,
            IReadOnlyList<SaveSectionSchema> sections, SaveSectionSchema readablePrevious = null,
            params SaveSectionSchema[] earlier)
        {
            if (schemaVersion < 1 || !SaveSnapshot.IsFingerprint(buildFingerprint) ||
                !SaveSnapshot.IsFingerprint(catalogFingerprint)) throw new ArgumentException("Invalid save contract.");
            if (sections == null || sections.Count < 1 || sections.Count > SaveSnapshotCodec.MaximumSections)
                throw new ArgumentException("Invalid section contract.", nameof(sections));
            foreach (SaveSectionSchema section in sections)
            {
                if (section == null || _sections.ContainsKey(section.Id))
                    throw new ArgumentException("Duplicate or missing section contract.", nameof(sections));
                _sections.Add(section.Id, section.Version);
            }
            // Only one section may migrate. Require each predecessor explicitly, newest first.
            if (readablePrevious != null &&
                (!_sections.TryGetValue(readablePrevious.Id, out int current) ||
                 readablePrevious.Version != current - 1))
                throw new ArgumentException("Expected a declared predecessor.", nameof(readablePrevious));
            _oldestReadable = readablePrevious;
            if (earlier == null) throw new ArgumentNullException(nameof(earlier));
            foreach (var prior in earlier)
            {
                if (prior == null || _oldestReadable == null || prior.Id != _oldestReadable.Id ||
                    prior.Version != _oldestReadable.Version - 1)
                    throw new ArgumentException("Expected consecutive declared predecessors.", nameof(earlier));
                _oldestReadable = prior;
            }
            SchemaVersion = schemaVersion;
            BuildFingerprint = buildFingerprint;
            CatalogFingerprint = catalogFingerprint;
        }

        public int SchemaVersion { get; }
        public string BuildFingerprint { get; }
        public string CatalogFingerprint { get; }

        public OperationResult Validate(SaveSnapshot snapshot) => Validate(snapshot, false);

        /// <summary>Allow declared predecessors on input only. Publication still requires Validate.</summary>
        public OperationResult ValidateForRead(SaveSnapshot snapshot) => Validate(snapshot, true);

        private OperationResult Validate(SaveSnapshot snapshot, bool reading)
        {
            if (snapshot == null) return OperationResult.Fail(SaveFailures.Corrupt);
            if (snapshot.SchemaVersion != SchemaVersion) return OperationResult.Fail(SaveFailures.UnsupportedSchema);
            if (snapshot.BuildFingerprint != BuildFingerprint || snapshot.CatalogFingerprint != CatalogFingerprint)
                return OperationResult.Fail(SaveFailures.ContentMismatch);
            if (snapshot.Sections.Count != _sections.Count) return OperationResult.Fail(SaveFailures.SectionMismatch);
            foreach (SaveSection section in snapshot.Sections)
                if (!_sections.TryGetValue(section.Schema.Id, out int version) ||
                    (version != section.Schema.Version &&
                     !(reading && _oldestReadable != null && _oldestReadable.Id == section.Schema.Id &&
                       section.Schema.Version >= _oldestReadable.Version && section.Schema.Version < version)))
                    return OperationResult.Fail(SaveFailures.SectionMismatch);
            return OperationResult.Success();
        }
    }
}
