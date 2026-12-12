using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;

namespace PCShopEmpire3D.Assembly
{
    public sealed partial class AssemblyBuildAuthority
    {
        private const int MotherboardHistoryVersion = 1;

        public OperationResult<byte[]> CaptureMotherboardHistory()
        {
            var validation = ValidateInvariants();
            if (validation.IsFailure)
                return OperationResult<byte[]>.Fail(validation.Error);
            if (IsTerminalClosed || _isElectricallyEnergized || ReceiptCount > 50000 ||
                _atx24PowerCableReceipts.Count != 0 || _eps12vPowerCableReceipts.Count != 0 ||
                _pcieGpuPowerCableReceipts.Count != 0)
                return OperationResult<byte[]>.Fail(AssemblyFailures.InvariantViolation);

            try
            {
                using (var writer = new SnapshotSectionWriter())
                {
                    writer.Int(MotherboardHistoryVersion);
                    writer.Id(BuildId);
                    writer.Int(ReceiptCount);
                    foreach (var receipt in GetReceipts())
                    {
                        if (receipt.OperationKind < AssemblyOperationKind.AttachMotherboard ||
                            receipt.OperationKind > AssemblyOperationKind.UnsecureMotherboardFastener)
                            return OperationResult<byte[]>.Fail(AssemblyFailures.InvariantViolation);
                        writer.Id(receipt.OperationId);
                        writer.Int((int)receipt.OperationKind);
                        writer.Id(receipt.ItemId);
                        writer.Id(receipt.ProductId);
                        writer.Id(receipt.SourceAttachOperationId);
                        writer.Id(receipt.SourceSecureOperationId);
                        writer.Long(receipt.InventoryRevision);
                    }
                    return OperationResult<byte[]>.Success(writer.Finish());
                }
            }
            catch (SnapshotSectionLimitException) { return OperationResult<byte[]>.Fail(AssemblyFailures.InvariantViolation); }
        }

        // This instance supplies the trusted chassis layout. Its inventory and current
        // mechanical state are never transplanted into the loaded session.
        public OperationResult<AssemblyBuildAuthority> RestoreMotherboardSnapshot(
            InventoryAuthority inventory, byte[] snapshot, byte[] history)
        {
            if (inventory == null || !inventory.IsSnapshotCandidate || ReferenceEquals(inventory, _inventory) ||
                !inventory.UsesCatalog(_componentCatalog.OwnerCatalog) || snapshot == null ||
                snapshot.Length > SnapshotSectionWriter.MaximumBytes || history?.Length > SnapshotSectionWriter.MaximumBytes)
                return InvalidMotherboardSave();

            if (!_inventory.TryGetContainer(HandsContainerId, out var expectedHands) ||
                !inventory.TryGetContainer(HandsContainerId, out var hands) || hands.UnitCapacity != expectedHands.UnitCapacity)
                return InvalidMotherboardSave();

            var mounts = new Dictionary<StableId<ContainerIdScope>, InventorySerializedTransferAccess>();
            var ids = new[] { WorkbenchContainerId, ProcessorSocketContainerId, MemorySlotContainerId,
                StorageSlotContainerId, ProcessorCoolerSlotContainerId, GraphicsCardSlotContainerId,
                PowerSupplyBayContainerId, Atx24PowerCableRouteContainerId, Eps12vPowerCableRouteContainerId,
                PcieGpuPowerCableRouteContainerId };
            foreach (var id in ids)
            {
                if (id.IsEmpty) continue;
                if (mounts.ContainsKey(id) || !_inventory.TryGetContainer(id, out var expectedMount) ||
                    !inventory.TryGetContainer(id, out var mount) || mount.UnitCapacity != expectedMount.UnitCapacity ||
                    !inventory.TryResolveSnapshotTransferAccess(id, out var access))
                    return InvalidMotherboardSave();
                mounts.Add(id, access);
            }

            InventorySerializedTransferAccess Access(StableId<ContainerIdScope> id) => id.IsEmpty ? null : mounts[id];
            var candidate = new AssemblyBuildAuthority(_componentCatalog, inventory, BuildId, ChassisId,
                MotherboardSlotId, MotherboardFastenerId, HandsContainerId, WorkbenchContainerId,
                SupportedMotherboardFormFactor, Access(WorkbenchContainerId), ProcessorSlotId, ProcessorRetentionId,
                ProcessorSocketContainerId, SupportedCpuSocketFamily, Access(ProcessorSocketContainerId),
                _memorySlotDefinition, Access(MemorySlotContainerId), _storageSlotDefinition, Access(StorageSlotContainerId),
                _processorCoolerSlotDefinition, Access(ProcessorCoolerSlotContainerId),
                _graphicsCardSlotDefinition, Access(GraphicsCardSlotContainerId),
                _powerSupplyBayDefinition, Access(PowerSupplyBayContainerId),
                _atx24PowerCableDefinition, Access(Atx24PowerCableRouteContainerId),
                _eps12vPowerCableDefinition, Access(Eps12vPowerCableRouteContainerId),
                _pcieGpuPowerCableDefinition, Access(PcieGpuPowerCableRouteContainerId));

            if (history != null)
            {
                try
                {
                    using (var reader = new SnapshotSectionReader(history))
                    {
                        if (reader.Int() != MotherboardHistoryVersion || reader.Id<PcBuildIdScope>() != BuildId)
                            return InvalidMotherboardSave();
                        int count = reader.Count();
                        for (int i = 0; i < count; i++)
                            if (!candidate.ReadMotherboardReceipt(reader)) return InvalidMotherboardSave();
                        reader.Finish();
                    }
                }
                catch (IOException) { return InvalidMotherboardSave(); }
                catch (InvalidDataException) { return InvalidMotherboardSave(); }
                catch (ArgumentException) { return InvalidMotherboardSave(); }
            }

            var projection = candidate.CaptureMotherboardSnapshot();
            if (projection.IsFailure || !projection.Value.SequenceEqual(snapshot) ||
                !candidate.HasMatchingMotherboardTransfers())
                return InvalidMotherboardSave();
            foreach (var id in mounts.Keys)
            {
                int expected = id == WorkbenchContainerId && !candidate._motherboardItemId.IsEmpty ? 1 : 0;
                var quantity = inventory.GetContainerQuantity(id);
                if (quantity.IsFailure || quantity.Value != expected) return InvalidMotherboardSave();
            }
            if (!inventory.TryBindSnapshotAssembly(mounts.Keys)) return InvalidMotherboardSave();
            return OperationResult<AssemblyBuildAuthority>.Success(candidate);
        }

        private bool ReadMotherboardReceipt(SnapshotSectionReader reader)
        {
            var operation = reader.Id<AssemblyOperationIdScope>();
            var kind = (AssemblyOperationKind)reader.Int();
            var item = reader.Id<ItemInstanceIdScope>();
            var product = reader.Id<ProductDefinitionIdScope>();
            var attach = reader.Id<AssemblyOperationIdScope>();
            var secure = reader.Id<AssemblyOperationIdScope>();
            long inventoryRevision = reader.Long();
            if (operation.IsEmpty || _receipts.ContainsKey(operation) ||
                !_inventory.TryGetSerializedItem(item, out var physical) || physical.ProductId != product ||
                !_componentCatalog.TryGet(product, out var specification) ||
                !AssemblyCompatibilityEvaluator.EvaluateMotherboardSeat(specification, SupportedMotherboardFormFactor).IsCompatible)
                return false;

            var previous = _motherboardSeatState;
            StableId<ContainerIdScope> source = default, target = default;
            switch (kind)
            {
                case AssemblyOperationKind.AttachMotherboard:
                    source = HandsContainerId;
                    target = WorkbenchContainerId;
                    _motherboardSeatState = AssemblySeatState.SeatedUnsecured;
                    _motherboardItemId = item;
                    _motherboardProductId = product;
                    _installedByOperationId = operation;
                    break;
                case AssemblyOperationKind.DetachMotherboard:
                    source = WorkbenchContainerId;
                    target = HandsContainerId;
                    _motherboardSeatState = AssemblySeatState.Empty;
                    _motherboardItemId = default;
                    _motherboardProductId = default;
                    _installedByOperationId = default;
                    break;
                case AssemblyOperationKind.SecureMotherboardFastener:
                    _motherboardSeatState = AssemblySeatState.SeatedSecured;
                    _securedByOperationId = operation;
                    break;
                case AssemblyOperationKind.UnsecureMotherboardFastener:
                    _motherboardSeatState = AssemblySeatState.SeatedUnsecured;
                    _securedByOperationId = default;
                    break;
                default:
                    return false;
            }

            var receipt = new AssemblyOperationReceipt(operation, kind, BuildId, ChassisId, MotherboardSlotId,
                item, product, source, target, attach, secure, source.IsEmpty ? MotherboardFastenerId : default,
                source.IsEmpty ? 0 : -1, Revision, previous, _motherboardSeatState, Revision + 1, inventoryRevision,
                _processorSocketState, _memorySlotState, _storageSlotState, _processorCoolerSlotState, _processorCoolerTimState);
            _receipts.Add(operation, receipt);
            Revision++;
            return true;
        }

        private bool HasMatchingMotherboardTransfers()
        {
            // Assembly chronology was checked by CaptureMotherboardSnapshot. Stock also
            // has an independent transfer journal from the moment a reserved board is handed over.
            var moves = _receipts.Values.Where(r => !r.SourceContainerId.IsEmpty).ToDictionary(r => r.InventoryRevision);
            var reservedSince = _inventory.GetLiveManagedReservationRevisions();
            foreach (var kit in _inventory.LiveMotherboardKitRegistrations())
            {
                var pickup = kit.PickupReceipt;
                if (kit.AssemblyHandoffReceipt?.WorkbenchContainerId != WorkbenchContainerId) continue;
                foreach (var transfer in kit.AssemblyTransferReceipts)
                {
                    if (!moves.TryGetValue(transfer.AppliedRevision, out var move) || move.ItemId != pickup.ItemId ||
                        move.ProductId != pickup.ProductId || move.SourceContainerId != transfer.SourceContainerId ||
                        move.TargetContainerId != transfer.TargetContainerId) return false;
                    moves.Remove(transfer.AppliedRevision);
                }
            }
            return moves.Values.All(move => !reservedSince.TryGetValue(move.ItemId, out long reservationRevision) ||
                move.InventoryRevision < reservationRevision);
        }

        private static OperationResult<AssemblyBuildAuthority> InvalidMotherboardSave() =>
            OperationResult<AssemblyBuildAuthority>.Fail(AssemblyFailures.InvariantViolation);
    }
}
