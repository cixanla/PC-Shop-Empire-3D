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

        // Used by the pause menu without serializing or sorting the complete receipt journal.
        public bool HasOnlyMotherboardOperations() =>
            HasOperationsThrough(AssemblyOperationKind.UnsecureMotherboardFastener);

        public bool HasOnlyMotherboardProcessorAndMemoryOperations() =>
            HasOperationsThrough(AssemblyOperationKind.OpenMemoryRetention);

        public bool HasOnlyOperationsThroughStorage() =>
            HasOperationsThrough(AssemblyOperationKind.UnsecureStorageDevice);

        private bool HasOperationsThrough(AssemblyOperationKind lastSupported)
        {
            foreach (var receipt in _receipts.Values)
                if (receipt.OperationKind < AssemblyOperationKind.AttachMotherboard ||
                    receipt.OperationKind > lastSupported)
                    return false;
            return _atx24PowerCableReceipts.Count == 0 && _eps12vPowerCableReceipts.Count == 0 &&
                   _pcieGpuPowerCableReceipts.Count == 0;
        }

        public OperationResult<byte[]> CaptureMotherboardHistory() => CaptureAssemblyHistory(MotherboardHistoryVersion);

        private OperationResult<byte[]> CaptureAssemblyHistory(int version)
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
                    writer.Int(version);
                    writer.Id(BuildId);
                    writer.Int(ReceiptCount);
                    var lastSupportedKind = version == ProcessorCoolerHistoryVersion ? AssemblyOperationKind.UnretainProcessorCooler :
                        version == StorageHistoryVersion ? AssemblyOperationKind.UnsecureStorageDevice :
                        version == MemoryHistoryVersion ? AssemblyOperationKind.OpenMemoryRetention :
                        version == ProcessorHistoryVersion ? AssemblyOperationKind.OpenProcessorRetention :
                        AssemblyOperationKind.UnsecureMotherboardFastener;
                    foreach (var receipt in GetReceipts())
                    {
                        if (receipt.OperationKind < AssemblyOperationKind.AttachMotherboard ||
                            receipt.OperationKind > lastSupportedKind)
                            return OperationResult<byte[]>.Fail(AssemblyFailures.InvariantViolation);
                        writer.Id(receipt.OperationId);
                        writer.Int((int)receipt.OperationKind);
                        writer.Id(receipt.ItemId);
                        writer.Id(receipt.ProductId);
                        writer.Id(receipt.SourceAttachOperationId);
                        writer.Id(receipt.SourceSecureOperationId);
                        writer.Long(receipt.InventoryRevision);
                        if (IsProcessorCoolerOperation(receipt.OperationKind))
                        {
                            writer.Id(receipt.SourceProcessorSeatOperationId);
                            writer.Id(receipt.SourceProcessorRetentionOperationId);
                            writer.Id(receipt.SourceProcessorCoolerSeatOperationId);
                            writer.Id(receipt.SourceProcessorCoolerRetentionOperationId);
                            writer.Int((int)receipt.ProcessorCoolerMountOrientation);
                            writer.Int((int)receipt.PreviousProcessorCoolerTimState);
                            writer.Int((int)receipt.ResultingProcessorCoolerTimState);
                        }
                        else if (IsStorageOperation(receipt.OperationKind))
                        {
                            writer.Id(receipt.SourceStorageSeatOperationId);
                            writer.Id(receipt.SourceStorageRetentionOperationId);
                            writer.Int((int)receipt.M2KeyOrientation);
                        }
                        else if (IsMemoryOperation(receipt.OperationKind))
                        {
                            writer.Id(receipt.SourceMemorySeatOperationId);
                            writer.Id(receipt.SourceMemoryRetentionOperationId);
                            writer.Int((int)receipt.DimmKeyOrientation);
                        }
                        else if (IsProcessorOperation(receipt.OperationKind))
                        {
                            writer.Id(receipt.SourceProcessorSeatOperationId);
                            writer.Id(receipt.SourceProcessorRetentionOperationId);
                        }
                    }
                    return OperationResult<byte[]>.Success(writer.Finish());
                }
            }
            catch (SnapshotSectionLimitException) { return OperationResult<byte[]>.Fail(AssemblyFailures.InvariantViolation); }
        }

        // This instance supplies the trusted chassis layout. Its inventory and current
        // mechanical state are never transplanted into the loaded session.
        public OperationResult<AssemblyBuildAuthority> RestoreMotherboardSnapshot(
            InventoryAuthority inventory, byte[] snapshot, byte[] history) =>
            RestoreAssemblySnapshot(inventory, snapshot, null, history);

        private OperationResult<AssemblyBuildAuthority> RestoreAssemblySnapshot(
            InventoryAuthority inventory, byte[] snapshot, byte[] processorSnapshot, byte[] history,
            byte[] memorySnapshot = null, byte[] storageSnapshot = null, byte[] coolerSnapshot = null)
        {
            if (inventory == null || !inventory.IsSnapshotCandidate || ReferenceEquals(inventory, _inventory) ||
                !inventory.UsesCatalog(_componentCatalog.OwnerCatalog) || snapshot == null ||
                snapshot.Length > SnapshotSectionWriter.MaximumBytes || processorSnapshot?.Length > SnapshotSectionWriter.MaximumBytes ||
                memorySnapshot?.Length > SnapshotSectionWriter.MaximumBytes || storageSnapshot?.Length > SnapshotSectionWriter.MaximumBytes ||
                coolerSnapshot?.Length > SnapshotSectionWriter.MaximumBytes || history?.Length > SnapshotSectionWriter.MaximumBytes)
                return InvalidAssemblySave();

            if (!_inventory.TryGetContainer(HandsContainerId, out var expectedHands) ||
                !inventory.TryGetContainer(HandsContainerId, out var hands) || hands.UnitCapacity != expectedHands.UnitCapacity)
                return InvalidAssemblySave();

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
                    return InvalidAssemblySave();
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
                        int version = reader.Int();
                        int maximumVersion = coolerSnapshot != null ? ProcessorCoolerHistoryVersion :
                            storageSnapshot != null ? StorageHistoryVersion :
                            memorySnapshot != null ? MemoryHistoryVersion :
                            processorSnapshot != null ? ProcessorHistoryVersion : MotherboardHistoryVersion;
                        if (version < MotherboardHistoryVersion || version > maximumVersion ||
                            (storageSnapshot != null && version != maximumVersion) ||
                            reader.Id<PcBuildIdScope>() != BuildId)
                            return InvalidAssemblySave();
                        int count = reader.Count();
                        for (int i = 0; i < count; i++)
                            if (!candidate.ReadAssemblyReceipt(reader, version)) return InvalidAssemblySave();
                        reader.Finish();
                    }
                }
                catch (IOException) { return InvalidAssemblySave(); }
                catch (InvalidDataException) { return InvalidAssemblySave(); }
                catch (ArgumentException) { return InvalidAssemblySave(); }
            }

            var projection = candidate.CaptureMotherboardSnapshot();
            if (projection.IsFailure || !projection.Value.SequenceEqual(snapshot) ||
                !candidate.HasMatchingAssemblyTransfers())
                return InvalidAssemblySave();
            if (processorSnapshot != null)
            {
                var socket = candidate.CaptureProcessorSocketSnapshot();
                if (socket.IsFailure || !socket.Value.SequenceEqual(processorSnapshot)) return InvalidAssemblySave();
            }
            if (memorySnapshot != null)
            {
                var memory = candidate.CaptureMemorySlotSnapshot();
                if (memory.IsFailure || !memory.Value.SequenceEqual(memorySnapshot)) return InvalidAssemblySave();
            }
            if (storageSnapshot != null)
            {
                var storage = candidate.CaptureStorageSlotSnapshot();
                if (storage.IsFailure || !storage.Value.SequenceEqual(storageSnapshot)) return InvalidAssemblySave();
            }
            if (coolerSnapshot != null)
            {
                var cooler = candidate.CaptureProcessorCoolerSlotSnapshot();
                if (cooler.IsFailure || !cooler.Value.SequenceEqual(coolerSnapshot)) return InvalidAssemblySave();
            }
            foreach (var id in mounts.Keys)
            {
                bool occupied = (id == WorkbenchContainerId && !candidate._motherboardItemId.IsEmpty) ||
                    (id == ProcessorSocketContainerId && !candidate._processorItemId.IsEmpty) ||
                    (id == MemorySlotContainerId && !candidate._memoryItemId.IsEmpty) ||
                    (id == StorageSlotContainerId && !candidate._storageItemId.IsEmpty) ||
                    (id == ProcessorCoolerSlotContainerId && !candidate._processorCoolerItemId.IsEmpty);
                var quantity = inventory.GetContainerQuantity(id);
                if (quantity.IsFailure || quantity.Value != (occupied ? 1 : 0)) return InvalidAssemblySave();
            }
            if (!inventory.TryBindSnapshotAssembly(mounts.Keys)) return InvalidAssemblySave();
            return OperationResult<AssemblyBuildAuthority>.Success(candidate);
        }

        private bool ReadAssemblyReceipt(SnapshotSectionReader reader, int version)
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
                !_componentCatalog.TryGet(product, out var specification))
                return false;
            if (IsProcessorCoolerOperation(kind))
                return version == ProcessorCoolerHistoryVersion && HasProcessorCoolerSlot &&
                    ReadProcessorCoolerReceipt(reader, kind, operation, item, product, attach, secure, inventoryRevision, specification);
            if (IsStorageOperation(kind))
                return version >= StorageHistoryVersion && HasStorageSlot &&
                    ReadStorageReceipt(reader, kind, operation, item, product, attach, secure, inventoryRevision, specification);
            if (IsProcessorOperation(kind) || IsMemoryOperation(kind))
            {
                if (!_componentCatalog.TryGet(_motherboardProductId, out var motherboard)) return false;
                if (IsMemoryOperation(kind))
                {
                    if (version < MemoryHistoryVersion || !HasMemorySlot) return false;
                    // Descendants must match the validated seat via IsMatchingMemorySeatReceipt.
                    if (kind == AssemblyOperationKind.SeatMemoryModule &&
                        !AssemblyCompatibilityEvaluator.EvaluateMemoryModuleSeat(specification, motherboard,
                            SupportedDimmType, DimmKeyOrientation.NotchAligned).IsCompatible) return false;
                }
                else if (version < ProcessorHistoryVersion || !HasProcessorSocket ||
                    !AssemblyCompatibilityEvaluator.EvaluateProcessorSeat(specification, motherboard, SupportedCpuSocketFamily).IsCompatible)
                    return false;
                return ReadSocketReceipt(reader, kind, operation, item, product, attach, secure, inventoryRevision);
            }
            if (!AssemblyCompatibilityEvaluator.EvaluateMotherboardSeat(specification, SupportedMotherboardFormFactor).IsCompatible)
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

        private bool HasMatchingAssemblyTransfers()
        {
            // The reconstructed assembly chronology has passed ValidateInvariants. Stock also
            // has an independent transfer journal from the moment a reserved part is handed over.
            var moves = _receipts.Values.Where(r => !r.SourceContainerId.IsEmpty).ToDictionary(r => r.InventoryRevision);
            var reservedSince = _inventory.GetLiveManagedReservationRevisions();
            foreach (var kit in _inventory.LiveAssemblyKitRegistrations())
            {
                var pickup = kit.PickupReceipt;
                var mount = pickup.ComponentKind switch
                {
                    PcComponentKind.Motherboard => WorkbenchContainerId,
                    PcComponentKind.Processor => ProcessorSocketContainerId,
                    PcComponentKind.MemoryModule => MemorySlotContainerId,
                    PcComponentKind.StorageDevice => StorageSlotContainerId,
                    PcComponentKind.ProcessorCooler => ProcessorCoolerSlotContainerId,
                    _ => default
                };
                if (mount.IsEmpty || kit.AssemblyHandoffReceipt?.WorkbenchContainerId != mount) continue;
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

        private static OperationResult<AssemblyBuildAuthority> InvalidAssemblySave() =>
            OperationResult<AssemblyBuildAuthority>.Fail(AssemblyFailures.InvariantViolation);
    }
}
