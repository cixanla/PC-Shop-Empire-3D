using System.Collections.Generic;
using System.Linq;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;
using Container = PCShopEmpire3D.Core.Primitives.StableId<PCShopEmpire3D.Inventory.ContainerIdScope>;
using StockOperation = PCShopEmpire3D.Core.Primitives.StableId<PCShopEmpire3D.Inventory.InventorySerializedReservationWorkOrderBuildKitOperationIdScope>;

namespace PCShopEmpire3D.Orders
{
    public sealed partial class CustomPcBuildKitAuthority
    {
        // The garage supplies the same slot order as Create. The motherboard mounts on the
        // order's bench. Remaining mounts are optional, starting with the processor.
        internal static OperationResult<CustomPcBuildKitAuthority> RestoreSnapshot(
            CustomPcWorkOrderAuthority workOrders, Container source, Container hands,
            IReadOnlyList<Container> kitBins, IReadOnlyList<Container> assemblyMounts, byte[] payload)
        {
            var invalid = OperationResult<CustomPcBuildKitAuthority>.Fail(InvalidSnapshot);
            if (workOrders == null || !workOrders.Inventory.IsSnapshotCandidate ||
                kitBins == null || kitBins.Count < 1 || kitBins.Count > 10 || assemblyMounts == null ||
                assemblyMounts.Count >= kitBins.Count || payload == null || payload.Length == 0 ||
                payload.Length > SnapshotSectionWriter.MaximumBytes || workOrders.ValidateInvariants().IsFailure)
                return invalid;

            var bins = new Container[10];
            var mounts = new Container[9];
            var access = new InventorySerializedTransferAccess[bins.Length];
            var distinct = new HashSet<Container>();
            var inventory = workOrders.Inventory;
            if (!HasValidContainerTopology(workOrders, inventory, source, hands, kitBins[0]))
                return invalid;
            for (int i = 0; i < kitBins.Count; i++)
            {
                bins[i] = kitBins[i];
                if (!distinct.Add(bins[i]) || !HasValidBuildKitContainer(workOrders, inventory, bins[i], source, hands) ||
                    !inventory.TryResolveSnapshotTransferAccess(bins[i], out access[i]))
                    return invalid;
            }
            for (int i = 0; i < assemblyMounts.Count; i++)
            {
                mounts[i] = assemblyMounts[i];
                if (!mounts[i].IsEmpty && (!distinct.Add(mounts[i]) ||
                    !HasValidAssemblyTargetContainer(workOrders, inventory, mounts[i], source, hands, kitBins, true)))
                    return invalid;
            }

            var kit = new CustomPcBuildKitAuthority(workOrders, source, hands,
                bins[0], access[0], bins[1], access[1], bins[2], access[2], bins[3], access[3],
                bins[4], access[4], bins[5], access[5], bins[6], access[6], bins[7], access[7],
                bins[8], access[8], bins[9], access[9], mounts[0], mounts[1], mounts[2], mounts[3],
                mounts[4], mounts[5], mounts[6], mounts[7], mounts[8]);
            foreach (var operation in inventory.SnapshotBuildKitOperations(workOrders.WorkbenchContainerId))
                if (!kit.RestoreStockHistory(operation))
                    return invalid;

            // Re-encode the complete independent stock history. Missing steps, forged IDs,
            // reordered moves and trailing bytes all fail before any capability is published.
            var expected = kit.CaptureSnapshot();
            if (expected.IsFailure || !payload.SequenceEqual(expected.Value) ||
                !inventory.TryBindSnapshotBuildKit(workOrders.WorkbenchContainerId, kitBins))
                return invalid;
            return OperationResult<CustomPcBuildKitAuthority>.Success(kit);
        }

        private bool RestoreStockHistory(StockOperation stockOperation)
        {
            if (!_inventory.TryResolveSnapshotBuildKit(stockOperation, out var pickup, out var placement, out var handoff) ||
                !_workOrders.TryGetWorkOrder(StableId<CustomPcBuildOrderIdScope>.Parse(pickup.Allocation.WorkOrderId.Value), out var order))
                return false;

            var line = order.Lines.FirstOrDefault(candidate => candidate.LineId.Value == pickup.LineId.Value);
            if (line == null || !TryGetComponentConfiguration(line.ComponentKind, line.PowerCableType,
                    out var bin, out var access, out var pickupStage, out var placedStage) ||
                !ReferenceEquals(access, pickup.BuildKitAccess) || bin != pickup.BuildKitContainerId ||
                pickup.SourceContainerId != _sourceContainerId || pickup.HandsContainerId != _handsContainerId)
                return false;

            var operation = StableId<CustomPcBuildKitOperationIdScope>.Parse(stockOperation.Value);
            var component = new CustomPcBuildKitOrderComponentKey(order.Id, line.ComponentKind, line.PowerCableType);
            if (_registrationsByOrderAndComponent.ContainsKey(component))
                return false;
            var held = new CustomPcBuildKitReceipt(operation, order, line, pickup.SourceContainerId,
                _handsContainerId, bin, pickupStage, pickup.AppliedRevision);
            var registration = new CustomPcBuildKitRegistration(held, pickup);
            _registrationsByOperation.Add(operation, registration);
            _registrationsByOrderAndComponent.Add(component, registration);
            Revision++;
            if (placement == null)
                return handoff == null;

            var placed = new CustomPcBuildKitReceipt(operation, order, line, held.SourceContainerId,
                _handsContainerId, bin, placedStage, placement.AppliedRevision);
            if (!registration.TryPublishPlacement(placed, placement))
                return false;
            Revision++;
            if (handoff == null)
                return true;

            var handoffOperation = StableId<CustomPcBuildKitAssemblyOperationIdScope>.Parse(handoff.OperationId.Value);
            var released = new CustomPcBuildKitAssemblyHandoffReceipt(handoffOperation, order, line, placed,
                bin, _handsContainerId, handoff.WorkbenchContainerId, handoff.AppliedRevision);
            if (!registration.TryPublishAssemblyHandoff(released, handoff))
                return false;
            _assemblyHandoffsByOperation.Add(handoffOperation, registration);
            Revision++;
            return true;
        }
    }
}
