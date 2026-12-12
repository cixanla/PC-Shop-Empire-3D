using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using PCShopEmpire3D.Assembly;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Save;

namespace PCShopEmpire3D.Tests.EditMode.Assembly
{
    public sealed class AssemblyBuildAuthorityTests
    {
        [Test]
        public void CompatibilityEvaluatorAcceptsExactFormFactorAndRejectsMismatchOrMissingData()
        {
            Fixture fixture = Fixture.Create();
            fixture.Components.TryGet(fixture.ItemProductId, out PcComponentSpecification specification);

            AssemblyCompatibilityResult exact =
                AssemblyCompatibilityEvaluator.EvaluateMotherboardSeat(
                    specification,
                    MotherboardFormFactor.MicroAtx);
            AssemblyCompatibilityResult mismatch =
                AssemblyCompatibilityEvaluator.EvaluateMotherboardSeat(
                    specification,
                    MotherboardFormFactor.Atx);
            AssemblyCompatibilityResult missing =
                AssemblyCompatibilityEvaluator.EvaluateMotherboardSeat(
                    null,
                    MotherboardFormFactor.MicroAtx);

            Assert.That(exact.IsCompatible, Is.True);
            Assert.That(exact.Reason, Is.EqualTo(Failure.None));
            Assert.That(mismatch.IsCompatible, Is.False);
            Assert.That(mismatch.Reason,
                Is.EqualTo(AssemblyFailures.MotherboardFormFactorMismatch));
            Assert.That(missing.Reason,
                Is.EqualTo(AssemblyFailures.UnknownComponentSpecification));
        }

        [TestCase(0, AssemblySeatState.Empty)]
        [TestCase(1, AssemblySeatState.SeatedUnsecured)]
        [TestCase(2, AssemblySeatState.SeatedSecured)]
        [TestCase(3, AssemblySeatState.SeatedUnsecured)]
        [TestCase(4, AssemblySeatState.Empty)]
        [TestCase(5, AssemblySeatState.SeatedUnsecured)]
        public void MotherboardRestoresFromDiskWithExactCustodyAndReplay(int steps, AssemblySeatState expected)
        {
            var fixture = Fixture.Create();
            var build = fixture.Authority;
            var attach = OperationId("save.attach");
            var secure = OperationId("save.secure");
            var loosen = OperationId("save.loosen");
            var detach = OperationId("save.detach");
            var reattach = OperationId("save.reattach");
            var operations = new Func<AssemblyBuildAuthority, OperationResult<AssemblyOperationReceipt>>[]
            {
                b => b.AttachMotherboard(attach, fixture.ItemId, fixture.SlotId),
                b => b.SecureMotherboardFastener(secure, fixture.ItemId, fixture.SlotId, fixture.FastenerId, attach, 1),
                b => b.UnsecureMotherboardFastener(loosen, fixture.ItemId, fixture.SlotId, fixture.FastenerId, attach, secure, 2),
                b => b.DetachMotherboard(detach, fixture.ItemId, fixture.SlotId),
                b => b.AttachMotherboard(reattach, fixture.ItemId, fixture.SlotId)
            };
            foreach (var apply in operations.Take(steps))
                Assert.That(apply(build).IsSuccess, Is.True);

            var parts = new[]
            {
                new SaveSection("inventory", InventorySnapshot.SchemaVersion, fixture.Inventory.CaptureSnapshot().Value.CopyBytes()),
                new SaveSection("motherboard", 1, build.CaptureMotherboardSnapshot().Value),
                new SaveSection("assembly-history", 1, build.CaptureMotherboardHistory().Value)
            };
            var bytes = ReadFromSaveFile(parts);
            var inventory = InventoryAuthority.RestoreSnapshot(fixture.Products, new InventorySnapshot(bytes["inventory"])).Value;
            var loaded = build.RestoreMotherboardSnapshot(inventory, bytes["motherboard"], bytes["assembly-history"]);
            Assert.That(loaded.IsSuccess, Is.True, loaded.Error.Code);
            var restored = loaded.Value;
            Assert.That(restored.MotherboardSeatState, Is.EqualTo(expected));
            Assert.That(restored.MotherboardItemId, Is.EqualTo(build.MotherboardItemId));
            Assert.That(inventory.TryGetSerializedItem(fixture.ItemId, out var item), Is.True);
            Assert.That(item.ContainerId, Is.EqualTo(expected == AssemblySeatState.Empty ? fixture.HandsId : fixture.WorkbenchId));
            for (int i = 0; i < steps; i++)
            {
                var replay = operations[i](restored);
                Assert.That(replay.IsSuccess, Is.True, replay.Error.Code);
                Assert.That(replay.Value, Is.SameAs(restored.GetReceipts()[i]));
            }
            Assert.That(restored.CaptureMotherboardSnapshot().Value, Is.EqualTo(bytes["motherboard"]));
            Assert.That(restored.CaptureMotherboardHistory().Value, Is.EqualTo(bytes["assembly-history"]));
            Assert.That(inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(bytes["inventory"]));
            Assert.That(build.RestoreMotherboardSnapshot(inventory, bytes["motherboard"], bytes["assembly-history"]).IsFailure, Is.True);
            if (steps < operations.Length)
                Assert.That(operations[steps](restored).IsSuccess, Is.True);
        }

        internal static Dictionary<string, byte[]> ReadFromSaveFile(SaveSection[] parts)
        {
            var contract = new SaveContract(1, new string('a', 64), new string('b', 64), parts.Select(p => p.Schema).ToArray());
            var slot = Guid.NewGuid();
            var save = new SaveSnapshot(slot, Guid.NewGuid(), 1, 1, contract.BuildFingerprint, contract.CatalogFingerprint, parts);
            var directory = Path.Combine(Path.GetTempPath(), "pcshop-assembly-" + slot.ToString("N"));
            try
            {
                var store = new AtomicSaveStore(directory, contract);
                Assert.That(store.Write(save, default).IsSuccess, Is.True);
                return store.Read(slot).Value.Snapshot.Sections.ToDictionary(p => p.Schema.Id, p => p.CopyPayload());
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [Test]
        public void RestoredSameSkuReplacementStaysSeatedWhenFirstMotherboardOperationsReplay()
        {
            var fixture = Fixture.Create();
            var build = fixture.Authority;
            var first = fixture.ItemId;
            var second = StableId<ItemInstanceIdScope>.Parse("item.motherboard-second");
            var attach = OperationId("first.attach");
            var detach = OperationId("first.detach");

            Assert.That(build.AttachMotherboard(attach, first, fixture.SlotId).IsSuccess, Is.True);
            Assert.That(build.DetachMotherboard(detach, first, fixture.SlotId).IsSuccess, Is.True);
            Assert.That(fixture.Inventory.TransferSerializedItem(first, fixture.StorageId).IsSuccess, Is.True);
            Assert.That(fixture.Inventory.ReceiveSerializedItem(second, fixture.ItemProductId, fixture.HandsId,
                InventoryCondition.New, InventoryUnitCost.Create("EUR", 12_900).Value).IsSuccess, Is.True);
            Assert.That(build.AttachMotherboard(OperationId("second.attach"), second, fixture.SlotId).IsSuccess, Is.True);

            var stock = fixture.Inventory.CaptureSnapshot().Value;
            var state = build.CaptureMotherboardSnapshot().Value;
            var history = build.CaptureMotherboardHistory().Value;
            var inventory = InventoryAuthority.RestoreSnapshot(fixture.Products, stock).Value;
            var loaded = build.RestoreMotherboardSnapshot(inventory, state, history);
            Assert.That(loaded.IsSuccess, Is.True, loaded.Error.Code);
            var restored = loaded.Value;
            var receipts = restored.GetReceipts();

            CheckReplacement();
            Assert.That(restored.AttachMotherboard(attach, first, fixture.SlotId).Value, Is.SameAs(receipts[0]));
            CheckReplacement();
            Assert.That(restored.DetachMotherboard(detach, first, fixture.SlotId).Value, Is.SameAs(receipts[1]));
            CheckReplacement();

            void CheckReplacement()
            {
                Assert.That(restored.MotherboardSeatState, Is.EqualTo(AssemblySeatState.SeatedUnsecured));
                Assert.That(restored.MotherboardItemId, Is.EqualTo(second));
                Assert.That(inventory.TryGetSerializedItem(first, out var stored), Is.True);
                Assert.That(stored.ContainerId, Is.EqualTo(fixture.StorageId));
                Assert.That(inventory.TryGetSerializedItem(second, out var seated), Is.True);
                Assert.That(seated.ContainerId, Is.EqualTo(fixture.WorkbenchId));
                Assert.That(restored.CaptureMotherboardSnapshot().Value, Is.EqualTo(state));
                Assert.That(restored.CaptureMotherboardHistory().Value, Is.EqualTo(history));
                Assert.That(inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(stock.CopyBytes()));
            }
        }

        [Test]
        public void InvalidMotherboardHistoryLeavesStockAndMountAvailableForRetry()
        {
            var fixture = Fixture.Create();
            var build = fixture.Authority;
            var empty = build.CaptureMotherboardSnapshot().Value;
            Assert.That(build.AttachMotherboard(OperationId("save.retry"), fixture.ItemId, fixture.SlotId).IsSuccess, Is.True);
            var state = build.CaptureMotherboardSnapshot().Value;
            var history = build.CaptureMotherboardHistory().Value;
            var inventory = InventoryAuthority.RestoreSnapshot(fixture.Products, fixture.Inventory.CaptureSnapshot().Value).Value;
            Assert.That(build.RestoreMotherboardSnapshot(fixture.Inventory, state, history).IsFailure, Is.True);
            Assert.That(build.RestoreMotherboardSnapshot(inventory, empty, null).IsFailure, Is.True);
            Assert.That(build.RestoreMotherboardSnapshot(inventory, state, null).IsFailure, Is.True);
            Assert.That(build.RestoreMotherboardSnapshot(inventory, state, history.Take(history.Length - 1).ToArray()).IsFailure, Is.True);
            Assert.That(build.RestoreMotherboardSnapshot(inventory, state, history.Concat(new byte[] { 0 }).ToArray()).IsFailure, Is.True);
            Assert.That(build.RestoreMotherboardSnapshot(inventory, state, history).IsSuccess, Is.True);
        }

        [Test]
        public void MotherboardSnapshotTracksOnlyCurrentOperationsWithoutMutatingEitherAuthority()
        {
            var fixture = Fixture.Create();
            var build = fixture.Authority;
            var attach = OperationId("operation.snapshot-attach");
            var secure = OperationId("operation.snapshot-secure");

            Check(AssemblySeatState.Empty, "", "");
            Assert.That(build.AttachMotherboard(attach, fixture.ItemId, fixture.SlotId).IsSuccess, Is.True);
            Check(AssemblySeatState.SeatedUnsecured, attach.Value, "");
            Assert.That(build.SecureMotherboardFastener(secure, fixture.ItemId, fixture.SlotId,
                fixture.FastenerId, attach, build.Revision).IsSuccess, Is.True);
            Check(AssemblySeatState.SeatedSecured, attach.Value, secure.Value);
            Assert.That(build.UnsecureMotherboardFastener(OperationId("operation.snapshot-loosen"),
                fixture.ItemId, fixture.SlotId, fixture.FastenerId, attach, secure, build.Revision).IsSuccess, Is.True);
            Check(AssemblySeatState.SeatedUnsecured, attach.Value, "");
            Assert.That(build.DetachMotherboard(OperationId("operation.snapshot-detach"),
                fixture.ItemId, fixture.SlotId).IsSuccess, Is.True);
            Check(AssemblySeatState.Empty, "", "");

            void Check(AssemblySeatState seat, string installedBy, string securedBy)
            {
                long revision = build.Revision;
                long inventoryRevision = fixture.Inventory.Revision;
                int receipts = build.ReceiptCount;
                byte[] bytes = build.CaptureMotherboardSnapshot().Value;
                Assert.That(build.CaptureMotherboardSnapshot().Value, Is.EqualTo(bytes));
                Assert.That(build.Revision, Is.EqualTo(revision));
                Assert.That(build.ReceiptCount, Is.EqualTo(receipts));
                Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));

                using (var reader = new BinaryReader(new MemoryStream(bytes)))
                {
                    string Id() => Encoding.ASCII.GetString(reader.ReadBytes(reader.ReadInt32()));
                    Assert.That(reader.ReadInt32(), Is.EqualTo(1));
                    Assert.That(reader.ReadInt64(), Is.EqualTo(revision));
                    Assert.That(Id(), Is.EqualTo(fixture.BuildId.Value));
                    Assert.That(Id(), Is.EqualTo(fixture.ChassisId.Value));
                    Assert.That(Id(), Is.EqualTo(fixture.WorkbenchId.Value));
                    Assert.That(Id(), Is.EqualTo(fixture.HandsId.Value));
                    Assert.That(Id(), Is.EqualTo(fixture.SlotId.Value));
                    Assert.That(Id(), Is.EqualTo(fixture.FastenerId.Value));
                    Assert.That(reader.ReadInt32(), Is.EqualTo((int)MotherboardFormFactor.MicroAtx));
                    Assert.That(reader.ReadInt32(), Is.EqualTo((int)seat));
                    bool empty = seat == AssemblySeatState.Empty;
                    Assert.That(Id(), Is.EqualTo(empty ? "" : fixture.ItemId.Value));
                    Assert.That(Id(), Is.EqualTo(empty ? "" : fixture.ItemProductId.Value));
                    Assert.That(Id(), Is.EqualTo(installedBy));
                    Assert.That(Id(), Is.EqualTo(securedBy));
                    Assert.That(reader.BaseStream.Position, Is.EqualTo(bytes.Length));
                }
            }
        }

        [Test]
        public void AttachSeatsExactSerializedMotherboardAndMovesInventoryAtomically()
        {
            Fixture fixture = Fixture.Create();
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult<AssemblyOperationReceipt> result =
                fixture.Authority.AttachMotherboard(
                    OperationId("operation.attach-001"),
                    fixture.ItemId,
                    fixture.SlotId);

            Assert.That(result.IsSuccess, Is.True);
            AssemblyOperationReceipt receipt = result.Value;
            Assert.That(receipt.OperationKind,
                Is.EqualTo(AssemblyOperationKind.AttachMotherboard));
            Assert.That(receipt.BuildId, Is.EqualTo(fixture.BuildId));
            Assert.That(receipt.ChassisId, Is.EqualTo(fixture.ChassisId));
            Assert.That(receipt.SlotId, Is.EqualTo(fixture.SlotId));
            Assert.That(receipt.ItemId, Is.EqualTo(fixture.ItemId));
            Assert.That(receipt.ProductId, Is.EqualTo(fixture.ItemProductId));
            Assert.That(receipt.SourceContainerId, Is.EqualTo(fixture.HandsId));
            Assert.That(receipt.TargetContainerId, Is.EqualTo(fixture.WorkbenchId));
            Assert.That(receipt.ResultingSeatState,
                Is.EqualTo(AssemblySeatState.SeatedUnsecured));
            Assert.That(receipt.AssemblyRevision, Is.EqualTo(1));
            Assert.That(receipt.InventoryRevision, Is.EqualTo(inventoryRevision + 1));
            Assert.That(fixture.Authority.MotherboardSeatState,
                Is.EqualTo(AssemblySeatState.SeatedUnsecured));
            Assert.That(fixture.Authority.MotherboardItemId, Is.EqualTo(fixture.ItemId));
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ItemId,
                out InventoryItemRecord moved), Is.True);
            Assert.That(moved.ContainerId, Is.EqualTo(fixture.WorkbenchId));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void ExactAttachReplayReturnsSameReceiptAndConflictDoesNotMutate()
        {
            Fixture fixture = Fixture.Create();
            StableId<AssemblyOperationIdScope> operationId = OperationId("operation.attach-replay");
            AssemblyOperationReceipt original = fixture.Authority.AttachMotherboard(
                operationId,
                fixture.ItemId,
                fixture.SlotId).Value;
            long assemblyRevision = fixture.Authority.Revision;
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult<AssemblyOperationReceipt> replay =
                fixture.Authority.AttachMotherboard(
                    operationId,
                    fixture.ItemId,
                    fixture.SlotId);
            OperationResult<AssemblyOperationReceipt> conflict =
                fixture.Authority.AttachMotherboard(
                    operationId,
                    StableId<ItemInstanceIdScope>.Parse("item.conflicting"),
                    fixture.SlotId);

            Assert.That(replay.IsSuccess, Is.True);
            Assert.That(replay.Value, Is.SameAs(original));
            Assert.That(conflict.Error, Is.EqualTo(AssemblyFailures.OperationConflict));
            Assert.That(fixture.Authority.Revision, Is.EqualTo(assemblyRevision));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(1));
        }

        [Test]
        public void DetachReturnsSameSerializedMotherboardToHandsAndReplaysExactly()
        {
            Fixture fixture = Fixture.Create();
            fixture.Authority.AttachMotherboard(
                OperationId("operation.attach-before-detach"),
                fixture.ItemId,
                fixture.SlotId);
            StableId<AssemblyOperationIdScope> detachId = OperationId("operation.detach-001");

            AssemblyOperationReceipt detached = fixture.Authority.DetachMotherboard(
                detachId,
                fixture.ItemId,
                fixture.SlotId).Value;
            long assemblyRevision = fixture.Authority.Revision;
            long inventoryRevision = fixture.Inventory.Revision;
            AssemblyOperationReceipt replay = fixture.Authority.DetachMotherboard(
                detachId,
                fixture.ItemId,
                fixture.SlotId).Value;

            Assert.That(detached.OperationKind,
                Is.EqualTo(AssemblyOperationKind.DetachMotherboard));
            Assert.That(detached.ItemId, Is.EqualTo(fixture.ItemId));
            Assert.That(detached.ProductId, Is.EqualTo(fixture.ItemProductId));
            Assert.That(detached.SourceContainerId, Is.EqualTo(fixture.WorkbenchId));
            Assert.That(detached.TargetContainerId, Is.EqualTo(fixture.HandsId));
            Assert.That(detached.SourceAttachOperationId,
                Is.EqualTo(OperationId("operation.attach-before-detach")));
            Assert.That(detached.ResultingSeatState, Is.EqualTo(AssemblySeatState.Empty));
            Assert.That(replay, Is.SameAs(detached));
            Assert.That(fixture.Authority.Revision, Is.EqualTo(assemblyRevision));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Authority.MotherboardSeatState,
                Is.EqualTo(AssemblySeatState.Empty));
            Assert.That(fixture.Authority.MotherboardItemId.IsEmpty, Is.True);
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ItemId,
                out InventoryItemRecord moved), Is.True);
            Assert.That(moved.ContainerId, Is.EqualTo(fixture.HandsId));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void WrongSlotFormFactorAndUnknownSpecificationFailWithoutMutation()
        {
            Fixture wrongSlot = Fixture.Create();
            AssertFailureWithoutMutation(
                wrongSlot,
                wrongSlot.Authority.AttachMotherboard(
                    OperationId("operation.wrong-slot"),
                    wrongSlot.ItemId,
                    StableId<AssemblySlotIdScope>.Parse("slot.wrong")),
                AssemblyFailures.UnknownSlot);

            Fixture mismatch = Fixture.Create(
                itemProductId: "component.motherboard-atx");
            AssertFailureWithoutMutation(
                mismatch,
                mismatch.Authority.AttachMotherboard(
                    OperationId("operation.form-factor-mismatch"),
                    mismatch.ItemId,
                    mismatch.SlotId),
                AssemblyFailures.MotherboardFormFactorMismatch);

            Fixture unknownSpecification = Fixture.Create(
                itemProductId: "component.motherboard-unclassified");
            AssertFailureWithoutMutation(
                unknownSpecification,
                unknownSpecification.Authority.AttachMotherboard(
                    OperationId("operation.unknown-specification"),
                    unknownSpecification.ItemId,
                    unknownSpecification.SlotId),
                AssemblyFailures.UnknownComponentSpecification);
        }

        [Test]
        public void OccupiedSeatAndEmptyDetachFailuresAreFailClosed()
        {
            Fixture occupiedSeat = Fixture.Create();
            occupiedSeat.Authority.AttachMotherboard(
                OperationId("operation.first-seat"),
                occupiedSeat.ItemId,
                occupiedSeat.SlotId);
            long assemblyRevision = occupiedSeat.Authority.Revision;
            long inventoryRevision = occupiedSeat.Inventory.Revision;
            OperationResult<AssemblyOperationReceipt> second =
                occupiedSeat.Authority.AttachMotherboard(
                    OperationId("operation.second-seat"),
                    occupiedSeat.ItemId,
                    occupiedSeat.SlotId);
            Assert.That(second.Error, Is.EqualTo(AssemblyFailures.SlotOccupied));
            Assert.That(occupiedSeat.Authority.Revision, Is.EqualTo(assemblyRevision));
            Assert.That(occupiedSeat.Inventory.Revision, Is.EqualTo(inventoryRevision));

            Fixture emptySeat = Fixture.Create();
            long emptyInventoryRevision = emptySeat.Inventory.Revision;
            Assert.That(emptySeat.Authority.DetachMotherboard(
                    OperationId("operation.detach-empty"),
                    emptySeat.ItemId,
                    emptySeat.SlotId).Error,
                Is.EqualTo(AssemblyFailures.SlotEmpty));
            Assert.That(emptySeat.Authority.Revision, Is.Zero);
            Assert.That(emptySeat.Inventory.Revision, Is.EqualTo(emptyInventoryRevision));
        }

        [Test]
        public void CreateRejectsOccupiedWorkbenchWithoutClaimingInventory()
        {
            Fixture fixture = Fixture.CreateUnclaimed(fillWorkbench: true);
            StableId<ItemInstanceIdScope> occupiedItem =
                StableId<ItemInstanceIdScope>.Parse("item.workbench-occupied");
            long revision = fixture.Inventory.Revision;

            OperationResult<AssemblyBuildAuthority> result = fixture.TryCreateAuthority();

            Assert.That(result.Error, Is.EqualTo(AssemblyFailures.SlotOccupied));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(revision));
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                occupiedItem, out InventoryItemRecord occupied), Is.True);
            Assert.That(occupied.ContainerId, Is.EqualTo(fixture.WorkbenchId));
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ItemId, out InventoryItemRecord held), Is.True);
            Assert.That(held.ContainerId, Is.EqualTo(fixture.HandsId));
            Assert.That(fixture.Inventory.ValidateInvariants().IsSuccess, Is.True);

            Assert.That(fixture.Inventory.TransferSerializedItem(
                occupiedItem, fixture.StorageId).IsSuccess, Is.True);
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                occupiedItem, out InventoryItemRecord recovered), Is.True);
            Assert.That(recovered.ContainerId, Is.EqualTo(fixture.StorageId));
        }

        [Test]
        public void SecondAuthorityClaimingSameWorkbenchReturnsPlanForeignWithoutMutation()
        {
            Fixture fixture = Fixture.CreateUnclaimed();
            OperationResult<AssemblyBuildAuthority> first = fixture.TryCreateAuthority();
            Assert.That(first.IsSuccess, Is.True);
            long revision = fixture.Inventory.Revision;

            OperationResult<AssemblyBuildAuthority> second = fixture.TryCreateAuthority();

            Assert.That(second.Error, Is.EqualTo(AssemblyFailures.PlanForeign));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(revision));
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ItemId, out InventoryItemRecord held), Is.True);
            Assert.That(held.ContainerId, Is.EqualTo(fixture.HandsId));
            Assert.That(first.Value.ValidateInvariants().IsSuccess, Is.True);
            Assert.That(fixture.Inventory.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void FullHandsDetachReturnsStableCapacityFailureWithoutMutation()
        {
            Fixture fixture = Fixture.Create();
            Assert.That(fixture.Authority.AttachMotherboard(
                OperationId("operation.attach-before-full-hands"),
                fixture.ItemId,
                fixture.SlotId).IsSuccess, Is.True);
            for (int index = 0; index < 2; index++)
            {
                Assert.That(fixture.Inventory.ReceiveSerializedItem(
                    StableId<ItemInstanceIdScope>.Parse($"item.hands-blocker-{index}"),
                    fixture.ItemProductId,
                    fixture.HandsId,
                    InventoryCondition.New,
                    InventoryUnitCost.Create("EUR", 1).Value).IsSuccess, Is.True);
            }

            long assemblyRevision = fixture.Authority.Revision;
            long inventoryRevision = fixture.Inventory.Revision;
            int receiptCount = fixture.Authority.ReceiptCount;

            OperationResult<AssemblyOperationReceipt> result =
                fixture.Authority.DetachMotherboard(
                    OperationId("operation.detach-to-full-hands"),
                    fixture.ItemId,
                    fixture.SlotId);

            Assert.That(result.Error, Is.EqualTo(AssemblyFailures.HandsCapacityExceeded));
            Assert.That(result.Error.Code, Is.EqualTo("assembly.hands.capacity"));
            Assert.That(fixture.Authority.MotherboardSeatState,
                Is.EqualTo(AssemblySeatState.SeatedUnsecured));
            Assert.That(fixture.Authority.MotherboardItemId, Is.EqualTo(fixture.ItemId));
            Assert.That(fixture.Authority.Revision, Is.EqualTo(assemblyRevision));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(receiptCount));
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ItemId, out InventoryItemRecord seated), Is.True);
            Assert.That(seated.ContainerId, Is.EqualTo(fixture.WorkbenchId));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void InventoryRevisionOverflowMapsToCanonicalRevisionOverflowWithoutMutation()
        {
            Fixture fixture = Fixture.Create();
            PropertyInfo revisionProperty = typeof(InventoryAuthority).GetProperty(
                nameof(InventoryAuthority.Revision));
            revisionProperty.GetSetMethod(nonPublic: true).Invoke(
                fixture.Inventory,
                new object[] { long.MaxValue });

            OperationResult<AssemblyOperationReceipt> result =
                fixture.Authority.AttachMotherboard(
                    OperationId("operation.inventory-revision-overflow"),
                    fixture.ItemId,
                    fixture.SlotId);

            Assert.That(result.Error, Is.EqualTo(AssemblyFailures.RevisionOverflow));
            Assert.That(result.Error.Code, Is.EqualTo("assembly.revision-overflow"));
            Assert.That(fixture.Authority.Revision, Is.Zero);
            Assert.That(fixture.Authority.ReceiptCount, Is.Zero);
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(long.MaxValue));
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ItemId, out InventoryItemRecord unchanged), Is.True);
            Assert.That(unchanged.ContainerId, Is.EqualTo(fixture.HandsId));
        }

        [Test]
        public void CreateAtInventoryRevisionMaxReturnsCanonicalOverflowAndDoesNotClaimWorkbench()
        {
            Fixture fixture = Fixture.CreateUnclaimed();
            PropertyInfo revisionProperty = typeof(InventoryAuthority).GetProperty(
                nameof(InventoryAuthority.Revision));
            revisionProperty.GetSetMethod(nonPublic: true).Invoke(
                fixture.Inventory,
                new object[] { long.MaxValue });

            OperationResult<AssemblyBuildAuthority> first = fixture.TryCreateAuthority();
            OperationResult<AssemblyBuildAuthority> retry = fixture.TryCreateAuthority();

            Assert.That(first.Error, Is.EqualTo(AssemblyFailures.RevisionOverflow));
            Assert.That(retry.Error, Is.EqualTo(AssemblyFailures.RevisionOverflow));
            Assert.That(first.Error.Code, Is.EqualTo("assembly.revision-overflow"));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(long.MaxValue));
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ItemId, out InventoryItemRecord unchanged), Is.True);
            Assert.That(unchanged.ContainerId, Is.EqualTo(fixture.HandsId));
            Assert.That(fixture.Inventory.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void WrongDetachItemIdentityReturnsIdentityConflictWithoutMutation()
        {
            Fixture fixture = Fixture.Create();
            fixture.Authority.AttachMotherboard(
                OperationId("operation.attach-before-wrong-detach"),
                fixture.ItemId,
                fixture.SlotId);
            long assemblyRevision = fixture.Authority.Revision;
            long inventoryRevision = fixture.Inventory.Revision;
            int receiptCount = fixture.Authority.ReceiptCount;

            OperationResult<AssemblyOperationReceipt> result =
                fixture.Authority.DetachMotherboard(
                    StableId<AssemblyOperationIdScope>.Parse(
                        "operation.wrong-detach-identity"),
                    StableId<ItemInstanceIdScope>.Parse("item.motherboard-foreign"),
                    fixture.SlotId);

            Assert.That(result.Error, Is.EqualTo(AssemblyFailures.IdentityConflict));
            Assert.That(fixture.Authority.Revision, Is.EqualTo(assemblyRevision));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(receiptCount));
            Assert.That(fixture.Authority.MotherboardItemId, Is.EqualTo(fixture.ItemId));
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ItemId, out InventoryItemRecord seated), Is.True);
            Assert.That(seated.ContainerId, Is.EqualTo(fixture.WorkbenchId));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void BenchmarkRemainsBlockedBeforeAndAfterUnsecuredMotherboardSeat()
        {
            Fixture fixture = Fixture.Create();

            Assert.That(fixture.Authority.EvaluateBenchmarkReadiness().Error,
                Is.EqualTo(AssemblyFailures.MotherboardMissing));
            fixture.Authority.AttachMotherboard(
                OperationId("operation.benchmark-gate"),
                fixture.ItemId,
                fixture.SlotId);
            Assert.That(fixture.Authority.EvaluateBenchmarkReadiness().Error,
                Is.EqualTo(AssemblyFailures.MotherboardUnsecured));
        }

        [Test]
        public void ElectricalReadinessRejectsUnsupportedTopologyWithoutMutation()
        {
            Fixture fixture = Fixture.Create();
            StableId<AssemblyOperationIdScope> attachId =
                OperationId("operation.electrical-topology-attach");
            Assert.That(fixture.Authority.AttachMotherboard(
                attachId,
                fixture.ItemId,
                fixture.SlotId).IsSuccess, Is.True);
            Assert.That(fixture.Authority.SecureMotherboardFastener(
                OperationId("operation.electrical-topology-secure"),
                fixture.ItemId,
                fixture.SlotId,
                fixture.FastenerId,
                attachId,
                fixture.Authority.Revision).IsSuccess, Is.True);
            long assemblyRevision = fixture.Authority.Revision;
            long inventoryRevision = fixture.Inventory.Revision;
            int receiptCount = fixture.Authority.ReceiptCount;

            OperationResult<ElectricalReadinessSnapshot> result =
                fixture.Authority.EvaluateElectricalReadiness();

            Assert.That(result.Error,
                Is.EqualTo(ElectricalReadinessFailures.ConfigurationUnsupported));
            Assert.That(fixture.Authority.Revision, Is.EqualTo(assemblyRevision));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(receiptCount));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void SecureAndUnsecurePreserveExactMotherboardAndInventory()
        {
            Fixture fixture = Fixture.Create();
            StableId<AssemblyOperationIdScope> attachId =
                OperationId("operation.fastener-attach");
            fixture.Authority.AttachMotherboard(
                attachId,
                fixture.ItemId,
                fixture.SlotId);
            long inventoryRevision = fixture.Inventory.Revision;
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ItemId,
                out InventoryItemRecord before), Is.True);

            StableId<AssemblyOperationIdScope> secureId =
                OperationId("operation.fastener-secure");
            OperationResult<AssemblyOperationReceipt> secure =
                fixture.Authority.SecureMotherboardFastener(
                    secureId,
                    fixture.ItemId,
                    fixture.SlotId,
                    fixture.FastenerId,
                    attachId,
                    1);
            OperationResult<AssemblyOperationReceipt> secureReplay =
                fixture.Authority.SecureMotherboardFastener(
                    secureId,
                    fixture.ItemId,
                    fixture.SlotId,
                    fixture.FastenerId,
                    attachId,
                    1);

            Assert.That(secure.IsSuccess, Is.True);
            Assert.That(secureReplay.Value, Is.SameAs(secure.Value));
            Assert.That(secure.Value.OperationKind,
                Is.EqualTo(AssemblyOperationKind.SecureMotherboardFastener));
            Assert.That(secure.Value.FastenerId, Is.EqualTo(fixture.FastenerId));
            Assert.That(secure.Value.SequenceIndex, Is.Zero);
            Assert.That(secure.Value.ExpectedAssemblyRevision, Is.EqualTo(1));
            Assert.That(secure.Value.PreviousSeatState,
                Is.EqualTo(AssemblySeatState.SeatedUnsecured));
            Assert.That(secure.Value.ResultingSeatState,
                Is.EqualTo(AssemblySeatState.SeatedSecured));
            Assert.That(secure.Value.SourceContainerId.IsEmpty, Is.True);
            Assert.That(secure.Value.TargetContainerId.IsEmpty, Is.True);
            Assert.That(fixture.Authority.MotherboardSeatState,
                Is.EqualTo(AssemblySeatState.SeatedSecured));
            Assert.That(fixture.Authority.SecuredByOperationId, Is.EqualTo(secureId));
            Assert.That(fixture.Authority.EvaluateBenchmarkReadiness().Error,
                Is.EqualTo(AssemblyFailures.BuildIncomplete));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));

            StableId<AssemblyOperationIdScope> unsecureId =
                OperationId("operation.fastener-unsecure");
            OperationResult<AssemblyOperationReceipt> unsecure =
                fixture.Authority.UnsecureMotherboardFastener(
                    unsecureId,
                    fixture.ItemId,
                    fixture.SlotId,
                    fixture.FastenerId,
                    attachId,
                    secureId,
                    2);
            OperationResult<AssemblyOperationReceipt> unsecureReplay =
                fixture.Authority.UnsecureMotherboardFastener(
                    unsecureId,
                    fixture.ItemId,
                    fixture.SlotId,
                    fixture.FastenerId,
                    attachId,
                    secureId,
                    2);

            Assert.That(unsecure.IsSuccess, Is.True);
            Assert.That(unsecureReplay.Value, Is.SameAs(unsecure.Value));
            Assert.That(unsecure.Value.SourceAttachOperationId, Is.EqualTo(attachId));
            Assert.That(unsecure.Value.SourceSecureOperationId, Is.EqualTo(secureId));
            Assert.That(unsecure.Value.PreviousSeatState,
                Is.EqualTo(AssemblySeatState.SeatedSecured));
            Assert.That(unsecure.Value.ResultingSeatState,
                Is.EqualTo(AssemblySeatState.SeatedUnsecured));
            Assert.That(fixture.Authority.SecuredByOperationId.IsEmpty, Is.True);
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ItemId,
                out InventoryItemRecord after), Is.True);
            Assert.That(after.Id, Is.EqualTo(before.Id));
            Assert.That(after.ProductId, Is.EqualTo(before.ProductId));
            Assert.That(after.ContainerId, Is.EqualTo(before.ContainerId));
            Assert.That(fixture.Authority.Revision, Is.EqualTo(3));
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(3));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void WrongFastenerIdentityAndStaleRevisionAreFailClosed()
        {
            Fixture fixture = Fixture.Create();
            StableId<AssemblyOperationIdScope> attachId =
                OperationId("operation.fastener-failure-attach");
            fixture.Authority.AttachMotherboard(
                attachId,
                fixture.ItemId,
                fixture.SlotId);
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult<AssemblyOperationReceipt> wrongFastener =
                fixture.Authority.SecureMotherboardFastener(
                    OperationId("operation.fastener-wrong-id"),
                    fixture.ItemId,
                    fixture.SlotId,
                    StableId<AssemblyFastenerIdScope>.Parse("fastener.foreign"),
                    attachId,
                    1);
            OperationResult<AssemblyOperationReceipt> stale =
                fixture.Authority.SecureMotherboardFastener(
                    OperationId("operation.fastener-stale"),
                    fixture.ItemId,
                    fixture.SlotId,
                    fixture.FastenerId,
                    attachId,
                    0);
            OperationResult<AssemblyOperationReceipt> wrongItem =
                fixture.Authority.SecureMotherboardFastener(
                    OperationId("operation.fastener-wrong-item"),
                    StableId<ItemInstanceIdScope>.Parse("item.foreign"),
                    fixture.SlotId,
                    fixture.FastenerId,
                    attachId,
                    1);

            Assert.That(wrongFastener.Error, Is.EqualTo(AssemblyFailures.InvalidFastener));
            Assert.That(stale.Error, Is.EqualTo(AssemblyFailures.PlanStale));
            Assert.That(wrongItem.Error, Is.EqualTo(AssemblyFailures.IdentityConflict));
            Assert.That(fixture.Authority.Revision, Is.EqualTo(1));
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(1));
            Assert.That(fixture.Authority.MotherboardSeatState,
                Is.EqualTo(AssemblySeatState.SeatedUnsecured));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void DelayedFastenerReplayReturnsHistoricalReceiptWithoutRollingStateBack()
        {
            Fixture fixture = Fixture.Create();
            StableId<AssemblyOperationIdScope> attachId = OperationId("operation.delayed-attach");
            StableId<AssemblyOperationIdScope> secureId = OperationId("operation.delayed-secure");
            StableId<AssemblyOperationIdScope> unsecureId =
                OperationId("operation.delayed-unsecure");
            fixture.Authority.AttachMotherboard(attachId, fixture.ItemId, fixture.SlotId);
            AssemblyOperationReceipt secure = fixture.Authority.SecureMotherboardFastener(
                secureId,
                fixture.ItemId,
                fixture.SlotId,
                fixture.FastenerId,
                attachId,
                1).Value;
            fixture.Authority.UnsecureMotherboardFastener(
                unsecureId,
                fixture.ItemId,
                fixture.SlotId,
                fixture.FastenerId,
                attachId,
                secureId,
                2);
            fixture.Authority.DetachMotherboard(
                OperationId("operation.delayed-detach"),
                fixture.ItemId,
                fixture.SlotId);
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult<AssemblyOperationReceipt> replay =
                fixture.Authority.SecureMotherboardFastener(
                    secureId,
                    fixture.ItemId,
                    fixture.SlotId,
                    fixture.FastenerId,
                    attachId,
                    1);
            OperationResult<AssemblyOperationReceipt> crossKindConflict =
                fixture.Authority.UnsecureMotherboardFastener(
                    secureId,
                    fixture.ItemId,
                    fixture.SlotId,
                    fixture.FastenerId,
                    attachId,
                    secureId,
                    2);

            Assert.That(replay.Value, Is.SameAs(secure));
            Assert.That(crossKindConflict.Error,
                Is.EqualTo(AssemblyFailures.OperationConflict));
            Assert.That(fixture.Authority.MotherboardSeatState,
                Is.EqualTo(AssemblySeatState.Empty));
            Assert.That(fixture.Authority.Revision, Is.EqualTo(4));
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(4));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void FastenerOrderLineageSlotAndSameKindConflictsAreFailClosed()
        {
            Fixture fixture = Fixture.Create();
            StableId<AssemblyOperationIdScope> attachId =
                OperationId("operation.fastener-order-attach");
            StableId<AssemblyOperationIdScope> secureId =
                OperationId("operation.fastener-order-secure");
            StableId<AssemblyOperationIdScope> foreignSecureId =
                OperationId("operation.fastener-order-foreign-secure");
            fixture.Authority.AttachMotherboard(
                attachId,
                fixture.ItemId,
                fixture.SlotId);
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult<AssemblyOperationReceipt> unsecureBeforeSecure =
                fixture.Authority.UnsecureMotherboardFastener(
                    OperationId("operation.fastener-order-early-unsecure"),
                    fixture.ItemId,
                    fixture.SlotId,
                    fixture.FastenerId,
                    attachId,
                    foreignSecureId,
                    1);
            OperationResult<AssemblyOperationReceipt> secure =
                fixture.Authority.SecureMotherboardFastener(
                    secureId,
                    fixture.ItemId,
                    fixture.SlotId,
                    fixture.FastenerId,
                    attachId,
                    1);
            OperationResult<AssemblyOperationReceipt> secondSecure =
                fixture.Authority.SecureMotherboardFastener(
                    OperationId("operation.fastener-order-second-secure"),
                    fixture.ItemId,
                    fixture.SlotId,
                    fixture.FastenerId,
                    attachId,
                    2);
            OperationResult<AssemblyOperationReceipt> wrongLineage =
                fixture.Authority.UnsecureMotherboardFastener(
                    OperationId("operation.fastener-order-wrong-lineage"),
                    fixture.ItemId,
                    fixture.SlotId,
                    fixture.FastenerId,
                    attachId,
                    foreignSecureId,
                    2);
            OperationResult<AssemblyOperationReceipt> wrongSlot =
                fixture.Authority.UnsecureMotherboardFastener(
                    OperationId("operation.fastener-order-wrong-slot"),
                    fixture.ItemId,
                    StableId<AssemblySlotIdScope>.Parse("slot.foreign"),
                    fixture.FastenerId,
                    attachId,
                    secureId,
                    2);
            OperationResult<AssemblyOperationReceipt> sameKindConflict =
                fixture.Authority.SecureMotherboardFastener(
                    secureId,
                    fixture.ItemId,
                    fixture.SlotId,
                    fixture.FastenerId,
                    attachId,
                    2);

            Assert.That(unsecureBeforeSecure.Error,
                Is.EqualTo(AssemblyFailures.FastenerOutOfOrder));
            Assert.That(secure.IsSuccess, Is.True);
            Assert.That(secondSecure.Error,
                Is.EqualTo(AssemblyFailures.FastenerOutOfOrder));
            Assert.That(wrongLineage.Error,
                Is.EqualTo(AssemblyFailures.FastenerOutOfOrder));
            Assert.That(wrongSlot.Error, Is.EqualTo(AssemblyFailures.UnknownSlot));
            Assert.That(sameKindConflict.Error,
                Is.EqualTo(AssemblyFailures.OperationConflict));
            Assert.That(fixture.Authority.MotherboardSeatState,
                Is.EqualTo(AssemblySeatState.SeatedSecured));
            Assert.That(fixture.Authority.Revision, Is.EqualTo(2));
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(2));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void ReceiptHistoryFoldRejectsHistoricalSecureLineageCorruption()
        {
            Fixture fixture = Fixture.Create();
            StableId<AssemblyOperationIdScope> attachId =
                OperationId("operation.history-fold-attach");
            StableId<AssemblyOperationIdScope> secureOneId =
                OperationId("operation.history-fold-secure-one");
            StableId<AssemblyOperationIdScope> secureTwoId =
                OperationId("operation.history-fold-secure-two");
            fixture.Authority.AttachMotherboard(attachId, fixture.ItemId, fixture.SlotId);
            fixture.Authority.SecureMotherboardFastener(
                secureOneId,
                fixture.ItemId,
                fixture.SlotId,
                fixture.FastenerId,
                attachId,
                1);
            fixture.Authority.UnsecureMotherboardFastener(
                OperationId("operation.history-fold-unsecure-one"),
                fixture.ItemId,
                fixture.SlotId,
                fixture.FastenerId,
                attachId,
                secureOneId,
                2);
            fixture.Authority.SecureMotherboardFastener(
                secureTwoId,
                fixture.ItemId,
                fixture.SlotId,
                fixture.FastenerId,
                attachId,
                3);
            AssemblyOperationReceipt unsecureTwo = fixture.Authority
                .UnsecureMotherboardFastener(
                    OperationId("operation.history-fold-unsecure-two"),
                    fixture.ItemId,
                    fixture.SlotId,
                    fixture.FastenerId,
                    attachId,
                    secureTwoId,
                    4).Value;
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);

            FieldInfo sourceSecureField = typeof(AssemblyOperationReceipt).GetField(
                "<SourceSecureOperationId>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(sourceSecureField, Is.Not.Null);
            sourceSecureField.SetValue(unsecureTwo, secureOneId);

            Assert.That(fixture.Authority.ValidateInvariants().Error,
                Is.EqualTo(AssemblyFailures.InvariantViolation));
        }

        [Test]
        public void ReceiptHistoryFoldRejectsInventoryRevisionRegressionAndTransferWithoutAdvance()
        {
            Fixture fixture = Fixture.Create();
            StableId<AssemblyOperationIdScope> attachId =
                OperationId("operation.history-inventory-attach");
            StableId<AssemblyOperationIdScope> secureId =
                OperationId("operation.history-inventory-secure");
            AssemblyOperationReceipt attach = fixture.Authority.AttachMotherboard(
                attachId,
                fixture.ItemId,
                fixture.SlotId).Value;
            AssemblyOperationReceipt secure = fixture.Authority
                .SecureMotherboardFastener(
                    secureId,
                    fixture.ItemId,
                    fixture.SlotId,
                    fixture.FastenerId,
                    attachId,
                    1).Value;
            FieldInfo inventoryRevisionField = typeof(AssemblyOperationReceipt).GetField(
                "<InventoryRevision>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(inventoryRevisionField, Is.Not.Null);
            Assert.That(attach.InventoryRevision, Is.GreaterThan(1));

            long secureInventoryRevision = secure.InventoryRevision;
            inventoryRevisionField.SetValue(secure, attach.InventoryRevision - 1L);
            Assert.That(fixture.Authority.ValidateInvariants().Error,
                Is.EqualTo(AssemblyFailures.InvariantViolation));

            inventoryRevisionField.SetValue(secure, secureInventoryRevision);
            AssemblyOperationReceipt unsecure = fixture.Authority
                .UnsecureMotherboardFastener(
                    OperationId("operation.history-inventory-unsecure"),
                    fixture.ItemId,
                    fixture.SlotId,
                    fixture.FastenerId,
                    attachId,
                    secureId,
                    2).Value;
            AssemblyOperationReceipt detach = fixture.Authority.DetachMotherboard(
                OperationId("operation.history-inventory-detach"),
                fixture.ItemId,
                fixture.SlotId).Value;
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);

            inventoryRevisionField.SetValue(detach, unsecure.InventoryRevision);
            Assert.That(fixture.Authority.ValidateInvariants().Error,
                Is.EqualTo(AssemblyFailures.InvariantViolation));
        }

        [Test]
        public void SecuredMotherboardCannotDetachUntilExactUnsecureSucceeds()
        {
            Fixture fixture = Fixture.Create();
            StableId<AssemblyOperationIdScope> attachId = OperationId("operation.detach-gate-attach");
            StableId<AssemblyOperationIdScope> secureId = OperationId("operation.detach-gate-secure");
            fixture.Authority.AttachMotherboard(attachId, fixture.ItemId, fixture.SlotId);
            fixture.Authority.SecureMotherboardFastener(
                secureId,
                fixture.ItemId,
                fixture.SlotId,
                fixture.FastenerId,
                attachId,
                1);
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult<AssemblyOperationReceipt> blocked =
                fixture.Authority.DetachMotherboard(
                    OperationId("operation.detach-while-secured"),
                    fixture.ItemId,
                    fixture.SlotId);

            Assert.That(blocked.Error, Is.EqualTo(AssemblyFailures.ComponentSecured));
            Assert.That(fixture.Authority.Revision, Is.EqualTo(2));
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(2));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));

            Assert.That(fixture.Authority.UnsecureMotherboardFastener(
                OperationId("operation.detach-gate-unsecure"),
                fixture.ItemId,
                fixture.SlotId,
                fixture.FastenerId,
                attachId,
                secureId,
                2).IsSuccess, Is.True);
            Assert.That(fixture.Authority.DetachMotherboard(
                OperationId("operation.detach-after-unsecure"),
                fixture.ItemId,
                fixture.SlotId).IsSuccess, Is.True);
            Assert.That(fixture.Authority.MotherboardSeatState,
                Is.EqualTo(AssemblySeatState.Empty));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void FastenerRevisionOverflowLeavesAuthoritiesUnchanged()
        {
            Fixture fixture = Fixture.Create();
            StableId<AssemblyOperationIdScope> attachId =
                OperationId("operation.fastener-overflow-attach");
            AssemblyOperationReceipt attach = fixture.Authority.AttachMotherboard(
                attachId,
                fixture.ItemId,
                fixture.SlotId).Value;
            PropertyInfo revisionProperty = typeof(AssemblyBuildAuthority).GetProperty(
                nameof(AssemblyBuildAuthority.Revision));
            revisionProperty.GetSetMethod(nonPublic: true).Invoke(
                fixture.Authority,
                new object[] { long.MaxValue });
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult<AssemblyOperationReceipt> result =
                fixture.Authority.SecureMotherboardFastener(
                    OperationId("operation.fastener-overflow"),
                    fixture.ItemId,
                    fixture.SlotId,
                    fixture.FastenerId,
                    attachId,
                    long.MaxValue);

            Assert.That(result.Error, Is.EqualTo(AssemblyFailures.RevisionOverflow));
            Assert.That(fixture.Authority.Revision, Is.EqualTo(long.MaxValue));
            Assert.That(fixture.Authority.MotherboardSeatState,
                Is.EqualTo(AssemblySeatState.SeatedUnsecured));
            Assert.That(fixture.Authority.MotherboardItemId, Is.EqualTo(fixture.ItemId));
            Assert.That(fixture.Authority.MotherboardProductId,
                Is.EqualTo(fixture.ItemProductId));
            Assert.That(fixture.Authority.InstalledByOperationId, Is.EqualTo(attachId));
            Assert.That(fixture.Authority.SecuredByOperationId.IsEmpty, Is.True);
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(1));
            Assert.That(fixture.Authority.GetReceipts(), Is.EqualTo(new[] { attach }));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
        }

        [Test]
        public void ManagedWorkbenchRejectsRawTransferAndExactDetachStillSucceeds()
        {
            Fixture fixture = Fixture.Create();
            fixture.Authority.AttachMotherboard(
                OperationId("operation.attach-before-custody-check"),
                fixture.ItemId,
                fixture.SlotId);
            long assemblyRevision = fixture.Authority.Revision;
            long inventoryRevision = fixture.Inventory.Revision;
            int receiptCount = fixture.Authority.ReceiptCount;

            OperationResult rawTransfer = fixture.Inventory.TransferSerializedItem(
                fixture.ItemId,
                fixture.StorageId);

            Assert.That(rawTransfer.Error,
                Is.EqualTo(InventoryFailures.SerializedTransferContainerManaged));
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ItemId,
                out InventoryItemRecord seated), Is.True);
            Assert.That(seated.ContainerId, Is.EqualTo(fixture.WorkbenchId));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
            Assert.That(fixture.Authority.Revision, Is.EqualTo(assemblyRevision));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(receiptCount));

            OperationResult<AssemblyOperationReceipt> detach =
                fixture.Authority.DetachMotherboard(
                    OperationId("operation.detach-after-custody-check"),
                    fixture.ItemId,
                    fixture.SlotId);

            Assert.That(detach.IsSuccess, Is.True);
            Assert.That(fixture.Authority.Revision, Is.EqualTo(assemblyRevision + 1));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision + 1));
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(receiptCount + 1));
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ItemId,
                out InventoryItemRecord detached), Is.True);
            Assert.That(detached.ContainerId, Is.EqualTo(fixture.HandsId));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void ManagedWorkbenchRejectsRawTransferBeforeAttachWithoutMutation()
        {
            Fixture fixture = Fixture.Create();
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult result = fixture.Inventory.TransferSerializedItem(
                fixture.ItemId,
                fixture.WorkbenchId);

            Assert.That(result.Error,
                Is.EqualTo(InventoryFailures.SerializedTransferContainerManaged));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Authority.Revision, Is.Zero);
            Assert.That(fixture.Authority.ReceiptCount, Is.Zero);
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ItemId,
                out InventoryItemRecord unchanged), Is.True);
            Assert.That(unchanged.ContainerId, Is.EqualTo(fixture.HandsId));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void ReservedMotherboardCannotAttachUntilReservationIsReleased()
        {
            Fixture fixture = Fixture.Create();
            StableId<ReservationIdScope> reservationId =
                StableId<ReservationIdScope>.Parse("reservation.motherboard-seat");
            StableId<InventoryClaimIdScope> claimId =
                StableId<InventoryClaimIdScope>.Parse("claim.motherboard-seat");
            Assert.That(fixture.Inventory.ReserveSerializedItem(
                reservationId,
                claimId,
                fixture.ItemId).IsSuccess, Is.True);
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult<AssemblyOperationReceipt> blocked =
                fixture.Authority.AttachMotherboard(
                    OperationId("operation.attach-reserved"),
                    fixture.ItemId,
                    fixture.SlotId);

            Assert.That(blocked.Error, Is.EqualTo(AssemblyFailures.ItemNotInActorHands));
            Assert.That(fixture.Authority.Revision, Is.Zero);
            Assert.That(fixture.Authority.ReceiptCount, Is.Zero);
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Inventory.ReservationCount, Is.EqualTo(1));
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ItemId,
                out InventoryItemRecord reserved), Is.True);
            Assert.That(reserved.ContainerId, Is.EqualTo(fixture.HandsId));

            Assert.That(fixture.Inventory.ReleaseReservation(reservationId).IsSuccess, Is.True);
            Assert.That(fixture.Authority.AttachMotherboard(
                OperationId("operation.attach-after-release"),
                fixture.ItemId,
                fixture.SlotId).IsSuccess, Is.True);
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void SeatedMotherboardCannotBeReservedWithoutMutation()
        {
            Fixture fixture = Fixture.Create();
            fixture.Authority.AttachMotherboard(
                OperationId("operation.attach-before-reservation"),
                fixture.ItemId,
                fixture.SlotId);
            long assemblyRevision = fixture.Authority.Revision;
            long inventoryRevision = fixture.Inventory.Revision;
            int receiptCount = fixture.Authority.ReceiptCount;

            OperationResult reservation = fixture.Inventory.ReserveSerializedItem(
                StableId<ReservationIdScope>.Parse("reservation.seated-motherboard"),
                StableId<InventoryClaimIdScope>.Parse("claim.seated-motherboard"),
                fixture.ItemId);

            Assert.That(reservation.Error,
                Is.EqualTo(InventoryFailures.SerializedTransferContainerManaged));
            Assert.That(fixture.Authority.Revision, Is.EqualTo(assemblyRevision));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(receiptCount));
            Assert.That(fixture.Inventory.ReservationCount, Is.Zero);
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void CreateRejectsValueEqualForeignCatalogAuthority()
        {
            Fixture fixture = Fixture.Create();
            ProductCatalog valueEqualForeign = ProductCatalog.Create(
                fixture.Products.Definitions).Value;
            InventoryAuthority foreignInventory = InventoryAuthority.Create(
                valueEqualForeign).Value;
            foreignInventory.RegisterContainer(InventoryContainerDefinition.Create(
                fixture.HandsId,
                InventoryContainerKind.ActorHands,
                2).Value);
            foreignInventory.RegisterContainer(InventoryContainerDefinition.Create(
                fixture.WorkbenchId,
                InventoryContainerKind.Workbench,
                1).Value);

            OperationResult<AssemblyBuildAuthority> result = AssemblyBuildAuthority.Create(
                fixture.Components,
                foreignInventory,
                StableId<PcBuildIdScope>.Parse("build.foreign-catalog"),
                StableId<ChassisIdScope>.Parse("chassis.foreign-catalog"),
                fixture.SlotId,
                fixture.FastenerId,
                fixture.HandsId,
                fixture.WorkbenchId,
                MotherboardFormFactor.MicroAtx);

            Assert.That(result.Error, Is.EqualTo(AssemblyFailures.CatalogAuthorityMismatch));
            Assert.That(foreignInventory.Revision, Is.EqualTo(2));
        }

        [Test]
        public void PublicFailureCodesMatchIssue53AssemblyContract()
        {
            Assert.That(AssemblyFailures.InvalidBuildId.Code, Is.EqualTo("assembly.invalid-build"));
            Assert.That(AssemblyFailures.InvalidChassisId.Code, Is.EqualTo("assembly.invalid-chassis"));
            Assert.That(AssemblyFailures.InvalidSlotId.Code, Is.EqualTo("assembly.invalid-slot"));
            Assert.That(AssemblyFailures.InvalidFastener.Code,
                Is.EqualTo("assembly.invalid-fastener"));
            Assert.That(AssemblyFailures.InvalidComponent.Code, Is.EqualTo("assembly.invalid-component"));
            Assert.That(AssemblyFailures.ComponentKindMismatch.Code,
                Is.EqualTo("assembly.component-kind-mismatch"));
            Assert.That(AssemblyFailures.FormFactorMismatch.Code,
                Is.EqualTo("assembly.form-factor-mismatch"));
            Assert.That(AssemblyFailures.SlotOccupied.Code, Is.EqualTo("assembly.slot-occupied"));
            Assert.That(AssemblyFailures.ComponentNotInActorHands.Code,
                Is.EqualTo("assembly.component-not-in-hands"));
            Assert.That(AssemblyFailures.ComponentNotSeated.Code,
                Is.EqualTo("assembly.component-not-seated"));
            Assert.That(AssemblyFailures.ComponentSecured.Code,
                Is.EqualTo("assembly.component-secured"));
            Assert.That(AssemblyFailures.FastenerOutOfOrder.Code,
                Is.EqualTo("assembly.fastener-out-of-order"));
            Assert.That(AssemblyFailures.IdentityConflict.Code,
                Is.EqualTo("assembly.identity-conflict"));
            Assert.That(AssemblyFailures.PlanForeign.Code, Is.EqualTo("assembly.plan-foreign"));
            Assert.That(AssemblyFailures.PlanStale.Code, Is.EqualTo("assembly.plan-stale"));
            Assert.That(AssemblyFailures.RevisionOverflow.Code,
                Is.EqualTo("assembly.revision-overflow"));
            Assert.That(AssemblyFailures.HandsCapacityExceeded.Code,
                Is.EqualTo("assembly.hands.capacity"));
            Assert.That(AssemblyFailures.InventoryRevisionOverflow,
                Is.EqualTo(AssemblyFailures.RevisionOverflow));
        }

        [Test]
        public void SnapshotAndReceiptLookupExposeStableReadOnlyProjection()
        {
            Fixture fixture = Fixture.Create();
            StableId<AssemblyOperationIdScope> operationId = OperationId("operation.snapshot");
            AssemblyOperationReceipt receipt = fixture.Authority.AttachMotherboard(
                operationId,
                fixture.ItemId,
                fixture.SlotId).Value;

            AssemblyBuildSnapshot snapshot = fixture.Authority.GetSnapshot();

            Assert.That(snapshot.BuildId, Is.EqualTo(fixture.BuildId));
            Assert.That(snapshot.ChassisId, Is.EqualTo(fixture.ChassisId));
            Assert.That(snapshot.MotherboardSlotId, Is.EqualTo(fixture.SlotId));
            Assert.That(snapshot.MotherboardFastenerId, Is.EqualTo(fixture.FastenerId));
            Assert.That(snapshot.HandsContainerId, Is.EqualTo(fixture.HandsId));
            Assert.That(snapshot.WorkbenchContainerId, Is.EqualTo(fixture.WorkbenchId));
            Assert.That(snapshot.SupportedMotherboardFormFactor,
                Is.EqualTo(MotherboardFormFactor.MicroAtx));
            Assert.That(snapshot.MotherboardSeatState,
                Is.EqualTo(AssemblySeatState.SeatedUnsecured));
            Assert.That(snapshot.MotherboardItemId, Is.EqualTo(fixture.ItemId));
            Assert.That(snapshot.MotherboardProductId, Is.EqualTo(fixture.ItemProductId));
            Assert.That(snapshot.InstalledByOperationId, Is.EqualTo(operationId));
            Assert.That(snapshot.SecuredByOperationId.IsEmpty, Is.True);
            Assert.That(snapshot.Revision, Is.EqualTo(1));
            Assert.That(fixture.Authority.TryGetReceipt(operationId, out AssemblyOperationReceipt found),
                Is.True);
            Assert.That(found, Is.SameAs(receipt));
            Assert.That(fixture.Authority.GetReceipts(), Is.EqualTo(new[] { receipt }));
        }

        [TestCase(0, ProcessorSocketState.EmptyOpen)]
        [TestCase(1, ProcessorSocketState.ProcessorSeatedOpen)]
        [TestCase(2, ProcessorSocketState.ProcessorRetained)]
        [TestCase(3, ProcessorSocketState.ProcessorRetained)]
        [TestCase(4, ProcessorSocketState.ProcessorRetained)]
        [TestCase(5, ProcessorSocketState.ProcessorSeatedOpen)]
        [TestCase(6, ProcessorSocketState.EmptyOpen)]
        public void ProcessorRestoresFromDiskWithOriginalSeatAndReplay(int steps, ProcessorSocketState expected)
        {
            var f = ProcessorFixture.Create();
            f.AttachAndSecureMotherboard();
            var build = f.Authority;
            var seat = OperationId("save.cpu.seat");
            var close = OperationId("save.cpu.close");
            var loosen = OperationId("save.board.loosen");
            var tighten = OperationId("save.board.tighten");
            var open = OperationId("save.cpu.open");
            var remove = OperationId("save.cpu.remove");
            var operations = new Func<AssemblyBuildAuthority, OperationResult<AssemblyOperationReceipt>>[]
            {
                b => b.SeatProcessor(seat, f.ProcessorItemId, f.ProcessorSlotId, f.AttachId, f.SecureId, 2),
                b => b.CloseProcessorRetention(close, f.ProcessorItemId, f.ProcessorSlotId, f.RetentionId, seat, 3),
                b => b.UnsecureMotherboardFastener(loosen, f.MotherboardItemId, f.MotherboardSlotId, f.FastenerId, f.AttachId, f.SecureId, 4),
                b => b.SecureMotherboardFastener(tighten, f.MotherboardItemId, f.MotherboardSlotId, f.FastenerId, f.AttachId, 5),
                b => b.OpenProcessorRetention(open, f.ProcessorItemId, f.ProcessorSlotId, f.RetentionId, seat, close, 6),
                b => b.RemoveProcessor(remove, f.ProcessorItemId, f.ProcessorSlotId, seat, 7)
            };
            foreach (var apply in operations.Take(steps))
                Assert.That(apply(build).IsSuccess, Is.True);

            var parts = new[]
            {
                new SaveSection("inventory", InventorySnapshot.SchemaVersion, f.Inventory.CaptureSnapshot().Value.CopyBytes()),
                new SaveSection("motherboard", 1, build.CaptureMotherboardSnapshot().Value),
                new SaveSection("processor", 1, build.CaptureProcessorSocketSnapshot().Value),
                new SaveSection("assembly-history", 2, build.CaptureProcessorAssemblyHistory().Value)
            };
            var bytes = ReadFromSaveFile(parts);
            var inventory = InventoryAuthority.RestoreSnapshot(f.Products, new InventorySnapshot(bytes["inventory"])).Value;
            var result = build.RestoreProcessorSocketSnapshot(inventory, bytes["motherboard"], bytes["processor"], bytes["assembly-history"]);
            Assert.That(result.IsSuccess, Is.True, result.Error.Code);
            var loaded = result.Value;
            Assert.That(loaded.ProcessorSocketState, Is.EqualTo(expected));
            Assert.That(loaded.ProcessorItemId, Is.EqualTo(build.ProcessorItemId));
            Assert.That(inventory.TryGetSerializedItem(f.ProcessorItemId, out var physical), Is.True);
            Assert.That(physical.ContainerId, Is.EqualTo(expected == ProcessorSocketState.EmptyOpen ? f.HandsId : f.ProcessorSocketContainerId));
            for (int i = 0; i < steps; i++)
            {
                var replay = operations[i](loaded);
                Assert.That(replay.IsSuccess, Is.True, replay.Error.Code);
                Assert.That(replay.Value, Is.SameAs(loaded.GetReceipts()[i + 2]));
            }
            Assert.That(loaded.CaptureProcessorAssemblyHistory().Value, Is.EqualTo(bytes["assembly-history"]));
            Assert.That(loaded.CaptureProcessorSocketSnapshot().Value, Is.EqualTo(bytes["processor"]));
            Assert.That(inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(bytes["inventory"]));
            if (steps < operations.Length)
                Assert.That(operations[steps](loaded).IsSuccess, Is.True);
        }

        [Test]
        public void ProcessorHistoryCannotReplaceOriginalBoardFastenerWithLaterValidFastener()
        {
            var f = ProcessorFixture.Create();
            f.AttachAndSecureMotherboard();
            var build = f.Authority;
            var seat = OperationId("save.cpu.seat");
            // Equal-length valid IDs let the test replace only the reference in the last receipt.
            var later = OperationId(f.SecureId.Value.Substring(0, f.SecureId.Value.Length - 1) + "2");
            Assert.That(build.SeatProcessor(seat, f.ProcessorItemId, f.ProcessorSlotId, f.AttachId, f.SecureId, 2).IsSuccess, Is.True);
            Assert.That(build.UnsecureMotherboardFastener(OperationId("save.loosen"), f.MotherboardItemId,
                f.MotherboardSlotId, f.FastenerId, f.AttachId, f.SecureId, 3).IsSuccess, Is.True);
            Assert.That(build.SecureMotherboardFastener(later, f.MotherboardItemId, f.MotherboardSlotId,
                f.FastenerId, f.AttachId, 4).IsSuccess, Is.True);
            var closed = build.CloseProcessorRetention(OperationId("save.cpu.close"), f.ProcessorItemId,
                f.ProcessorSlotId, f.RetentionId, seat, 5);
            Assert.That(closed.IsSuccess, Is.True);
            Assert.That(closed.Value.SourceSecureOperationId, Is.EqualTo(f.SecureId));
            var board = build.CaptureMotherboardSnapshot().Value;
            var cpu = build.CaptureProcessorSocketSnapshot().Value;
            var history = build.CaptureProcessorAssemblyHistory().Value;
            var bad = (byte[])history.Clone();
            int offset = Encoding.ASCII.GetString(bad).LastIndexOf(f.SecureId.Value, StringComparison.Ordinal);
            Assert.That(offset, Is.GreaterThan(0));
            Encoding.ASCII.GetBytes(later.Value).CopyTo(bad, offset);
            var stock = InventoryAuthority.RestoreSnapshot(f.Products, f.Inventory.CaptureSnapshot().Value).Value;
            Assert.That(build.RestoreProcessorSocketSnapshot(stock, board, cpu, bad).IsFailure, Is.True);
            Assert.That(build.RestoreProcessorSocketSnapshot(stock, board, cpu, history).IsSuccess, Is.True);
        }

        [Test]
        public void InvalidProcessorSectionsRejectBeforeBindingAndLegacyBoardHistoryStillLoads()
        {
            var f = ProcessorFixture.Create();
            f.AttachAndSecureMotherboard();
            var build = f.Authority;
            var stock = InventoryAuthority.RestoreSnapshot(f.Products, f.Inventory.CaptureSnapshot().Value).Value;
            var board = build.CaptureMotherboardSnapshot().Value;
            var cpu = build.CaptureProcessorSocketSnapshot().Value;
            var history = build.CaptureProcessorAssemblyHistory().Value;
            var legacy = build.CaptureMotherboardHistory().Value;
            Assert.That(build.RestoreProcessorSocketSnapshot(stock, board, cpu, null).IsFailure, Is.True);
            Assert.That(build.RestoreProcessorSocketSnapshot(stock, board, null, history).IsFailure, Is.True);
            Assert.That(build.RestoreProcessorSocketSnapshot(stock, board, cpu.Take(cpu.Length - 1).ToArray(), history).IsFailure, Is.True);
            Assert.That(build.RestoreProcessorSocketSnapshot(stock, board, cpu, history.Concat(new byte[] { 0 }).ToArray()).IsFailure, Is.True);
            Assert.That(build.RestoreMotherboardSnapshot(stock, board, history).IsFailure, Is.True);
            Assert.That(build.RestoreProcessorSocketSnapshot(stock, board, cpu, legacy).IsSuccess, Is.True);
            Assert.That(build.RestoreProcessorSocketSnapshot(stock, board, cpu, history).IsFailure, Is.True);
        }

        [Test]
        public void ProcessorSocketSnapshotRequiresSupportedLayout()
        {
            Assert.That(Fixture.Create().Authority.CaptureProcessorSocketSnapshot().Error,
                Is.EqualTo(AssemblyFailures.ProcessorSocketUnavailable));
        }

        [Test]
        public void ProcessorSeatRetentionAndRemovalPreserveExactCustodyAndReplay()
        {
            ProcessorFixture fixture = ProcessorFixture.Create();
            fixture.AttachAndSecureMotherboard();
            CheckSnapshot(ProcessorSocketState.EmptyOpen, "", "");
            long inventoryBeforeSeat = fixture.Inventory.Revision;
            StableId<AssemblyOperationIdScope> seatId =
                OperationId("operation.processor-seat");

            OperationResult<AssemblyOperationReceipt> seated =
                fixture.Authority.SeatProcessor(
                    seatId,
                    fixture.ProcessorItemId,
                    fixture.ProcessorSlotId,
                    fixture.AttachId,
                    fixture.SecureId,
                    2);
            OperationResult<AssemblyOperationReceipt> seatReplay =
                fixture.Authority.SeatProcessor(
                    seatId,
                    fixture.ProcessorItemId,
                    fixture.ProcessorSlotId,
                    fixture.AttachId,
                    fixture.SecureId,
                    2);

            Assert.That(seated.IsSuccess, Is.True);
            Assert.That(seatReplay.Value, Is.SameAs(seated.Value));
            Assert.That(seated.Value.OperationKind,
                Is.EqualTo(AssemblyOperationKind.SeatProcessor));
            Assert.That(seated.Value.PreviousProcessorSocketState,
                Is.EqualTo(ProcessorSocketState.EmptyOpen));
            Assert.That(seated.Value.ResultingProcessorSocketState,
                Is.EqualTo(ProcessorSocketState.ProcessorSeatedOpen));
            Assert.That(seated.Value.SourceContainerId, Is.EqualTo(fixture.HandsId));
            Assert.That(seated.Value.TargetContainerId,
                Is.EqualTo(fixture.ProcessorSocketContainerId));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryBeforeSeat + 1));
            Assert.That(fixture.Authority.EvaluateBenchmarkReadiness().Error,
                Is.EqualTo(AssemblyFailures.ProcessorUnretained));

            CheckSnapshot(ProcessorSocketState.ProcessorSeatedOpen, seatId.Value, "");
            long inventoryBeforeRetention = fixture.Inventory.Revision;
            StableId<AssemblyOperationIdScope> retainId =
                OperationId("operation.processor-retain");
            AssemblyOperationReceipt retained =
                fixture.Authority.CloseProcessorRetention(
                    retainId,
                    fixture.ProcessorItemId,
                    fixture.ProcessorSlotId,
                    fixture.RetentionId,
                    seatId,
                    3).Value;
            AssemblyOperationReceipt retainedReplay =
                fixture.Authority.CloseProcessorRetention(
                    retainId,
                    fixture.ProcessorItemId,
                    fixture.ProcessorSlotId,
                    fixture.RetentionId,
                    seatId,
                    3).Value;

            Assert.That(retainedReplay, Is.SameAs(retained));
            Assert.That(retained.ResultingProcessorSocketState,
                Is.EqualTo(ProcessorSocketState.ProcessorRetained));
            Assert.That(retained.RetentionId, Is.EqualTo(fixture.RetentionId));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryBeforeRetention));
            Assert.That(fixture.Authority.EvaluateBenchmarkReadiness().Error,
                Is.EqualTo(AssemblyFailures.BuildIncomplete));

            CheckSnapshot(ProcessorSocketState.ProcessorRetained, seatId.Value, retainId.Value);
            StableId<AssemblyOperationIdScope> openId =
                OperationId("operation.processor-open");
            Assert.That(fixture.Authority.OpenProcessorRetention(
                openId,
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                fixture.RetentionId,
                seatId,
                retainId,
                4).IsSuccess, Is.True);
            CheckSnapshot(ProcessorSocketState.ProcessorSeatedOpen, seatId.Value, "");
            long inventoryBeforeRemove = fixture.Inventory.Revision;
            StableId<AssemblyOperationIdScope> removeId =
                OperationId("operation.processor-remove");
            AssemblyOperationReceipt removed = fixture.Authority.RemoveProcessor(
                removeId,
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                seatId,
                5).Value;
            AssemblyOperationReceipt removeReplay = fixture.Authority.RemoveProcessor(
                removeId,
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                seatId,
                5).Value;

            Assert.That(removeReplay, Is.SameAs(removed));
            Assert.That(removed.ResultingProcessorSocketState,
                Is.EqualTo(ProcessorSocketState.EmptyOpen));
            Assert.That(fixture.Authority.Revision, Is.EqualTo(6));
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(6));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryBeforeRemove + 1));
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ProcessorItemId,
                out InventoryItemRecord returned), Is.True);
            Assert.That(returned.ContainerId, Is.EqualTo(fixture.HandsId));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
            CheckSnapshot(ProcessorSocketState.EmptyOpen, "", "");

            void CheckSnapshot(ProcessorSocketState state, string seatedBy, string retainedBy)
            {
                var build = fixture.Authority;
                long revision = build.Revision;
                int receipts = build.ReceiptCount;
                byte[] inventory = fixture.Inventory.CaptureSnapshot().Value.CopyBytes();
                byte[] bytes = build.CaptureProcessorSocketSnapshot().Value;
                Assert.That(build.CaptureProcessorSocketSnapshot().Value, Is.EqualTo(bytes));
                Assert.That(build.Revision, Is.EqualTo(revision));
                Assert.That(build.ReceiptCount, Is.EqualTo(receipts));
                Assert.That(build.ProcessorSocketState, Is.EqualTo(state));
                Assert.That(fixture.Inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(inventory));
                Assert.That(build.ValidateInvariants().IsSuccess, Is.True);

                using (var reader = new BinaryReader(new MemoryStream(bytes)))
                {
                    string Id() => Encoding.ASCII.GetString(reader.ReadBytes(reader.ReadInt32()));
                    Assert.That(reader.ReadInt32(), Is.EqualTo(1));
                    Assert.That(reader.ReadInt64(), Is.EqualTo(revision));
                    Assert.That(Id(), Is.EqualTo(fixture.BuildId.Value));
                    Assert.That(Id(), Is.EqualTo(fixture.ChassisId.Value));
                    Assert.That(Id(), Is.EqualTo(fixture.MotherboardItemId.Value));
                    Assert.That(Id(), Is.EqualTo(fixture.MotherboardProductId.Value));
                    Assert.That(Id(), Is.EqualTo(fixture.AttachId.Value));
                    Assert.That(Id(), Is.EqualTo(fixture.SecureId.Value));
                    Assert.That(Id(), Is.EqualTo(fixture.ProcessorSlotId.Value));
                    Assert.That(Id(), Is.EqualTo(fixture.RetentionId.Value));
                    Assert.That(Id(), Is.EqualTo(fixture.ProcessorSocketContainerId.Value));
                    Assert.That(reader.ReadInt32(), Is.EqualTo((int)CpuSocketFamily.Lga1700));
                    Assert.That(reader.ReadInt32(), Is.EqualTo((int)state));
                    bool empty = state == ProcessorSocketState.EmptyOpen;
                    Assert.That(Id(), Is.EqualTo(empty ? "" : fixture.ProcessorItemId.Value));
                    Assert.That(Id(), Is.EqualTo(empty ? "" : fixture.ProcessorProductId.Value));
                    Assert.That(Id(), Is.EqualTo(seatedBy));
                    Assert.That(Id(), Is.EqualTo(retainedBy));
                    Assert.That(reader.BaseStream.Position, Is.EqualTo(bytes.Length));
                }
            }
        }

        [Test]
        public void ProcessorMismatchAndStaleLineageFailWithoutMutation()
        {
            ProcessorFixture mismatch = ProcessorFixture.Create(
                "component.processor-am5");
            mismatch.AttachAndSecureMotherboard();
            long mismatchInventoryRevision = mismatch.Inventory.Revision;

            OperationResult<AssemblyOperationReceipt> incompatible =
                mismatch.Authority.SeatProcessor(
                    OperationId("operation.processor-mismatch"),
                    mismatch.ProcessorItemId,
                    mismatch.ProcessorSlotId,
                    mismatch.AttachId,
                    mismatch.SecureId,
                    2);

            Assert.That(incompatible.Error,
                Is.EqualTo(AssemblyFailures.CpuSocketFamilyMismatch));
            Assert.That(mismatch.Authority.Revision, Is.EqualTo(2));
            Assert.That(mismatch.Authority.ProcessorSocketState,
                Is.EqualTo(ProcessorSocketState.EmptyOpen));
            Assert.That(mismatch.Inventory.Revision,
                Is.EqualTo(mismatchInventoryRevision));

            ProcessorFixture stale = ProcessorFixture.Create();
            stale.AttachAndSecureMotherboard();
            long staleInventoryRevision = stale.Inventory.Revision;
            OperationResult<AssemblyOperationReceipt> staleResult =
                stale.Authority.SeatProcessor(
                    OperationId("operation.processor-stale"),
                    stale.ProcessorItemId,
                    stale.ProcessorSlotId,
                    stale.AttachId,
                    stale.SecureId,
                    1);

            Assert.That(staleResult.Error, Is.EqualTo(AssemblyFailures.PlanStale));
            Assert.That(stale.Authority.Revision, Is.EqualTo(2));
            Assert.That(stale.Inventory.Revision, Is.EqualTo(staleInventoryRevision));
            Assert.That(stale.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void InstalledProcessorBlocksMotherboardDetachUntilOpenedAndRemoved()
        {
            ProcessorFixture fixture = ProcessorFixture.Create();
            fixture.AttachAndSecureMotherboard();
            StableId<AssemblyOperationIdScope> seatId =
                OperationId("operation.detach-gate-seat");
            StableId<AssemblyOperationIdScope> retainId =
                OperationId("operation.detach-gate-retain");
            fixture.Authority.SeatProcessor(
                seatId,
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                fixture.AttachId,
                fixture.SecureId,
                2);
            fixture.Authority.CloseProcessorRetention(
                retainId,
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                fixture.RetentionId,
                seatId,
                3);
            long securedAssemblyRevision = fixture.Authority.Revision;
            long securedInventoryRevision = fixture.Inventory.Revision;
            int securedReceiptCount = fixture.Authority.ReceiptCount;

            OperationResult<AssemblyOperationReceipt> securedBlocked =
                fixture.Authority.DetachMotherboard(
                    OperationId("operation.detach-gate-secured-blocked"),
                    fixture.MotherboardItemId,
                    fixture.MotherboardSlotId);

            Assert.That(securedBlocked.Error,
                Is.EqualTo(AssemblyFailures.ProcessorInstalled));
            Assert.That(fixture.Authority.Revision, Is.EqualTo(securedAssemblyRevision));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(securedInventoryRevision));
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(securedReceiptCount));
            fixture.Authority.UnsecureMotherboardFastener(
                OperationId("operation.detach-gate-unsecure"),
                fixture.MotherboardItemId,
                fixture.MotherboardSlotId,
                fixture.FastenerId,
                fixture.AttachId,
                fixture.SecureId,
                4);
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult<AssemblyOperationReceipt> blocked =
                fixture.Authority.DetachMotherboard(
                    OperationId("operation.detach-gate-blocked"),
                    fixture.MotherboardItemId,
                    fixture.MotherboardSlotId);

            Assert.That(blocked.Error, Is.EqualTo(AssemblyFailures.ProcessorInstalled));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Authority.OpenProcessorRetention(
                OperationId("operation.detach-gate-open"),
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                fixture.RetentionId,
                seatId,
                retainId,
                5).IsSuccess, Is.True);
            Assert.That(fixture.Authority.RemoveProcessor(
                OperationId("operation.detach-gate-remove"),
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                seatId,
                6).IsSuccess, Is.True);
            Assert.That(fixture.Authority.DetachMotherboard(
                OperationId("operation.detach-gate-detach"),
                fixture.MotherboardItemId,
                fixture.MotherboardSlotId).IsSuccess, Is.True);
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void ProcessorSeatReportsHostStateBeforeLineageWithoutMutation()
        {
            ProcessorFixture fixture = ProcessorFixture.Create();
            long initialInventoryRevision = fixture.Inventory.Revision;

            OperationResult<AssemblyOperationReceipt> missing =
                fixture.Authority.SeatProcessor(
                    OperationId("operation.processor-host-missing"),
                    fixture.ProcessorItemId,
                    fixture.ProcessorSlotId,
                    default,
                    default,
                    0);

            Assert.That(missing.Error, Is.EqualTo(AssemblyFailures.MotherboardMissing));
            Assert.That(fixture.Authority.Revision, Is.Zero);
            Assert.That(fixture.Authority.ReceiptCount, Is.Zero);
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(initialInventoryRevision));

            Assert.That(fixture.Authority.AttachMotherboard(
                fixture.AttachId,
                fixture.MotherboardItemId,
                fixture.MotherboardSlotId).IsSuccess, Is.True);
            long attachedInventoryRevision = fixture.Inventory.Revision;
            int attachedReceiptCount = fixture.Authority.ReceiptCount;

            OperationResult<AssemblyOperationReceipt> unsecured =
                fixture.Authority.SeatProcessor(
                    OperationId("operation.processor-host-unsecured"),
                    fixture.ProcessorItemId,
                    fixture.ProcessorSlotId,
                    fixture.AttachId,
                    default,
                    1);

            Assert.That(unsecured.Error,
                Is.EqualTo(AssemblyFailures.MotherboardUnsecured));
            Assert.That(fixture.Authority.Revision, Is.EqualTo(1));
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(attachedReceiptCount));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(attachedInventoryRevision));
            Assert.That(fixture.Authority.ProcessorSocketState,
                Is.EqualTo(ProcessorSocketState.EmptyOpen));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void ProcessorSnapshotExposesStableSocketRetentionAndBenchmarkGates()
        {
            ProcessorFixture fixture = ProcessorFixture.Create();
            Assert.That(fixture.Authority.EvaluateBenchmarkReadiness().Error,
                Is.EqualTo(AssemblyFailures.MotherboardMissing));
            fixture.AttachAndSecureMotherboard();
            Assert.That(fixture.Authority.EvaluateBenchmarkReadiness().Error,
                Is.EqualTo(AssemblyFailures.ProcessorMissing));

            AssemblyBuildSnapshot snapshot = fixture.Authority.GetSnapshot();

            Assert.That(snapshot.HasProcessorSocket, Is.True);
            Assert.That(snapshot.ProcessorSlotId, Is.EqualTo(fixture.ProcessorSlotId));
            Assert.That(snapshot.ProcessorRetentionId, Is.EqualTo(fixture.RetentionId));
            Assert.That(snapshot.ProcessorSocketContainerId,
                Is.EqualTo(fixture.ProcessorSocketContainerId));
            Assert.That(snapshot.SupportedCpuSocketFamily,
                Is.EqualTo(CpuSocketFamily.Lga1700));
            Assert.That(snapshot.ProcessorSocketState,
                Is.EqualTo(ProcessorSocketState.EmptyOpen));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void OccupiedProcessorSocketFailsAtomicPairClaimWithoutManagingWorkbench()
        {
            ProcessorFixture fixture = ProcessorFixture.CreateUnclaimed(
                fillProcessorSocket: true);
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult<AssemblyBuildAuthority> result =
                fixture.TryCreateAuthority();

            Assert.That(result.Error,
                Is.EqualTo(AssemblyFailures.ProcessorSocketOccupied));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Inventory.TransferSerializedItem(
                fixture.MotherboardItemId,
                fixture.WorkbenchId).IsSuccess, Is.True);
            Assert.That(fixture.Inventory.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void ProcessorSocketCapacityMustBeExactlyOneAndPairClaimFailureIsAtomic()
        {
            ProcessorFixture fixture = ProcessorFixture.CreateUnclaimed(
                processorSocketCapacity: 2);
            long inventoryRevision = fixture.Inventory.Revision;

            OperationResult<AssemblyBuildAuthority> result =
                fixture.TryCreateAuthority();

            Assert.That(result.Error,
                Is.EqualTo(AssemblyFailures.InvalidProcessorSocketContainer));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Inventory.TransferSerializedItem(
                fixture.MotherboardItemId,
                fixture.WorkbenchId).IsSuccess, Is.True);
            Assert.That(fixture.Inventory.TransferSerializedItem(
                fixture.ProcessorItemId,
                fixture.ProcessorSocketContainerId).IsSuccess, Is.True);
            Assert.That(fixture.Inventory.GetContainerQuantity(
                fixture.ProcessorSocketContainerId).Value, Is.EqualTo(1));
            Assert.That(fixture.Inventory.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void ProcessorFullCycleDelayedReplayAndConflictsNeverRewriteFinalCustody()
        {
            ProcessorFixture fixture = ProcessorFixture.Create();
            fixture.AttachAndSecureMotherboard();
            StableId<AssemblyOperationIdScope> seatId =
                OperationId("operation.processor-delayed-seat");
            StableId<AssemblyOperationIdScope> closeId =
                OperationId("operation.processor-delayed-close");
            StableId<AssemblyOperationIdScope> openId =
                OperationId("operation.processor-delayed-open");
            StableId<AssemblyOperationIdScope> removeId =
                OperationId("operation.processor-delayed-remove");

            AssemblyOperationReceipt seat = fixture.Authority.SeatProcessor(
                seatId,
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                fixture.AttachId,
                fixture.SecureId,
                2).Value;
            AssemblyOperationReceipt close = fixture.Authority.CloseProcessorRetention(
                closeId,
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                fixture.RetentionId,
                seatId,
                3).Value;
            AssemblyOperationReceipt open = fixture.Authority.OpenProcessorRetention(
                openId,
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                fixture.RetentionId,
                seatId,
                closeId,
                4).Value;
            AssemblyOperationReceipt remove = fixture.Authority.RemoveProcessor(
                removeId,
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                seatId,
                5).Value;
            long finalAssemblyRevision = fixture.Authority.Revision;
            long finalInventoryRevision = fixture.Inventory.Revision;
            int finalReceiptCount = fixture.Authority.ReceiptCount;

            Assert.That(fixture.Authority.SeatProcessor(
                seatId,
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                fixture.AttachId,
                fixture.SecureId,
                2).Value, Is.SameAs(seat));
            Assert.That(fixture.Authority.CloseProcessorRetention(
                closeId,
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                fixture.RetentionId,
                seatId,
                3).Value, Is.SameAs(close));
            Assert.That(fixture.Authority.OpenProcessorRetention(
                openId,
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                fixture.RetentionId,
                seatId,
                closeId,
                4).Value, Is.SameAs(open));
            Assert.That(fixture.Authority.RemoveProcessor(
                removeId,
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                seatId,
                5).Value, Is.SameAs(remove));

            Assert.That(fixture.Authority.SeatProcessor(
                seatId,
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                fixture.AttachId,
                default,
                2).Error, Is.EqualTo(AssemblyFailures.OperationConflict));
            Assert.That(fixture.Authority.CloseProcessorRetention(
                seatId,
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                fixture.RetentionId,
                seatId,
                3).Error, Is.EqualTo(AssemblyFailures.OperationConflict));
            Assert.That(fixture.Authority.Revision, Is.EqualTo(finalAssemblyRevision));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(finalInventoryRevision));
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(finalReceiptCount));
            Assert.That(fixture.Authority.ProcessorSocketState,
                Is.EqualTo(ProcessorSocketState.EmptyOpen));
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ProcessorItemId,
                out InventoryItemRecord returned), Is.True);
            Assert.That(returned.ContainerId, Is.EqualTo(fixture.HandsId));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void ProcessorRemoveIntoFullHandsFailsWithoutMutation()
        {
            ProcessorFixture fixture = ProcessorFixture.Create();
            fixture.AttachAndSecureMotherboard();
            StableId<AssemblyOperationIdScope> seatId =
                OperationId("operation.processor-full-hands-seat");
            Assert.That(fixture.Authority.SeatProcessor(
                seatId,
                fixture.ProcessorItemId,
                fixture.ProcessorSlotId,
                fixture.AttachId,
                fixture.SecureId,
                2).IsSuccess, Is.True);
            for (int index = 0; index < 3; index++)
            {
                Assert.That(fixture.Inventory.ReceiveSerializedItem(
                    StableId<ItemInstanceIdScope>.Parse($"item.hands-blocker-{index}"),
                    fixture.ProcessorProductId,
                    fixture.HandsId,
                    InventoryCondition.OpenBox,
                    InventoryUnitCost.Create("EUR", 10_000 + index).Value).IsSuccess,
                    Is.True);
            }

            long assemblyRevision = fixture.Authority.Revision;
            long inventoryRevision = fixture.Inventory.Revision;
            int receiptCount = fixture.Authority.ReceiptCount;
            OperationResult<AssemblyOperationReceipt> blocked =
                fixture.Authority.RemoveProcessor(
                    OperationId("operation.processor-full-hands-remove"),
                    fixture.ProcessorItemId,
                    fixture.ProcessorSlotId,
                    seatId,
                    3);

            Assert.That(blocked.Error, Is.EqualTo(AssemblyFailures.HandsCapacityExceeded));
            Assert.That(fixture.Authority.Revision, Is.EqualTo(assemblyRevision));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(inventoryRevision));
            Assert.That(fixture.Authority.ReceiptCount, Is.EqualTo(receiptCount));
            Assert.That(fixture.Authority.ProcessorSocketState,
                Is.EqualTo(ProcessorSocketState.ProcessorSeatedOpen));
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ProcessorItemId,
                out InventoryItemRecord seated), Is.True);
            Assert.That(seated.ContainerId,
                Is.EqualTo(fixture.ProcessorSocketContainerId));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        private static void AssertFailureWithoutMutation(
            Fixture fixture,
            OperationResult<AssemblyOperationReceipt> result,
            Failure expectedFailure)
        {
            Assert.That(result.Error, Is.EqualTo(expectedFailure));
            Assert.That(fixture.Authority.Revision, Is.Zero);
            Assert.That(fixture.Authority.ReceiptCount, Is.Zero);
            Assert.That(fixture.Authority.MotherboardSeatState, Is.EqualTo(AssemblySeatState.Empty));
            Assert.That(fixture.Inventory.TryGetSerializedItem(
                fixture.ItemId,
                out InventoryItemRecord unchanged), Is.True);
            Assert.That(unchanged.ContainerId, Is.EqualTo(fixture.HandsId));
            Assert.That(fixture.Authority.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void UnknownMotherboardHistoryVersionLeavesMountAvailable()
        {
            var fixture = Fixture.Create();
            var build = fixture.Authority;
            Assert.That(build.AttachMotherboard(OperationId("cloud.save-attach"), fixture.ItemId, fixture.SlotId).IsSuccess, Is.True);
            var state = build.CaptureMotherboardSnapshot().Value;
            var history = build.CaptureMotherboardHistory().Value;
            var inventory = InventoryAuthority.RestoreSnapshot(fixture.Products, fixture.Inventory.CaptureSnapshot().Value).Value;
            var bad = (byte[])history.Clone();
            bad[0] = 2;
            Assert.That(build.RestoreMotherboardSnapshot(inventory, state, bad).IsFailure, Is.True);
            Assert.That(build.RestoreMotherboardSnapshot(inventory, state, history).IsSuccess, Is.True);
        }

        [Test]
        public void UnknownMotherboardProjectionVersionLeavesMountAvailable()
        {
            var fixture = Fixture.Create();
            var build = fixture.Authority;
            Assert.That(build.AttachMotherboard(OperationId("cloud.save-attach"), fixture.ItemId, fixture.SlotId).IsSuccess, Is.True);
            var state = build.CaptureMotherboardSnapshot().Value;
            var history = build.CaptureMotherboardHistory().Value;
            var inventory = InventoryAuthority.RestoreSnapshot(fixture.Products, fixture.Inventory.CaptureSnapshot().Value).Value;
            var bad = (byte[])state.Clone();
            bad[0] = 2;
            Assert.That(build.RestoreMotherboardSnapshot(inventory, bad, history).IsFailure, Is.True);
            Assert.That(build.RestoreMotherboardSnapshot(inventory, state, history).IsSuccess, Is.True);
        }

        private static StableId<AssemblyOperationIdScope> OperationId(string value)
        {
            return StableId<AssemblyOperationIdScope>.Parse(value);
        }

        private sealed class Fixture
        {
            private Fixture()
            {
            }

            public ProductCatalog Products { get; private set; }

            public PcComponentCatalog Components { get; private set; }

            public InventoryAuthority Inventory { get; private set; }

            public AssemblyBuildAuthority Authority { get; private set; }

            public StableId<PcBuildIdScope> BuildId { get; private set; }

            public StableId<ChassisIdScope> ChassisId { get; private set; }

            public StableId<AssemblySlotIdScope> SlotId { get; private set; }

            public StableId<AssemblyFastenerIdScope> FastenerId { get; private set; }

            public StableId<ContainerIdScope> HandsId { get; private set; }

            public StableId<ContainerIdScope> WorkbenchId { get; private set; }

            public StableId<ContainerIdScope> StorageId { get; private set; }

            public StableId<ItemInstanceIdScope> ItemId { get; private set; }

            public StableId<ProductDefinitionIdScope> ItemProductId { get; private set; }

            public static Fixture Create(string itemProductId = "component.motherboard-matx")
            {
                Fixture fixture = CreateUnclaimed(itemProductId);
                fixture.Authority = fixture.TryCreateAuthority().Value;
                return fixture;
            }

            public static Fixture CreateUnclaimed(
                string itemProductId = "component.motherboard-matx",
                bool fillWorkbench = false)
            {
                var fixture = new Fixture
                {
                    BuildId = StableId<PcBuildIdScope>.Parse("build.prototype-001"),
                    ChassisId = StableId<ChassisIdScope>.Parse("chassis.prototype-001"),
                    SlotId = StableId<AssemblySlotIdScope>.Parse("slot.motherboard-main"),
                    FastenerId = StableId<AssemblyFastenerIdScope>.Parse(
                        "fastener.motherboard-main-01"),
                    HandsId = StableId<ContainerIdScope>.Parse("container.actor-hands"),
                    WorkbenchId = StableId<ContainerIdScope>.Parse("container.assembly-workbench"),
                    StorageId = StableId<ContainerIdScope>.Parse("container.storage"),
                    ItemId = StableId<ItemInstanceIdScope>.Parse("item.motherboard-001"),
                    ItemProductId = StableId<ProductDefinitionIdScope>.Parse(itemProductId)
                };

                ProductDefinition microAtx = Definition(
                    "component.motherboard-matx",
                    "Micro ATX Motherboard");
                ProductDefinition atx = Definition(
                    "component.motherboard-atx",
                    "ATX Motherboard");
                ProductDefinition unclassified = Definition(
                    "component.motherboard-unclassified",
                    "Unclassified Motherboard");
                fixture.Products = ProductCatalog.Create(
                    new[] { microAtx, atx, unclassified }).Value;
                fixture.Components = PcComponentCatalog.Create(
                    fixture.Products,
                    new[]
                    {
                        PcComponentSpecification.Create(
                            fixture.Products,
                            microAtx.Id,
                            PcComponentKind.Motherboard,
                            MotherboardFormFactor.MicroAtx).Value,
                        PcComponentSpecification.Create(
                            fixture.Products,
                            atx.Id,
                            PcComponentKind.Motherboard,
                            MotherboardFormFactor.Atx).Value
                    }).Value;

                fixture.Inventory = InventoryAuthority.Create(fixture.Products).Value;
                fixture.Inventory.RegisterContainer(InventoryContainerDefinition.Create(
                    fixture.HandsId,
                    InventoryContainerKind.ActorHands,
                    2).Value);
                fixture.Inventory.RegisterContainer(InventoryContainerDefinition.Create(
                    fixture.WorkbenchId,
                    InventoryContainerKind.Workbench,
                    1).Value);
                fixture.Inventory.RegisterContainer(InventoryContainerDefinition.Create(
                    fixture.StorageId,
                    InventoryContainerKind.Storage,
                    4).Value);
                fixture.Inventory.ReceiveSerializedItem(
                    fixture.ItemId,
                    fixture.ItemProductId,
                    fixture.HandsId,
                    InventoryCondition.New,
                    InventoryUnitCost.Create("EUR", 12_900).Value);
                if (fillWorkbench)
                {
                    fixture.Inventory.ReceiveSerializedItem(
                        StableId<ItemInstanceIdScope>.Parse("item.workbench-occupied"),
                        microAtx.Id,
                        fixture.WorkbenchId,
                        InventoryCondition.OpenBox,
                        InventoryUnitCost.Create("EUR", 9_900).Value);
                }

                return fixture;
            }

            public OperationResult<AssemblyBuildAuthority> TryCreateAuthority()
            {
                return AssemblyBuildAuthority.Create(
                    Components,
                    Inventory,
                    BuildId,
                    ChassisId,
                    SlotId,
                    FastenerId,
                    HandsId,
                    WorkbenchId,
                    MotherboardFormFactor.MicroAtx);
            }

            private static ProductDefinition Definition(string id, string displayName)
            {
                return ProductDefinition.Create(
                    StableId<ProductDefinitionIdScope>.Parse(id),
                    StableId<ProductCategoryIdScope>.Parse("pc-components"),
                    displayName,
                    ProductTrackingPolicy.SerializedInstance,
                    730).Value;
            }
        }

        private sealed class ProcessorFixture
        {
            private ProcessorFixture()
            {
            }

            public ProductCatalog Products { get; private set; }

            public PcComponentCatalog Components { get; private set; }

            public InventoryAuthority Inventory { get; private set; }

            public AssemblyBuildAuthority Authority { get; private set; }

            public StableId<PcBuildIdScope> BuildId { get; private set; }

            public StableId<ChassisIdScope> ChassisId { get; private set; }

            public StableId<AssemblySlotIdScope> MotherboardSlotId { get; private set; }

            public StableId<AssemblySlotIdScope> ProcessorSlotId { get; private set; }

            public StableId<AssemblyFastenerIdScope> FastenerId { get; private set; }

            public StableId<AssemblyRetentionIdScope> RetentionId { get; private set; }

            public StableId<ContainerIdScope> HandsId { get; private set; }

            public StableId<ContainerIdScope> WorkbenchId { get; private set; }

            public StableId<ContainerIdScope> ProcessorSocketContainerId { get; private set; }

            public StableId<ContainerIdScope> StorageId { get; private set; }

            public StableId<ItemInstanceIdScope> MotherboardItemId { get; private set; }

            public StableId<ItemInstanceIdScope> ProcessorItemId { get; private set; }

            public StableId<ProductDefinitionIdScope> MotherboardProductId { get; private set; }

            public StableId<ProductDefinitionIdScope> ProcessorProductId { get; private set; }

            public StableId<AssemblyOperationIdScope> AttachId { get; private set; }

            public StableId<AssemblyOperationIdScope> SecureId { get; private set; }

            public static ProcessorFixture Create(
                string processorProductId = "component.processor-lga1700")
            {
                ProcessorFixture fixture = CreateUnclaimed(processorProductId);
                fixture.Authority = fixture.TryCreateAuthority().Value;
                return fixture;
            }

            public static ProcessorFixture CreateUnclaimed(
                string processorProductId = "component.processor-lga1700",
                bool fillProcessorSocket = false,
                int processorSocketCapacity = 1)
            {
                var fixture = new ProcessorFixture
                {
                    BuildId = StableId<PcBuildIdScope>.Parse("build.processor-prototype"),
                    ChassisId = StableId<ChassisIdScope>.Parse("chassis.processor-prototype"),
                    MotherboardSlotId = StableId<AssemblySlotIdScope>.Parse(
                        "slot.motherboard-main"),
                    ProcessorSlotId = StableId<AssemblySlotIdScope>.Parse(
                        "slot.processor-main"),
                    FastenerId = StableId<AssemblyFastenerIdScope>.Parse(
                        "fastener.motherboard-main-01"),
                    RetentionId = StableId<AssemblyRetentionIdScope>.Parse(
                        "retention.processor-main"),
                    HandsId = StableId<ContainerIdScope>.Parse("container.actor-hands"),
                    WorkbenchId = StableId<ContainerIdScope>.Parse(
                        "container.assembly-workbench"),
                    ProcessorSocketContainerId = StableId<ContainerIdScope>.Parse(
                        "container.processor-socket"),
                    StorageId = StableId<ContainerIdScope>.Parse("container.storage"),
                    MotherboardItemId = StableId<ItemInstanceIdScope>.Parse(
                        "item.motherboard-processor-fixture"),
                    ProcessorItemId = StableId<ItemInstanceIdScope>.Parse(
                        "item.processor-fixture"),
                    MotherboardProductId = StableId<ProductDefinitionIdScope>.Parse(
                        "component.motherboard-lga1700"),
                    ProcessorProductId = StableId<ProductDefinitionIdScope>.Parse(
                        processorProductId),
                    AttachId = OperationId("operation.processor-fixture-attach"),
                    SecureId = OperationId("operation.processor-fixture-secure")
                };

                ProductDefinition motherboard = Definition(
                    "component.motherboard-lga1700",
                    "LGA1700 Motherboard");
                ProductDefinition processor = Definition(
                    "component.processor-lga1700",
                    "LGA1700 Processor");
                ProductDefinition mismatchedProcessor = Definition(
                    "component.processor-am5",
                    "AM5 Processor");
                fixture.Products = ProductCatalog.Create(new[]
                {
                    motherboard,
                    processor,
                    mismatchedProcessor
                }).Value;
                fixture.Components = PcComponentCatalog.Create(
                    fixture.Products,
                    new[]
                    {
                        PcComponentSpecification.CreateMotherboard(
                            fixture.Products,
                            motherboard.Id,
                            MotherboardFormFactor.MicroAtx,
                            CpuSocketFamily.Lga1700).Value,
                        PcComponentSpecification.CreateProcessor(
                            fixture.Products,
                            processor.Id,
                            CpuSocketFamily.Lga1700).Value,
                        PcComponentSpecification.CreateProcessor(
                            fixture.Products,
                            mismatchedProcessor.Id,
                            CpuSocketFamily.Am5).Value
                    }).Value;

                fixture.Inventory = InventoryAuthority.Create(fixture.Products).Value;
                fixture.Inventory.RegisterContainer(InventoryContainerDefinition.Create(
                    fixture.HandsId,
                    InventoryContainerKind.ActorHands,
                    3).Value);
                fixture.Inventory.RegisterContainer(InventoryContainerDefinition.Create(
                    fixture.WorkbenchId,
                    InventoryContainerKind.Workbench,
                    1).Value);
                fixture.Inventory.RegisterContainer(InventoryContainerDefinition.Create(
                    fixture.ProcessorSocketContainerId,
                    InventoryContainerKind.Workbench,
                    processorSocketCapacity).Value);
                fixture.Inventory.RegisterContainer(InventoryContainerDefinition.Create(
                    fixture.StorageId,
                    InventoryContainerKind.Storage,
                    4).Value);
                fixture.Inventory.ReceiveSerializedItem(
                    fixture.MotherboardItemId,
                    fixture.MotherboardProductId,
                    fixture.HandsId,
                    InventoryCondition.New,
                    InventoryUnitCost.Create("EUR", 14_900).Value);
                fixture.Inventory.ReceiveSerializedItem(
                    fixture.ProcessorItemId,
                    fixture.ProcessorProductId,
                    fixture.HandsId,
                    InventoryCondition.New,
                    InventoryUnitCost.Create("EUR", 24_900).Value);
                if (fillProcessorSocket)
                {
                    fixture.Inventory.ReceiveSerializedItem(
                        StableId<ItemInstanceIdScope>.Parse(
                            "item.processor-socket-occupied"),
                        processor.Id,
                        fixture.ProcessorSocketContainerId,
                        InventoryCondition.OpenBox,
                        InventoryUnitCost.Create("EUR", 20_000).Value);
                }

                return fixture;
            }

            public OperationResult<AssemblyBuildAuthority> TryCreateAuthority()
            {
                return AssemblyBuildAuthority.CreateWithProcessorSocket(
                    Components,
                    Inventory,
                    BuildId,
                    ChassisId,
                    MotherboardSlotId,
                    FastenerId,
                    ProcessorSlotId,
                    RetentionId,
                    HandsId,
                    WorkbenchId,
                    ProcessorSocketContainerId,
                    MotherboardFormFactor.MicroAtx,
                    CpuSocketFamily.Lga1700);
            }

            public void AttachAndSecureMotherboard()
            {
                Assert.That(Authority.AttachMotherboard(
                    AttachId,
                    MotherboardItemId,
                    MotherboardSlotId).IsSuccess, Is.True);
                Assert.That(Authority.SecureMotherboardFastener(
                    SecureId,
                    MotherboardItemId,
                    MotherboardSlotId,
                    FastenerId,
                    AttachId,
                    1).IsSuccess, Is.True);
            }

            private static ProductDefinition Definition(string id, string displayName)
            {
                return ProductDefinition.Create(
                    StableId<ProductDefinitionIdScope>.Parse(id),
                    StableId<ProductCategoryIdScope>.Parse("pc-components"),
                    displayName,
                    ProductTrackingPolicy.SerializedInstance,
                    730).Value;
            }
        }
    }
}
