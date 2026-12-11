using System;
using System.IO;
using System.Text;
using PCShopEmpire3D.Core.Primitives;

namespace PCShopEmpire3D.Inventory
{
    /// <summary>Owned versioned inventory section, without live authority or capability references.</summary>
    public sealed class InventorySnapshot
    {
        public const int SchemaVersion = 1;
        public const int MaximumBytes = 4 * 1024 * 1024;
        private readonly byte[] _bytes;

        public InventorySnapshot(byte[] bytes)
        {
            if (bytes == null || bytes.Length > MaximumBytes)
                throw new ArgumentException("Inventory snapshot exceeds its byte budget.", nameof(bytes));
            _bytes = (byte[])bytes.Clone();
        }

        public byte[] CopyBytes() => (byte[])_bytes.Clone();
    }

    public static class InventorySnapshotFailures
    {
        public static readonly Failure Invalid = Failure.FromCode("inventory.snapshot-invalid");
        public static readonly Failure UnsupportedSchema = Failure.FromCode("inventory.snapshot-schema-unsupported");
        public static readonly Failure LimitExceeded = Failure.FromCode("inventory.snapshot-limit-exceeded");
    }

    internal sealed class InventorySnapshotWriter : IDisposable
    {
        private readonly MemoryStream _stream = new MemoryStream();
        private readonly BinaryWriter _writer;
        internal InventorySnapshotWriter() => _writer = new BinaryWriter(_stream, Encoding.ASCII, true);
        internal void Int(int value) { Budget(4); _writer.Write(value); }
        internal void Long(long value) { Budget(8); _writer.Write(value); }
        internal void Flag(bool value) => Int(value ? 1 : 0);
        internal void Id<T>(StableId<T> id) where T : IStableIdScope => Text(id.Value);
        internal void Text(string value)
        {
            if (value == null || value.Length > 128) throw new InvalidDataException();
            foreach (char c in value) if (c > 127) throw new InvalidDataException();
            Int(value.Length); Budget(value.Length); _writer.Write(Encoding.ASCII.GetBytes(value));
        }
        internal byte[] Finish() => _stream.ToArray();
        private void Budget(int count)
        {
            if (_stream.Length + count > InventorySnapshot.MaximumBytes) throw new InventorySnapshotLimitException();
        }
        public void Dispose() { _writer.Dispose(); _stream.Dispose(); }
    }

    internal sealed class InventorySnapshotReader : IDisposable
    {
        private readonly MemoryStream _stream;
        private readonly BinaryReader _reader;
        internal InventorySnapshotReader(InventorySnapshot snapshot)
        {
            _stream = new MemoryStream(snapshot.CopyBytes(), false);
            _reader = new BinaryReader(_stream, Encoding.ASCII);
        }
        internal int Int() => _reader.ReadInt32();
        internal long Long() => _reader.ReadInt64();
        internal bool Flag()
        {
            int value = Int();
            if (value != 0 && value != 1) throw new InvalidDataException();
            return value == 1;
        }
        internal int Count()
        {
            int value = Int();
            if (value < 0 || value > 50000 || value > (_stream.Length - _stream.Position) / 4)
                throw new InvalidDataException();
            return value;
        }
        internal string Text()
        {
            int length = Int();
            if (length < 0 || length > 128 || length > _stream.Length - _stream.Position) throw new InvalidDataException();
            byte[] bytes = _reader.ReadBytes(length);
            foreach (byte value in bytes) if (value > 127) throw new InvalidDataException();
            return Encoding.ASCII.GetString(bytes);
        }
        internal StableId<T> Id<T>() where T : IStableIdScope
        {
            string value = Text();
            return value.Length == 0 ? default : StableId<T>.Parse(value);
        }
        internal void Finish() { if (_stream.Position != _stream.Length) throw new InvalidDataException(); }
        public void Dispose() { _reader.Dispose(); _stream.Dispose(); }
    }

    internal sealed class InventorySnapshotLimitException : IOException { }
}
