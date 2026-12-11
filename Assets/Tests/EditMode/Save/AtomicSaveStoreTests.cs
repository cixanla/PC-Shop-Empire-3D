using System;
using System.IO;
using NUnit.Framework;
using PCShopEmpire3D.Save;

namespace PCShopEmpire3D.Tests.EditMode.Save
{
    public sealed class AtomicSaveStoreTests
    {
        private string _directory;
        private string Active => Path.Combine(_directory, "slot-" + SaveTestData.Slot.ToString("N") + ".pse-save");
        private string Previous => Active + ".previous";
        private AtomicSaveStore Store => new AtomicSaveStore(_directory, SaveTestData.Contract);

        [SetUp]
        public void SetUp() => _directory = Path.Combine(Path.GetTempPath(), "pse-save-test-" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
        }

        [Test]
        public void ThreeWritesPreservePreviousGoodAndReadDoesNotModifyFiles()
        {
            Assert.That(Store.Read(SaveTestData.Slot).Error, Is.EqualTo(SaveFailures.Missing));
            Assert.That(Directory.Exists(_directory), Is.False);
            var first = Store.Write(SaveTestData.Snapshot(), default);
            Assert.That(first.State, Is.EqualTo(SaveCommitState.Committed));
            Assert.That(File.Exists(Previous), Is.False);
            byte[] one = File.ReadAllBytes(Active);
            var second = Store.Write(SaveTestData.Snapshot(2, Guid.NewGuid()), first.Receipt.Revision);
            Assert.That(second.IsSuccess, Is.True);
            Assert.That(File.ReadAllBytes(Previous), Is.EqualTo(one));
            byte[] two = File.ReadAllBytes(Active);
            var third = Store.Write(SaveTestData.Snapshot(3, Guid.NewGuid()), second.Receipt.Revision);
            Assert.That(third.IsSuccess, Is.True);
            Assert.That(File.ReadAllBytes(Previous), Is.EqualTo(two));
            var read = Store.Read(SaveTestData.Slot);
            Assert.That(read.Value.Snapshot.Sequence, Is.EqualTo(3));
            Assert.That(read.Value.Source, Is.EqualTo(SaveReadSource.Active));
            Assert.That(read.Value.PrimaryFailure.IsNone, Is.True);
            Assert.That(read.Value.Revision.ContentHash, Is.EqualTo(third.Receipt.Revision.ContentHash));
            Assert.That(Directory.GetFiles(_directory, "*.tmp"), Is.Empty);
        }

        [TestCase("before-write")]
        [TestCase("partial-write")]
        [TestCase("after-flush")]
        [TestCase("readback")]
        [TestCase("substituted-readback")]
        [TestCase("before-publish")]
        public void FailedOverwritePreservesBothCommittedGenerations(string fault)
        {
            var first = Store.Write(SaveTestData.Snapshot(), default);
            var second = Store.Write(SaveTestData.Snapshot(2, Guid.NewGuid()), first.Receipt.Revision);
            byte[] active = File.ReadAllBytes(Active), previous = File.ReadAllBytes(Previous);
            var faulty = new AtomicSaveStore(_directory, SaveTestData.Contract, new FaultFiles(fault));
            var result = faulty.Write(SaveTestData.Snapshot(3, Guid.NewGuid()), second.Receipt.Revision);
            Assert.That(result.State, Is.EqualTo(SaveCommitState.NotCommitted));
            Assert.That(result.Error.IsNone, Is.False);
            Assert.That(File.ReadAllBytes(Active), Is.EqualTo(active));
            Assert.That(File.ReadAllBytes(Previous), Is.EqualTo(previous));
            Assert.That(Store.Read(SaveTestData.Slot).Value.Snapshot.Sequence, Is.EqualTo(2));
            Assert.That(Directory.GetFiles(_directory, "*.tmp"), Is.Empty);
        }

        [TestCase("partial-write")]
        [TestCase("before-publish")]
        public void FailedFirstSaveDoesNotCreateCommittedData(string fault)
        {
            var result = new AtomicSaveStore(_directory, SaveTestData.Contract, new FaultFiles(fault))
                .Write(SaveTestData.Snapshot(), default);
            Assert.That(result.State, Is.EqualTo(SaveCommitState.NotCommitted));
            Assert.That(Store.Read(SaveTestData.Slot).Error, Is.EqualTo(SaveFailures.Missing));
            Assert.That(File.Exists(Active), Is.False);
            Assert.That(File.Exists(Previous), Is.False);
        }

        [TestCase("after-publish")]
        [TestCase("cleanup")]
        public void ErrorAfterSuccessfulPublicationDoesNotReportLostSave(string fault)
        {
            var first = Store.Write(SaveTestData.Snapshot(), default);
            var result = new AtomicSaveStore(_directory, SaveTestData.Contract, new FaultFiles(fault))
                .Write(SaveTestData.Snapshot(2, Guid.NewGuid()), first.Receipt.Revision);
            Assert.That(result.State, Is.EqualTo(SaveCommitState.Committed));
            Assert.That(result.Error.IsNone, Is.True);
            Assert.That(Store.Read(SaveTestData.Slot).Value.Snapshot.Sequence, Is.EqualTo(2));
            Assert.That(SaveSnapshotCodec.Decode(File.ReadAllBytes(Previous), SaveTestData.Contract).Value.Sequence, Is.EqualTo(1));
        }

        [Test]
        public void UnreadableResultAfterPublicationIsExplicitlyUnknown()
        {
            var first = Store.Write(SaveTestData.Snapshot(), default);
            var result = new AtomicSaveStore(_directory, SaveTestData.Contract, new FaultFiles("read-after-publish"))
                .Write(SaveTestData.Snapshot(2, Guid.NewGuid()), first.Receipt.Revision);
            Assert.That(result.State, Is.EqualTo(SaveCommitState.Unknown));
            Assert.That(result.Receipt, Is.Null);
            Assert.That(Store.Read(SaveTestData.Slot).Value.Snapshot.Sequence, Is.EqualTo(2));
            Assert.That(Store.Write(SaveTestData.Snapshot(2, Guid.NewGuid()), first.Receipt.Revision).Error,
                Is.EqualTo(SaveFailures.Conflict));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CorruptOrMissingPrimaryReturnsExplicitBackupWithoutRepairOrOverwrite(bool missing)
        {
            var first = Store.Write(SaveTestData.Snapshot(), default);
            Store.Write(SaveTestData.Snapshot(2, Guid.NewGuid()), first.Receipt.Revision);
            byte[] backup = File.ReadAllBytes(Previous);
            if (missing) File.Delete(Active); else File.WriteAllBytes(Active, new byte[] { 1, 2, 3 });
            var read = Store.Read(SaveTestData.Slot);
            Assert.That(read.IsSuccess, Is.True);
            Assert.That(read.Value.Source, Is.EqualTo(SaveReadSource.Previous));
            Assert.That(read.Value.PrimaryFailure, Is.EqualTo(missing ? SaveFailures.Missing : SaveFailures.Corrupt));
            Assert.That(read.Value.RequiresRecovery, Is.True);
            var attempted = Store.Write(SaveTestData.Snapshot(2, Guid.NewGuid()), read.Value.Revision);
            Assert.That(attempted.Error, Is.EqualTo(SaveFailures.RecoveryRequired));
            Assert.That(File.ReadAllBytes(Previous), Is.EqualTo(backup));
            if (missing) Assert.That(File.Exists(Active), Is.False);
            else Assert.That(File.ReadAllBytes(Active), Is.EqualTo(new byte[] { 1, 2, 3 }));
        }

        [TestCase("format", "save.unsupported-format")]
        [TestCase("schema", "save.unsupported-schema")]
        [TestCase("content", "save.content-mismatch")]
        [TestCase("section", "save.section-mismatch")]
        [TestCase("slot", "save.conflict")]
        public void IncompatiblePrimaryNeverFallsBackOrIsOverwritten(string kind, string error)
        {
            var first = Store.Write(SaveTestData.Snapshot(), default);
            Store.Write(SaveTestData.Snapshot(2, Guid.NewGuid()), first.Receipt.Revision);
            SaveSnapshot snapshot = SaveTestData.Snapshot(2, Guid.NewGuid(), kind == "slot" ? Guid.NewGuid() : SaveTestData.Slot);
            var contract = SaveTestData.Contract;
            if (kind == "schema" || kind == "content" || kind == "section")
            {
                var sections = new[] { new SaveSection("clock", kind == "section" ? 2 : 1, new byte[] { 1 }),
                    new SaveSection("finance", 1, new byte[] { 2 }) };
                snapshot = new SaveSnapshot(SaveTestData.Slot, Guid.NewGuid(), 2, kind == "schema" ? 2 : 1,
                    kind == "content" ? new string('c', 64) : SaveTestData.Build, SaveTestData.Catalog, sections);
                contract = new SaveContract(snapshot.SchemaVersion, snapshot.BuildFingerprint, snapshot.CatalogFingerprint,
                    new[] { sections[0].Schema, sections[1].Schema });
            }
            byte[] bytes = SaveSnapshotCodec.Encode(snapshot, contract).Value;
            if (kind == "format") bytes[8] = 2;
            File.WriteAllBytes(Active, bytes);
            byte[] backup = File.ReadAllBytes(Previous);
            Assert.That(Store.Read(SaveTestData.Slot).Error.Code, Is.EqualTo(error));
            Assert.That(Store.Write(SaveTestData.Snapshot(2, Guid.NewGuid()), first.Receipt.Revision).IsSuccess, Is.False);
            Assert.That(File.ReadAllBytes(Active), Is.EqualTo(bytes));
            Assert.That(File.ReadAllBytes(Previous), Is.EqualTo(backup));
        }

        [Test]
        public void StaleWriterAndSameIdCannotReplaceCurrentSave()
        {
            var one = Store.Write(SaveTestData.Snapshot(), default);
            var two = Store.Write(SaveTestData.Snapshot(2, Guid.NewGuid()), one.Receipt.Revision);
            byte[] bytes = File.ReadAllBytes(Active);
            Assert.That(Store.Write(SaveTestData.Snapshot(2, Guid.NewGuid()), one.Receipt.Revision).Error, Is.EqualTo(SaveFailures.Conflict));
            Assert.That(Store.Write(SaveTestData.Snapshot(3, two.Receipt.Snapshot.SnapshotId), two.Receipt.Revision).Error, Is.EqualTo(SaveFailures.Conflict));
            Assert.That(Store.Write(SaveTestData.Snapshot(), default).Error, Is.EqualTo(SaveFailures.Conflict));
            Assert.That(File.ReadAllBytes(Active), Is.EqualTo(bytes));
        }

        [Test]
        public void MaximumSequenceCannotWrapAndForeignSlotTokenCannotWrite()
        {
            Directory.CreateDirectory(_directory);
            File.WriteAllBytes(Active, SaveTestData.Encode(SaveTestData.Snapshot(long.MaxValue)));
            var loaded = Store.Read(SaveTestData.Slot).Value;
            Assert.That(Store.Write(SaveTestData.Snapshot(), loaded.Revision).Error, Is.EqualTo(SaveFailures.Conflict));
            var other = new SaveSnapshot(Guid.NewGuid(), Guid.NewGuid(), 2, 1, SaveTestData.Build, SaveTestData.Catalog,
                SaveTestData.Snapshot().Sections);
            Assert.That(Store.Write(other, loaded.Revision).Error, Is.EqualTo(SaveFailures.Conflict));
        }

        [Test]
        public void RealSlotLockPreventsConcurrentWriter()
        {
            var first = Store.Write(SaveTestData.Snapshot(), default);
            using (new FileStream(Active + ".lock", FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                var result = Store.Write(SaveTestData.Snapshot(2, Guid.NewGuid()), first.Receipt.Revision);
                Assert.That(result.Error, Is.EqualTo(SaveFailures.SlotUnavailable));
                Assert.That(result.State, Is.EqualTo(SaveCommitState.NotCommitted));
            }
        }

        [Test]
        public void OrphanTemporaryIsNeverCommittedOrDeletedByReadOrNextWrite()
        {
            Directory.CreateDirectory(_directory);
            string orphan = Active + ".previous-run.tmp";
            byte[] bytes = SaveTestData.Encode(SaveTestData.Snapshot(42));
            File.WriteAllBytes(orphan, bytes);
            Assert.That(Store.Read(SaveTestData.Slot).Error, Is.EqualTo(SaveFailures.Missing));
            Assert.That(Store.Write(SaveTestData.Snapshot(), default).IsSuccess, Is.True);
            Assert.That(File.ReadAllBytes(orphan), Is.EqualTo(bytes));
            Assert.That(Store.Read(SaveTestData.Slot).Value.Snapshot.Sequence, Is.EqualTo(1));
        }

        [Test]
        public void UnreadablePrimaryDoesNotFallBackAndOversizeIsBoundedBeforeAllocation()
        {
            var first = Store.Write(SaveTestData.Snapshot(), default);
            Store.Write(SaveTestData.Snapshot(2, Guid.NewGuid()), first.Receipt.Revision);
            var denied = new AtomicSaveStore(_directory, SaveTestData.Contract, new FaultFiles("read-primary"));
            Assert.That(denied.Read(SaveTestData.Slot).Error, Is.EqualTo(SaveFailures.IoFailed));
            using (var stream = new FileStream(Active, FileMode.Create)) stream.SetLength(SaveSnapshotCodec.MaximumFileBytes + 1L);
            Assert.That(Store.Read(SaveTestData.Slot).Error, Is.EqualTo(SaveFailures.LimitExceeded));
        }

        [Test]
        public void TwoCorruptFilesDoNotCreateANewSessionOrOverwriteEitherFile()
        {
            Directory.CreateDirectory(_directory);
            byte[] corrupt = { 9, 8, 7 };
            File.WriteAllBytes(Active, corrupt);
            File.WriteAllBytes(Previous, corrupt);
            Assert.That(Store.Read(SaveTestData.Slot).Error, Is.EqualTo(SaveFailures.Corrupt));
            Assert.That(Store.Write(SaveTestData.Snapshot(), default).Error, Is.EqualTo(SaveFailures.RecoveryRequired));
            Assert.That(File.ReadAllBytes(Active), Is.EqualTo(corrupt));
            Assert.That(File.ReadAllBytes(Previous), Is.EqualTo(corrupt));
        }

        [Test]
        public void GrowingFileUsesOnlyTheValidatedLengthAndReturnsControlledFailure()
        {
            using (var growing = new GrowingStream())
            {
                Assert.Throws<IOException>(() => LocalSaveFileSystem.ReadBounded(growing, 16));
                Assert.That(growing.LengthReads, Is.EqualTo(1));
            }
            Store.Write(SaveTestData.Snapshot(), default);
            var result = new AtomicSaveStore(_directory, SaveTestData.Contract, new FaultFiles("growth"))
                .Read(SaveTestData.Slot);
            Assert.That(result.Error, Is.EqualTo(SaveFailures.IoFailed));
        }

        [Test]
        public void ShortStreamReadsAreAccumulatedWithoutTreatingThemAsEndOfFile()
        {
            using (var stream = new ShortReadStream())
                Assert.That(LocalSaveFileSystem.ReadBounded(stream, 4), Is.EqualTo(new byte[] { 1, 2, 3, 4 }));
        }

        private sealed class GrowingStream : MemoryStream
        {
            internal GrowingStream() : base(new byte[] { 1, 2, 3, 4 }) { }
            internal int LengthReads { get; private set; }
            public override long Length => ++LengthReads == 1 ? 3 : (long)int.MaxValue + 1;
        }

        private sealed class ShortReadStream : MemoryStream
        {
            internal ShortReadStream() : base(new byte[] { 1, 2, 3, 4 }) { }
            public override int Read(byte[] buffer, int offset, int count) => base.Read(buffer, offset, Math.Min(1, count));
        }

        private sealed class FaultFiles : ISaveFileSystem
        {
            private readonly LocalSaveFileSystem _real = new LocalSaveFileSystem();
            private readonly string _fault;
            private bool _published;
            internal FaultFiles(string fault) => _fault = fault;
            public IDisposable AcquireLock(string path) => _real.AcquireLock(path);
            public bool Exists(string path) => _real.Exists(path);
            public byte[] ReadBounded(string path, int maximumBytes)
            {
                if (_fault == "growth" && path.EndsWith(".pse-save", StringComparison.Ordinal))
                    using (var stream = new GrowingStream()) return LocalSaveFileSystem.ReadBounded(stream, maximumBytes);
                if ((_fault == "readback" && path.EndsWith(".tmp", StringComparison.Ordinal)) ||
                    (_fault == "read-primary" && path.EndsWith(".pse-save", StringComparison.Ordinal)) ||
                    (_fault == "read-after-publish" && _published)) throw new IOException("Injected read failure.");
                if (_fault == "substituted-readback" && path.EndsWith(".tmp", StringComparison.Ordinal))
                    return SaveTestData.Encode(SaveTestData.Snapshot(3, Guid.NewGuid()));
                return _real.ReadBounded(path, maximumBytes);
            }
            public void WriteNewDurable(string path, byte[] bytes)
            {
                if (_fault == "before-write") throw new IOException("Injected create failure.");
                if (_fault == "partial-write")
                {
                    File.WriteAllBytes(path, new byte[] { 0, 1 });
                    throw new IOException("Injected interrupted write.");
                }
                _real.WriteNewDurable(path, bytes);
                if (_fault == "after-flush") throw new IOException("Injected close failure.");
            }
            public void Publish(string temporary, string active, string previous, bool replace)
            {
                if (_fault == "before-publish") throw new IOException("Injected replace failure.");
                _real.Publish(temporary, active, previous, replace);
                _published = true;
                if (_fault == "after-publish") throw new IOException("Injected error after successful replace.");
            }
            public void DeleteTemporary(string path)
            {
                if (_fault == "cleanup") throw new IOException("Injected cleanup failure.");
                _real.DeleteTemporary(path);
            }
        }
    }
}
