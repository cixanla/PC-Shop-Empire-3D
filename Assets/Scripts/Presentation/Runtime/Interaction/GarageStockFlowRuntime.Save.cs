using System;
using System.Collections.Generic;
using System.IO;
using PCShopEmpire3D.Assembly;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Save;
using PCShopEmpire3D.World.Interaction;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PCShopEmpire3D.Presentation.Interaction
{
    public sealed partial class GarageStockFlowRuntime
    {
        private GarageSaveSlot _slot;
        private readonly Dictionary<PhysicalItemProjection, (string Id, Pose Pose)> _startingParts = new();
        private MotherboardAssemblyItemBinding _board;
        private ProcessorAssemblyItemBinding _processor;
        private DimmAssemblyItemBinding _memory;
        private M2StorageAssemblyItemBinding _storage;
        private Collider _storageCollider;
        private ProcessorCoolerAssemblyItemBinding _cooler;
        private Collider _coolerCollider;
        internal bool MemoryLatchesMoving => _memory != null && _memory.Slot != null && _memory.Slot.IsLatchAnimating;
        private static string _freshFromHash;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearNewGameRequest() => _freshFromHash = null;
        private bool _saveAvailable;

#if UNITY_EDITOR
        // Automated scene runs opt into a unique temporary directory and never touch player saves.
        internal static string TestSaveDirectory { get; set; }
#endif

        public bool ResumedPaidGarage { get; private set; }
        public string SaveMessage { get; private set; }
        internal bool SaveLocked => _slot != null ? !_slot.CanWrite : SaveMessage != null;
        internal bool CanSave => _saveAvailable && _slot != null && _slot.CanWrite &&
            Session.CanSavePaidGarage() && HasSupportedLayout();

        private static string SaveDirectory()
        {
#if UNITY_EDITOR
            if (TestSaveDirectory != null) return TestSaveDirectory;
            if (Application.isBatchMode || !Application.isPlaying ||
                Array.Exists(Environment.GetCommandLineArgs(), a =>
                    string.Equals(a, "-runTests", StringComparison.OrdinalIgnoreCase))) return null;
#endif
            var args = Environment.GetCommandLineArgs();
#if DEVELOPMENT_BUILD
            const string test = "-pse-garage-save-test=";
            foreach (var arg in args)
                if (arg.StartsWith(test, StringComparison.Ordinal))
                    return Guid.TryParseExact(arg.Substring(test.Length), "N", out var id)
                        ? Path.Combine(Application.temporaryCachePath, "garage-tests", id.ToString("N"))
                        : null;
#endif
            foreach (var arg in args)
                if (arg.StartsWith("-pse-", StringComparison.OrdinalIgnoreCase) &&
                    arg.EndsWith("-smoke", StringComparison.OrdinalIgnoreCase)) return null;
            return Path.Combine(Application.persistentDataPath, Application.isEditor ? "GarageEditor" : "Garage");
        }

        private void ResetSaveState()
        {
            _slot = null;
            _startingParts.Clear();
            _board = null;
            _processor = null;
            _memory = null;
            _storage = null;
            _storageCollider = null;
            _cooler = null;
            _coolerCollider = null;
            ResumedPaidGarage = false;
            _saveAvailable = false;
            SaveMessage = null;
        }

        private void InitializeGarage()
        {
            string path = includeAssemblyPrototype ? SaveDirectory() : null;
            if (path != null)
            {
                var requested = _freshFromHash;
                _freshFromHash = null;
                _slot = new GarageSaveSlot(path);
                var read = _slot.Read();
                bool fresh = requested != null && read.IsSuccess && !_slot.Recovered &&
                    requested == _slot.ReadHash;
                if (requested != null && read.IsFailure)
                {
                    _slot = null;
                    SaveMessage = "Kayıt değişti. Üzerine yazılmayacak.";
                }
                if (read.IsSuccess && !fresh)
                {
                    if (TryRestoreWorld(read.Value))
                    {
                        SaveMessage = _slot.Recovered
                            ? "Önceki sağlam kayıt açıldı. Dosyalar korumaya alındı."
                            : BoardMessage("Garaj yüklendi.", "Son satışın korundu.");
                        return;
                    }
                    SaveMessage = "Garaj düzeni kayıtla uyuşmuyor. Kayıt korundu.";
                    _slot = null;
                }
                else if (read.IsFailure && read.Error != SaveFailures.Missing)
                    SaveMessage = "Kayıt açılamadı. Dosya korundu. Geçici bir garaj açıldı.";
                else if (fresh)
                    SaveMessage = "Yeni garaj açıldı. Kaydedene kadar önceki satış korunur.";
            }
            Session = GarageStockFlowSession.CreateArrived(includeAssemblyPrototype);
            _saveAvailable = _slot != null && CaptureLayout(Session);
        }

        private string BoardMessage(string prefix, string fallback)
        {
            string detail = Session.AssemblyBuild.MotherboardSeatState switch
            {
                AssemblySeatState.SeatedSecured => "Anakart vidası sıkılı.",
                AssemblySeatState.SeatedUnsecured => "Anakart vidası gevşek.",
                _ => fallback
            };
            string latch = Session.AssemblyBuild.ProcessorSocketState switch
            {
                ProcessorSocketState.ProcessorSeatedOpen => " İşlemci mandalı açık.",
                ProcessorSocketState.ProcessorRetained => " İşlemci mandalı kapalı.",
                _ => string.Empty
            };
            string memory = Session.AssemblyBuild.MemorySlotState switch
            {
                MemorySlotState.MemoryModuleSeatedOpen => " RAM mandalları açık.",
                MemorySlotState.MemoryModuleRetained => " RAM mandalları kapalı.",
                _ => string.Empty
            };
            string storage = Session.AssemblyBuild.StorageSlotState switch
            {
                StorageSlotState.StorageDeviceSeatedUnsecured => " M.2 vidası gevşek.",
                StorageSlotState.StorageDeviceSecured => " M.2 vidası sıkılı.",
                _ => string.Empty
            };
            string cooler = Session.AssemblyBuild.ProcessorCoolerSlotState switch
            {
                ProcessorCoolerSlotState.CoolerSeatedUnsecured => " Soğutucu gevşek.",
                ProcessorCoolerSlotState.CoolerRetained => " Soğutucu sabit.",
                _ when Session.AssemblyBuild.HasProcessorCoolerSeatHistory(Session.ProcessorCoolerItemId) =>
                    " Soğutucu söküldü. Macun kullanıldı.",
                _ => string.Empty
            };
            return prefix + " " + detail + latch + memory + storage + cooler;
        }

        // Retain every authored pose, including the board's loose pose when reopening a mount.
        private bool CaptureLayout(GarageStockFlowSession session)
        {
            _startingParts.Clear();
            _board = null;
            _processor = null;
            _memory = null;
            _storage = null;
            _storageCollider = null;
            _cooler = null;
            _coolerCollider = null;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in session.Inventory.GetSerializedItems())
                if (item.ContainerId == session.WorldFloorContainerId ||
                    item.Id == session.MotherboardItemId || item.Id == session.ProcessorItemId ||
                    item.Id == session.MemoryItemId || item.Id == session.StorageItemId ||
                    item.Id == session.ProcessorCoolerItemId)
                    ids.Add(item.Id.Value);
            foreach (var projection in FindObjectsByType<PhysicalItemProjection>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string id = projection.ItemIdValue;
                if (projection.gameObject.scene != gameObject.scene || !ids.Contains(id)) continue;
                if (!projection.gameObject.activeInHierarchy || projection.Ownership != PhysicalItemOwnership.World)
                    return false;
                var t = projection.transform;
                _startingParts.Add(projection, (id, new Pose(t.position, t.rotation)));
                if (id == session.MotherboardItemId.Value)
                {
                    _board = projection.GetComponent<MotherboardAssemblyItemBinding>();
                    if (_board == null || _board.Runtime != this || _board.PhysicalItem != projection ||
                        _board.InventoryItemIdValue != id || _board.Seat == null || !_board.Seat.IsConfigured ||
                        _board.Fastener == null || !_board.Fastener.IsConfigured ||
                        _board.Fastener.FastenerIdValue != session.MotherboardFastenerId.Value)
                        return false;
                }
                else if (id == session.ProcessorItemId.Value)
                {
                    _processor = projection.GetComponent<ProcessorAssemblyItemBinding>();
                    if (_processor == null || _processor.Runtime != this || _processor.PhysicalItem != projection ||
                        _processor.InventoryItemIdValue != id || _processor.Socket == null ||
                        !_processor.Socket.IsConfigured || _processor.Socket.SlotIdValue != session.ProcessorSlotId.Value ||
                        _processor.Socket.RetentionIdValue != session.ProcessorRetentionId.Value)
                        return false;
                }
                else if (id == session.MemoryItemId.Value)
                {
                    _memory = projection.GetComponent<DimmAssemblyItemBinding>();
                    if (_memory == null || _memory.PhysicalItem != projection || !MatchesMemorySlot(session))
                        return false;
                }
                else if (id == session.StorageItemId.Value)
                {
                    _storage = projection.GetComponent<M2StorageAssemblyItemBinding>();
                    _storageCollider = projection.GetComponent<Collider>();
                    if (_storage == null || _storage.PhysicalItem != projection) return false;
                }
                else if (id == session.ProcessorCoolerItemId.Value)
                {
                    _cooler = projection.GetComponent<ProcessorCoolerAssemblyItemBinding>();
                    _coolerCollider = projection.GetComponent<Collider>();
                    if (_cooler == null || _cooler.PhysicalItem != projection) return false;
                }
            }
            foreach (var part in _startingParts.Values)
                if (!ids.Remove(part.Id)) return false;
            return _board != null && _processor != null && _memory != null && ids.Count == 0 &&
                HasMemoryMount() && MatchesStorageMount(session) && MatchesCoolerMount(session);
        }

        // Stable IDs identify the logical slot. Its physical anchors must belong to this board too.
        private bool HasMemoryMount()
        {
            var slot = _memory.Slot;
            return slot.AssemblyRoot == _board.PhysicalItem.transform && slot.transform.parent == slot.AssemblyRoot &&
                slot.SnapAnchor.parent == slot.transform && slot.FocusCollider.transform.parent == slot.transform &&
                slot.LeftLatchPivot.parent == slot.transform && slot.RightLatchPivot.parent == slot.transform &&
                slot.SnapAnchor != slot.LeftLatchPivot && slot.SnapAnchor != slot.RightLatchPivot;
        }

        private bool MatchesMemorySlot(GarageStockFlowSession session)
        {
            if (_memory == null || _memory.Runtime != this || _memory.PhysicalItem == null ||
                _memory.InventoryItemIdValue != session.MemoryItemId.Value) return false;
            var slot = _memory.Slot;
            if (slot == null || !slot.IsConfigured) return false;
            return slot.SlotIdValue == session.MemorySlotId.Value &&
                slot.RetentionIdValue == session.MemoryRetentionId.Value &&
                slot.ChannelIdValue == session.MemoryChannelId.Value && slot.BankIdValue == session.MemoryBankId.Value;
        }

        private bool MatchesStorageMount(GarageStockFlowSession session)
        {
            if (_storage == null || _storage.Runtime != this || _storage.PhysicalItem == null ||
                _storage.InventoryItemIdValue != session.StorageItemId.Value ||
                _storageCollider == null || !_storageCollider.enabled || _storageCollider.isTrigger ||
                _storageCollider.gameObject != _storage.PhysicalItem.gameObject) return false;
            var slot = _storage.Slot;
            return slot != null && slot.IsConfigured && slot.SlotIdValue == session.StorageSlotId.Value &&
                slot.StandoffIdValue == session.StorageStandoffId.Value &&
                slot.CaptiveScrewIdValue == session.StorageCaptiveScrewId.Value &&
                slot.AssemblyRoot == _board.PhysicalItem.transform && slot.transform.parent == slot.AssemblyRoot &&
                slot.SeatedAnchor.parent == slot.transform && slot.FocusCollider.transform.parent == slot.transform &&
                slot.CaptiveScrewPivot.parent == slot.transform && slot.SeatedAnchor != slot.CaptiveScrewPivot;
        }

        private bool MatchesCoolerMount(GarageStockFlowSession session)
        {
            if (_cooler == null || _cooler.Runtime != this || _cooler.PhysicalItem == null ||
                _cooler.InventoryItemIdValue != session.ProcessorCoolerItemId.Value ||
                _coolerCollider == null || !_coolerCollider.enabled || _coolerCollider.isTrigger ||
                _coolerCollider.gameObject != _cooler.PhysicalItem.gameObject) return false;
            var slot = _cooler.Slot;
            return slot != null && slot.IsConfigured && slot.SlotIdValue == session.ProcessorCoolerSlotId.Value &&
                slot.BracketIdValue == session.ProcessorCoolerBracketId.Value &&
                slot.AssemblyRoot == _board.PhysicalItem.transform && slot.transform.parent == _processor.Socket.transform &&
                slot.SnapAnchor.parent == slot.transform && slot.FocusCollider.transform.parent == slot.transform &&
                slot.BracketPivot.parent == slot.transform && slot.SnapAnchor != slot.BracketPivot;
        }

        private bool HasSupportedLayout()
        {
            if (itemBinding == null || itemBinding.Projection == null ||
                itemBinding.Projection.gameObject.activeSelf || itemBinding.HasPreparedTransfer ||
                Parcel == null || !Parcel.IsOpened || _board == null || _board.PhysicalItem == null ||
                _board.Runtime != this || _board.Seat == null || _board.Fastener == null ||
                _processor == null || _processor.Runtime != this || _processor.PhysicalItem == null ||
                _processor.Socket == null || !_processor.Socket.IsConfigured) return false;
            var state = Session.AssemblyBuild.MotherboardSeatState;
            var socket = Session.AssemblyBuild.ProcessorSocketState;
            var memory = Session.AssemblyBuild.MemorySlotState;
            var storage = Session.AssemblyBuild.StorageSlotState;
            var cooler = Session.AssemblyBuild.ProcessorCoolerSlotState;
            if (!_board.Fastener.MatchesAuthorityState(state) ||
                !_processor.Socket.MatchesAuthorityState(state, socket) ||
                !MatchesMemorySlot(Session) || !HasMemoryMount() ||
                !_memory.Slot.MatchesAuthorityState(state, memory) || !MatchesStorageMount(Session) ||
                !_storage.Slot.MatchesPhysicalState(state, storage) || !MatchesCoolerMount(Session) ||
                !_cooler.Slot.MatchesPhysicalState(state, socket, cooler)) return false;
            foreach (var pair in _startingParts)
            {
                var item = pair.Key;
                if (item == null || item.ItemIdValue != pair.Value.Id || !item.gameObject.activeInHierarchy ||
                    item.gameObject.scene != gameObject.scene || item.Ownership != PhysicalItemOwnership.World)
                    return false;
                bool mounted = item == _board.PhysicalItem && state != AssemblySeatState.Empty;
                bool seated = item == _processor.PhysicalItem && socket != ProcessorSocketState.EmptyOpen;
                bool installed = item == _memory.PhysicalItem && memory != MemorySlotState.EmptyOpen;
                bool inserted = item == _storage.PhysicalItem && storage != StorageSlotState.EmptyOpen;
                bool cooling = item == _cooler.PhysicalItem && cooler != ProcessorCoolerSlotState.EmptyOpen;
                Pose pose = mounted ? _board.Seat.SnapPose : seated ? _processor.Socket.SnapPose :
                    installed ? _memory.Slot.SnapPose : inserted ? _storage.Slot.SeatedPose : pair.Value.Pose;
                if (cooling)
                {
                    var seat = _cooler.Slot.ResolveSeatPose(Session.AssemblyBuild.ProcessorCoolerMountOrientation);
                    if (seat.IsFailure) return false;
                    pose = seat.Value;
                }
                if (((mounted || seated || installed || inserted || cooling) && !item.IsStablePlacement) ||
                    item.transform.position != pose.position ||
                    item.transform.rotation != pose.rotation) return false;
            }
            return true;
        }

        // A second projection created after scene initialization must not disappear on load.
        private bool HasUniqueParts()
        {
            foreach (var item in FindObjectsByType<PhysicalItemProjection>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (item.gameObject.scene != gameObject.scene || _startingParts.ContainsKey(item)) continue;
                foreach (var part in _startingParts.Values)
                    if (part.Id == item.ItemIdValue) return false;
            }
            return true;
        }

        private bool TryRestoreWorld(GarageStockFlowSession candidate)
        {
            if (itemBinding == null || itemBinding.Runtime != this || itemBinding.Projection == null ||
                itemBinding.InventoryItemId != candidate.ItemId ||
                itemBinding.Projection.ItemIdValue != candidate.ItemId.Value ||
                Parcel == null || Parcel.ValidateContract().IsFailure ||
                Parcel.ItemProjection != itemBinding.Projection || !CaptureLayout(candidate))
                return false;

            var state = candidate.AssemblyBuild.MotherboardSeatState;
            var socket = candidate.AssemblyBuild.ProcessorSocketState;
            var memory = candidate.AssemblyBuild.MemorySlotState;
            var storage = candidate.AssemblyBuild.StorageSlotState;
            var cooler = candidate.AssemblyBuild.ProcessorCoolerSlotState;
            var fan = _cooler.PhysicalItem;
            var drive = _storage.PhysicalItem;
            var module = _memory.PhysicalItem;
            var board = _board.PhysicalItem;
            var processor = _processor.PhysicalItem;
            // The runtime can initialize before the part binding's Awake.
            _processor.CaptureInitialLoosePose();
            _memory.CaptureInitialLoosePose();
            _storage.CaptureInitialLoosePose();
            _cooler.CaptureInitialLoosePose();
            if (state != AssemblySeatState.Empty &&
                board.SynchronizeStableWorldPose(_board.Seat.SnapPose).IsFailure) return false;

            // The bindings consult EnsureInitialized. Publish only for synchronous validation
            // and undo the complete mount before falling back to the authored garage.
            Session = candidate;
            _board.Fastener.ApplyAuthoritativeState(state);
            _processor.Socket.ApplyAuthoritativeState(state, socket);
            bool seated = socket != ProcessorSocketState.EmptyOpen;
            bool placed = seated && processor.SynchronizeStableWorldPose(_processor.Socket.SnapPose).IsSuccess;
            bool installed = memory != MemorySlotState.EmptyOpen;
            bool memoryPlaced = (!seated || placed) && installed &&
                module.SynchronizeStableWorldPose(_memory.Slot.SnapPose).IsSuccess;
            _memory.Slot.RestoreAuthoritativeState(state, memory);
            bool inserted = storage != StorageSlotState.EmptyOpen;
            bool storagePlaced = (!seated || placed) && (!installed || memoryPlaced) && inserted &&
                drive.SynchronizeStableWorldPose(_storage.Slot.SeatedPose).IsSuccess;
            _storage.Slot.ApplyAuthoritativeState(state, storage);
            bool cooling = cooler != ProcessorCoolerSlotState.EmptyOpen;
            bool coolerPlaced = false;
            if (cooling && placed && (!installed || memoryPlaced) && (!inserted || storagePlaced))
            {
                var pose = _cooler.Slot.ResolveSeatPose(candidate.AssemblyBuild.ProcessorCoolerMountOrientation);
                coolerPlaced = pose.IsSuccess && fan.SynchronizeStableWorldPose(pose.Value).IsSuccess;
            }
            _cooler.Slot.ApplyAuthoritativeState(state, socket, cooler);
            if ((seated && !placed) || (installed && !memoryPlaced) || (inserted && !storagePlaced) ||
                (cooling && !coolerPlaced) || !_cooler.Slot.MatchesPhysicalState(state, socket, cooler) ||
                _cooler.ValidateProjectionInvariant().IsFailure ||
                !_storage.Slot.MatchesPhysicalState(state, storage) ||
                _storage.ValidateProjectionInvariant().IsFailure ||
                !_memory.Slot.MatchesAuthorityState(state, memory) ||
                _board.ValidateProjectionInvariant().IsFailure || _processor.ValidateProjectionInvariant().IsFailure ||
                _memory.ValidateProjectionInvariant().IsFailure || Parcel.TryOpen().IsFailure)
            {
                Session = null;
                if (coolerPlaced) fan.SynchronizeStableWorldPose(_startingParts[fan].Pose);
                _cooler.Slot.ApplyAuthoritativeState(AssemblySeatState.Empty, ProcessorSocketState.EmptyOpen,
                    ProcessorCoolerSlotState.EmptyOpen);
                if (storagePlaced) drive.SynchronizeStableWorldPose(_startingParts[drive].Pose);
                if (memoryPlaced) module.SynchronizeStableWorldPose(_startingParts[module].Pose);
                if (placed) processor.SynchronizeStableWorldPose(_startingParts[processor].Pose);
                if (state != AssemblySeatState.Empty)
                    board.SynchronizeStableWorldPose(_startingParts[board].Pose);
                _memory.Slot.RestoreAuthoritativeState(AssemblySeatState.Empty, MemorySlotState.EmptyOpen);
                _storage.Slot.ApplyAuthoritativeState(AssemblySeatState.Empty, StorageSlotState.EmptyOpen);
                _board.Fastener.ApplyAuthoritativeState(AssemblySeatState.Empty);
                _processor.Socket.ApplyAuthoritativeState(AssemblySeatState.Empty, ProcessorSocketState.EmptyOpen);
                Physics.SyncTransforms();
                return false;
            }
            ResumedPaidGarage = true;
            _saveAvailable = true;
            itemBinding.Projection.gameObject.SetActive(false);
            Physics.SyncTransforms();
            return true;
        }

        internal bool SavePaidGarage()
        {
            if (!CanSave) return false;
            if (!HasUniqueParts() || _board.ValidateProjectionInvariant().IsFailure ||
                _processor.ValidateProjectionInvariant().IsFailure || _memory.ValidateProjectionInvariant().IsFailure ||
                _storage.ValidateProjectionInvariant().IsFailure || _cooler.ValidateProjectionInvariant().IsFailure)
            {
                SaveMessage = "Parça düzeni doğrulanamadı. Mevcut kayıt korundu.";
                return false;
            }
            OperationResult write = _slot.Write(Session);
            SaveMessage = write.IsSuccess
                ? BoardMessage("Kaydedildi.", "Sonraki açılışta bu garajdan devam edeceksin.")
                : "Kayıt doğrulanamadı. Garaj açık kaldı.";
            return write.IsSuccess;
        }

        internal void StartNewGarage()
        {
            if (!ResumedPaidGarage || _slot == null || !_slot.CanWrite) return;
            int index = gameObject.scene.buildIndex;
            if (index < 0 || !Application.CanStreamedLevelBeLoaded(index)) return;
            _freshFromHash = _slot.ReadHash;
            try
            {
                if (SceneManager.LoadSceneAsync(index, LoadSceneMode.Single) == null)
                    _freshFromHash = null;
            }
            catch (Exception)
            {
                _freshFromHash = null;
                throw;
            }
        }

        internal bool CanStartNewGarage => ResumedPaidGarage && _slot != null && _slot.CanWrite;
    }
}
