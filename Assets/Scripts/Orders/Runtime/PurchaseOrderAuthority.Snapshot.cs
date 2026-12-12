using System;
using System.IO;
using System.Linq;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Core.Time;
using PCShopEmpire3D.Inventory;

namespace PCShopEmpire3D.Orders
{
    public sealed partial class PurchaseOrderAuthority
    {
        public const int SnapshotVersion = 1;
        private static readonly Failure InvalidSnapshot = Failure.FromCode("orders.purchase.snapshot-invalid");

        public OperationResult<byte[]> CaptureSnapshot()
        {
            if (ValidateInvariants().IsFailure)
                return OperationResult<byte[]>.Fail(OrderFailures.InvariantViolation);

            try
            {
                using var w = new SnapshotSectionWriter();
                void CountRows(int count)
                {
                    if (count > 50000) throw new SnapshotSectionLimitException();
                    w.Int(count);
                }
                void Time(SimulationTimestamp time) { w.Long(time.Tick); w.Long(time.ElapsedMilliseconds); }

                w.Int(SnapshotVersion);
                w.Long(Revision);
                CountRows(Count);
                foreach (var order in GetOrders())
                {
                    w.Id(order.Id);
                    w.Id(order.SupplierId);
                    w.Int((int)order.Status);
                    Time(order.PlacedAt);
                    CountRows(order.Lines.Count);
                    foreach (var line in order.Lines)
                    {
                        w.Id(line.ProductId);
                        w.Int(line.Quantity);
                        w.Text(line.UnitCost.CurrencyCode);
                        w.Long(line.UnitCost.MinorUnits);
                    }
                    if (order.Status == PurchaseOrderStatus.Placed) continue;
                    w.Id(order.DeliveryId);
                    Time(order.ConfirmedAt);
                    Time(order.EtaStart);
                    Time(order.EtaEnd);
                    if (order.Status == PurchaseOrderStatus.Confirmed) continue;
                    Time(order.DispatchedAt);
                    if (order.Status == PurchaseOrderStatus.InTransit) continue;
                    Time(order.ArrivedAt);
                    // ValidateManifest guarantees the delivery ID and costs match the order.
                    var intake = order.Manifest.Intake;
                    CountRows(intake.SerializedItems.Count);
                    foreach (var item in intake.SerializedItems)
                    {
                        w.Id(item.ItemId);
                        w.Id(item.ProductId);
                        w.Int((int)item.Condition);
                    }
                    CountRows(intake.Batches.Count);
                    foreach (var batch in intake.Batches)
                    {
                        w.Id(batch.BatchId);
                        w.Id(batch.ProductId);
                        w.Int((int)batch.Condition);
                        w.Int(batch.Quantity);
                    }
                    if (order.Status == PurchaseOrderStatus.Arrived) continue;
                    w.Id(order.ReceivingContainerId);
                    Time(order.AcceptedAt);
                }
                return OperationResult<byte[]>.Success(w.Finish());
            }
            catch (SnapshotSectionLimitException) { return OperationResult<byte[]>.Fail(InvalidSnapshot); }
        }

        public static OperationResult<PurchaseOrderAuthority> RestoreSnapshot(
            ProductCatalog catalog, InventoryAuthority inventory, byte[] payload)
        {
            var invalid = OperationResult<PurchaseOrderAuthority>.Fail(InvalidSnapshot);
            if (catalog == null || inventory == null || !inventory.IsSnapshotCandidate ||
                !inventory.UsesCatalog(catalog) || payload == null || payload.Length > SnapshotSectionWriter.MaximumBytes)
                return invalid;

            try
            {
                var bytes = (byte[])payload.Clone();
                using var r = new SnapshotSectionReader(bytes);
                if (r.Int() != SnapshotVersion) return invalid;
                long revision = r.Long();
                int count = r.Count();
                var candidate = new PurchaseOrderAuthority(catalog);
                for (int i = 0; i < count; i++)
                    if (!candidate.ReadOrder(r, inventory)) return invalid;
                r.Finish();
                if (candidate.Revision != revision) return invalid;
                var canonical = candidate.CaptureSnapshot();
                return canonical.IsSuccess && canonical.Value.SequenceEqual(bytes)
                    ? OperationResult<PurchaseOrderAuthority>.Success(candidate) : invalid;
            }
            catch (InvalidDataException) { return invalid; }
            catch (IOException) { return invalid; }
            catch (ArgumentException) { return invalid; }
        }

        private bool ReadOrder(SnapshotSectionReader r, InventoryAuthority inventory)
        {
            SimulationTimestamp Time() => SimulationTimestamp.Create(r.Long(), r.Long());
            var id = r.Id<PurchaseOrderIdScope>();
            var supplier = r.Id<SupplierIdScope>();
            var status = (PurchaseOrderStatus)r.Int();
            if (!IsValidStatus(status)) return false;
            var placed = Time();
            var lines = new PurchaseOrderLine[r.Count()];
            for (int i = 0; i < lines.Length; i++)
            {
                var product = r.Id<ProductDefinitionIdScope>();
                int quantity = r.Int();
                if (!InventoryUnitCost.Create(r.Text(), r.Long()).TryGetValue(out var cost) ||
                    !PurchaseOrderLine.Create(product, quantity, cost).TryGetValue(out lines[i])) return false;
            }
            if (PlaceOrder(id, supplier, lines, placed).IsFailure) return false;
            if (status == PurchaseOrderStatus.Placed) return true;
            var delivery = r.Id<DeliveryIdScope>();
            if (ConfirmOrder(id, delivery, Time(), Time(), Time()).IsFailure) return false;
            if (status == PurchaseOrderStatus.Confirmed) return true;
            if (DispatchOrder(id, Time()).IsFailure) return false;
            if (status == PurchaseOrderStatus.InTransit) return true;

            var arrived = Time();
            var costs = lines.ToDictionary(line => line.ProductId, line => line.UnitCost);
            var items = new InventorySerializedIntake[r.Count()];
            for (int i = 0; i < items.Length; i++)
            {
                var item = r.Id<ItemInstanceIdScope>();
                var product = r.Id<ProductDefinitionIdScope>();
                if (!costs.TryGetValue(product, out var cost) ||
                    !InventorySerializedIntake.Create(item, product, (InventoryCondition)r.Int(), cost)
                        .TryGetValue(out items[i])) return false;
            }
            var batches = new InventoryBatchIntake[r.Count()];
            for (int i = 0; i < batches.Length; i++)
            {
                var batch = r.Id<BatchIdScope>();
                var product = r.Id<ProductDefinitionIdScope>();
                if (!costs.TryGetValue(product, out var cost) ||
                    !InventoryBatchIntake.Create(batch, product, (InventoryCondition)r.Int(), r.Int(), cost)
                        .TryGetValue(out batches[i])) return false;
            }
            if (!InventoryIntake.Create(items, batches).TryGetValue(out var intake) ||
                !DeliveryManifest.Create(delivery, intake).TryGetValue(out var manifest) ||
                RegisterArrival(id, manifest, arrived).IsFailure) return false;
            if (status == PurchaseOrderStatus.Arrived) return true;

            // Stock may have moved or been consumed. Never replay ReceiveIntake on load.
            var receiving = r.Id<ContainerIdScope>();
            var accepted = Time();
            if (!accepted.IsAtOrAfter(arrived) || !inventory.TryGetContainer(receiving, out var container) ||
                container.Kind != InventoryContainerKind.Receiving || intake.UnitQuantity > container.UnitCapacity)
                return false;
            RecordAcceptance(_orders[id], receiving, accepted);
            return true;
        }
    }
}
