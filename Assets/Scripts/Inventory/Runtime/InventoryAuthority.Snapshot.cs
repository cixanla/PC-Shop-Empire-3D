using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using Allocation = PCShopEmpire3D.Inventory.InventorySerializedReservationWorkOrderAllocationReceipt;
using KitReceipt = PCShopEmpire3D.Inventory.InventorySerializedReservationWorkOrderBuildKitReceipt;
using KitRegistration = PCShopEmpire3D.Inventory.InventorySerializedReservationWorkOrderBuildKitRegistration;
using KitStage = PCShopEmpire3D.Inventory.InventorySerializedReservationWorkOrderBuildKitStage;
using Handoff = PCShopEmpire3D.Inventory.InventorySerializedReservationWorkOrderBuildKitAssemblyHandoffReceipt;
using Transfer = PCShopEmpire3D.Inventory.InventorySerializedReservationWorkOrderBuildKitAssemblyTransferReceipt;

namespace PCShopEmpire3D.Inventory
{
    public sealed partial class InventoryAuthority
    {
        private bool _restoredSettlementOwnerRequired;
        private bool _restoredFromSnapshot;
        // Only capabilities read from disk may be handed to a restored kit, once.
        private readonly HashSet<StableId<ContainerIdScope>> _pendingKitContainers = new HashSet<StableId<ContainerIdScope>>();
        private readonly HashSet<StableId<ContainerIdScope>> _restoredKitBenches = new HashSet<StableId<ContainerIdScope>>();
        private readonly HashSet<StableId<ContainerIdScope>> _pendingAssemblyContainers = new HashSet<StableId<ContainerIdScope>>();
        internal bool IsSnapshotCandidate => _restoredFromSnapshot;
        public bool RequiresSettlementOwnerRebind => _restoredSettlementOwnerRequired && SettlementOwner == null;

        // Commitments to fulfilled checkout records, never evidence of payment.
        private readonly HashSet<string> _checkoutReceipts = new HashSet<string>(StringComparer.Ordinal);
        internal int CheckoutReceiptCount => _checkoutReceipts.Count;
        internal bool HasCheckoutReceipt(string digest) => _checkoutReceipts.Contains(digest);

        // V2 keeps the original 64 hex digits for fulfillment. Only a paid sale
        // appends a second SHA-256 to that row. Legacy rows never imply payment.
        private readonly Dictionary<string, string> _payments = new Dictionary<string, string>();
        internal bool HasTerminalWorkOrders => _workOrderConsumptionsByOperation.Count != 0;
        internal void RecordPayment(string stock, string payment) => _payments.Add(stock, payment);
        internal bool MatchesPayment(string stock, string payment) =>
            _payments.TryGetValue(stock, out var saved) && saved == payment;

        public OperationResult<InventorySnapshot> CaptureSnapshot() => CaptureSnapshot(InventorySnapshot.SchemaVersion);

        private OperationResult<InventorySnapshot> CaptureSnapshot(int version)
        {
            if (Revision < 0 || ValidateInvariants().IsFailure)
                return OperationResult<InventorySnapshot>.Fail(InventorySnapshotFailures.Invalid);
            try
            {
                using (var w = new SnapshotSectionWriter())
                {
                    w.Int(version); w.Long(Revision);
                    w.Flag(SettlementOwner != null || _restoredSettlementOwnerRequired);
                    WriteRows(w, _containers.Values.OrderBy(x => x.Id.Value, StringComparer.Ordinal), x =>
                    { w.Id(x.Id); w.Int((int)x.Kind); w.Int(x.UnitCapacity); });
                    WriteRows(w, _items.Values.OrderBy(x => x.Id.Value, StringComparer.Ordinal), x => WriteItem(w, x));
                    WriteRows(w, _batches.Values.OrderBy(x => x.Id.Value, StringComparer.Ordinal), x =>
                    { w.Id(x.Id); w.Id(x.ProductId); w.Int((int)x.Condition); WriteCost(w, x.UnitCost); });
                    WriteRows(w, _batchQuantities.OrderBy(x => x.Key.BatchId.Value, StringComparer.Ordinal)
                        .ThenBy(x => x.Key.ContainerId.Value, StringComparer.Ordinal), x =>
                    { w.Id(x.Key.BatchId); w.Id(x.Key.ContainerId); w.Int(x.Value); });
                    WriteRows(w, _reservations.Values.OrderBy(x => x.Id.Value, StringComparer.Ordinal), x => WriteReservation(w, x));
                    WriteRows(w, _managedSerializedTransferContainers.Keys.OrderBy(x => x.Value, StringComparer.Ordinal), x => w.Id(x));
                    WriteRows(w, _managedSerializedReservationSets.Values.OrderBy(x => x.ClaimId.Value, StringComparer.Ordinal), x =>
                    {
                        w.Id(x.OperationId); w.Id(x.ClaimId); w.Long(x.AppliedRevision);
                        WriteRows(w, x.Requests, q => { w.Id(q.ReservationId); w.Id(q.ClaimId); w.Id(q.ItemId); });
                    });
                    WriteRows(w, _serializedReservationWorkOrderAllocationsByClaim.Values.OrderBy(x => x.ClaimId.Value, StringComparer.Ordinal), x =>
                    {
                        w.Id(x.ClaimId); w.Id(x.OperationId); w.Id(x.WorkOrderId); w.Id(x.WorkTicketId);
                        w.Id(x.WorkbenchContainerId); w.Long(x.AppliedRevision);
                    });
                    WriteRows(w, _serializedReservationWorkOrderBuildKitsByItem.Values.OrderBy(x => x.PickupReceipt.ItemId.Value, StringComparer.Ordinal), x =>
                    {
                        WriteKitReceipt(w, x.PickupReceipt);
                        w.Flag(x.PlacementReceipt != null);
                        if (x.PlacementReceipt != null) WriteKitReceipt(w, x.PlacementReceipt);
                        w.Flag(x.AssemblyHandoffReceipt != null);
                        if (x.AssemblyHandoffReceipt != null)
                        {
                            var h = x.AssemblyHandoffReceipt;
                            w.Id(h.OperationId); w.Id(h.WorkbenchContainerId); w.Long(h.AppliedRevision);
                        }
                        WriteRows(w, x.AssemblyTransferReceipts, t =>
                        { w.Id(t.SourceContainerId); w.Id(t.TargetContainerId); w.Int((int)t.Stage); w.Long(t.AppliedRevision); });
                    });
                    WriteRows(w, _workOrderConsumptionsByOperation.Values.OrderBy(x => x.OperationId.Value, StringComparer.Ordinal), x =>
                    {
                        w.Id(x.OperationId); w.Id(x.Allocation.ClaimId); w.Long(x.AppliedRevision);
                        WriteRows(w, x.Lines, line => { WriteItem(w, line.Item); WriteReservation(w, line.Reservation); });
                    });
                    if (version >= 2)
                        WriteRows(w, _checkoutReceipts.OrderBy(x => x, StringComparer.Ordinal),
                            key => w.Text(_payments.TryGetValue(key, out var paid) ? key + paid : key));
                    return OperationResult<InventorySnapshot>.Success(new InventorySnapshot(w.Finish()));
                }
            }
            catch (SnapshotSectionLimitException) { return OperationResult<InventorySnapshot>.Fail(InventorySnapshotFailures.LimitExceeded); }
        }

        /// <summary>Builds a detached candidate. Does not replay stock commands or mutate the source/live session.</summary>
        public static OperationResult<InventoryAuthority> RestoreSnapshot(ProductCatalog catalog, InventorySnapshot snapshot)
        {
            if (catalog == null || snapshot == null) return SnapshotFailure();
            try
            {
                using (var r = new SnapshotSectionReader(snapshot.CopyBytes()))
                {
                    int version = r.Int();
                    if (version != 1 && version != InventorySnapshot.SchemaVersion)
                        return OperationResult<InventoryAuthority>.Fail(InventorySnapshotFailures.UnsupportedSchema);
                    var target = new InventoryAuthority(catalog) { Revision = r.Long(), _restoredSettlementOwnerRequired = r.Flag(), _restoredFromSnapshot = true };
                    if (target.Revision < 0) return SnapshotFailure();
                    ReadRows(r, () =>
                    {
                        var definition = InventoryContainerDefinition.Create(r.Id<ContainerIdScope>(), (InventoryContainerKind)r.Int(), r.Int());
                        if (definition.IsFailure) throw new InvalidDataException();
                        target._containers.Add(definition.Value.Id, definition.Value);
                    });
                    ReadRows(r, () => { var item = target.ReadSnapshotItem(r); target._items.Add(item.Id, item); });
                    ReadRows(r, () =>
                    {
                        var batch = new InventoryBatchRecord(r.Id<BatchIdScope>(), r.Id<ProductDefinitionIdScope>(),
                            (InventoryCondition)r.Int(), ReadCost(r));
                        target._batches.Add(batch.Id, batch);
                    });
                    ReadRows(r, () => target._batchQuantities.Add(new BatchPositionKey(r.Id<BatchIdScope>(), r.Id<ContainerIdScope>()), r.Int()));
                    ReadRows(r, () => { var reservation = ReadReservation(r); target._reservations.Add(reservation.Id, reservation); });
                    ReadRows(r, () =>
                    {
                        var id = r.Id<ContainerIdScope>();
                        target._managedSerializedTransferContainers.Add(id, new InventorySerializedTransferAccess(target, id));
                        if (target._containers.TryGetValue(id, out var container) && container.Kind == InventoryContainerKind.BuildKit)
                            target._pendingKitContainers.Add(id);
                        else if (container != null && container.Kind == InventoryContainerKind.Workbench)
                            target._pendingAssemblyContainers.Add(id);
                    });
                    ReadRows(r, () => target.RestoreManagedSet(r));
                    ReadRows(r, () => target.RestoreAllocation(r));
                    ReadRows(r, () => target.RestoreKit(r));
                    ReadRows(r, () => target.RestoreConsumption(r));
                    if (version >= 2)
                    {
                        ReadRows(r, () =>
                        {
                            string digest = r.Text();
                            if ((digest.Length != 64 && digest.Length != 128) || !digest.All(Uri.IsHexDigit) ||
                                !target._checkoutReceipts.Add(digest.Substring(0, 64))) throw new InvalidDataException();
                            if (digest.Length == 128)
                            {
                                if (!target._restoredSettlementOwnerRequired) throw new InvalidDataException();
                                target.RecordPayment(digest.Substring(0, 64), digest.Substring(64));
                            }
                        });
                        if (target.CheckoutReceiptCount > target.Revision) return SnapshotFailure();
                    }
                    r.Finish();
                    // Rebuild only live indexes. Historical indexes retain the exact canonical objects.
                    foreach (var a in target._serializedReservationWorkOrderAllocationsByClaim.Values)
                        if (!target._workOrderConsumptionsByClaim.ContainsKey(a.ClaimId))
                            target._serializedReservationWorkOrderAllocationsByWorkbench.Add(a.WorkbenchContainerId, a);
                    foreach (var k in target._serializedReservationWorkOrderBuildKitsByItem.Values)
                        if (!target._consumedWorkOrderItems.ContainsKey(k.PickupReceipt.ItemId))
                            target._serializedReservationWorkOrderBuildKitsByContainer.Add(k.PickupReceipt.BuildKitContainerId, k);
                    if (target.ValidateInvariants().IsFailure) return SnapshotFailure();
                    // Reject noncanonical/lossy representations instead of silently normalizing a save.
                    var canonical = target.CaptureSnapshot(version);
                    if (canonical.IsFailure || !canonical.Value.CopyBytes().SequenceEqual(snapshot.CopyBytes())) return SnapshotFailure();
                    return OperationResult<InventoryAuthority>.Success(target);
                }
            }
            catch (IOException) { return SnapshotFailure(); }
            catch (InvalidDataException) { return SnapshotFailure(); }
            catch (ArgumentException) { return SnapshotFailure(); }
            catch (KeyNotFoundException) { return SnapshotFailure(); }
        }

        private void RestoreManagedSet(SnapshotSectionReader r)
        {
            var operation = r.Id<InventorySerializedReservationSetOperationIdScope>();
            var claim = r.Id<InventoryClaimIdScope>();
            long revision = r.Long();
            var requests = new List<InventorySerializedReservationRequest>();
            ReadRows(r, () =>
            {
                var request = InventorySerializedReservationRequest.Create(r.Id<ReservationIdScope>(), r.Id<InventoryClaimIdScope>(), r.Id<ItemInstanceIdScope>());
                if (request.IsFailure) throw new InvalidDataException();
                requests.Add(request.Value);
            });
            var immutable = requests.AsReadOnly();
            var access = new InventorySerializedReservationSetAccess(this, operation, claim, immutable, revision);
            var registration = new ManagedSerializedReservationSetRegistration(operation, claim, revision, immutable, access);
            _managedSerializedReservationSets.Add(claim, registration);
            _managedSerializedReservationSetOperations.Add(operation, registration);
        }

        private void RestoreAllocation(SnapshotSectionReader r)
        {
            var claim = r.Id<InventoryClaimIdScope>();
            var allocation = new Allocation(this, _managedSerializedReservationSets[claim].Access,
                r.Id<InventorySerializedReservationWorkOrderOperationIdScope>(), r.Id<InventorySerializedReservationWorkOrderIdScope>(),
                r.Id<InventorySerializedReservationWorkTicketIdScope>(), r.Id<ContainerIdScope>(), r.Long());
            _serializedReservationWorkOrderAllocationsByClaim.Add(claim, allocation);
            _serializedReservationWorkOrderAllocationsByOperation.Add(allocation.OperationId, allocation);
            _serializedReservationWorkOrderAllocationsByOrder.Add(allocation.WorkOrderId, allocation);
            _serializedReservationWorkOrderAllocationsByTicket.Add(allocation.WorkTicketId, allocation);
        }

        private void RestoreKit(SnapshotSectionReader r)
        {
            var pickup = ReadKitReceipt(r);
            var registration = new KitRegistration(pickup);
            if (r.Flag() && !registration.TryPublishPlacement(ReadKitReceipt(r))) throw new InvalidDataException();
            if (r.Flag())
            {
                var operation = r.Id<InventorySerializedReservationWorkOrderBuildKitAssemblyOperationIdScope>();
                var bench = r.Id<ContainerIdScope>();
                var handoff = new Handoff(this, registration.PlacementReceipt,
                    _managedSerializedTransferContainers[bench], operation, bench, r.Long());
                if (!registration.TryPublishAssemblyHandoff(handoff)) throw new InvalidDataException();
                _serializedReservationWorkOrderBuildKitAssemblyHandoffsByOperation.Add(operation, registration);
            }
            ReadRows(r, () =>
            {
                var transfer = new Transfer(this, registration.AssemblyHandoffReceipt,
                    r.Id<ContainerIdScope>(), r.Id<ContainerIdScope>(), (KitStage)r.Int(), r.Long());
                if (!registration.TryPublishAssemblyTransfer(transfer)) throw new InvalidDataException();
            });
            _serializedReservationWorkOrderBuildKitsByOperation.Add(pickup.OperationId, registration);
            _serializedReservationWorkOrderBuildKitsByItem.Add(pickup.ItemId, registration);
        }

        private void RestoreConsumption(SnapshotSectionReader r)
        {
            var operation = r.Id<InventoryWorkOrderConsumptionIdScope>();
            var allocation = _serializedReservationWorkOrderAllocationsByClaim[r.Id<InventoryClaimIdScope>()];
            long revision = r.Long();
            var lines = new List<InventoryWorkOrderConsumedLine>();
            ReadRows(r, () =>
            {
                var item = ReadSnapshotItem(r); var reservation = ReadReservation(r);
                if (!allocation.Requests.Any(request => MatchesSerializedReservation(reservation, request)))
                    throw new InvalidDataException();
                var registration = _serializedReservationWorkOrderBuildKitsByItem[item.Id];
                if (registration.PlacementReceipt == null || registration.AssemblyHandoffReceipt == null)
                    throw new InvalidDataException();
                lines.Add(new InventoryWorkOrderConsumedLine(item, reservation, registration));
            });
            var receipt = new InventoryWorkOrderConsumptionReceipt(this, operation, allocation, lines.ToArray(), revision);
            _workOrderConsumptionsByOperation.Add(operation, receipt);
            _workOrderConsumptionsByClaim.Add(allocation.ClaimId, receipt);
            foreach (var line in lines)
            {
                _consumedWorkOrderItems.Add(line.Item.Id, receipt);
                _consumedWorkOrderReservations.Add(line.Reservation.Id, receipt);
            }
        }

        private static void WriteRows<T>(SnapshotSectionWriter w, IEnumerable<T> rows, Action<T> write)
        {
            T[] values = rows.ToArray();
            if (values.Length > 50000) throw new SnapshotSectionLimitException();
            w.Int(values.Length);
            foreach (T value in values) write(value);
        }
        private static void ReadRows(SnapshotSectionReader r, Action read)
        { int count = r.Count(); for (int i = 0; i < count; i++) read(); }
        private static OperationResult<InventoryAuthority> SnapshotFailure() => OperationResult<InventoryAuthority>.Fail(InventorySnapshotFailures.Invalid);
        private static void WriteCost(SnapshotSectionWriter w, InventoryUnitCost cost) { w.Text(cost.CurrencyCode); w.Long(cost.MinorUnits); }
        private static InventoryUnitCost ReadCost(SnapshotSectionReader r)
        {
            var result = InventoryUnitCost.Create(r.Text(), r.Long());
            if (result.IsFailure) throw new InvalidDataException();
            return result.Value;
        }
        private static void WriteItem(SnapshotSectionWriter w, InventoryItemRecord item)
        { w.Id(item.Id); w.Id(item.ProductId); w.Id(item.ContainerId); w.Int((int)item.Condition); WriteCost(w, item.UnitCost); w.Int((int)item.StateFlags); }
        private InventoryItemRecord ReadSnapshotItem(SnapshotSectionReader r)
        {
            var item = new InventoryItemRecord(r.Id<ItemInstanceIdScope>(), r.Id<ProductDefinitionIdScope>(), r.Id<ContainerIdScope>(),
                (InventoryCondition)r.Int(), ReadCost(r), (InventorySerializedItemStateFlags)r.Int());
            // Frozen consumed items are absent from _items, so validate their catalog and scalar fields here too.
            if (item.Id.IsEmpty || !_containers.ContainsKey(item.ContainerId) || !InventoryValidation.IsValidCondition(item.Condition) ||
                !AreValidSerializedItemStateFlags(item.StateFlags) || !ProductHasTrackingPolicy(item.ProductId, ProductTrackingPolicy.SerializedInstance))
                throw new InvalidDataException();
            return item;
        }
        private static void WriteReservation(SnapshotSectionWriter w, InventoryReservation reservation)
        {
            w.Id(reservation.Id); w.Id(reservation.ClaimId); w.Int((int)reservation.TargetKind); w.Id(reservation.ItemId);
            w.Id(reservation.BatchId); w.Id(reservation.ContainerId); w.Int(reservation.Quantity); w.Int((int)reservation.ReleasePolicy);
        }
        private static InventoryReservation ReadReservation(SnapshotSectionReader r)
        {
            var value = new InventoryReservation(r.Id<ReservationIdScope>(), r.Id<InventoryClaimIdScope>(),
                (InventoryReservationTargetKind)r.Int(), r.Id<ItemInstanceIdScope>(), r.Id<BatchIdScope>(),
                r.Id<ContainerIdScope>(), r.Int(), (InventoryReservationReleasePolicy)r.Int());
            if (value.Id.IsEmpty || value.ClaimId.IsEmpty ||
                (value.ReleasePolicy != InventoryReservationReleasePolicy.Releasable && value.ReleasePolicy != InventoryReservationReleasePolicy.ConsumeOnly) ||
                (value.TargetKind == InventoryReservationTargetKind.SerializedItem &&
                    (value.ItemId.IsEmpty || !value.BatchId.IsEmpty || !value.ContainerId.IsEmpty || value.Quantity != 1)) ||
                (value.TargetKind == InventoryReservationTargetKind.BatchPosition &&
                    (!value.ItemId.IsEmpty || value.BatchId.IsEmpty || value.ContainerId.IsEmpty || value.Quantity < 1)) ||
                (value.TargetKind != InventoryReservationTargetKind.SerializedItem && value.TargetKind != InventoryReservationTargetKind.BatchPosition))
                throw new InvalidDataException();
            return value;
        }
        private static void WriteKitReceipt(SnapshotSectionWriter w, KitReceipt receipt)
        {
            w.Id(receipt.Allocation.ClaimId); w.Id(receipt.BuildKitAccess.ManagedContainerId);
            w.Id(receipt.OperationId); w.Id(receipt.LineId); w.Id(receipt.ProductId); w.Id(receipt.ItemId);
            w.Id(receipt.ReservationId); w.Int((int)receipt.ComponentKind); w.Id(receipt.SourceContainerId);
            w.Id(receipt.HandsContainerId); w.Id(receipt.BuildKitContainerId); w.Int((int)receipt.Stage); w.Long(receipt.AppliedRevision);
        }
        private KitReceipt ReadKitReceipt(SnapshotSectionReader r) => new KitReceipt(this,
            _serializedReservationWorkOrderAllocationsByClaim[r.Id<InventoryClaimIdScope>()],
            _managedSerializedTransferContainers[r.Id<ContainerIdScope>()],
            r.Id<InventorySerializedReservationWorkOrderBuildKitOperationIdScope>(), r.Id<InventorySerializedReservationWorkOrderLineIdScope>(),
            r.Id<ProductDefinitionIdScope>(), r.Id<ItemInstanceIdScope>(), r.Id<ReservationIdScope>(), (PcComponentKind)r.Int(),
            r.Id<ContainerIdScope>(), r.Id<ContainerIdScope>(), r.Id<ContainerIdScope>(), (KitStage)r.Int(), r.Long());

        // Restore consumers must rebind the canonical objects; allocating new lookalikes breaks ownership.
        internal bool HasPublishedSnapshotAllocations(ISet<StableId<InventorySerializedReservationWorkOrderIdScope>> orders)
        {
            // A bare allocation can survive interrupted publication. Kit custody or settlement
            // requires a published ticket and must not disappear from the Orders section.
            if (!_restoredFromSnapshot) return false;
            foreach (var registration in _serializedReservationWorkOrderBuildKitsByOperation.Values)
                if (!orders.Contains(registration.PickupReceipt.Allocation.WorkOrderId)) return false;
            foreach (var receipt in _workOrderConsumptionsByOperation.Values)
                if (!orders.Contains(receipt.Allocation.WorkOrderId)) return false;
            return true;
        }

        internal bool TryResolveSnapshotAllocation(StableId<InventorySerializedReservationWorkOrderIdScope> id, out Allocation allocation)
        {
            allocation = null;
            return _restoredFromSnapshot && _serializedReservationWorkOrderAllocationsByOrder.TryGetValue(id, out allocation) &&
                OwnsSerializedReservationWorkOrderAllocationHistory(allocation);
        }
        internal bool TryResolveSnapshotTransferAccess(StableId<ContainerIdScope> id, out InventorySerializedTransferAccess access)
        {
            access = null;
            return _restoredFromSnapshot && _managedSerializedTransferContainers.TryGetValue(id, out access);
        }
        internal bool TryResolveSnapshotReservationSet(StableId<InventoryClaimIdScope> id, out InventorySerializedReservationSetAccess access)
        {
            access = null;
            if (!_restoredFromSnapshot || !_managedSerializedReservationSets.TryGetValue(id, out var registration) ||
                !OwnsManagedSerializedReservationSetHistory(registration.Access)) return false;
            access = registration.Access;
            return true;
        }
        internal IEnumerable<StableId<InventorySerializedReservationWorkOrderBuildKitOperationIdScope>>
            SnapshotBuildKitOperations(StableId<ContainerIdScope> bench)
        {
            foreach (var registration in _serializedReservationWorkOrderBuildKitsByOperation.Values)
                if (registration.PickupReceipt.Allocation.WorkbenchContainerId == bench)
                    yield return registration.PickupReceipt.OperationId;
        }

        internal bool HasMatchingKitPublication(KitReceipt pickup, KitReceipt placement, Handoff handoff)
        {
            return _serializedReservationWorkOrderBuildKitsByOperation.TryGetValue(pickup.OperationId, out var registration) &&
                   ReferenceEquals(pickup, registration.PickupReceipt) &&
                   ReferenceEquals(placement, registration.PlacementReceipt) &&
                   ReferenceEquals(handoff, registration.AssemblyHandoffReceipt);
        }

        // A load candidate can publish each restored mount to exactly one assembly.
        internal bool TryBindSnapshotAssembly(IReadOnlyCollection<StableId<ContainerIdScope>> mounts)
        {
            if (!_restoredFromSnapshot || mounts.Count == 0 || !mounts.All(_pendingAssemblyContainers.Contains))
                return false;
            _pendingAssemblyContainers.ExceptWith(mounts);
            return true;
        }

        internal Dictionary<StableId<ItemInstanceIdScope>, long> GetLiveManagedReservationRevisions()
        {
            var revisions = new Dictionary<StableId<ItemInstanceIdScope>, long>();
            foreach (var registration in _managedSerializedReservationSets.Values)
            {
                if (_workOrderConsumptionsByClaim.ContainsKey(registration.ClaimId)) continue;
                foreach (var request in registration.Requests)
                    revisions.Add(request.ItemId, registration.AppliedRevision);
            }
            return revisions;
        }

        internal IEnumerable<InventorySerializedReservationWorkOrderBuildKitRegistration> LiveAssemblyKitRegistrations()
        {
            foreach (var registration in _serializedReservationWorkOrderBuildKitsByOperation.Values)
            {
                var pickup = registration.PickupReceipt;
                if (!_workOrderConsumptionsByClaim.ContainsKey(pickup.Allocation.ClaimId))
                    yield return registration;
            }
        }

        internal bool TryBindSnapshotBuildKit(StableId<ContainerIdScope> bench, IReadOnlyList<StableId<ContainerIdScope>> bins)
        {
            if (!_restoredFromSnapshot || _restoredKitBenches.Contains(bench) || bins.Count == 0 ||
                !bins.All(_pendingKitContainers.Contains))
                return false;
            _restoredKitBenches.Add(bench);
            _pendingKitContainers.ExceptWith(bins);
            return true;
        }

        internal bool TryResolveSnapshotBuildKit(StableId<InventorySerializedReservationWorkOrderBuildKitOperationIdScope> id,
            out KitReceipt pickup, out KitReceipt placement, out Handoff handoff)
        {
            pickup = null; placement = null; handoff = null;
            if (!_restoredFromSnapshot || !_serializedReservationWorkOrderBuildKitsByOperation.TryGetValue(id, out var registration) ||
                !OwnsWorkOrderBuildKitRegistrationHistory(registration)) return false;
            pickup = registration.PickupReceipt; placement = registration.PlacementReceipt; handoff = registration.AssemblyHandoffReceipt;
            return true;
        }
    }
}
