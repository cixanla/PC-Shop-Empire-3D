using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using PCShopEmpire3D.Save;

namespace PCShopEmpire3D.Tests.EditMode.Save
{
    public sealed class SaveSnapshotCodecTests
    {
        [Test]
        public void CanonicalBytesPreserveLongSequenceAndIgnoreCultureAndInputOrder()
        {
            CultureInfo original = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
                byte[] bytes = SaveTestData.Encode(SaveTestData.Snapshot(9007199254740993));
                Assert.That(SaveSnapshotCodec.ContentHash(bytes), Is.EqualTo("d0337c66d65061b89bba527b6d837b880f3686b61df36d0601be21c110291e8a"));
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
                var decoded = SaveSnapshotCodec.Decode(bytes, SaveTestData.Contract);
                Assert.That(decoded.IsSuccess, Is.True);
                Assert.That(decoded.Value.Sequence, Is.EqualTo(9007199254740993));
                Assert.That(decoded.Value.SlotId, Is.EqualTo(SaveTestData.Slot));
                Assert.That(decoded.Value.SnapshotId, Is.EqualTo(SaveTestData.FirstId));
                Assert.That(decoded.Value.Sections.Select(x => x.Schema.Id), Is.EqualTo(new[] { "clock", "finance" }));
                Assert.That(SaveTestData.Encode(decoded.Value), Is.EqualTo(bytes));
            }
            finally { CultureInfo.CurrentCulture = original; }
        }

        [Test]
        public void SnapshotOwnsItsCollectionsAndPayloadBytes()
        {
            byte[] data = { 7 };
            var sections = new[] { new SaveSection("clock", 1, data), new SaveSection("finance", 1, data) };
            var snapshot = new SaveSnapshot(SaveTestData.Slot, SaveTestData.FirstId, 1, 1,
                SaveTestData.Build, SaveTestData.Catalog, sections);
            data[0] = 9;
            sections[0] = new SaveSection("other", 1, data);
            byte[] copy = snapshot.Sections[0].CopyPayload();
            copy[0] = 99;
            Assert.That(snapshot.Sections[0].CopyPayload(), Is.EqualTo(new byte[] { 7 }));
            Assert.That(SaveTestData.Contract.Validate(snapshot).IsSuccess, Is.True);
        }

        [Test]
        public void EveryTruncationAndSingleByteTamperIsRejectedWithoutThrowing()
        {
            byte[] valid = SaveTestData.Encode(SaveTestData.Snapshot());
            for (int i = 0; i < valid.Length; i++)
            {
                Assert.That(SaveSnapshotCodec.Decode(valid.Take(i).ToArray(), SaveTestData.Contract).IsFailure, Is.True, "truncate " + i);
                byte[] tampered = (byte[])valid.Clone();
                tampered[i] ^= 128;
                Assert.That(SaveSnapshotCodec.Decode(tampered, SaveTestData.Contract).IsFailure, Is.True, "tamper " + i);
            }
        }

        [TestCase(8, 2, "save.unsupported-format")]
        [TestCase(12, 2, "save.unsupported-schema")]
        [TestCase(56, int.MaxValue, "save.corrupt")]
        [TestCase(192, int.MaxValue, "save.limit-exceeded")]
        [TestCase(192, -1, "save.limit-exceeded")]
        [TestCase(196, int.MaxValue, "save.corrupt")]
        [TestCase(205, 0, "save.corrupt")]
        [TestCase(209, int.MaxValue, "save.limit-exceeded")]
        [TestCase(209, -1, "save.limit-exceeded")]
        [TestCase(209, 4096, "save.corrupt")]
        public void ValidDigestCannotAuthorizeMalformedMetadata(int offset, int value, string error)
        {
            byte[] bytes = SaveTestData.Encode(SaveTestData.Snapshot());
            byte[] number = BitConverter.GetBytes(value);
            if (!BitConverter.IsLittleEndian) Array.Reverse(number);
            Array.Copy(number, 0, bytes, offset, number.Length);
            Rehash(bytes);
            Assert.That(SaveSnapshotCodec.Decode(bytes, SaveTestData.Contract).Error.Code, Is.EqualTo(error));
        }

        [Test]
        public void TrailingDataRejectedEvenWithRecomputedDigest()
        {
            byte[] valid = SaveTestData.Encode(SaveTestData.Snapshot());
            byte[] bytes = new byte[valid.Length + 1];
            Array.Copy(valid, bytes, valid.Length - 32);
            Rehash(bytes);
            Assert.That(SaveSnapshotCodec.Decode(bytes, SaveTestData.Contract).Error, Is.EqualTo(SaveFailures.Corrupt));
        }

        [TestCase("build")]
        [TestCase("catalog")]
        [TestCase("missing")]
        [TestCase("extra")]
        [TestCase("section-version")]
        public void ContractIsTrustedOutsideTheFile(string kind)
        {
            var schemas = new[] { new SaveSectionSchema("clock", 1), new SaveSectionSchema("finance", 1) }.ToList();
            if (kind == "missing") schemas.RemoveAt(0);
            if (kind == "extra") schemas.Add(new SaveSectionSchema("world", 1));
            if (kind == "section-version") schemas[0] = new SaveSectionSchema("clock", 2);
            var contract = new SaveContract(1, kind == "build" ? new string('c', 64) : SaveTestData.Build,
                kind == "catalog" ? new string('d', 64) : SaveTestData.Catalog, schemas);
            var result = SaveSnapshotCodec.Decode(SaveTestData.Encode(SaveTestData.Snapshot()), contract);
            Assert.That(result.Error, Is.EqualTo(kind == "build" || kind == "catalog"
                ? SaveFailures.ContentMismatch : SaveFailures.SectionMismatch));
        }

        [Test]
        public void InvalidIdentityDuplicateSectionAndOversizePayloadCannotBeCreated()
        {
            Assert.Throws<ArgumentException>(() => SaveTestData.Snapshot(slot: Guid.Empty));
            Assert.Throws<ArgumentException>(() => SaveTestData.Snapshot(id: Guid.Empty));
            Assert.Throws<ArgumentException>(() => SaveTestData.Snapshot(0));
            Assert.Throws<ArgumentException>(() => new SaveSection("Bad-İD", 1, new byte[] { 1 }));
            Assert.Throws<ArgumentException>(() => new SaveSection("clock", 1, new byte[SaveSnapshotCodec.MaximumSectionBytes + 1]));
            var section = new SaveSection("clock", 1, new byte[] { 1 });
            Assert.Throws<ArgumentException>(() => new SaveSnapshot(SaveTestData.Slot, SaveTestData.FirstId,
                1, 1, SaveTestData.Build, SaveTestData.Catalog, new[] { section, section }));
            Assert.That(SaveSnapshotCodec.Decode(new byte[SaveSnapshotCodec.MaximumFileBytes + 1], SaveTestData.Contract).Error,
                Is.EqualTo(SaveFailures.LimitExceeded));
        }

        [Test]
        public void MaximumSectionSizeRoundTripsAndAggregateLimitRejectsBeforeEncoding()
        {
            var section = new SaveSection("clock", 1, new byte[SaveSnapshotCodec.MaximumSectionBytes]);
            var contract = new SaveContract(1, SaveTestData.Build, SaveTestData.Catalog, new[] { section.Schema });
            var snapshot = new SaveSnapshot(SaveTestData.Slot, SaveTestData.FirstId, 1, 1,
                SaveTestData.Build, SaveTestData.Catalog, new[] { section });
            var encoded = SaveSnapshotCodec.Encode(snapshot, contract);
            Assert.That(SaveSnapshotCodec.Decode(encoded.Value, contract).Value.Sections[0].Length,
                Is.EqualTo(SaveSnapshotCodec.MaximumSectionBytes));
            var four = Enumerable.Range(1, 4).Select(n => new SaveSection("section-" + n, 1, section.CopyPayload())).ToArray();
            Assert.Throws<ArgumentException>(() => new SaveSnapshot(SaveTestData.Slot, SaveTestData.FirstId, 1, 1,
                SaveTestData.Build, SaveTestData.Catalog, four));
        }

        [Test]
        public void SaveAssemblyOnlyReferencesCoreAmongProjectAssemblies()
        {
            string[] references = typeof(SaveSnapshot).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();
            Assert.That(references.Where(n => n.StartsWith("PSE.", StringComparison.Ordinal)), Is.EqualTo(new[] { "PSE.Core" }));
            Assert.That(references.Any(n => n.StartsWith("Unity", StringComparison.Ordinal)), Is.False);
        }

        private static void Rehash(byte[] bytes)
        {
            using (SHA256 sha = SHA256.Create())
                Array.Copy(sha.ComputeHash(bytes, 0, bytes.Length - 32), 0, bytes, bytes.Length - 32, 32);
        }
    }
}
