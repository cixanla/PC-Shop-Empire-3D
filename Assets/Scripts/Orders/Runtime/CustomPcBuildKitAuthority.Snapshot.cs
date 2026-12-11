using System.Collections.Generic;
using PCShopEmpire3D.Core.Primitives;

namespace PCShopEmpire3D.Orders
{
    public sealed partial class CustomPcBuildKitAuthority
    {
        public const int SnapshotVersion = 1;

        private enum SnapshotStep { Pickup = 1, Placement = 2, AssemblyHandoff = 3 }

        private static readonly Failure InvalidSnapshot =
            Failure.FromCode("orders.custom-pc-build-kit-snapshot-invalid");
        private static readonly Failure OversizedSnapshot =
            Failure.FromCode("orders.custom-pc-build-kit-snapshot-too-large");

        /// <summary>
        /// Captures the published kit history of one workbench in Inventory commit order.
        /// Order and line IDs refer to the work-order section. Inventory owns item custody.
        /// A placement shares its pickup operation ID and a handoff has its own operation ID.
        /// </summary>
        public OperationResult<byte[]> CaptureSnapshot()
        {
            if (Revision > 50000 || ActiveKitCount > 50000)
                return OperationResult<byte[]>.Fail(OversizedSnapshot);
            if (Revision < 0 || ValidateInvariants().IsFailure)
                return OperationResult<byte[]>.Fail(InvalidSnapshot);

            var steps = new List<(long Revision, SnapshotStep Kind, CustomPcBuildKitReceipt Receipt,
                CustomPcBuildKitAssemblyHandoffReceipt Handoff)>();
            foreach (var registration in _registrationsByOperation.Values)
            {
                // An Inventory-first handoff must finish publishing before this section can be saved.
                if (!_inventory.HasMatchingKitPublication(registration.InventoryPickupReceipt,
                        registration.InventoryPlacementReceipt, registration.InventoryAssemblyHandoffReceipt))
                    return OperationResult<byte[]>.Fail(InvalidSnapshot);
                var pickup = registration.PickupReceipt;
                var placement = registration.PlacementReceipt;
                var handoff = registration.AssemblyHandoffReceipt;
                steps.Add((pickup.InventoryAppliedRevision, SnapshotStep.Pickup, pickup, null));
                if (placement != null)
                {
                    if (placement.InventoryAppliedRevision <= pickup.InventoryAppliedRevision)
                        return OperationResult<byte[]>.Fail(InvalidSnapshot);
                    steps.Add((placement.InventoryAppliedRevision, SnapshotStep.Placement, placement, null));
                }

                if (handoff != null)
                {
                    if (placement == null || handoff.InventoryAppliedRevision <= placement.InventoryAppliedRevision)
                        return OperationResult<byte[]>.Fail(InvalidSnapshot);
                    steps.Add((handoff.InventoryAppliedRevision, SnapshotStep.AssemblyHandoff, placement, handoff));
                }
            }

            if (steps.Count != Revision)
                return OperationResult<byte[]>.Fail(InvalidSnapshot);

            steps.Sort((left, right) => left.Revision.CompareTo(right.Revision));
            try
            {
                using (var writer = new SnapshotSectionWriter())
                {
                    writer.Int(SnapshotVersion);
                    writer.Long(Revision);
                    writer.Id(_workOrders.WorkbenchContainerId);
                    writer.Int(steps.Count);

                    long previousRevision = 0;
                    foreach (var step in steps)
                    {
                        if (step.Revision <= previousRevision)
                            return OperationResult<byte[]>.Fail(InvalidSnapshot);
                        previousRevision = step.Revision;

                        writer.Int((int)step.Kind);
                        writer.Long(step.Revision);
                        writer.Id(step.Receipt.OperationId);
                        writer.Id(step.Receipt.BuildOrder.Id);
                        writer.Id(step.Receipt.Line.LineId);
                        writer.Id(step.Receipt.SourceContainerId);
                        writer.Id(step.Receipt.HandsContainerId);
                        writer.Id(step.Receipt.BuildKitContainerId);
                        writer.Int((int)step.Receipt.Stage);
                        if (step.Handoff != null)
                        {
                            writer.Id(step.Handoff.OperationId);
                            writer.Id(step.Handoff.WorkbenchContainerId);
                        }
                    }

                    return OperationResult<byte[]>.Success(writer.Finish());
                }
            }
            catch (SnapshotSectionLimitException)
            {
                return OperationResult<byte[]>.Fail(OversizedSnapshot);
            }
        }
    }
}
