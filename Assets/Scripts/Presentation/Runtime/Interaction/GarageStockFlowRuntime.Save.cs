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
                AssemblySeatState.SeatedSecured => "Anakart kasada, vidası sıkılı.",
                AssemblySeatState.SeatedUnsecured => "Anakart kasada, vidası gevşek.",
                _ => fallback
            };
            return prefix + " " + detail;
        }

        // Retain every authored pose, including the board's loose pose when reopening a mount.
        private bool CaptureLayout(GarageStockFlowSession session)
        {
            _startingParts.Clear();
            _board = null;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in session.Inventory.GetSerializedItems())
                if (item.ContainerId == session.WorldFloorContainerId || item.Id == session.MotherboardItemId)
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
            }
            foreach (var part in _startingParts.Values)
                if (!ids.Remove(part.Id)) return false;
            return _board != null && ids.Count == 0;
        }

        private bool HasSupportedLayout()
        {
            if (itemBinding == null || itemBinding.Projection == null ||
                itemBinding.Projection.gameObject.activeSelf || itemBinding.HasPreparedTransfer ||
                Parcel == null || !Parcel.IsOpened || _board == null || _board.PhysicalItem == null ||
                _board.Runtime != this || _board.Seat == null || _board.Fastener == null) return false;
            var state = Session.AssemblyBuild.MotherboardSeatState;
            if (!_board.Fastener.MatchesAuthorityState(state)) return false;
            foreach (var pair in _startingParts)
            {
                var item = pair.Key;
                if (item == null || item.ItemIdValue != pair.Value.Id || !item.gameObject.activeInHierarchy ||
                    item.gameObject.scene != gameObject.scene || item.Ownership != PhysicalItemOwnership.World)
                    return false;
                bool mounted = item == _board.PhysicalItem && state != AssemblySeatState.Empty;
                Pose pose = mounted ? _board.Seat.SnapPose : pair.Value.Pose;
                if ((mounted && !item.IsStablePlacement) || item.transform.position != pose.position ||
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
            var board = _board.PhysicalItem;
            if (state != AssemblySeatState.Empty &&
                board.SynchronizeStableWorldPose(_board.Seat.SnapPose).IsFailure) return false;

            // Binding validation consults EnsureInitialized. Publish the candidate only to this
            // synchronous check, and roll the pose back before falling back to a fresh garage.
            Session = candidate;
            _board.Fastener.ApplyAuthoritativeState(state);
            if (_board.ValidateProjectionInvariant().IsFailure || Parcel.TryOpen().IsFailure)
            {
                Session = null;
                if (state != AssemblySeatState.Empty)
                    board.SynchronizeStableWorldPose(_startingParts[board].Pose);
                _board.Fastener.ApplyAuthoritativeState(AssemblySeatState.Empty);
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
            if (!HasUniqueParts() || _board.ValidateProjectionInvariant().IsFailure)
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
