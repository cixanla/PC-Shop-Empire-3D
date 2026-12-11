using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Core.Time;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Retail;

using BenchId = PCShopEmpire3D.Core.Primitives.StableId<PCShopEmpire3D.Inventory.ContainerIdScope>;
using RestoredBenches = System.Collections.Generic.IReadOnlyDictionary<PCShopEmpire3D.Core.Primitives.StableId<PCShopEmpire3D.Inventory.ContainerIdScope>, PCShopEmpire3D.Orders.CustomPcWorkOrderAuthorityCreation>;

namespace PCShopEmpire3D.Orders
{
    public sealed partial class CustomPcWorkOrderAuthority
    {
        private const int MaximumBenchSections = 64;
        private const long MaximumTotalBytes = 16L * 1024 * 1024;

        // Publish the capability for every saved bench together, after validating all sections.
        internal static OperationResult<RestoredBenches> RestoreSnapshots(CustomPcQuoteAuthority quotes,
            IReadOnlyList<byte[]> sections)
        {
            if (quotes == null || sections == null || !quotes.Inventory.IsSnapshotCandidate ||
                sections.Count == 0 || sections.Count > MaximumBenchSections)
                return OperationResult<RestoredBenches>.Fail(InvalidSnapshot);

            var candidates = new Dictionary<BenchId, CustomPcWorkOrderAuthorityCreation>();
            var publishers = new Dictionary<BenchId, object>();
            var orderIds = new HashSet<StableId<InventorySerializedReservationWorkOrderIdScope>>();
            long totalBytes = 0;
            try
            {
                foreach (var payload in sections)
                {
                    if (payload == null || payload.Length > SnapshotSectionWriter.MaximumBytes ||
                        (totalBytes += payload.Length) > MaximumTotalBytes)
                        throw new InvalidDataException();
                    using (var reader = new SnapshotSectionReader((byte[])payload.Clone()))
                    {
                        var bench = ReadSavedBench(quotes, reader, orderIds);
                        reader.Finish();
                        if (bench.ValidateRecords(requireRegisteredPublisher: false).IsFailure)
                            throw new InvalidDataException();
                        candidates.Add(bench.WorkbenchContainerId, new CustomPcWorkOrderAuthorityCreation(bench, bench._issueAccess));
                        publishers.Add(bench.WorkbenchContainerId, bench);
                    }
                }
            }
            catch (IOException) { return OperationResult<RestoredBenches>.Fail(InvalidSnapshot); }
            catch (InvalidDataException) { return OperationResult<RestoredBenches>.Fail(InvalidSnapshot); }
            catch (ArgumentException) { return OperationResult<RestoredBenches>.Fail(InvalidSnapshot); }

            if (!quotes.Inventory.HasPublishedSnapshotAllocations(orderIds) || !quotes.TryBindRestoredWorkOrderPublishers(publishers))
                return OperationResult<RestoredBenches>.Fail(InvalidSnapshot);
            return OperationResult<RestoredBenches>.Success(new ReadOnlyDictionary<BenchId, CustomPcWorkOrderAuthorityCreation>(candidates));
        }

        private static CustomPcWorkOrderAuthority ReadSavedBench(CustomPcQuoteAuthority quotes,
            SnapshotSectionReader reader, HashSet<StableId<InventorySerializedReservationWorkOrderIdScope>> orderIds)
        {
            if (reader.Int() != SnapshotVersion) throw new InvalidDataException();
            long revision = reader.Long();
            var id = reader.Id<ContainerIdScope>();
            int count = reader.Count();
            if (revision != count || !quotes.Inventory.TryGetContainer(id, out var container) ||
                container.Kind != InventoryContainerKind.Workbench)
                throw new InvalidDataException();

            var bench = new CustomPcWorkOrderAuthority(quotes, id);
            for (int index = 0; index < count; index++)
            {
                var order = reader.Id<CustomPcBuildOrderIdScope>();
                var ticket = reader.Id<CustomPcWorkTicketIdScope>();
                var operation = reader.Id<CustomPcWorkOrderOperationIdScope>();
                if (!quotes.TryGetQuote(reader.Id<CustomPcQuoteIdScope>(), out var quote) ||
                    reader.Text() != quote.Request.Id.Value || reader.Text() != quote.Request.CustomerBinding.Id.Value ||
                    reader.Text() != quote.InventoryClaimId.Value)
                    throw new InvalidDataException();

                var issuedAt = SimulationTimestamp.Create(reader.Long(), reader.Long());
                long allocationRevision = reader.Long();
                if (reader.Int() != (int)CustomPcBuildOrderStatus.ReservationSetAllocated ||
                    reader.Int() != (int)CustomPcWorkTicketStatus.PostedAtWorkbenchStation ||
                    reader.Count() != quote.Lines.Count)
                    throw new InvalidDataException();
                foreach (var line in quote.Lines)
                {
                    if (reader.Text() != line.LineId.Value || reader.Text() != line.ProductId.Value ||
                        reader.Text() != line.ItemId.Value || reader.Text() != line.ReservationId.Value ||
                        reader.Int() != (int)line.ComponentKind || reader.Int() != (int)line.PowerCableType ||
                        reader.Text() != line.UnitCost.CurrencyCode || reader.Long() != line.UnitCost.MinorUnits ||
                        reader.Text() != line.UnitPrice.Currency.Value || reader.Long() != line.UnitPrice.MinorUnits)
                        throw new InvalidDataException();
                }
                bench.RestoreIssue(order, ticket, operation, quote, issuedAt, allocationRevision, orderIds);
            }
            return bench;
        }

        private void RestoreIssue(StableId<CustomPcBuildOrderIdScope> orderId, StableId<CustomPcWorkTicketIdScope> ticketId,
            StableId<CustomPcWorkOrderOperationIdScope> operationId, CustomPcQuoteRecord quote,
            SimulationTimestamp issuedAt, long allocationRevision, HashSet<StableId<InventorySerializedReservationWorkOrderIdScope>> orderIds)
        {
            if (!ValidateIssueInput(orderId, ticketId, operationId, quote, issuedAt).IsNone ||
                !_inventory.TryResolveSnapshotAllocation(ToInventoryWorkOrderId(orderId), out var allocation) ||
                allocation.AppliedRevision != allocationRevision || allocation.OperationId != ToInventoryOperationId(operationId) ||
                allocation.WorkTicketId != ToInventoryWorkTicketId(ticketId) || allocation.WorkbenchContainerId != _workbenchContainerId ||
                !_quotes.TryGetOwnedReservationSetHistory(quote, out var reservations) ||
                !ReferenceEquals(reservations, allocation.ReservationSetAccess) || !orderIds.Add(allocation.WorkOrderId))
                throw new InvalidDataException();

            if (_latestIssuesByWorkbench.TryGetValue(_workbenchContainerId, out var previous) &&
                (previous.BuildOrder.InventoryAllocationRevision >= allocationRevision ||
                 !_inventory.TryGetWorkOrderConsumption(_allocationsByOrder[previous.BuildOrder.Id], out var consumed) ||
                 consumed.AppliedRevision >= allocationRevision))
                throw new InvalidDataException();

            RecordIssue(orderId, ticketId, operationId, quote, issuedAt, allocation);
        }
    }
}
