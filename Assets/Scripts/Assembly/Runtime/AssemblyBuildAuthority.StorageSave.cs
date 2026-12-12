using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;

namespace PCShopEmpire3D.Assembly
{
    public sealed partial class AssemblyBuildAuthority
    {
        public const int StorageSlotSnapshotVersion = 1;
        public const int StorageHistoryVersion = 4;

        public OperationResult<byte[]> CaptureStorageAssemblyHistory() =>
            HasStorageSlot ? CaptureAssemblyHistory(StorageHistoryVersion) :
                OperationResult<byte[]>.Fail(AssemblyFailures.InvalidStorageSlotDefinition);

        public OperationResult<AssemblyBuildAuthority> RestoreStorageSlotSnapshot(
            InventoryAuthority inventory, byte[] motherboard, byte[] processor, byte[] memory,
            byte[] storage, byte[] history)
        {
            if (!HasStorageSlot)
                return OperationResult<AssemblyBuildAuthority>.Fail(AssemblyFailures.InvalidStorageSlotDefinition);
            if (processor == null || memory == null || storage == null || history == null)
                return InvalidAssemblySave();
            return RestoreAssemblySnapshot(inventory, motherboard, processor, history, memory, storage);
        }

        // The captive screw and standoff belong to the board even with no SSD installed.
        public OperationResult<byte[]> CaptureStorageSlotSnapshot()
        {
            var validation = ValidateInvariants();
            if (validation.IsFailure)
                return OperationResult<byte[]>.Fail(validation.Error);
            if (!HasStorageSlot)
                return OperationResult<byte[]>.Fail(AssemblyFailures.InvalidStorageSlotDefinition);

            var seat = StorageSeatedByOperationId.IsEmpty ? null : _receipts[StorageSeatedByOperationId];
            using (var writer = new SnapshotSectionWriter())
            {
                writer.Int(StorageSlotSnapshotVersion);
                writer.Long(Revision);
                writer.Id(BuildId);
                writer.Id(ChassisId);
                writer.Id(MotherboardItemId);
                writer.Id(MotherboardProductId);
                writer.Id(InstalledByOperationId);
                writer.Id(SecuredByOperationId);
                writer.Id(StorageSlotId);
                writer.Id(StorageStandoffId);
                writer.Id(StorageCaptiveScrewId);
                writer.Id(StorageSlotContainerId);
                writer.Int((int)SupportedM2StorageType);
                writer.Int((int)StorageSlotState);
                writer.Id(StorageItemId);
                writer.Id(StorageProductId);
                writer.Id(StorageSeatedByOperationId);
                writer.Id(StorageSecuredByOperationId);
                writer.Int(seat == null ? 0 : (int)seat.M2KeyOrientation);
                writer.Id(seat?.SourceAttachOperationId ?? default);
                writer.Id(seat?.SourceSecureOperationId ?? default);
                return OperationResult<byte[]>.Success(writer.Finish());
            }
        }

        private bool ReadStorageReceipt(SnapshotSectionReader reader, AssemblyOperationKind kind,
            StableId<AssemblyOperationIdScope> operation, StableId<ItemInstanceIdScope> item,
            StableId<ProductDefinitionIdScope> product, StableId<AssemblyOperationIdScope> attach,
            StableId<AssemblyOperationIdScope> secure, long inventoryRevision, PcComponentSpecification specification)
        {
            var seat = reader.Id<AssemblyOperationIdScope>();
            var retention = reader.Id<AssemblyOperationIdScope>();
            var orientation = (M2KeyOrientation)reader.Int();
            var previous = _storageSlotState;
            StableId<ContainerIdScope> source = default, target = default;
            switch (kind)
            {
                case AssemblyOperationKind.SeatStorageDevice:
                    // Check each insertion, including drives removed before the save.
                    if (!_componentCatalog.TryGet(_motherboardProductId, out var motherboard) ||
                        !AssemblyCompatibilityEvaluator.EvaluateStorageDeviceSeat(
                            specification, motherboard, SupportedM2StorageType, orientation).IsCompatible)
                        return false;
                    source = HandsContainerId;
                    target = StorageSlotContainerId;
                    _storageSlotState = StorageSlotState.StorageDeviceSeatedUnsecured;
                    _storageItemId = item;
                    _storageProductId = product;
                    _storageSeatedByOperationId = operation;
                    break;
                case AssemblyOperationKind.SecureStorageDevice:
                    _storageSlotState = StorageSlotState.StorageDeviceSecured;
                    _storageSecuredByOperationId = operation;
                    break;
                case AssemblyOperationKind.UnsecureStorageDevice:
                    _storageSlotState = StorageSlotState.StorageDeviceSeatedUnsecured;
                    _storageSecuredByOperationId = default;
                    break;
                case AssemblyOperationKind.RemoveStorageDevice:
                    source = StorageSlotContainerId;
                    target = HandsContainerId;
                    _storageSlotState = StorageSlotState.EmptyOpen;
                    _storageItemId = default;
                    _storageProductId = default;
                    _storageSeatedByOperationId = default;
                    break;
                default:
                    return false;
            }

            var receipt = new AssemblyOperationReceipt(operation, kind, BuildId, ChassisId, StorageSlotId,
                item, product, source, target, attach, secure, default, source.IsEmpty ? StorageCaptiveScrewId : default,
                default, default, source.IsEmpty ? 0 : -1, Revision, _motherboardSeatState, _motherboardSeatState,
                _processorSocketState, _processorSocketState, Revision + 1, inventoryRevision,
                _memorySlotState, _memorySlotState, default, default, default,
                previous, _storageSlotState, seat, retention, orientation,
                previousProcessorCoolerSlotState: _processorCoolerSlotState, resultingProcessorCoolerSlotState: _processorCoolerSlotState,
                previousProcessorCoolerTimState: _processorCoolerTimState, resultingProcessorCoolerTimState: _processorCoolerTimState);
            _receipts.Add(operation, receipt);
            Revision++;
            return true;
        }
    }
}
