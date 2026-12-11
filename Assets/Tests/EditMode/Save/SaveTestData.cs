using System;
using PCShopEmpire3D.Save;

namespace PCShopEmpire3D.Tests.EditMode.Save
{
    internal static class SaveTestData
    {
        internal static readonly Guid Slot = Guid.Parse("00112233-4455-6677-8899-aabbccddeeff");
        internal static readonly Guid FirstId = Guid.Parse("ffeeddcc-bbaa-9988-7766-554433221100");
        internal static readonly string Build = new string('a', 64);
        internal static readonly string Catalog = new string('b', 64);
        internal static SaveContract Contract => new SaveContract(1, Build, Catalog,
            new[] { new SaveSectionSchema("clock", 1), new SaveSectionSchema("finance", 1) });
        internal static SaveSnapshot Snapshot(long sequence = 1, Guid? id = null, Guid? slot = null)
            => new SaveSnapshot(slot ?? Slot, id ?? FirstId, sequence, 1, Build, Catalog,
                new[] { new SaveSection("finance", 1, new byte[] { 0, 1, 255 }),
                    new SaveSection("clock", 1, new byte[] { 128, 42 }) });
        internal static byte[] Encode(SaveSnapshot snapshot) => SaveSnapshotCodec.Encode(snapshot, Contract).Value;
    }
}
