using System;
using System.Collections.Generic;
using PCShopEmpire3D.Core.Primitives;
using Allocation = PCShopEmpire3D.Inventory.InventorySerializedReservationWorkOrderAllocationReceipt;
using KitReceipt = PCShopEmpire3D.Inventory.InventorySerializedReservationWorkOrderBuildKitReceipt;
using KitRegistration = PCShopEmpire3D.Inventory.InventorySerializedReservationWorkOrderBuildKitRegistration;
using KitStage = PCShopEmpire3D.Inventory.InventorySerializedReservationWorkOrderBuildKitStage;
using Handoff = PCShopEmpire3D.Inventory.InventorySerializedReservationWorkOrderBuildKitAssemblyHandoffReceipt;
using Transfer = PCShopEmpire3D.Inventory.InventorySerializedReservationWorkOrderBuildKitAssemblyTransferReceipt;

namespace PCShopEmpire3D.Inventory
{
    internal sealed class InventoryWorkOrderConsumptionIdScope : IStableIdScope { }

    /// <summary>
    /// A frozen line plus the exact custody objects that produced it. Copies of values and
    /// transfer membership detect changes to the retained history, including later appends.
    /// This proof is never returned by ordinary live-stock queries.
    /// </summary>
    internal sealed class InventoryWorkOrderConsumedLine
    {
        private readonly InventoryItemRecord _sourceItem;
        private readonly InventoryReservation _sourceReservation;
        private readonly KitReceipt _pickup;
        private readonly KitReceipt _placement;
        private readonly Handoff _handoff;
        private readonly Transfer[] _transfers;
        private readonly Transfer[] _transferValues;

        internal InventoryWorkOrderConsumedLine(
            InventoryItemRecord item, InventoryReservation reservation, KitRegistration registration)
        {
            _sourceItem = item;
            _sourceReservation = reservation;
            Item = new InventoryItemRecord(item.Id, item.ProductId, item.ContainerId,
                item.Condition, item.UnitCost, item.StateFlags);
            Reservation = new InventoryReservation(reservation.Id, reservation.ClaimId,
                reservation.TargetKind, reservation.ItemId, reservation.BatchId,
                reservation.ContainerId, reservation.Quantity, reservation.ReleasePolicy);
            Registration = registration;
            Pickup = registration.PickupReceipt;
            Placement = registration.PlacementReceipt;
            AssemblyHandoff = registration.AssemblyHandoffReceipt;
            _pickup = Copy(Pickup);
            _placement = Copy(Placement);
            _handoff = new Handoff(AssemblyHandoff.Owner, AssemblyHandoff.PlacementReceipt,
                AssemblyHandoff.AssemblyAccess, AssemblyHandoff.OperationId,
                AssemblyHandoff.WorkbenchContainerId, AssemblyHandoff.AppliedRevision);
            _transfers = new Transfer[registration.AssemblyTransferReceipts.Count];
            _transferValues = new Transfer[_transfers.Length];
            for (int i = 0; i < _transfers.Length; i++)
            {
                Transfer value = registration.AssemblyTransferReceipts[i];
                _transfers[i] = value;
                _transferValues[i] = new Transfer(value.Owner, value.Handoff,
                    value.SourceContainerId, value.TargetContainerId, value.Stage,
                    value.AppliedRevision);
            }
        }

        internal InventoryItemRecord Item { get; }
        internal InventoryReservation Reservation { get; }
        internal KitRegistration Registration { get; }
        internal KitReceipt Pickup { get; }
        internal KitReceipt Placement { get; }
        internal Handoff AssemblyHandoff { get; }

        internal bool MatchesLive(InventoryItemRecord item, InventoryReservation reservation) =>
            ReferenceEquals(item, _sourceItem) && ReferenceEquals(reservation, _sourceReservation) &&
            MatchesCapturedEvidence();

        internal bool MatchesCapturedEvidence()
        {
            if (Item == null || Reservation == null || Registration == null ||
                Pickup == null || Placement == null || AssemblyHandoff == null ||
                Item.Id != _sourceItem.Id || Item.ProductId != _sourceItem.ProductId ||
                Item.ContainerId != _sourceItem.ContainerId || Item.Condition != _sourceItem.Condition ||
                !Item.UnitCost.Equals(_sourceItem.UnitCost) || Item.StateFlags != _sourceItem.StateFlags ||
                Reservation.Id != _sourceReservation.Id ||
                Reservation.ClaimId != _sourceReservation.ClaimId ||
                Reservation.TargetKind != _sourceReservation.TargetKind ||
                Reservation.ItemId != _sourceReservation.ItemId ||
                Reservation.BatchId != _sourceReservation.BatchId ||
                Reservation.ContainerId != _sourceReservation.ContainerId ||
                Reservation.Quantity != _sourceReservation.Quantity ||
                Reservation.ReleasePolicy != _sourceReservation.ReleasePolicy ||
                !ReferenceEquals(Pickup, Registration.PickupReceipt) ||
                !ReferenceEquals(Placement, Registration.PlacementReceipt) ||
                !ReferenceEquals(AssemblyHandoff, Registration.AssemblyHandoffReceipt) ||
                !Matches(Pickup, _pickup) || !Matches(Placement, _placement) ||
                !ReferenceEquals(AssemblyHandoff.Owner, _handoff.Owner) ||
                !ReferenceEquals(AssemblyHandoff.PlacementReceipt, _handoff.PlacementReceipt) ||
                !ReferenceEquals(AssemblyHandoff.AssemblyAccess, _handoff.AssemblyAccess) ||
                AssemblyHandoff.OperationId != _handoff.OperationId ||
                AssemblyHandoff.WorkbenchContainerId != _handoff.WorkbenchContainerId ||
                AssemblyHandoff.AppliedRevision != _handoff.AppliedRevision ||
                Registration.AssemblyTransferReceipts.Count != _transfers.Length)
            {
                return false;
            }

            for (int i = 0; i < _transfers.Length; i++)
            {
                Transfer actual = Registration.AssemblyTransferReceipts[i];
                Transfer expected = _transferValues[i];
                if (!ReferenceEquals(actual, _transfers[i]) || actual == null ||
                    !ReferenceEquals(actual.Owner, expected.Owner) ||
                    !ReferenceEquals(actual.Handoff, expected.Handoff) ||
                    actual.SourceContainerId != expected.SourceContainerId ||
                    actual.TargetContainerId != expected.TargetContainerId ||
                    actual.Stage != expected.Stage || actual.AppliedRevision != expected.AppliedRevision)
                {
                    return false;
                }
            }

            return true;
        }

        private static KitReceipt Copy(KitReceipt value) => new KitReceipt(value.Owner,
            value.Allocation, value.BuildKitAccess, value.OperationId, value.LineId,
            value.ProductId, value.ItemId, value.ReservationId, value.ComponentKind,
            value.SourceContainerId, value.HandsContainerId, value.BuildKitContainerId,
            value.Stage, value.AppliedRevision);

        private static bool Matches(KitReceipt actual, KitReceipt expected) =>
            actual != null && ReferenceEquals(actual.Owner, expected.Owner) &&
            ReferenceEquals(actual.Allocation, expected.Allocation) &&
            ReferenceEquals(actual.BuildKitAccess, expected.BuildKitAccess) &&
            actual.OperationId == expected.OperationId && actual.LineId == expected.LineId &&
            actual.ProductId == expected.ProductId && actual.ItemId == expected.ItemId &&
            actual.ReservationId == expected.ReservationId && actual.ComponentKind == expected.ComponentKind &&
            actual.SourceContainerId == expected.SourceContainerId &&
            actual.HandsContainerId == expected.HandsContainerId &&
            actual.BuildKitContainerId == expected.BuildKitContainerId &&
            actual.Stage == expected.Stage && actual.AppliedRevision == expected.AppliedRevision;
    }

    internal sealed class InventoryWorkOrderConsumptionReceipt
    {
        private readonly Allocation _allocationEvidence;

        internal InventoryWorkOrderConsumptionReceipt(InventoryAuthority owner,
            StableId<InventoryWorkOrderConsumptionIdScope> operationId, Allocation allocation,
            InventoryWorkOrderConsumedLine[] lines, long appliedRevision)
        {
            Owner = owner;
            OperationId = operationId;
            Allocation = allocation;
            _allocationEvidence = new Allocation(owner, allocation.ReservationSetAccess,
                allocation.OperationId, allocation.WorkOrderId, allocation.WorkTicketId,
                allocation.WorkbenchContainerId, allocation.AppliedRevision);
            Lines = Array.AsReadOnly((InventoryWorkOrderConsumedLine[])lines.Clone());
            AppliedRevision = appliedRevision;
        }

        internal InventoryAuthority Owner { get; }
        internal StableId<InventoryWorkOrderConsumptionIdScope> OperationId { get; }
        internal Allocation Allocation { get; }
        internal IReadOnlyList<InventoryWorkOrderConsumedLine> Lines { get; }
        internal long AppliedRevision { get; }

        internal bool MatchesAllocationEvidence() => Allocation != null &&
            ReferenceEquals(Allocation.Owner, _allocationEvidence.Owner) &&
            ReferenceEquals(Allocation.ReservationSetAccess, _allocationEvidence.ReservationSetAccess) &&
            Allocation.OperationId == _allocationEvidence.OperationId &&
            Allocation.WorkOrderId == _allocationEvidence.WorkOrderId &&
            Allocation.WorkTicketId == _allocationEvidence.WorkTicketId &&
            Allocation.WorkbenchContainerId == _allocationEvidence.WorkbenchContainerId &&
            Allocation.AppliedRevision == _allocationEvidence.AppliedRevision;
    }

    internal sealed class InventoryWorkOrderConsumptionPlan
    {
        internal InventoryWorkOrderConsumptionPlan(InventoryWorkOrderConsumptionReceipt receipt,
            long expectedRevision, bool isReplay)
        {
            Receipt = receipt;
            ExpectedRevision = expectedRevision;
            IsReplay = isReplay;
        }

        internal InventoryWorkOrderConsumptionReceipt Receipt { get; }
        internal long ExpectedRevision { get; }
        internal bool IsReplay { get; }
    }

    public sealed partial class InventoryAuthority
    {
        private readonly Dictionary<StableId<InventoryWorkOrderConsumptionIdScope>,
            InventoryWorkOrderConsumptionReceipt> _workOrderConsumptionsByOperation =
                new Dictionary<StableId<InventoryWorkOrderConsumptionIdScope>, InventoryWorkOrderConsumptionReceipt>();
        private readonly Dictionary<StableId<InventoryClaimIdScope>, InventoryWorkOrderConsumptionReceipt>
            _workOrderConsumptionsByClaim = new Dictionary<StableId<InventoryClaimIdScope>, InventoryWorkOrderConsumptionReceipt>();
        private readonly Dictionary<StableId<ItemInstanceIdScope>, InventoryWorkOrderConsumptionReceipt>
            _consumedWorkOrderItems = new Dictionary<StableId<ItemInstanceIdScope>, InventoryWorkOrderConsumptionReceipt>();
        private readonly Dictionary<StableId<ReservationIdScope>, InventoryWorkOrderConsumptionReceipt>
            _consumedWorkOrderReservations = new Dictionary<StableId<ReservationIdScope>, InventoryWorkOrderConsumptionReceipt>();

        /// <summary>
        /// Inventory-only preflight for a settlement coordinator. Delivery, assembly closure,
        /// tender and ledger must also be prepared before committing this plan. No public
        /// caller may use this to bypass a managed reservation claim.
        /// </summary>
        internal OperationResult<InventoryWorkOrderConsumptionPlan> PrepareWorkOrderConsumption(
            StableId<InventoryWorkOrderConsumptionIdScope> operationId, Allocation allocation)
        {
            if (operationId.IsEmpty || allocation == null || !ValidateInvariants().IsSuccess)
            {
                return OperationResult<InventoryWorkOrderConsumptionPlan>.Fail(
                    InventoryFailures.WorkOrderConsumptionInvalid);
            }

            if (_workOrderConsumptionsByOperation.TryGetValue(operationId, out var existing))
            {
                return ReferenceEquals(existing.Allocation, allocation) && OwnsWorkOrderConsumption(existing)
                    ? OperationResult<InventoryWorkOrderConsumptionPlan>.Success(
                        new InventoryWorkOrderConsumptionPlan(existing, Revision, true))
                    : OperationResult<InventoryWorkOrderConsumptionPlan>.Fail(InventoryFailures.WorkOrderConsumptionInvalid);
            }

            if (!OwnsSerializedReservationWorkOrderAllocation(allocation) ||
                _workOrderConsumptionsByClaim.ContainsKey(allocation.ClaimId))
            {
                return OperationResult<InventoryWorkOrderConsumptionPlan>.Fail(InventoryFailures.WorkOrderConsumptionInvalid);
            }

            if (Revision == long.MaxValue)
            {
                return OperationResult<InventoryWorkOrderConsumptionPlan>.Fail(InventoryFailures.RevisionOverflow);
            }

            var lines = new InventoryWorkOrderConsumedLine[allocation.Requests.Count];
            for (int i = 0; i < lines.Length; i++)
            {
                InventorySerializedReservationRequest request = allocation.Requests[i];
                if (!_items.TryGetValue(request.ItemId, out var item) ||
                    !_reservations.TryGetValue(request.ReservationId, out var reservation) ||
                    !_serializedReservationWorkOrderBuildKitsByItem.TryGetValue(request.ItemId, out var kit) ||
                    !ReferenceEquals(kit.PickupReceipt.Allocation, allocation) ||
                    kit.CurrentStage != KitStage.AssemblyWorkbench ||
                    !OwnsWorkOrderBuildKitRegistration(kit))
                {
                    return OperationResult<InventoryWorkOrderConsumptionPlan>.Fail(InventoryFailures.WorkOrderConsumptionInvalid);
                }

                lines[i] = new InventoryWorkOrderConsumedLine(item, reservation, kit);
            }

            return OperationResult<InventoryWorkOrderConsumptionPlan>.Success(
                new InventoryWorkOrderConsumptionPlan(new InventoryWorkOrderConsumptionReceipt(
                    this, operationId, allocation, lines, Revision + 1), Revision, false));
        }

        internal OperationResult ValidatePreparedWorkOrderConsumption(InventoryWorkOrderConsumptionPlan plan)
        {
            InventoryWorkOrderConsumptionReceipt receipt = plan?.Receipt;
            if (receipt == null || !ReferenceEquals(receipt.Owner, this) || !ValidateInvariants().IsSuccess)
                return OperationResult.Fail(InventoryFailures.WorkOrderConsumptionInvalid);
            if (plan.ExpectedRevision != Revision)
                return OperationResult.Fail(InventoryFailures.WorkOrderConsumptionStale);
            if (plan.IsReplay)
                return OwnsWorkOrderConsumption(receipt) ? OperationResult.Success() :
                    OperationResult.Fail(InventoryFailures.WorkOrderConsumptionInvalid);
            if (Revision == long.MaxValue)
                return OperationResult.Fail(InventoryFailures.RevisionOverflow);
            if (receipt.OperationId.IsEmpty || receipt.AppliedRevision != Revision + 1 ||
                _workOrderConsumptionsByOperation.ContainsKey(receipt.OperationId) ||
                !OwnsSerializedReservationWorkOrderAllocation(receipt.Allocation) ||
                !HasExactWorkOrderConsumptionLines(receipt, false))
                return OperationResult.Fail(InventoryFailures.WorkOrderConsumptionInvalid);
            return OperationResult.Success();
        }

        internal OperationResult<InventoryWorkOrderConsumptionReceipt> CommitPreparedWorkOrderConsumption(
            InventoryWorkOrderConsumptionPlan plan)
        {
            OperationResult valid = ValidatePreparedWorkOrderConsumption(plan);
            if (valid.IsFailure)
                return OperationResult<InventoryWorkOrderConsumptionReceipt>.Fail(valid.Error);
            InventoryWorkOrderConsumptionReceipt receipt = plan.Receipt;
            if (!plan.IsReplay)
            {
                // Every identity, ownership and revision check finishes before the first write.
                _workOrderConsumptionsByOperation.Add(receipt.OperationId, receipt);
                _workOrderConsumptionsByClaim.Add(receipt.Allocation.ClaimId, receipt);
                foreach (InventoryWorkOrderConsumedLine line in receipt.Lines)
                {
                    _consumedWorkOrderItems.Add(line.Item.Id, receipt);
                    _consumedWorkOrderReservations.Add(line.Reservation.Id, receipt);
                    _items.Remove(line.Item.Id);
                    _reservations.Remove(line.Reservation.Id);
                    _serializedReservationWorkOrderBuildKitsByContainer.Remove(line.Pickup.BuildKitContainerId);
                }
                _serializedReservationWorkOrderAllocationsByWorkbench.Remove(receipt.Allocation.WorkbenchContainerId);
                Revision++;
            }
            return OperationResult<InventoryWorkOrderConsumptionReceipt>.Success(receipt);
        }

        internal bool OwnsWorkOrderConsumption(InventoryWorkOrderConsumptionReceipt receipt)
        {
            return receipt != null && ReferenceEquals(receipt.Owner, this) &&
                   !receipt.OperationId.IsEmpty && receipt.AppliedRevision > 0 && receipt.AppliedRevision <= Revision &&
                   OwnsSerializedReservationWorkOrderAllocationRecord(receipt.Allocation) &&
                   receipt.AppliedRevision > receipt.Allocation.AppliedRevision &&
                   _workOrderConsumptionsByOperation.TryGetValue(receipt.OperationId, out var byOperation) &&
                   ReferenceEquals(receipt, byOperation) &&
                   _workOrderConsumptionsByClaim.TryGetValue(receipt.Allocation.ClaimId, out var byClaim) &&
                   ReferenceEquals(receipt, byClaim) &&
                   (!_serializedReservationWorkOrderAllocationsByWorkbench.TryGetValue(
                        receipt.Allocation.WorkbenchContainerId, out var active) || !ReferenceEquals(active, receipt.Allocation)) &&
                   HasExactWorkOrderConsumptionLines(receipt, true);
        }

        private bool HasExactWorkOrderConsumptionLines(InventoryWorkOrderConsumptionReceipt receipt, bool terminal)
        {
            if (!receipt.MatchesAllocationEvidence() || receipt.Lines == null || receipt.Lines.Count == 0 ||
                receipt.Lines.Count != receipt.Allocation.Requests.Count) return false;
            var items = new HashSet<StableId<ItemInstanceIdScope>>();
            var reservations = new HashSet<StableId<ReservationIdScope>>();
            foreach (InventoryWorkOrderConsumedLine line in receipt.Lines)
            {
                if (line == null || !line.MatchesCapturedEvidence() ||
                    !items.Add(line.Item.Id) || !reservations.Add(line.Reservation.Id) ||
                    line.Item.Id != line.Pickup.ItemId ||
                    line.Reservation.Id != line.Pickup.ReservationId ||
                    line.Item.ProductId != line.Pickup.ProductId ||
                    !InventoryValidation.IsValidCondition(line.Item.Condition) ||
                    !line.Item.UnitCost.IsValid || !AreValidSerializedItemStateFlags(line.Item.StateFlags) ||
                    !ReferenceEquals(line.Pickup.Allocation, receipt.Allocation) ||
                    line.Registration.CurrentStage != KitStage.AssemblyWorkbench ||
                    !ContainsExactWorkOrderAllocationRequest(receipt.Allocation, line.Reservation.Id, line.Item.Id) ||
                    !OwnsWorkOrderBuildKitRegistration(line.Registration, terminal ? line : null)) return false;
                foreach (Transfer transfer in line.Registration.AssemblyTransferReceipts)
                    if (transfer.AppliedRevision >= receipt.AppliedRevision) return false;

                if (terminal)
                {
                    if (_items.ContainsKey(line.Item.Id) || _reservations.ContainsKey(line.Reservation.Id) ||
                        !_consumedWorkOrderItems.TryGetValue(line.Item.Id, out var itemProof) ||
                        !_consumedWorkOrderReservations.TryGetValue(line.Reservation.Id, out var reservationProof) ||
                        !ReferenceEquals(receipt, itemProof) || !ReferenceEquals(receipt, reservationProof)) return false;
                }
                else if (_consumedWorkOrderItems.ContainsKey(line.Item.Id) ||
                         _consumedWorkOrderReservations.ContainsKey(line.Reservation.Id) ||
                         !_items.TryGetValue(line.Item.Id, out var item) ||
                         !_reservations.TryGetValue(line.Reservation.Id, out var reservation) ||
                         !line.MatchesLive(item, reservation)) return false;
            }
            return true;
        }

        private bool HasValidWorkOrderConsumptions()
        {
            if (_workOrderConsumptionsByOperation.Count != _workOrderConsumptionsByClaim.Count ||
                _consumedWorkOrderItems.Count != _consumedWorkOrderReservations.Count) return false;
            long lines = 0;
            foreach (var entry in _workOrderConsumptionsByOperation)
            {
                if (entry.Value == null || entry.Key != entry.Value.OperationId ||
                    !OwnsWorkOrderConsumption(entry.Value)) return false;
                lines += entry.Value.Lines.Count;
            }
            return lines == _consumedWorkOrderItems.Count;
        }

        internal bool TryGetWorkOrderConsumption(Allocation allocation,
            out InventoryWorkOrderConsumptionReceipt receipt)
        {
            receipt = null;
            if (allocation == null || !_workOrderConsumptionsByClaim.TryGetValue(allocation.ClaimId, out var owned) ||
                !ReferenceEquals(owned.Allocation, allocation) || !OwnsWorkOrderConsumption(owned)) return false;
            receipt = owned;
            return true;
        }

        internal bool TryGetHistoricalReservationLine(InventorySerializedReservationSetAccess access,
            StableId<ReservationIdScope> reservationId, StableId<ItemInstanceIdScope> itemId,
            out InventoryItemRecord item, out InventoryReservation reservation)
        {
            item = null;
            reservation = null;
            if (!OwnsManagedSerializedReservationSetHistory(access)) return false;
            if (_workOrderConsumptionsByClaim.TryGetValue(access.ManagedClaimId, out var receipt))
            {
                // The history gate above validates this exact receipt and every frozen line.
                foreach (var line in receipt.Lines)
                {
                    if (line.Item.Id != itemId || line.Reservation.Id != reservationId) continue;
                    item = line.Item;
                    reservation = line.Reservation;
                    return true;
                }
                return false;
            }
            return _items.TryGetValue(itemId, out item) &&
                   _reservations.TryGetValue(reservationId, out reservation) &&
                   reservation.ClaimId == access.ManagedClaimId && reservation.ItemId == itemId;
        }

        internal bool OwnsManagedSerializedReservationSetHistory(InventorySerializedReservationSetAccess access) =>
            OwnsManagedSerializedReservationSet(access) ||
            (OwnsManagedSerializedReservationSetRecord(access) &&
             _workOrderConsumptionsByClaim.TryGetValue(access.ManagedClaimId, out var receipt) &&
             ReferenceEquals(receipt.Allocation.ReservationSetAccess, access) && OwnsWorkOrderConsumption(receipt));

        internal bool OwnsSerializedReservationWorkOrderAllocationHistory(Allocation allocation) =>
            OwnsSerializedReservationWorkOrderAllocation(allocation) ||
            (allocation != null && _workOrderConsumptionsByClaim.TryGetValue(allocation.ClaimId, out var receipt) &&
             ReferenceEquals(receipt.Allocation, allocation) && OwnsWorkOrderConsumption(receipt));

        private bool OwnsWorkOrderBuildKitRegistrationHistory(KitRegistration registration) =>
            OwnsWorkOrderBuildKitRegistration(registration) ||
            (registration?.PickupReceipt != null &&
             _consumedWorkOrderItems.TryGetValue(registration.PickupReceipt.ItemId, out var receipt) &&
             OwnsWorkOrderConsumption(receipt));

        private bool HasWorkOrderBuildKitContainerBinding(KitRegistration registration, bool terminal)
        {
            bool same = _serializedReservationWorkOrderBuildKitsByContainer.TryGetValue(
                registration.PickupReceipt.BuildKitContainerId, out var active) && ReferenceEquals(registration, active);
            return terminal ? !same : same;
        }

        private bool OwnsHistoricalBuildKitTransferAccess(StableId<ContainerIdScope> container,
            InventorySerializedTransferAccess access) => access != null &&
            ReferenceEquals(access.Owner, this) &&
            _managedSerializedTransferContainers.TryGetValue(container, out var owned) &&
            ReferenceEquals(access, owned);

        private bool TryGetWorkOrderRegistrationItem(StableId<ItemInstanceIdScope> id,
            InventoryWorkOrderConsumedLine terminalLine, out InventoryItemRecord item)
        {
            if (terminalLine == null) return _items.TryGetValue(id, out item);
            item = terminalLine.Item;
            return item != null && item.Id == id;
        }

        private bool TryGetWorkOrderRegistrationReservation(StableId<ReservationIdScope> id,
            InventoryWorkOrderConsumedLine terminalLine, out InventoryReservation reservation)
        {
            if (terminalLine == null) return _reservations.TryGetValue(id, out reservation);
            reservation = terminalLine.Reservation;
            return reservation != null && reservation.Id == id;
        }
    }
}
