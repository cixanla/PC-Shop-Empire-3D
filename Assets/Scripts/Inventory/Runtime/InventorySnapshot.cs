using System;
using PCShopEmpire3D.Core.Primitives;

namespace PCShopEmpire3D.Inventory
{
    /// <summary>Owned versioned inventory section, without live authority or capability references.</summary>
    public sealed class InventorySnapshot
    {
        public const int SchemaVersion = 2;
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
}
