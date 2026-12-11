using System.Linq;
using PCShopEmpire3D.Core.Primitives;

namespace PCShopEmpire3D.Orders
{
    public sealed partial class CustomPcWorkOrderAuthority
    {
        public const int SnapshotVersion = 1;

        private static readonly Failure InvalidSnapshot =
            Failure.FromCode("orders.custom-pc-work-order-snapshot-invalid");
        private static readonly Failure OversizedSnapshot =
            Failure.FromCode("orders.custom-pc-work-order-snapshot-too-large");

        /// <summary>
        /// Captures a single workbench's issued orders, tickets and operation identities.
        /// Rows follow Inventory allocation revision, which records their publication order
        /// even when the caller supplies timestamps or identifiers out of that order.
        /// </summary>
        public OperationResult<byte[]> CaptureSnapshot()
        {
            if (WorkOrderCount > 50000)
            {
                return OperationResult<byte[]>.Fail(OversizedSnapshot);
            }

            if (Revision != WorkOrderCount || ValidateInvariants().IsFailure)
            {
                return OperationResult<byte[]>.Fail(InvalidSnapshot);
            }

            try
            {
                using (var writer = new SnapshotSectionWriter())
                {
                    writer.Int(SnapshotVersion);
                    writer.Long(Revision);
                    writer.Id(WorkbenchContainerId);
                    writer.Int(WorkOrderCount);

                    long previousAllocationRevision = 0;
                    CustomPcWorkOrderIssueResult last = null;
                    foreach (var issue in _issuesByOrder.Values.OrderBy(
                        entry => entry.BuildOrder.InventoryAllocationRevision))
                    {
                        var order = issue.BuildOrder;
                        var allocation = _allocationsByOrder[order.Id];
                        if (allocation.AppliedRevision <= previousAllocationRevision ||
                            allocation.WorkOrderId != ToInventoryWorkOrderId(order.Id) ||
                            allocation.WorkTicketId != ToInventoryWorkTicketId(issue.WorkTicket.Id) ||
                            allocation.OperationId != ToInventoryOperationId(order.OperationId) ||
                            allocation.ClaimId != order.InventoryClaimId ||
                            allocation.WorkbenchContainerId != WorkbenchContainerId)
                        {
                            return OperationResult<byte[]>.Fail(InvalidSnapshot);
                        }

                        WriteIssue(writer, issue);
                        previousAllocationRevision = allocation.AppliedRevision;
                        last = issue;
                    }

                    if (last != null && !ReferenceEquals(last, _latestIssuesByWorkbench[WorkbenchContainerId]))
                    {
                        return OperationResult<byte[]>.Fail(InvalidSnapshot);
                    }

                    return OperationResult<byte[]>.Success(writer.Finish());
                }
            }
            catch (SnapshotSectionLimitException)
            {
                return OperationResult<byte[]>.Fail(OversizedSnapshot);
            }
        }

        private static void WriteIssue(SnapshotSectionWriter writer, CustomPcWorkOrderIssueResult issue)
        {
            var order = issue.BuildOrder;
            writer.Id(order.Id);
            writer.Id(issue.WorkTicket.Id);
            writer.Id(order.OperationId);
            writer.Id(order.SourceQuoteId);
            writer.Id(order.SourceRequestId);
            writer.Id(order.CustomerBindingId);
            writer.Id(order.InventoryClaimId);
            writer.Long(order.IssuedAt.Tick);
            writer.Long(order.IssuedAt.ElapsedMilliseconds);
            writer.Long(order.InventoryAllocationRevision);
            writer.Int((int)order.Status);
            writer.Int((int)issue.WorkTicket.Status);
            writer.Int(order.Lines.Count);

            foreach (var line in order.Lines)
            {
                writer.Id(line.LineId);
                writer.Id(line.ProductId);
                writer.Id(line.ItemId);
                writer.Id(line.ReservationId);
                writer.Int((int)line.ComponentKind);
                writer.Int((int)line.PowerCableType);
                writer.Text(line.UnitCost.CurrencyCode);
                writer.Long(line.UnitCost.MinorUnits);
                writer.Text(line.UnitPrice.Currency.Value);
                writer.Long(line.UnitPrice.MinorUnits);
            }
        }
    }
}
