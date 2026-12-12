using System;
using System.Collections.Generic;
using System.IO;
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
        private readonly Dictionary<PhysicalItemProjection, Pose> _looseParts = new();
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
            Session.CanSavePaidGarage() && HasOriginalLayout();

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
            _looseParts.Clear();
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
                            : "Garaj yüklendi. Son satışın korundu.";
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

        // This save stage only admits the scene-authored positions. A player who moved
        // a part must not be told it was saved and then see it jump back on reload.
        private bool CaptureLayout(GarageStockFlowSession session)
        {
            _looseParts.Clear();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in session.Inventory.GetSerializedItems())
                if (item.ContainerId == session.WorldFloorContainerId)
                    ids.Add(item.Id.Value);
            foreach (var projection in FindObjectsByType<PhysicalItemProjection>(FindObjectsSortMode.None))
            {
                if (projection.gameObject.scene != gameObject.scene || !ids.Contains(projection.ItemIdValue))
                    continue;
                var t = projection.transform;
                _looseParts.Add(projection, new Pose(t.position, t.rotation));
            }
            foreach (var part in _looseParts.Keys)
                if (!ids.Remove(part.ItemIdValue)) return false;
            return ids.Count == 0;
        }

        private bool HasOriginalLayout()
        {
            if (itemBinding == null || itemBinding.Projection == null ||
                itemBinding.Projection.gameObject.activeSelf || itemBinding.HasPreparedTransfer ||
                Parcel == null || !Parcel.IsOpened) return false;
            foreach (var pair in _looseParts)
            {
                var item = pair.Key;
                if (item == null || !item.gameObject.activeInHierarchy ||
                    item.Ownership != PhysicalItemOwnership.World ||
                    item.transform.position != pair.Value.position ||
                    item.transform.rotation != pair.Value.rotation)
                    return false;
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

            // Opening the shell is a visual operation. The sale and the intake already happened.
            if (Parcel.TryOpen().IsFailure) return false;
            Session = candidate;
            ResumedPaidGarage = true;
            _saveAvailable = true;
            itemBinding.Projection.gameObject.SetActive(false);
            Physics.SyncTransforms();
            return true;
        }

        internal bool SavePaidGarage()
        {
            if (!CanSave) return false;
            OperationResult write = _slot.Write(Session);
            SaveMessage = write.IsSuccess
                ? "Kaydedildi. Sonraki açılışta bu garajdan devam edeceksin."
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
