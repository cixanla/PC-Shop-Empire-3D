using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using PCShopEmpire3D.Core.Primitives;

namespace PCShopEmpire3D.Save
{
    /// <summary>Fixed little-endian v1 envelope. SHA-256 covers the entire header and payload.</summary>
    public static class SaveSnapshotCodec
    {
        public const int FormatVersion = 1;
        public const int MaximumFileBytes = 16 * 1024 * 1024;
        public const int MaximumSectionBytes = 4 * 1024 * 1024;
        public const int MaximumSections = 64;
        internal const int MaximumHeaderBytes = 8192;
        private const int DigestBytes = 32;
        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("PSESAVE\0");

        public static OperationResult<byte[]> Encode(SaveSnapshot snapshot, SaveContract contract)
        {
            if (contract == null) throw new ArgumentNullException(nameof(contract));
            OperationResult valid = contract.Validate(snapshot);
            if (valid.IsFailure) return OperationResult<byte[]>.Fail(valid.Error);
            using (var stream = new MemoryStream())
            {
                using (var writer = new BinaryWriter(stream, Encoding.ASCII, true))
                {
                    writer.Write(Magic);
                    writer.Write(FormatVersion);
                    writer.Write(snapshot.SchemaVersion);
                    writer.Write(snapshot.SlotId.ToByteArray());
                    writer.Write(snapshot.SnapshotId.ToByteArray());
                    writer.Write(snapshot.Sequence);
                    WriteText(writer, snapshot.BuildFingerprint);
                    WriteText(writer, snapshot.CatalogFingerprint);
                    writer.Write(snapshot.Sections.Count);
                    foreach (SaveSection section in snapshot.Sections)
                    {
                        WriteText(writer, section.Schema.Id);
                        writer.Write(section.Schema.Version);
                        writer.Write(section.Length);
                        section.WritePayload(writer);
                    }
                }
                if (stream.Length + DigestBytes > MaximumFileBytes)
                    return OperationResult<byte[]>.Fail(SaveFailures.LimitExceeded);
                byte[] prefix = stream.ToArray();
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] digest = sha.ComputeHash(prefix);
                    stream.Write(digest, 0, digest.Length);
                }
                return OperationResult<byte[]>.Success(stream.ToArray());
            }
        }

        public static OperationResult<SaveSnapshot> Decode(byte[] bytes, SaveContract contract)
        {
            if (contract == null) throw new ArgumentNullException(nameof(contract));
            if (bytes == null || bytes.Length < Magic.Length + 4 + DigestBytes) return Failed(SaveFailures.Corrupt);
            if (bytes.Length > MaximumFileBytes) return Failed(SaveFailures.LimitExceeded);
            // Own the input so callers cannot mutate the bytes between checksum and parsing.
            bytes = (byte[])bytes.Clone();
            for (int i = 0; i < Magic.Length; i++) if (bytes[i] != Magic[i]) return Failed(SaveFailures.Corrupt);
            using (var stream = new MemoryStream(bytes, 0, bytes.Length - DigestBytes, false))
            using (var reader = new BinaryReader(stream, Encoding.ASCII))
            {
                stream.Position = Magic.Length;
                // Future versions must not trigger an automatic rollback to an older save.
                if (reader.ReadInt32() != FormatVersion) return Failed(SaveFailures.UnsupportedFormat);
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] digest = sha.ComputeHash(bytes, 0, bytes.Length - DigestBytes);
                    int difference = 0;
                    for (int i = 0; i < DigestBytes; i++) difference |= digest[i] ^ bytes[bytes.Length - DigestBytes + i];
                    if (difference != 0) return Failed(SaveFailures.Corrupt);
                }
                try
                {
                    int schema = reader.ReadInt32();
                    if (schema != contract.SchemaVersion) return Failed(SaveFailures.UnsupportedSchema);
                    Guid slotId = new Guid(ReadExact(reader, 16));
                    Guid snapshotId = new Guid(ReadExact(reader, 16));
                    long sequence = reader.ReadInt64();
                    string build = ReadText(reader, 64);
                    string catalog = ReadText(reader, 64);
                    int count = reader.ReadInt32();
                    if (count < 1 || count > MaximumSections) return Failed(SaveFailures.LimitExceeded);
                    var sections = new List<SaveSection>(count);
                    string previous = null;
                    for (int i = 0; i < count; i++)
                    {
                        string id = ReadText(reader, 64);
                        if (!SaveSectionSchema.IsValidId(id) || (previous != null && StringComparer.Ordinal.Compare(previous, id) >= 0))
                            return Failed(SaveFailures.Corrupt);
                        previous = id;
                        int version = reader.ReadInt32();
                        int size = reader.ReadInt32();
                        if (size < 1 || size > MaximumSectionBytes) return Failed(SaveFailures.LimitExceeded);
                        sections.Add(new SaveSection(id, version, ReadExact(reader, size)));
                    }
                    if (stream.Position != stream.Length) return Failed(SaveFailures.Corrupt);
                    var snapshot = new SaveSnapshot(slotId, snapshotId, sequence, schema, build, catalog, sections);
                    OperationResult valid = contract.ValidateForRead(snapshot);
                    return valid.IsSuccess ? OperationResult<SaveSnapshot>.Success(snapshot) : Failed(valid.Error);
                }
                catch (EndOfStreamException) { return Failed(SaveFailures.Corrupt); }
                catch (ArgumentException) { return Failed(SaveFailures.Corrupt); }
                catch (InvalidDataException) { return Failed(SaveFailures.Corrupt); }
            }
        }

        internal static string ContentHash(byte[] bytes)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", string.Empty).ToLowerInvariant();
        }

        private static OperationResult<SaveSnapshot> Failed(Failure failure) => OperationResult<SaveSnapshot>.Fail(failure);
        private static void WriteText(BinaryWriter writer, string value)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(value);
            writer.Write(bytes.Length);
            writer.Write(bytes);
        }

        private static string ReadText(BinaryReader reader, int maximum)
        {
            int length = reader.ReadInt32();
            if (length < 1 || length > maximum) throw new InvalidDataException("Invalid text length.");
            byte[] bytes = ReadExact(reader, length);
            foreach (byte value in bytes) if (value > 127) throw new InvalidDataException("Non-ASCII metadata.");
            return Encoding.ASCII.GetString(bytes);
        }

        private static byte[] ReadExact(BinaryReader reader, int count)
        {
            if (reader.BaseStream.Length - reader.BaseStream.Position < count) throw new EndOfStreamException();
            byte[] bytes = reader.ReadBytes(count);
            if (bytes.Length != count) throw new EndOfStreamException();
            return bytes;
        }
    }
}
