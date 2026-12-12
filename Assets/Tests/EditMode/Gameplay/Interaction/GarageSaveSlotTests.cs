using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PCShopEmpire3D.Actors;
using PCShopEmpire3D.Assembly;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Core.Time;
using PCShopEmpire3D.Economy;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Orders;
using PCShopEmpire3D.Presentation.Interaction;
using PCShopEmpire3D.Save;

namespace PCShopEmpire3D.Tests.EditMode.Gameplay.Interaction
{
    public sealed class GarageSaveSlotTests
    {
        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "pse-garage-slot-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
        }

        [Test]
        public void PaidGarageResumesTwiceWithOneSaleAndTenUsableParts()
        {
            var slot = EmptySlot();
            var source = PaidGarage();
            Ok(slot.Write(source));
            for (int pass = 0; pass < 2; pass++)
            {
                var coldSlot = new GarageSaveSlot(_directory);
                var read = coldSlot.Read();
                Assert.That(read.IsSuccess, Is.True, read.IsFailure ? read.Error.Code : string.Empty);
                var session = read.Value;
                Assert.That(session.Inventory, Is.Not.SameAs(source.Inventory));
                Assert.That(session.Order.Id, Is.EqualTo(source.Order.Id));
                Assert.That(session.Order.DeliveryId, Is.EqualTo(source.Order.DeliveryId));
                Assert.That(session.Order.AcceptedAt, Is.EqualTo(source.Order.AcceptedAt));
                Assert.That(session.Order.Status, Is.EqualTo(PurchaseOrderStatus.Accepted));
                Assert.That(session.TryGetPrototypeCustomerVisit(out var visit), Is.True);
                Assert.That(visit.State, Is.EqualTo(CustomerVisitState.Exited));
                Assert.That(visit.ExitReason, Is.EqualTo(CustomerVisitExitReason.Fulfilled));
                Assert.That(session.TryGetPrototypeCustomerBuyAction(out _), Is.True);
                Assert.That(session.TryGetPrototypeCheckoutSettlement(out var receipt), Is.True);
                Assert.That(session.TryGetItem(out _), Is.False);
                Assert.That(session.Inventory.SerializedItemCount, Is.EqualTo(10));
                Assert.That(session.Inventory.ReservationCount, Is.Zero);
                Assert.That(session.Inventory.Revision, Is.EqualTo(source.Inventory.Revision));
                Assert.That(session.Inventory.CaptureSnapshot().Value.CopyBytes(),
                    Is.EqualTo(source.Inventory.CaptureSnapshot().Value.CopyBytes()));
                Assert.That(session.RetailBaskets.Count, Is.Zero);
                Assert.That(session.CustomerVisits.Revision, Is.EqualTo(source.CustomerVisits.Revision));
                Ok(session.SettlePrototypeCashCheckout());
                Assert.That(session.CheckoutSettlements.GetAccountDelta(
                    EconomyAccountKind.Cash, receipt.Currency).Value,
                    Is.EqualTo(GarageStockFlowSession.PrototypePriceMinorUnits));
                Assert.That(session.CheckoutSettlements.TransactionCount, Is.EqualTo(1));
                Assert.That(session.CheckoutSettlements.Revision, Is.EqualTo(source.CheckoutSettlements.Revision));
                Assert.That(session.TransferItem(session.HandsContainerId).IsFailure, Is.True);
                Assert.That(session.TryGetGraphicsCardAssemblyItem(out var remaining), Is.True);
                Assert.That(remaining.Id, Is.Not.EqualTo(session.ItemId));
                Assert.That(remaining.ProductId, Is.EqualTo(session.ProductId));
                Ok(session.Inventory.TransferSerializedItem(remaining.Id, session.HandsContainerId));
                Assert.That(session.TryGetGraphicsCardAssemblyItem(out var moved), Is.True);
                Assert.That(moved.ContainerId, Is.EqualTo(session.HandsContainerId));
                Assert.That(coldSlot.Write(session).IsFailure, Is.True);
                Ok(session.ValidateInvariants());
            }
        }

        [Test]
        public void UnfinishedSaleAndStaleWritersCannotOverwriteTheGoodFile()
        {
            var slot = EmptySlot();
            Assert.That(slot.Write(GarageStockFlowSession.CreateArrived(true)).IsFailure, Is.True);
            var paid = PaidGarage(false);
            Assert.That(slot.Write(paid).IsFailure, Is.True);
            Assert.That(Directory.Exists(_directory), Is.False);
            Ok(paid.MarkPrototypeCustomerExitArrival(Time(16)));
            Ok(slot.Write(paid));
            var other = new GarageSaveSlot(_directory);
            var prior = other.Read().Value;
            Ok(slot.Write(paid));
            Assert.That(other.Write(prior).Error, Is.EqualTo(SaveFailures.Conflict));
            Assert.That(other.CanWrite, Is.False);
            Assert.That(ReadRaw().Revision.Sequence, Is.EqualTo(2));
        }

        [Test]
        public void CorruptPrimaryRecoversPreviousWithoutOverwritingEitherFile()
        {
            var slot = EmptySlot();
            var paid = PaidGarage();
            Ok(slot.Write(paid));
            Ok(slot.Write(paid));
            string path = Directory.GetFiles(_directory, "*.pse-save").Single();
            File.WriteAllBytes(path, new byte[] { 1, 2, 3 });
            var after = new GarageSaveSlot(_directory);
            var loaded = after.Read();
            Assert.That(loaded.IsSuccess && after.Recovered, Is.True);
            Assert.That(after.Write(loaded.Value).IsFailure, Is.True);
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(new byte[] { 1, 2, 3 }));
            Assert.That(ReadRaw().Revision.Sequence, Is.EqualTo(1));
        }

        [Test]
        public void EveryBrokenSectionIsRejectedBeforeReplacingTheLiveGarage()
        {
            var live = PaidGarage();
            var good = live.CapturePaidGarage(1).Value;
            var original = live.Inventory.CaptureSnapshot().Value.CopyBytes();
            foreach (var broken in good.Sections)
            {
                var parts = good.Sections.Select(part => part != broken ? part :
                    new SaveSection(part.Schema.Id, part.Schema.Version, new byte[] { 1 })).ToArray();
                var other = new SaveSnapshot(good.SlotId, Guid.NewGuid(), 1, good.SchemaVersion,
                    good.BuildFingerprint, good.CatalogFingerprint, parts);
                Assert.That(GarageStockFlowSession.RestorePaidGarage(other).IsFailure, Is.True, broken.Schema.Id);
            }
            Assert.That(live.Inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(original));
            Assert.That(live.CheckoutSettlements.TransactionCount, Is.EqualTo(1));
            Ok(live.ValidateInvariants());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SeatedBoardSurvivesTwoReadsWithOneSaleAndCanBeRemoved(bool secured)
        {
            var slot = EmptySlot();
            var source = PaidGarage();
            Ok(slot.Write(source));
            Ok(source.PickupLooseMotherboardToHands());
            Assert.That(slot.Write(source).IsFailure, Is.True);
            Assert.That(source.AttachMotherboard(Attach).IsSuccess, Is.True);
            if (secured) Assert.That(source.SecureMotherboardFastener(Secure, Attach, 1).IsSuccess, Is.True);
            Ok(slot.Write(source));
            Assert.That(ReadRaw().Revision.Sequence, Is.EqualTo(2));
            for (int pass = 0; pass < 2; pass++)
            {
                var reopened = new GarageSaveSlot(_directory);
                var session = reopened.Read().Value;
                var bench = session.AssemblyBuild;
                Assert.That(bench.MotherboardSeatState, Is.EqualTo(secured
                    ? AssemblySeatState.SeatedSecured : AssemblySeatState.SeatedUnsecured));
                Assert.That(bench.MotherboardItemId, Is.EqualTo(source.MotherboardItemId));
                Assert.That(session.TryGetMotherboardItem(out var board), Is.True);
                Assert.That(board.ContainerId, Is.EqualTo(session.WorkbenchContainerId));
                Assert.That(session.Inventory.SerializedItemCount, Is.EqualTo(10));
                Assert.That(session.Inventory.GetTotalQuantity(session.MotherboardProductId).Value, Is.EqualTo(1));
                Assert.That(session.Inventory.CaptureSnapshot().Value.CopyBytes(),
                    Is.EqualTo(source.Inventory.CaptureSnapshot().Value.CopyBytes()));
                Assert.That(bench.CaptureMotherboardHistory().Value,
                    Is.EqualTo(source.AssemblyBuild.CaptureMotherboardHistory().Value));
                Ok(session.SettlePrototypeCashCheckout());
                Assert.That(session.CheckoutSettlements.TransactionCount, Is.EqualTo(1));
                if (secured)
                {
                    Assert.That(session.DetachMotherboard(Detach).IsFailure, Is.True);
                    Assert.That(session.SecureMotherboardFastener(Secure, Attach, 1).IsSuccess, Is.True);
                    Assert.That(bench.Revision, Is.EqualTo(2));
                    Assert.That(session.UnsecureMotherboardFastener(Loosen, Attach, Secure, 2).IsSuccess, Is.True);
                }
                Assert.That(session.DetachMotherboard(Detach).IsSuccess, Is.True);
                Assert.That(bench.ReceiptCount, Is.EqualTo(secured ? 4 : 2));
                Assert.That(session.TryGetMotherboardItem(out var held), Is.True);
                Assert.That(held.Id, Is.EqualTo(board.Id));
                Assert.That(held.ContainerId, Is.EqualTo(session.HandsContainerId));
                Assert.That(reopened.Write(session).IsFailure, Is.True);
                Ok(session.ValidateInvariants());
            }
            Assert.That(ReadRaw().Revision.Sequence, Is.EqualTo(2));
        }

        [Test]
        public void FirstSaleV1LoadsWithoutRewritingAndUpgradesOnlyOnExplicitSave()
        {
            var paid = PaidGarage();
            var legacy = WithAssembly(paid.CapturePaidGarage(1).Value, 1,
                paid.AssemblyBuild.CaptureMotherboardSnapshot().Value);
            var prior = new SaveContract(1, legacy.BuildFingerprint, legacy.CatalogFingerprint,
                legacy.Sections.Select(part => part.Schema).ToArray());
            Assert.That(new AtomicSaveStore(_directory, prior).Write(legacy, default).IsSuccess, Is.True);
            string file = Directory.GetFiles(_directory, "*.pse-save").Single();
            var original = File.ReadAllBytes(file);
            var slot = new GarageSaveSlot(_directory);
            var loaded = slot.Read().Value;
            Assert.That(loaded.AssemblyBuild.Revision, Is.Zero);
            Assert.That(File.ReadAllBytes(file), Is.EqualTo(original));
            Assert.That(GarageStockFlowSession.GarageContract.Validate(legacy).IsFailure, Is.True);
            Ok(loaded.PickupLooseMotherboardToHands());
            Assert.That(loaded.AttachMotherboard(Attach).IsSuccess, Is.True);
            Ok(slot.Write(loaded));
            Assert.That(AssemblySection(ReadRaw().Snapshot).Schema.Version, Is.EqualTo(6));
            Assert.That(File.ReadAllBytes(file + ".previous"), Is.EqualTo(original));
            Assert.That(new GarageSaveSlot(_directory).Read().Value.AssemblyBuild.Revision, Is.EqualTo(1));
        }

        [Test]
        public void RejectsWrongStockMissingHistoryAndMalformedAssemblyFrames()
        {
            var paid = PaidGarage();
            var empty = paid.CapturePaidGarage(1).Value;
            Ok(paid.PickupLooseMotherboardToHands());
            Assert.That(paid.AttachMotherboard(Attach).IsSuccess, Is.True);
            var seated = paid.CapturePaidGarage(1).Value;
            var bytes = BoardFrame(paid);
            Assert.That(GarageStockFlowSession.RestorePaidGarage(WithAssembly(empty, 2, bytes)).IsFailure, Is.True);
            Assert.That(GarageStockFlowSession.RestorePaidGarage(WithAssembly(seated, 2,
                BoardFrame(PaidGarage()))).IsFailure, Is.True);
            var state = paid.AssemblyBuild.CaptureMotherboardSnapshot().Value;
            Assert.That(GarageStockFlowSession.RestorePaidGarage(WithAssembly(seated, 1, state)).IsFailure, Is.True);
            foreach (var broken in new[] {
                new byte[3], new byte[5], new byte[] { 255, 255, 255, 127, 1 },
                bytes.Take(sizeof(int) + state.Length).ToArray(),
                bytes.Take(bytes.Length - 1).ToArray(), bytes.Concat(new byte[] { 0 }).ToArray() })
                Assert.That(GarageStockFlowSession.RestorePaidGarage(WithAssembly(seated, 2, broken)).IsFailure,
                    Is.True, "Payload length " + broken.Length);
            Assert.That(paid.SecureMotherboardFastener(Secure, Attach, 1).IsSuccess, Is.True);
            var secured = paid.CapturePaidGarage(1).Value;
            var mixed = bytes.Take(sizeof(int) + state.Length)
                .Concat(paid.AssemblyBuild.CaptureMotherboardHistory().Value).ToArray();
            Assert.That(GarageStockFlowSession.RestorePaidGarage(WithAssembly(secured, 2, mixed)).IsFailure, Is.True);
        }

        private static byte[] BoardFrame(GarageStockFlowSession session)
        {
            var board = session.AssemblyBuild.CaptureMotherboardSnapshot().Value;
            var size = new byte[sizeof(int)];
            BinaryPrimitives.WriteInt32LittleEndian(size, board.Length);
            return size.Concat(board).Concat(session.AssemblyBuild.CaptureMotherboardHistory().Value).ToArray();
        }

        private static GarageStockFlowSession SecuredBoard()
        {
            var paid = PaidGarage();
            Ok(paid.PickupLooseMotherboardToHands());
            Assert.That(paid.AttachMotherboard(Attach).IsSuccess, Is.True);
            Assert.That(paid.SecureMotherboardFastener(Secure, Attach, 1).IsSuccess, Is.True);
            return paid;
        }

        [Test]
        public void ReadCompatibilityIsConsecutiveAndLimitedToOneSection()
        {
            var paid = PaidGarage().CapturePaidGarage(1).Value;
            var schemas = new[] { new SaveSectionSchema("assembly", 3), new SaveSectionSchema("stock", 2) };
            var board = new SaveSectionSchema("assembly", 2);
            var first = new SaveSectionSchema("assembly", 1);
            var stock = new SaveSectionSchema("stock", 1);
            SaveContract Contract(SaveSectionSchema previous, params SaveSectionSchema[] earlier) =>
                new SaveContract(1, paid.BuildFingerprint, paid.CatalogFingerprint, schemas, previous, earlier);
            Assert.Throws<ArgumentException>(() => Contract(null, first));
            Assert.Throws<ArgumentException>(() => Contract(first));
            Assert.Throws<ArgumentException>(() => Contract(board, board));
            Assert.Throws<ArgumentException>(() => Contract(board, stock));
            var changed = new SaveSnapshot(paid.SlotId, Guid.NewGuid(), 1, paid.SchemaVersion,
                paid.BuildFingerprint, paid.CatalogFingerprint, new[]
                {
                    new SaveSection("assembly", 2, new byte[] { 1 }),
                    new SaveSection("stock", 1, new byte[] { 1 })
                });
            Assert.That(Contract(board, first).ValidateForRead(changed).IsFailure, Is.True);
        }

        [Test]
        public void SecuredV2StaysByteIdenticalUntilExplicitUpgradeWithProcessor()
        {
            var paid = SecuredBoard();
            var legacy = WithAssembly(paid.CapturePaidGarage(1).Value, 2, BoardFrame(paid));
            var prior = new SaveContract(1, legacy.BuildFingerprint, legacy.CatalogFingerprint,
                legacy.Sections.Select(part => part.Schema).ToArray());
            Assert.That(new AtomicSaveStore(_directory, prior).Write(legacy, default).IsSuccess, Is.True);
            string file = Directory.GetFiles(_directory, "*.pse-save").Single();
            var original = File.ReadAllBytes(file);
            var slot = new GarageSaveSlot(_directory);
            var loaded = slot.Read().Value;
            Assert.That(loaded.AssemblyBuild.ProcessorSocketState, Is.EqualTo(ProcessorSocketState.EmptyOpen));
            Assert.That(loaded.AssemblyBuild.CaptureMotherboardHistory().Value,
                Is.EqualTo(paid.AssemblyBuild.CaptureMotherboardHistory().Value));
            Assert.That(File.ReadAllBytes(file), Is.EqualTo(original));
            Assert.That(GarageStockFlowSession.GarageContract.Validate(legacy).IsFailure, Is.True);
            Ok(loaded.PickupLooseProcessorToHands());
            Assert.That(slot.Write(loaded).IsFailure, Is.True);
            Assert.That(File.ReadAllBytes(file), Is.EqualTo(original));
            Assert.That(loaded.SeatProcessor(Seat, Attach, Secure, 2).IsSuccess, Is.True);
            Ok(slot.Write(loaded));
            Assert.That(AssemblySection(ReadRaw().Snapshot).Schema.Version, Is.EqualTo(6));
            Assert.That(File.ReadAllBytes(file + ".previous"), Is.EqualTo(original));
            Assert.That(new GarageSaveSlot(_directory).Read().Value.AssemblyBuild.ProcessorItemId,
                Is.EqualTo(paid.ProcessorItemId));
        }

        [Test]
        public void SocketAndLeverResumeAcrossFastenerChangesRemovalAndReplay()
        {
            var slot = EmptySlot();
            var paid = SecuredBoard();
            Ok(slot.Write(paid));
            var original = AssemblySection(ReadRaw().Snapshot).CopyPayload();
            Ok(paid.PickupLooseProcessorToHands());
            Assert.That(slot.Write(paid).IsFailure, Is.True);
            Assert.That(paid.SeatProcessor(Seat, Attach, Secure, 2).IsSuccess, Is.True);
            void RoundTrip(ProcessorSocketState expected)
            {
                var history = paid.AssemblyBuild.CaptureProcessorAssemblyHistory().Value;
                var stock = paid.Inventory.CaptureSnapshot().Value.CopyBytes();
                Ok(slot.Write(paid));
                for (int i = 0; i < 2; i++)
                {
                    slot = new GarageSaveSlot(_directory);
                    paid = slot.Read().Value;
                    Assert.That(paid.AssemblyBuild.ProcessorSocketState, Is.EqualTo(expected));
                    Assert.That(paid.AssemblyBuild.CaptureProcessorAssemblyHistory().Value, Is.EqualTo(history));
                    Assert.That(paid.Inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(stock));
                    Assert.That(paid.TryGetProcessorItem(out var item), Is.True);
                    Assert.That(item.ContainerId, Is.EqualTo(expected == ProcessorSocketState.EmptyOpen
                        ? paid.WorldFloorContainerId : paid.ProcessorSocketContainerId));
                    Assert.That(paid.Inventory.SerializedItemCount, Is.EqualTo(10));
                    Ok(paid.SettlePrototypeCashCheckout());
                    Assert.That(paid.CheckoutSettlements.TransactionCount, Is.EqualTo(1));
                    Ok(paid.ValidateInvariants());
                }
            }

            RoundTrip(ProcessorSocketState.ProcessorSeatedOpen);
            long revision = paid.Inventory.Revision;
            Assert.That(paid.SeatProcessor(Seat, Attach, Secure, 2).IsSuccess, Is.True);
            Assert.That(paid.Inventory.Revision, Is.EqualTo(revision));
            Assert.That(paid.AssemblyBuild.ReceiptCount, Is.EqualTo(3));
            Assert.That(paid.CloseProcessorRetention(Close, Seat, 3).IsSuccess, Is.True);
            RoundTrip(ProcessorSocketState.ProcessorRetained);
            Assert.That(paid.RemoveProcessor(Operation("blocked"), Seat, 4).IsFailure, Is.True);
            Assert.That(paid.UnsecureMotherboardFastener(Loosen, Attach, Secure, 4).IsSuccess, Is.True);
            RoundTrip(ProcessorSocketState.ProcessorRetained);
            Assert.That(paid.OpenProcessorRetention(Operation("open"), Seat, Close, 5).IsSuccess, Is.True);
            RoundTrip(ProcessorSocketState.ProcessorSeatedOpen);
            Assert.That(paid.RemoveProcessor(Operation("remove"), Seat, 6).IsSuccess, Is.True);
            Assert.That(slot.Write(paid).IsFailure, Is.True);
            Ok(paid.DropHeldProcessorToWorld());
            RoundTrip(ProcessorSocketState.EmptyOpen);
            Assert.That(paid.AssemblyBuild.ReceiptCount, Is.EqualTo(7));
            var stale = WithAssembly(ReadRaw().Snapshot, 6, original);
            Assert.That(GarageStockFlowSession.RestorePaidGarage(stale).IsFailure, Is.True);
        }

        private static byte[] SocketFrame(GarageStockFlowSession paid)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(paid.Inventory.Revision);
            var bench = paid.AssemblyBuild;
            foreach (var projection in new[] { bench.CaptureMotherboardSnapshot().Value,
                         bench.CaptureProcessorSocketSnapshot().Value })
            {
                writer.Write(projection.Length);
                writer.Write(projection);
            }
            writer.Write(bench.CaptureProcessorAssemblyHistory().Value);
            return stream.ToArray();
        }

        [Test]
        public void RetainedV3DoesNotUpgradeUntilTheFirstExplicitMemorySave()
        {
            var paid = SecuredBoard();
            Ok(paid.PickupLooseProcessorToHands());
            Assert.That(paid.SeatProcessor(Seat, Attach, Secure, 2).IsSuccess, Is.True);
            Assert.That(paid.CloseProcessorRetention(Close, Seat, 3).IsSuccess, Is.True);
            var legacy = WithAssembly(paid.CapturePaidGarage(1).Value, 3, SocketFrame(paid));
            var prior = new SaveContract(1, legacy.BuildFingerprint, legacy.CatalogFingerprint,
                legacy.Sections.Select(part => part.Schema).ToArray());
            Assert.That(new AtomicSaveStore(_directory, prior).Write(legacy, default).IsSuccess, Is.True);
            string file = Directory.GetFiles(_directory, "*.pse-save").Single();
            var original = File.ReadAllBytes(file);
            var slot = new GarageSaveSlot(_directory);
            var loaded = slot.Read().Value;
            Assert.That(loaded.AssemblyBuild.MemorySlotState, Is.EqualTo(MemorySlotState.EmptyOpen));
            Assert.That(SocketFrame(loaded), Is.EqualTo(SocketFrame(paid)));
            Assert.That(File.ReadAllBytes(file), Is.EqualTo(original));
            Assert.That(GarageStockFlowSession.GarageContract.Validate(legacy).IsFailure, Is.True);
            Ok(loaded.PickupLooseMemoryToHands());
            Assert.That(slot.Write(loaded).IsFailure, Is.True);
            Assert.That(File.ReadAllBytes(file), Is.EqualTo(original));
            Assert.That(loaded.SeatMemoryModule(Operation("ram"), DimmKeyOrientation.NotchAligned,
                Attach, Secure, 4).IsSuccess, Is.True);
            Ok(slot.Write(loaded));
            Assert.That(AssemblySection(ReadRaw().Snapshot).Schema.Version, Is.EqualTo(6));
            Assert.That(File.ReadAllBytes(file + ".previous"), Is.EqualTo(original));
            var resumed = new GarageSaveSlot(_directory).Read().Value;
            Assert.That(resumed.AssemblyBuild.ProcessorSocketState, Is.EqualTo(ProcessorSocketState.ProcessorRetained));
            Assert.That(resumed.AssemblyBuild.MemoryItemId, Is.EqualTo(paid.MemoryItemId));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MemoryResumesWithBothLatchesAndCanBeRemovedAndReinstalled(bool withProcessor)
        {
            var slot = EmptySlot();
            var paid = SecuredBoard();
            if (withProcessor)
            {
                Ok(paid.PickupLooseProcessorToHands());
                Assert.That(paid.SeatProcessor(Seat, Attach, Secure, 2).IsSuccess, Is.True);
                Assert.That(paid.CloseProcessorRetention(Close, Seat, 3).IsSuccess, Is.True);
            }
            long start = paid.AssemblyBuild.Revision;
            var seat = Operation("ram");
            var close = Operation("latch");
            void RoundTrip(MemorySlotState expected)
            {
                var history = paid.AssemblyBuild.CaptureMemoryAssemblyHistory().Value;
                var stock = paid.Inventory.CaptureSnapshot().Value.CopyBytes();
                Ok(slot.Write(paid));
                for (int pass = 0; pass < 2; pass++)
                {
                    slot = new GarageSaveSlot(_directory);
                    paid = slot.Read().Value;
                    Assert.That(paid.AssemblyBuild.MemorySlotState, Is.EqualTo(expected));
                    Assert.That(paid.AssemblyBuild.ProcessorSocketState, Is.EqualTo(withProcessor
                        ? ProcessorSocketState.ProcessorRetained : ProcessorSocketState.EmptyOpen));
                    Assert.That(paid.AssemblyBuild.CaptureMemoryAssemblyHistory().Value, Is.EqualTo(history));
                    Assert.That(paid.Inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(stock));
                    Assert.That(paid.TryGetMemoryItem(out var item), Is.True);
                    Assert.That(item.Id, Is.EqualTo(paid.MemoryItemId));
                    Assert.That(item.ContainerId, Is.EqualTo(expected == MemorySlotState.EmptyOpen
                        ? paid.WorldFloorContainerId : paid.MemorySlotContainerId));
                    Assert.That(paid.Inventory.SerializedItemCount, Is.EqualTo(10));
                    Ok(paid.SettlePrototypeCashCheckout());
                    Assert.That(paid.CheckoutSettlements.TransactionCount, Is.EqualTo(1));
                    Ok(paid.ValidateInvariants());
                }
            }

            Ok(paid.PickupLooseMemoryToHands());
            long heldRevision = paid.Inventory.Revision;
            Assert.That(paid.SeatMemoryModule(seat, DimmKeyOrientation.Reversed, Attach, Secure, start)
                .IsFailure, Is.True);
            Assert.That(paid.Inventory.Revision, Is.EqualTo(heldRevision));
            Assert.That(paid.SeatMemoryModule(seat, DimmKeyOrientation.NotchAligned, Attach, Secure, start)
                .IsSuccess, Is.True);
            RoundTrip(MemorySlotState.MemoryModuleSeatedOpen);
            Assert.That(paid.SeatMemoryModule(seat, DimmKeyOrientation.NotchAligned, Attach, Secure, start)
                .IsSuccess, Is.True);
            Assert.That(paid.Inventory.Revision, Is.EqualTo(heldRevision + 1));
            Assert.That(paid.CloseMemoryRetention(close, seat, start + 1).IsSuccess, Is.True);
            RoundTrip(MemorySlotState.MemoryModuleRetained);
            Assert.That(paid.RemoveMemoryModule(Operation("blocked"), seat, start + 2).IsFailure, Is.True);
            Assert.That(paid.OpenMemoryRetention(Operation("open"), seat, close, start + 2).IsSuccess, Is.True);
            Assert.That(paid.RemoveMemoryModule(Operation("remove"), seat, start + 3).IsSuccess, Is.True);
            Assert.That(slot.Write(paid).IsFailure, Is.True);
            Ok(paid.DropHeldMemoryToWorld());
            RoundTrip(MemorySlotState.EmptyOpen);
            Ok(paid.PickupLooseMemoryToHands());
            Assert.That(paid.SeatMemoryModule(Operation("again"), DimmKeyOrientation.NotchAligned,
                Attach, Secure, start + 4).IsSuccess, Is.True);
            RoundTrip(MemorySlotState.MemoryModuleSeatedOpen);
        }

        private static byte[] MemoryFrame(GarageStockFlowSession paid)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(paid.Inventory.Revision);
            var bench = paid.AssemblyBuild;
            foreach (var projection in new[] { bench.CaptureMotherboardSnapshot().Value,
                         bench.CaptureProcessorSocketSnapshot().Value, bench.CaptureMemorySlotSnapshot().Value })
            {
                writer.Write(projection.Length);
                writer.Write(projection);
            }
            writer.Write(bench.CaptureMemoryAssemblyHistory().Value);
            return stream.ToArray();
        }

        [Test]
        public void MemoryFrameRejectsBadLengthStaleStockSplicedLatchesAndReversedSeatAfterRemoval()
        {
            var paid = SecuredBoard();
            var seat = Operation("ram");
            Ok(paid.PickupLooseMemoryToHands());
            Assert.That(paid.SeatMemoryModule(seat, DimmKeyOrientation.NotchAligned, Attach, Secure, 2)
                .IsSuccess, Is.True);
            var open = paid.CapturePaidGarage(1).Value;
            var bytes = MemoryFrame(paid);
            var history = paid.AssemblyBuild.CaptureMemoryAssemblyHistory().Value;
            int journal = bytes.Length - history.Length;
            int memory = journal - paid.AssemblyBuild.CaptureMemorySlotSnapshot().Value.Length - sizeof(int);
            void Reject(SaveSnapshot snapshot, byte[] payload) =>
                Assert.That(GarageStockFlowSession.RestorePaidGarage(WithAssembly(snapshot, 4, payload))
                    .IsFailure, Is.True);

            foreach (int length in new[] { -1, 0, int.MaxValue, bytes.Length - memory - sizeof(int) })
            {
                var copy = bytes.ToArray();
                BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(memory), length);
                Reject(open, copy);
            }
            Reject(open, bytes.Take(journal).ToArray());
            Reject(open, bytes.Concat(new byte[] { 1 }).ToArray());
            var stale = bytes.ToArray();
            BinaryPrimitives.WriteInt64LittleEndian(stale, paid.Inventory.Revision - 1);
            Reject(open, stale);
            var wrongVersion = bytes.ToArray();
            BinaryPrimitives.WriteInt32LittleEndian(wrongVersion.AsSpan(journal), 2);
            Reject(open, wrongVersion);
            Assert.That(paid.CloseMemoryRetention(Close, seat, 3).IsSuccess, Is.True);
            Reject(open, bytes.Take(journal).Concat(paid.AssemblyBuild.CaptureMemoryAssemblyHistory().Value).ToArray());
            Assert.That(paid.OpenMemoryRetention(Operation("open"), seat, Close, 4).IsSuccess, Is.True);
            Assert.That(paid.RemoveMemoryModule(Operation("remove"), seat, 5).IsSuccess, Is.True);
            Ok(paid.DropHeldMemoryToWorld());
            var removed = paid.CapturePaidGarage(1).Value;
            var forged = MemoryFrame(paid);
            int orientation = forged.Length - paid.AssemblyBuild.CaptureMemoryAssemblyHistory().Value.Length +
                              history.Length - sizeof(int);
            Assert.That(BinaryPrimitives.ReadInt32LittleEndian(forged.AsSpan(orientation)),
                Is.EqualTo((int)DimmKeyOrientation.NotchAligned));
            BinaryPrimitives.WriteInt32LittleEndian(forged.AsSpan(orientation), (int)DimmKeyOrientation.Reversed);
            Reject(removed, forged);
            Assert.That(GarageStockFlowSession.RestorePaidGarage(removed).IsSuccess, Is.True);
        }

        private static GarageStockFlowSession RetainedProcessorAndMemory()
        {
            var paid = SecuredBoard();
            Ok(paid.PickupLooseProcessorToHands());
            Assert.That(paid.SeatProcessor(Seat, Attach, Secure, 2).IsSuccess, Is.True);
            Assert.That(paid.CloseProcessorRetention(Close, Seat, 3).IsSuccess, Is.True);
            Ok(paid.PickupLooseMemoryToHands());
            var ram = Operation("ram");
            Assert.That(paid.SeatMemoryModule(ram, DimmKeyOrientation.NotchAligned, Attach, Secure, 4)
                .IsSuccess, Is.True);
            Assert.That(paid.CloseMemoryRetention(Operation("latches"), ram, 5).IsSuccess, Is.True);
            return paid;
        }

        [Test]
        public void RetainedV4StaysByteIdenticalUntilExplicitStorageSave()
        {
            var paid = RetainedProcessorAndMemory();
            var legacy = WithAssembly(paid.CapturePaidGarage(1).Value, 4, MemoryFrame(paid));
            var prior = new SaveContract(1, legacy.BuildFingerprint, legacy.CatalogFingerprint,
                legacy.Sections.Select(part => part.Schema).ToArray());
            Assert.That(new AtomicSaveStore(_directory, prior).Write(legacy, default).IsSuccess, Is.True);
            string file = Directory.GetFiles(_directory, "*.pse-save").Single();
            var original = File.ReadAllBytes(file);
            var slot = new GarageSaveSlot(_directory);
            var loaded = slot.Read().Value;
            Assert.That(loaded.AssemblyBuild.StorageSlotState, Is.EqualTo(StorageSlotState.EmptyOpen));
            Assert.That(MemoryFrame(loaded), Is.EqualTo(MemoryFrame(paid)));
            Assert.That(File.ReadAllBytes(file), Is.EqualTo(original));
            Assert.That(GarageStockFlowSession.GarageContract.Validate(legacy).IsFailure, Is.True);
            Ok(loaded.PickupLooseStorageToHands());
            Assert.That(slot.Write(loaded).IsFailure, Is.True);
            Assert.That(File.ReadAllBytes(file), Is.EqualTo(original));
            Assert.That(loaded.SeatStorageDevice(Operation("ssd"), M2KeyOrientation.KeyAligned, Attach, Secure, 6)
                .IsSuccess, Is.True);
            Ok(slot.Write(loaded));
            Assert.That(AssemblySection(ReadRaw().Snapshot).Schema.Version, Is.EqualTo(6));
            Assert.That(File.ReadAllBytes(file + ".previous"), Is.EqualTo(original));
            var resumed = new GarageSaveSlot(_directory).Read().Value;
            Assert.That(resumed.AssemblyBuild.ProcessorSocketState, Is.EqualTo(ProcessorSocketState.ProcessorRetained));
            Assert.That(resumed.AssemblyBuild.MemorySlotState, Is.EqualTo(MemorySlotState.MemoryModuleRetained));
            Assert.That(resumed.AssemblyBuild.StorageItemId, Is.EqualTo(paid.StorageItemId));
        }

        [Test]
        public void StorageResumesWithScrewRemovalAndReinstallationWithoutRepeatingPayment()
        {
            var slot = EmptySlot();
            var paid = SecuredBoard();
            var seat = Operation("storage");
            var screw = Operation("screw");
            void RoundTrip(StorageSlotState expected)
            {
                var history = paid.AssemblyBuild.CaptureStorageAssemblyHistory().Value;
                var stock = paid.Inventory.CaptureSnapshot().Value.CopyBytes();
                Ok(slot.Write(paid));
                for (int pass = 0; pass < 2; pass++)
                {
                    slot = new GarageSaveSlot(_directory);
                    paid = slot.Read().Value;
                    Assert.That(paid.AssemblyBuild.StorageSlotState, Is.EqualTo(expected));
                    Assert.That(paid.AssemblyBuild.CaptureStorageAssemblyHistory().Value, Is.EqualTo(history));
                    Assert.That(paid.Inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(stock));
                    Assert.That(paid.TryGetStorageItem(out var item), Is.True);
                    Assert.That(item.Id, Is.EqualTo(paid.StorageItemId));
                    Assert.That(item.ContainerId, Is.EqualTo(expected == StorageSlotState.EmptyOpen
                        ? paid.WorldFloorContainerId : paid.StorageSlotContainerId));
                    Assert.That(paid.Inventory.SerializedItemCount, Is.EqualTo(10));
                    Ok(paid.SettlePrototypeCashCheckout());
                    Assert.That(paid.CheckoutSettlements.TransactionCount, Is.EqualTo(1));
                    Ok(paid.ValidateInvariants());
                }
            }

            Ok(paid.PickupLooseStorageToHands());
            Assert.That(paid.SeatStorageDevice(seat, M2KeyOrientation.KeyAligned, Attach, Secure, 2)
                .IsSuccess, Is.True);
            RoundTrip(StorageSlotState.StorageDeviceSeatedUnsecured);
            Assert.That(paid.SecureStorageDevice(screw, seat, 3).IsSuccess, Is.True);
            RoundTrip(StorageSlotState.StorageDeviceSecured);
            Assert.That(paid.SecureStorageDevice(screw, seat, 3).IsSuccess, Is.True);
            Assert.That(paid.RemoveStorageDevice(Operation("blocked"), seat, 4).IsFailure, Is.True);
            Assert.That(paid.UnsecureStorageDevice(Operation("loosen-ssd"), seat, screw, 4).IsSuccess, Is.True);
            RoundTrip(StorageSlotState.StorageDeviceSeatedUnsecured);
            Assert.That(paid.RemoveStorageDevice(Operation("remove"), seat, 5).IsSuccess, Is.True);
            Assert.That(slot.Write(paid).IsFailure, Is.True);
            Ok(paid.DropHeldStorageToWorld());
            RoundTrip(StorageSlotState.EmptyOpen);
            Ok(paid.PickupLooseStorageToHands());
            Assert.That(paid.SeatStorageDevice(Operation("again"), M2KeyOrientation.KeyAligned, Attach, Secure, 6)
                .IsSuccess, Is.True);
            RoundTrip(StorageSlotState.StorageDeviceSeatedUnsecured);
        }

        [Test]
        public void StorageFrameRejectsSplicedHistoryBadLengthAndOldStock()
        {
            var paid = SecuredBoard();
            var seat = Operation("ssd");
            Ok(paid.PickupLooseStorageToHands());
            Assert.That(paid.SeatStorageDevice(seat, M2KeyOrientation.KeyAligned, Attach, Secure, 2)
                .IsSuccess, Is.True);
            var open = paid.CapturePaidGarage(1).Value;
            var bytes = StorageFrame(paid);
            Assert.That(GarageStockFlowSession.RestorePaidGarage(WithAssembly(open, 5, bytes)).IsSuccess, Is.True);
            int journal = bytes.Length - paid.AssemblyBuild.CaptureStorageAssemblyHistory().Value.Length;
            int storage = journal - paid.AssemblyBuild.CaptureStorageSlotSnapshot().Value.Length - sizeof(int);
            void Reject(byte[] payload, int version = 5) =>
                Assert.That(GarageStockFlowSession.RestorePaidGarage(WithAssembly(open, version, payload))
                    .IsFailure, Is.True);
            Reject(bytes, 4);
            foreach (int length in new[] { -1, 0, int.MaxValue, bytes.Length - storage - sizeof(int) })
            {
                var copy = bytes.ToArray();
                BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(storage), length);
                Reject(copy);
            }
            Reject(bytes.Take(journal).ToArray());
            Reject(bytes.Concat(new byte[] { 1 }).ToArray());
            var stale = bytes.ToArray();
            BinaryPrimitives.WriteInt64LittleEndian(stale, paid.Inventory.Revision - 1);
            Reject(stale);
            var previous = bytes.ToArray();
            BinaryPrimitives.WriteInt32LittleEndian(previous.AsSpan(journal), AssemblyBuildAuthority.MemoryHistoryVersion);
            Reject(previous);
            Assert.That(paid.SecureStorageDevice(Operation("screw"), seat, 3).IsSuccess, Is.True);
            Reject(bytes.Take(journal).Concat(paid.AssemblyBuild.CaptureStorageAssemblyHistory().Value).ToArray());
            Assert.That(GarageStockFlowSession.RestorePaidGarage(open).IsSuccess, Is.True);
        }

        private static byte[] StorageFrame(GarageStockFlowSession paid)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(paid.Inventory.Revision);
            var bench = paid.AssemblyBuild;
            foreach (var projection in new[] { bench.CaptureMotherboardSnapshot().Value,
                         bench.CaptureProcessorSocketSnapshot().Value, bench.CaptureMemorySlotSnapshot().Value,
                         bench.CaptureStorageSlotSnapshot().Value })
            {
                writer.Write(projection.Length);
                writer.Write(projection);
            }
            writer.Write(bench.CaptureStorageAssemblyHistory().Value);
            return stream.ToArray();
        }

        [Test]
        public void SecuredV5RemainsByteIdenticalUntilExplicitCoolerSave()
        {
            var paid = RetainedProcessorAndMemory();
            var storage = Operation("storage");
            Ok(paid.PickupLooseStorageToHands());
            Assert.That(paid.SeatStorageDevice(storage, M2KeyOrientation.KeyAligned, Attach, Secure, 6)
                .IsSuccess, Is.True);
            Assert.That(paid.SecureStorageDevice(Operation("screw"), storage, 7).IsSuccess, Is.True);
            var legacy = WithAssembly(paid.CapturePaidGarage(1).Value, 5, StorageFrame(paid));
            var prior = new SaveContract(1, legacy.BuildFingerprint, legacy.CatalogFingerprint,
                legacy.Sections.Select(part => part.Schema).ToArray());
            Assert.That(new AtomicSaveStore(_directory, prior).Write(legacy, default).IsSuccess, Is.True);
            var file = Directory.GetFiles(_directory, "*.pse-save").Single();
            var initial = File.ReadAllBytes(file);
            var slot = new GarageSaveSlot(_directory);
            var loaded = slot.Read().Value;
            Assert.That(StorageFrame(loaded), Is.EqualTo(StorageFrame(paid)));
            Assert.That(File.ReadAllBytes(file), Is.EqualTo(initial));
            Assert.That(GarageStockFlowSession.GarageContract.Validate(legacy).IsFailure, Is.True);
            Ok(loaded.PickupLooseProcessorCoolerToHands());
            Assert.That(loaded.SeatProcessorCooler(Operation("cooler"), ProcessorCoolerMountOrientation.Primary,
                Attach, Secure, Seat, Close, 8).IsSuccess, Is.True);
            Ok(slot.Write(loaded));
            Assert.That(AssemblySection(ReadRaw().Snapshot).Schema.Version, Is.EqualTo(6));
            Assert.That(File.ReadAllBytes(file + ".previous"), Is.EqualTo(initial));
            var resumed = new GarageSaveSlot(_directory).Read().Value;
            Assert.That(resumed.AssemblyBuild.ProcessorCoolerItemId, Is.EqualTo(paid.ProcessorCoolerItemId));
            Assert.That(resumed.AssemblyBuild.StorageSlotState, Is.EqualTo(StorageSlotState.StorageDeviceSecured));
            Assert.That(resumed.AssemblyBuild.MemorySlotState, Is.EqualTo(MemorySlotState.MemoryModuleRetained));
        }

        [Test]
        public void CoolerFrameRejectsWrongFlagsSplicedPasteAndInvalidTopology()
        {
            var paid = RetainedProcessorAndMemory();
            void RejectFlag(bool spent)
            {
                var snapshot = paid.CapturePaidGarage(1).Value;
                var stock = snapshot.Sections.Single(x => x.Schema.Id == "stock");
                var data = stock.CopyPayload();
                // Locate the exact starter item and skip its three IDs, condition, currency and cost.
                var id = System.Text.Encoding.ASCII.GetBytes(paid.ProcessorCoolerItemId.Value);
                int start = data.AsSpan().IndexOf(id);
                Assert.That(start, Is.GreaterThanOrEqualTo(sizeof(int)));
                int offset = start + id.Length;
                void SkipText() => offset += sizeof(int) + BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(offset));
                SkipText();
                SkipText();
                offset += sizeof(int);
                SkipText();
                offset += sizeof(long);
                int flag = (int)InventorySerializedItemStateFlags.PreAppliedConsumableConsumed;
                Assert.That(BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(offset)), Is.EqualTo(spent ? flag : 0));
                BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(offset), spent ? 0 : flag);
                var forged = new SaveSnapshot(snapshot.SlotId, Guid.NewGuid(), 1, snapshot.SchemaVersion,
                    snapshot.BuildFingerprint, snapshot.CatalogFingerprint, snapshot.Sections.Select(x =>
                        x.Schema.Id == "stock" ? new SaveSection("stock", x.Schema.Version, data) : x).ToArray());
                Assert.That(GarageStockFlowSession.RestorePaidGarage(forged).IsFailure, Is.True);
                Assert.That(GarageStockFlowSession.RestorePaidGarage(snapshot).IsSuccess, Is.True);
            }

            RejectFlag(false);
            Ok(paid.PickupLooseProcessorCoolerToHands());
            var seat = Operation("cooler");
            Assert.That(paid.SeatProcessorCooler(seat, ProcessorCoolerMountOrientation.Primary,
                Attach, Secure, Seat, Close, 6).IsSuccess, Is.True);
            RejectFlag(true);
            Assert.That(paid.RemoveProcessorCooler(Operation("remove"), seat, 7).IsSuccess, Is.True);
            Ok(paid.DropHeldProcessorCoolerToWorld());
            RejectFlag(true);
            var removed = paid.CapturePaidGarage(1).Value;
            var bytes = AssemblySection(removed).CopyPayload();
            int journal = bytes.Length - paid.AssemblyBuild.CaptureProcessorCoolerAssemblyHistory().Value.Length;
            int cooler = journal - paid.AssemblyBuild.CaptureProcessorCoolerSlotSnapshot().Value.Length - sizeof(int);
            void Reject(byte[] data, int version = 6) =>
                Assert.That(GarageStockFlowSession.RestorePaidGarage(WithAssembly(removed, version, data))
                    .IsFailure, Is.True);
            Reject(bytes, 5);
            Reject(bytes.Take(journal).ToArray());
            Reject(bytes.Concat(new byte[] { 1 }).ToArray());
            foreach (int length in new[] { -1, 0, int.MaxValue, bytes.Length - cooler - sizeof(int) })
            {
                var copy = bytes.ToArray();
                BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(cooler), length);
                Reject(copy);
            }
            var invalid = bytes.ToArray();
            BinaryPrimitives.WriteInt32LittleEndian(invalid.AsSpan(journal), AssemblyBuildAuthority.StorageHistoryVersion);
            Reject(invalid);
            foreach (int fromEnd in new[] { 4, 8, 12 })
            {
                var copy = bytes.ToArray();
                BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(copy.Length - fromEnd), 999);
                Reject(copy);
            }
            Assert.That(GarageStockFlowSession.RestorePaidGarage(removed).IsSuccess, Is.True);
        }

        [Test]
        public void GraphicsCardHistoryCannotOverwriteLastCoolerSaveEvenAfterRemoval()
        {
            var slot = EmptySlot();
            var paid = RetainedProcessorAndMemory();
            Ok(paid.PickupLooseProcessorCoolerToHands());
            var fan = Operation("fan");
            Assert.That(paid.SeatProcessorCooler(fan, ProcessorCoolerMountOrientation.Primary,
                Attach, Secure, Seat, Close, 6).IsSuccess, Is.True);
            Assert.That(paid.RetainProcessorCooler(Operation("lock"), fan, 7).IsSuccess, Is.True);
            Ok(slot.Write(paid));
            var original = ReadRaw().Revision.ContentHash;
            var card = Operation("gpu");
            Ok(paid.PickupLooseGraphicsCardToHands());
            Assert.That(paid.SeatGraphicsCard(card, GraphicsCardMountOrientation.Primary,
                Attach, Secure, 8).IsSuccess, Is.True);
            Assert.That(slot.Write(paid).IsFailure, Is.True);
            Assert.That(paid.RemoveGraphicsCard(Operation("remove"), card, 9).IsSuccess, Is.True);
            Ok(paid.DropHeldGraphicsCardToWorld());
            Assert.That(slot.Write(paid).IsFailure, Is.True);
            Assert.That(ReadRaw().Revision.ContentHash, Is.EqualTo(original));
        }

        [Test]
        public void CoolerRetainsOriginalOrientationAndSingleUsePasteAcrossRepeatedLoads()
        {
            var slot = EmptySlot();
            var paid = RetainedProcessorAndMemory();
            var cooler = Operation("cooler");
            var lockId = Operation("bracket");
            Ok(slot.Write(paid));
            var original = ReadRaw().Revision.ContentHash;
            Ok(paid.PickupLooseProcessorCoolerToHands());
            Assert.That(slot.Write(paid).IsFailure, Is.True);
            Assert.That(ReadRaw().Revision.ContentHash, Is.EqualTo(original));
            Assert.That(paid.SeatProcessorCooler(cooler, ProcessorCoolerMountOrientation.Rotated180,
                Attach, Secure, Seat, Close, 6).IsSuccess, Is.True);

            void RoundTrip(ProcessorCoolerSlotState state)
            {
                bool removed = state == ProcessorCoolerSlotState.EmptyOpen;
                var before = paid.Inventory.CaptureSnapshot().Value.CopyBytes();
                long revision = paid.AssemblyBuild.Revision;
                Ok(slot.Write(paid));
                for (int i = 0; i < 2; i++)
                {
                    slot = new GarageSaveSlot(_directory);
                    var read = slot.Read();
                    Assert.That(read.IsSuccess, Is.True);
                    paid = read.Value;
                    var bench = paid.AssemblyBuild;
                    Assert.That(bench.Revision, Is.EqualTo(revision));
                    Assert.That(bench.ProcessorCoolerSlotState, Is.EqualTo(state));
                    Assert.That(bench.ProcessorCoolerMountOrientation, Is.EqualTo(removed
                        ? default : ProcessorCoolerMountOrientation.Rotated180));
                    Assert.That(bench.ProcessorCoolerTimState, Is.EqualTo(removed
                        ? ProcessorCoolerTimState.Unsupported : ProcessorCoolerTimState.AppliedConsumed));
                    Assert.That(paid.TryGetProcessorCoolerItem(out var item), Is.True);
                    Assert.That(item.StateFlags, Is.EqualTo(InventorySerializedItemStateFlags.PreAppliedConsumableConsumed));
                    Assert.That(item.ContainerId, Is.EqualTo(removed
                        ? paid.WorldFloorContainerId : paid.ProcessorCoolerSlotContainerId));
                    Assert.That(paid.SeatProcessorCooler(cooler, ProcessorCoolerMountOrientation.Rotated180,
                        Attach, Secure, Seat, Close, 6).IsSuccess, Is.True);
                    Assert.That(paid.Inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(before));
                    Assert.That(paid.Inventory.SerializedItemCount, Is.EqualTo(10));
                    Ok(paid.SettlePrototypeCashCheckout());
                    Assert.That(paid.CheckoutSettlements.TransactionCount, Is.EqualTo(1));
                }
            }

            RoundTrip(ProcessorCoolerSlotState.CoolerSeatedUnsecured);
            Assert.That(paid.RetainProcessorCooler(lockId, cooler, 7).IsSuccess, Is.True);
            RoundTrip(ProcessorCoolerSlotState.CoolerRetained);
            Assert.That(paid.RemoveProcessorCooler(Operation("locked"), cooler, 8).IsFailure, Is.True);
            Assert.That(paid.UnretainProcessorCooler(Operation("unlock"), cooler, lockId, 8).IsSuccess, Is.True);
            RoundTrip(ProcessorCoolerSlotState.CoolerSeatedUnsecured);
            Assert.That(paid.RemoveProcessorCooler(Operation("remove"), cooler, 9).IsSuccess, Is.True);
            Ok(paid.DropHeldProcessorCoolerToWorld());
            RoundTrip(ProcessorCoolerSlotState.EmptyOpen);
            Ok(paid.PickupLooseProcessorCoolerToHands());
            Assert.That(paid.SeatProcessorCooler(Operation("reuse"), ProcessorCoolerMountOrientation.Primary,
                Attach, Secure, Seat, Close, 10).Error, Is.EqualTo(AssemblyFailures.ProcessorCoolerTimConsumed));
            Assert.That(paid.AssemblyBuild.Revision, Is.EqualTo(10));
        }

        [Test]
        public void SocketFrameRejectsStaleStockInvalidLengthsAndSplicedHistory()
        {
            var paid = SecuredBoard();
            var source = paid.CapturePaidGarage(1).Value;
            var bytes = SocketFrame(paid);
            Assert.That(GarageStockFlowSession.RestorePaidGarage(WithAssembly(source, 3, bytes)).IsSuccess, Is.True);
            int socket = sizeof(long) + sizeof(int) + paid.AssemblyBuild.CaptureMotherboardSnapshot().Value.Length;
            int history = socket + sizeof(int) + paid.AssemblyBuild.CaptureProcessorSocketSnapshot().Value.Length;
            void Reject(byte[] data, int version = 3) =>
                Assert.That(GarageStockFlowSession.RestorePaidGarage(WithAssembly(source, version, data))
                    .IsFailure, Is.True, "Unexpected accepted length " + data.Length);

            Reject(bytes, 4);
            Reject(bytes, 2);
            foreach (int start in new[] { sizeof(long), socket })
                foreach (int length in new[] { -1, 0, int.MaxValue, bytes.Length - start - sizeof(int) })
                {
                    var copy = bytes.ToArray();
                    BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(start), length);
                    Reject(copy);
                }
            foreach (int size in new[] { 1, sizeof(long), socket, history, bytes.Length - 1 })
                Reject(bytes.Take(size).ToArray());
            Reject(bytes.Concat(new byte[] { 1 }).ToArray());
            Reject(bytes.Take(history).Concat(paid.AssemblyBuild.CaptureMotherboardHistory().Value).ToArray());
            Ok(paid.PickupLooseProcessorToHands());
            Assert.That(paid.SeatProcessor(Seat, Attach, Secure, 2).IsSuccess, Is.True);
            var openHistory = paid.AssemblyBuild.CaptureProcessorAssemblyHistory().Value;
            Reject(bytes.Take(history).Concat(paid.AssemblyBuild.CaptureProcessorAssemblyHistory().Value).ToArray());
            Assert.That(paid.CloseProcessorRetention(Close, Seat, 3).IsSuccess, Is.True);
            var closed = paid.CapturePaidGarage(1).Value;
            source = closed;
            var closedBytes = SocketFrame(paid);
            int head = closedBytes.Length - paid.AssemblyBuild.CaptureProcessorAssemblyHistory().Value.Length;
            Reject(closedBytes.Take(head).Concat(openHistory).ToArray());
        }

        private static readonly StableId<AssemblyOperationIdScope> Seat = Operation("seat");
        private static readonly StableId<AssemblyOperationIdScope> Close = Operation("close");
        private static readonly StableId<AssemblyOperationIdScope> Attach = Operation("attach");
        private static readonly StableId<AssemblyOperationIdScope> Secure = Operation("secure");
        private static readonly StableId<AssemblyOperationIdScope> Loosen = Operation("loosen");
        private static readonly StableId<AssemblyOperationIdScope> Detach = Operation("detach");

        private static StableId<AssemblyOperationIdScope> Operation(string name) =>
            StableId<AssemblyOperationIdScope>.Parse("assembly.operation.tests.garage-" + name);

        private static SaveSection AssemblySection(SaveSnapshot snapshot) =>
            snapshot.Sections.Single(part => part.Schema.Id == "assembly");

        private static SaveSnapshot WithAssembly(SaveSnapshot source, int version, byte[] payload) =>
            new SaveSnapshot(source.SlotId, Guid.NewGuid(), 1, source.SchemaVersion, source.BuildFingerprint,
                source.CatalogFingerprint, source.Sections.Select(part => part.Schema.Id == "assembly"
                    ? new SaveSection("assembly", version, payload) : part).ToArray());

        private SaveReadReceipt ReadRaw() =>
            new AtomicSaveStore(_directory, GarageStockFlowSession.GarageContract)
                .Read(GarageStockFlowSession.GarageSlotId).Value;

        private GarageSaveSlot EmptySlot()
        {
            var slot = new GarageSaveSlot(_directory);
            Assert.That(slot.Read().Error, Is.EqualTo(SaveFailures.Missing));
            return slot;
        }

        private static GarageStockFlowSession PaidGarage(bool exited = true)
        {
            var s = GarageStockFlowSession.CreateArrived(true);
            Ok(s.AcceptArrivedDelivery());
            Ok(s.TransferItem(s.HandsContainerId));
            Ok(s.TransferItem(s.ShelfContainerId));
            Ok(s.PublishShelfOffer());
            Ok(s.StartPrototypeCustomerVisit(Time(10)));
            Ok(s.MarkPrototypeCustomerBrowseArrival(Time(11)));
            Ok(s.ConsultPrototypeCustomer(Time(12)));
            Ok(s.ApplyPrototypeCustomerBuy(s.EvaluatePrototypeCustomerOffer().Value, Time(13)));
            Ok(s.MarkPrototypeCustomerCheckoutArrival(Time(14)));
            Ok(s.BeginPrototypeCheckout());
            Ok(s.SettlePrototypeCashCheckout());
            Ok(s.BeginPrototypeCustomerExit(CustomerVisitExitReason.Fulfilled, Time(15)));
            if (exited) Ok(s.MarkPrototypeCustomerExitArrival(Time(16)));
            Ok(s.ValidateInvariants());
            return s;
        }

        private static SimulationTimestamp Time(long tick) => SimulationTimestamp.Create(tick, tick * 1000);

        private static void Ok(OperationResult result) =>
            Assert.That(result.IsSuccess, Is.True, result.IsFailure ? result.Error.Code : string.Empty);
    }
}
