using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Economy;
using PCShopEmpire3D.Retail;
using PCShopEmpire3D.Save;
using Fixture = PCShopEmpire3D.Tests.EditMode.Inventory.InventoryWorkOrderConsumptionTests.Fixture;

namespace PCShopEmpire3D.Tests.EditMode.Inventory
{
    public sealed class InventorySnapshotTests
    {
        [TestCase(1, false)]
        [TestCase(10, false)]
        [TestCase(1, true)]
        [TestCase(10, true)]
        public void RoundTripRebindsCompleteLiveOrConsumedGraphAndPreservesExactReplay(int count, bool consumed)
        {
            var f = new Fixture(count);
            if (consumed) Assert.That(f.Inventory.CommitPreparedWorkOrderConsumption(f.Prepare()).IsSuccess, Is.True);
            long originalRevision = f.Inventory.Revision;
            var snapshot = f.Inventory.CaptureSnapshot();
            Assert.That(snapshot.IsSuccess, Is.True, snapshot.Error.Code);
            var result = InventoryAuthority.RestoreSnapshot(f.Catalog, snapshot.Value);
            Assert.That(result.IsSuccess, Is.True, result.Error.Code);
            InventoryAuthority restored = result.Value;
            Assert.That(restored, Is.Not.SameAs(f.Inventory));
            Assert.That(restored.Revision, Is.EqualTo(originalRevision));
            Assert.That(restored.SerializedItemCount, Is.EqualTo(consumed ? 0 : count));
            Assert.That(restored.ReservationCount, Is.EqualTo(consumed ? 0 : count));
            Assert.That(restored.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(snapshot.Value.CopyBytes()));
            Assert.That(restored.TryResolveSnapshotAllocation(f.Allocation.WorkOrderId, out var allocation), Is.True);
            Assert.That(allocation, Is.Not.SameAs(f.Allocation));
            Assert.That(allocation.Owner, Is.SameAs(restored));
            Assert.That(restored.TryResolveSnapshotReservationSet(allocation.ClaimId, out var access), Is.True);
            Assert.That(allocation.ReservationSetAccess, Is.SameAs(access));
            Assert.That(restored.OwnsSerializedReservationWorkOrderAllocationHistory(f.Allocation), Is.False);
            for (int i = 0; i < count; i++)
            {
                var operation = StableId<InventorySerializedReservationWorkOrderBuildKitOperationIdScope>.Parse("pickup.first." + i);
                Assert.That(restored.TryResolveSnapshotBuildKit(operation, out var pickup, out var placement, out var handoff), Is.True);
                Assert.That(pickup, Is.Not.SameAs(placement));
                Assert.That(pickup.OperationId, Is.EqualTo(placement.OperationId));
                Assert.That(pickup.Allocation, Is.SameAs(allocation));
                Assert.That(handoff.PlacementReceipt, Is.SameAs(placement));
                Assert.That(restored.TryResolveSnapshotTransferAccess(handoff.WorkbenchContainerId, out var transferAccess), Is.True);
                Assert.That(handoff.AssemblyAccess, Is.SameAs(transferAccess));
                Assert.That(restored.PrepareSerializedItemTransfer(f.Requests[i].ItemId, f.Hands, f.AssemblyAccess[i]).IsFailure, Is.True);
            }
            var prepared = restored.PrepareWorkOrderConsumption(f.CloseId, allocation);
            Assert.That(prepared.IsSuccess, Is.True, prepared.Error.Code);
            Assert.That(prepared.Value.IsReplay, Is.EqualTo(consumed));
            var closed = restored.CommitPreparedWorkOrderConsumption(prepared.Value);
            Assert.That(closed.IsSuccess, Is.True, closed.Error.Code);
            Assert.That(restored.TryGetWorkOrderConsumption(allocation, out var owned), Is.True);
            Assert.That(owned, Is.SameAs(closed.Value));
            Assert.That(restored.CommitPreparedWorkOrderConsumption(restored.PrepareWorkOrderConsumption(f.CloseId, allocation).Value).Value,
                Is.SameAs(owned));
            Assert.That(restored.ReceiveSerializedItem(f.Requests[0].ItemId, f.Product, f.Floor, InventoryCondition.New, f.Cost).Error,
                Is.EqualTo(InventoryFailures.DuplicateItem));
            Assert.That(restored.ValidateInvariants().IsSuccess, Is.True);
            Assert.That(f.Inventory.Revision, Is.EqualTo(originalRevision));
            Assert.That(f.Inventory.SerializedItemCount, Is.EqualTo(consumed ? 0 : count));
        }

        [Test]
        public void HistoricAndNewLiveOrderCanShareWorkbenchAndKitAfterRestore()
        {
            var f = new Fixture(2);
            Assert.That(f.Inventory.CommitPreparedWorkOrderConsumption(f.Prepare()).IsSuccess, Is.True);
            var oldOrder = f.Allocation.WorkOrderId;
            f.CreateOrder("second", false);
            var snapshot = f.Inventory.CaptureSnapshot().Value;
            var restored = InventoryAuthority.RestoreSnapshot(f.Catalog, snapshot);
            Assert.That(restored.IsSuccess, Is.True, restored.Error.Code);
            Assert.That(restored.Value.TryResolveSnapshotAllocation(oldOrder, out var old), Is.True);
            Assert.That(restored.Value.TryResolveSnapshotAllocation(f.Allocation.WorkOrderId, out var live), Is.True);
            Assert.That(restored.Value.OwnsSerializedReservationWorkOrderAllocation(old), Is.False);
            Assert.That(restored.Value.OwnsSerializedReservationWorkOrderAllocation(live), Is.True);
            Assert.That(restored.Value.TryGetWorkOrderConsumption(old, out _), Is.True);
            Assert.That(restored.Value.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(snapshot.CopyBytes()));
        }

        [Test]
        public void RestoredLiveAllocationRejectsReplayWithDifferentOrderOrWorkbench()
        {
            var f = new Fixture(1);
            const string otherBenchId = "container.ticket-bench.second";
            f.Register(otherBenchId, InventoryContainerKind.Workbench, 1);
            var snapshot = f.Inventory.CaptureSnapshot().Value;
            var result = InventoryAuthority.RestoreSnapshot(f.Catalog, snapshot);
            Assert.That(result.IsSuccess, Is.True, result.Error.Code);
            var restored = result.Value;
            Assert.That(restored.TryResolveSnapshotAllocation(f.Allocation.WorkOrderId, out var allocation), Is.True);
            Assert.That(restored.TryResolveSnapshotReservationSet(allocation.ClaimId, out var access), Is.True);
            var otherOrder = StableId<InventorySerializedReservationWorkOrderIdScope>.Parse("order.second");
            var otherBench = StableId<ContainerIdScope>.Parse(otherBenchId);

            var wrongOrder = restored.AllocateManagedSerializedReservationSetToWorkOrder(
                access, allocation.OperationId, otherOrder, allocation.WorkTicketId, allocation.WorkbenchContainerId);
            var wrongBench = restored.AllocateManagedSerializedReservationSetToWorkOrder(
                access, allocation.OperationId, allocation.WorkOrderId, allocation.WorkTicketId, otherBench);

            Assert.That(wrongOrder.Error, Is.EqualTo(InventoryFailures.SerializedReservationWorkOrderConflict));
            Assert.That(wrongBench.Error, Is.EqualTo(InventoryFailures.SerializedReservationWorkOrderConflict));
            Assert.That(restored.TryResolveSnapshotAllocation(otherOrder, out _), Is.False);
            var exact = restored.AllocateManagedSerializedReservationSetToWorkOrder(
                access, allocation.OperationId, allocation.WorkOrderId, allocation.WorkTicketId, allocation.WorkbenchContainerId);
            Assert.That(exact.IsSuccess, Is.True, exact.Error.Code);
            Assert.That(exact.Value, Is.SameAs(allocation));
            Assert.That(restored.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(snapshot.CopyBytes()));
        }

        [Test]
        public void EveryTruncationRejectsWithoutChangingSourceAndSnapshotOwnsBytes()
        {
            var f = new Fixture(1);
            byte[] bytes = f.Inventory.CaptureSnapshot().Value.CopyBytes();
            for (int i = 0; i < bytes.Length; i++)
                Assert.That(InventoryAuthority.RestoreSnapshot(f.Catalog, new InventorySnapshot(bytes.Take(i).ToArray())).IsFailure,
                    Is.True, "truncated at " + i);
            byte[] input = (byte[])bytes.Clone();
            var snapshot = new InventorySnapshot(input); input[0] = 77;
            byte[] copy = snapshot.CopyBytes(); copy[0] = 88;
            Assert.That(InventoryAuthority.RestoreSnapshot(f.Catalog, snapshot).IsSuccess, Is.True);
            Assert.That(f.Inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(bytes));
        }

        [TestCase(0, 3)]
        [TestCase(12, 9)]
        [TestCase(16, -1)]
        [TestCase(16, int.MaxValue)]
        public void UnsupportedSchemaAndMalformedHeaderFailClosed(int offset, int value)
        {
            var f = new Fixture(1); byte[] bytes = f.Inventory.CaptureSnapshot().Value.CopyBytes();
            byte[] replacement = BitConverter.GetBytes(value); if (!BitConverter.IsLittleEndian) Array.Reverse(replacement);
            Array.Copy(replacement, 0, bytes, offset, 4);
            var restored = InventoryAuthority.RestoreSnapshot(f.Catalog, new InventorySnapshot(bytes));
            Assert.That(restored.Error, Is.EqualTo(offset == 0 ? InventorySnapshotFailures.UnsupportedSchema : InventorySnapshotFailures.Invalid));
        }

        [Test]
        public void LedgerBindingRequirementSurvivesButOwnerObjectNeverCrossesTheSnapshot()
        {
            var f = new Fixture(1);
            var oldOwner = CreateLedger(f.Catalog, f.Inventory);
            var restored = InventoryAuthority.RestoreSnapshot(f.Catalog, f.Inventory.CaptureSnapshot().Value).Value;
            Assert.That(restored.SettlementOwner, Is.Null);
            Assert.That(restored.RequiresSettlementOwnerRebind, Is.True);
            Assert.That(restored.TryBindSettlementOwner(oldOwner), Is.False);
            Assert.That(restored.RequiresSettlementOwnerRebind, Is.True);
            Assert.That(restored.SettlementOwner, Is.Null);
            var newOwner = CreateLedger(f.Catalog, restored);
            Assert.That(restored.RequiresSettlementOwnerRebind, Is.False);
            Assert.That(restored.SettlementOwner, Is.SameAs(newOwner));
            Assert.That(newOwner.ValidateInvariants().IsSuccess, Is.True);
            Assert.That(oldOwner.ValidateInvariants().IsSuccess, Is.True);
            Assert.That(f.Inventory.SettlementOwner, Is.SameAs(oldOwner));
        }

        [Test]
        public void RetailLedgerCannotDiscardTerminalWorkOrderHistory()
        {
            var f = new Fixture(1);
            var ledger = CreateLedger(f.Catalog, f.Inventory);
            var empty = ledger.CaptureSnapshot().Value;
            Assert.That(f.Inventory.CommitPreparedWorkOrderConsumption(f.Prepare()).IsSuccess, Is.True);
            Assert.That(ledger.CaptureSnapshot().Error.Code, Is.EqualTo("economy.cash.custom-pc-unsupported"));
            var stock = InventoryAuthority.RestoreSnapshot(f.Catalog, f.Inventory.CaptureSnapshot().Value).Value;
            var offers = ShelfOfferAuthority.Create(f.Catalog, stock).Value;
            var baskets = RetailBasketAuthority.Create(offers, stock).Value;
            var checkout = RetailCheckoutAuthority.Create(offers, baskets, stock).Value;
            Assert.That(CheckoutSettlementAuthority.RestoreSnapshot(checkout, empty).Error.Code,
                Is.EqualTo("economy.cash.custom-pc-unsupported"));
            Assert.That(CheckoutSettlementAuthority.Create(checkout).IsFailure, Is.True);
            Assert.That(stock.SettlementOwner, Is.Null);
        }

        private static CheckoutSettlementAuthority CreateLedger(ProductCatalog catalog, InventoryAuthority inventory)
        {
            var offers = ShelfOfferAuthority.Create(catalog, inventory).Value;
            var baskets = RetailBasketAuthority.Create(offers, inventory).Value;
            return CheckoutSettlementAuthority.Create(RetailCheckoutAuthority.Create(offers, baskets, inventory).Value).Value;
        }

        [Test]
        public void PreviousInventoryIsReadOnlyAndUpgradesInPlaceWithOriginalRevision()
        {
            var f = new Fixture(1);
            var bytes = f.Inventory.CaptureSnapshot().Value.CopyBytes();
            var legacy = bytes.Take(bytes.Length - 4).ToArray(); // no checkout count in v1
            legacy[0] = 1;
            var slot = Guid.NewGuid();
            var dir = Path.Combine(Path.GetTempPath(), slot.ToString("N"));
            string build = new string('a', 64), catalog = new string('b', 64);
            SaveContract Contract(int version, int other, SaveSectionSchema previous = null) =>
                new SaveContract(1, build, catalog, new[] { new SaveSectionSchema("inventory", version),
                    new SaveSectionSchema("world", other) }, previous);
            SaveSnapshot Save(long seq, int version, int other, byte[] payload) =>
                new SaveSnapshot(slot, Guid.NewGuid(), seq, 1, build, catalog, new[] {
                    new SaveSection("inventory", version, payload), new SaveSection("world", other, new byte[] { 1 }) });
            var current = Contract(InventorySnapshot.SchemaVersion, 2, new SaveSectionSchema("inventory", 1));
            var first = Save(1, 1, 2, legacy);
            try
            {
                var old = new AtomicSaveStore(dir, Contract(1, 2));
                Assert.That(old.Write(first, default).IsSuccess, Is.True);
                var store = new AtomicSaveStore(dir, current);
                var read = store.Read(slot).Value;
                Assert.That(read.Snapshot.Sections[0].Schema.Version, Is.EqualTo(1));
                var stock = InventoryAuthority.RestoreSnapshot(f.Catalog,
                    new InventorySnapshot(read.Snapshot.Sections[0].CopyPayload())).Value;
                Assert.That(SaveSnapshotCodec.Encode(read.Snapshot, current).Error, Is.EqualTo(SaveFailures.SectionMismatch));
                var next = Save(2, 2, 2, stock.CaptureSnapshot().Value.CopyBytes());
                Assert.That(store.Write(next, read.Revision).IsSuccess, Is.True);
                Assert.That(store.Write(next, read.Revision).Error, Is.EqualTo(SaveFailures.Conflict));
                var upgraded = new AtomicSaveStore(dir, Contract(2, 2)).Read(slot).Value;
                Assert.That(upgraded.Revision.Sequence, Is.EqualTo(2));
                Assert.That(upgraded.Snapshot.Sections[0].CopyPayload(), Is.EqualTo(bytes));
                foreach (var bad in new[] { Save(1, 3, 2, bytes), Save(1, 2, 1, bytes) })
                {
                    var sender = Contract(bad.Sections[0].Schema.Version, bad.Sections[1].Schema.Version);
                    var wire = SaveSnapshotCodec.Encode(bad, sender).Value;
                    Assert.That(SaveSnapshotCodec.Decode(wire, current).Error, Is.EqualTo(SaveFailures.SectionMismatch));
                }
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        [Test]
        public void ConsumedInventorySurvivesVersionedEnvelopeAndAtomicFileRoundTrip()
        {
            var f = new Fixture(10); f.Inventory.CommitPreparedWorkOrderConsumption(f.Prepare());
            var inventory = f.Inventory.CaptureSnapshot().Value;
            var section = new SaveSection("inventory", InventorySnapshot.SchemaVersion, inventory.CopyBytes());
            var contract = new SaveContract(1, new string('a', 64), new string('b', 64), new[] { section.Schema });
            Guid slot = Guid.NewGuid(); var save = new SaveSnapshot(slot, Guid.NewGuid(), 1, 1,
                contract.BuildFingerprint, contract.CatalogFingerprint, new[] { section });
            string directory = Path.Combine(Path.GetTempPath(), "pse-inventory-save-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new AtomicSaveStore(directory, contract); Assert.That(store.Write(save, default).IsSuccess, Is.True);
                var loaded = store.Read(slot).Value.Snapshot;
                var restored = InventoryAuthority.RestoreSnapshot(f.Catalog, new InventorySnapshot(loaded.Sections[0].CopyPayload()));
                Assert.That(restored.IsSuccess, Is.True, restored.Error.Code);
                Assert.That(restored.Value.SerializedItemCount, Is.Zero);
                Assert.That(restored.Value.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(inventory.CopyBytes()));
            }
            finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        }

        [Test]
        public void EmptyInventoryRoundTripsWithoutInventingStockOrRevision()
        {
            var f = new Fixture(1);
            var empty = InventoryAuthority.Create(f.Catalog).Value;
            var snapshot = empty.CaptureSnapshot().Value;
            var restored = InventoryAuthority.RestoreSnapshot(f.Catalog, snapshot);
            Assert.That(restored.IsSuccess, Is.True);
            Assert.That(restored.Value.Revision, Is.Zero);
            Assert.That(restored.Value.ContainerCount, Is.Zero);
            Assert.That(restored.Value.SerializedItemCount, Is.Zero);
            Assert.That(restored.Value.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(snapshot.CopyBytes()));
        }

        [Test]
        public void BatchPositionsReservationsAndFrozenCostsRoundTrip()
        {
            var productId = Id<ProductDefinitionIdScope>("product.paste");
            var product = ProductDefinition.Create(productId, Id<ProductCategoryIdScope>("consumables"),
                "Thermal paste", ProductTrackingPolicy.BatchQuantity, 365).Value;
            var catalog = ProductCatalog.Create(new[] { product }).Value;
            var source = InventoryAuthority.Create(catalog).Value;
            var receiving = Id<ContainerIdScope>("receiving"); var storage = Id<ContainerIdScope>("storage");
            Assert.That(source.RegisterContainer(InventoryContainerDefinition.Create(receiving, InventoryContainerKind.Receiving, 100).Value).IsSuccess, Is.True);
            Assert.That(source.RegisterContainer(InventoryContainerDefinition.Create(storage, InventoryContainerKind.Storage, 100).Value).IsSuccess, Is.True);
            var batch = Id<BatchIdScope>("batch.paste"); var cost = InventoryUnitCost.Create("EUR", 345).Value;
            Assert.That(source.ReceiveBatch(batch, productId, receiving, InventoryCondition.OpenBox, 12, cost).IsSuccess, Is.True);
            Assert.That(source.TransferBatch(batch, receiving, storage, 7).IsSuccess, Is.True);
            var reservation = Id<ReservationIdScope>("reservation.paste");
            Assert.That(source.ReserveBatch(reservation, Id<InventoryClaimIdScope>("claim.service"), batch, storage, 3).IsSuccess, Is.True);
            var snapshot = source.CaptureSnapshot().Value;
            var restored = InventoryAuthority.RestoreSnapshot(catalog, snapshot);
            Assert.That(restored.IsSuccess, Is.True, restored.Error.Code);
            Assert.That(restored.Value.GetBatchQuantity(batch, receiving).Value, Is.EqualTo(5));
            Assert.That(restored.Value.GetBatchQuantity(batch, storage).Value, Is.EqualTo(7));
            Assert.That(restored.Value.TryGetBatch(batch, out var savedBatch), Is.True);
            Assert.That(savedBatch.UnitCost, Is.EqualTo(cost));
            Assert.That(restored.Value.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(snapshot.CopyBytes()));
            Assert.That(restored.Value.ConsumeReservations(new[] { reservation }).IsSuccess, Is.True);
            Assert.That(restored.Value.GetBatchQuantity(batch, storage).Value, Is.EqualTo(4));
            Assert.That(source.GetBatchQuantity(batch, storage).Value, Is.EqualTo(7));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UnknownOrDifferentTrackingCatalogCannotRestoreInventory(bool consumed)
        {
            var f = new Fixture(1);
            if (consumed) f.Inventory.CommitPreparedWorkOrderConsumption(f.Prepare());
            var snapshot = f.Inventory.CaptureSnapshot().Value;
            var wrongProduct = ProductDefinition.Create(f.Product, Id<ProductCategoryIdScope>("wrong"),
                "Wrong", ProductTrackingPolicy.BatchQuantity, 1).Value;
            Assert.That(InventoryAuthority.RestoreSnapshot(ProductCatalog.Create(new[] { wrongProduct }).Value, snapshot).IsFailure, Is.True);
            var missingProduct = ProductDefinition.Create(Id<ProductDefinitionIdScope>("missing"), Id<ProductCategoryIdScope>("wrong"),
                "Missing", ProductTrackingPolicy.SerializedInstance, 1).Value;
            Assert.That(InventoryAuthority.RestoreSnapshot(ProductCatalog.Create(new[] { missingProduct }).Value, snapshot).IsFailure, Is.True);
        }

        [TestCase(127)]
        [TestCase(2)]
        public void InvalidFrozenReservationPolicyIsRejectedEvenWhenNoLiveReservationRemains(byte policy)
        {
            var f = new Fixture(1); f.Inventory.CommitPreparedWorkOrderConsumption(f.Prepare());
            byte[] bytes = f.Inventory.CaptureSnapshot().Value.CopyBytes();
            // The frozen release policy precedes the empty v2 checkout receipt count.
            bytes[bytes.Length - 8] = policy;
            Assert.That(InventoryAuthority.RestoreSnapshot(f.Catalog, new InventorySnapshot(bytes)).Error,
                Is.EqualTo(InventorySnapshotFailures.Invalid));
        }

        [Test]
        public void BoundedByteMutationNeverEscapesTheRestoreResultContract()
        {
            var f = new Fixture(1); f.Inventory.CommitPreparedWorkOrderConsumption(f.Prepare());
            byte[] baseline = f.Inventory.CaptureSnapshot().Value.CopyBytes();
            for (int i = 0; i < baseline.Length; i += 3)
            {
                byte[] changed = (byte[])baseline.Clone(); changed[i] ^= 0xff;
                var result = InventoryAuthority.RestoreSnapshot(f.Catalog, new InventorySnapshot(changed));
                if (result.IsSuccess) Assert.That(result.Value.ValidateInvariants().IsSuccess, Is.True);
            }
            Assert.That(f.Inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(baseline));
            Assert.That(InventoryAuthority.RestoreSnapshot(f.Catalog, new InventorySnapshot(baseline.Concat(new byte[] { 0 }).ToArray())).IsFailure, Is.True);
        }

        private static StableId<T> Id<T>(string value) where T : IStableIdScope => StableId<T>.Parse(value);

        [Test]
        public void NoncanonicalContainerOrderIsRejectedInsteadOfSilentlyReordered()
        {
            var f = new Fixture(1); byte[] bytes = f.Inventory.CaptureSnapshot().Value.CopyBytes();
            int first = 20, second, end;
            using (var stream = new MemoryStream(bytes, false))
            using (var reader = new BinaryReader(stream))
            {
                stream.Position = first;
                int firstLength = reader.ReadInt32(); stream.Position += firstLength + 8;
                second = (int)stream.Position;
                int secondLength = reader.ReadInt32(); stream.Position += secondLength + 8;
                end = (int)stream.Position;
            }
            byte[] reordered = bytes.Take(first).Concat(bytes.Skip(second).Take(end - second))
                .Concat(bytes.Skip(first).Take(second - first)).Concat(bytes.Skip(end)).ToArray();
            Assert.That(InventoryAuthority.RestoreSnapshot(f.Catalog, new InventorySnapshot(reordered)).Error,
                Is.EqualTo(InventorySnapshotFailures.Invalid));
        }
    }
}
