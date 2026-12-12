using UnityEngine;
using UnityEngine.InputSystem;

namespace PCShopEmpire3D.Presentation
{
    public sealed partial class GaragePrototypeHud
    {
        private float _noticeUntil;
        private bool _confirmNewGarage;
        private bool _wasPaused;
        private GUIStyle _title;
        private GUIStyle _copy;
        private GUIStyle _button;

        private void Start()
        {
            _noticeUntil = Time.unscaledTime + 6f;
        }

        private void Update()
        {
            bool paused = motor != null && motor.IsPaused;
            if (!paused)
            {
                _confirmNewGarage = false;
                _wasPaused = false;
                return;
            }

            // Ignore the opening input and ignore background keystrokes while focus is lost.
            if (_wasPaused && Application.isFocused && !_confirmNewGarage && stockFlow != null &&
                (Keyboard.current?.f5Key.wasPressedThisFrame == true ||
                 Gamepad.current?.buttonNorth.wasPressedThisFrame == true))
                SaveFromMenu();
            _wasPaused = true;
        }

        internal void SaveFromMenu()
        {
            if (motor == null || !motor.IsPaused || stockFlow == null ||
                (carryController != null && carryController.IsCarrying)) return;
            if (stockFlow.SavePaidGarage()) _noticeUntil = Time.unscaledTime + 4f;
        }

        private void PrepareStyles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label)
            {
                fontSize = 23, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft
            };
            _copy = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15, wordWrap = true, alignment = TextAnchor.MiddleLeft
            };
            _button = new GUIStyle(GUI.skin.button)
            {
                fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter
            };
            _title.normal.textColor = Color.white;
            _copy.normal.textColor = new Color(0.85f, 0.91f, 0.94f);
        }

        private static void Fill(Rect area, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void DrawLoadNotice()
        {
            if (stockFlow == null || string.IsNullOrEmpty(stockFlow.SaveMessage) ||
                Time.unscaledTime >= _noticeUntil) return;
            PrepareStyles();
            float width = Mathf.Min(510f, Screen.width - 24f);
            var box = new Rect((Screen.width - width) / 2f, Screen.height * 0.23f, width, 54f);
            Fill(box, new Color(0.04f, 0.09f, 0.12f, 0.96f));
            GUI.Label(new Rect(box.x + 14f, box.y, width - 28f, box.height), stockFlow.SaveMessage, _copy);
        }

        private void DrawPauseMenu()
        {
            PrepareStyles();
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.03f, 0.055f, 0.64f));
            float scale = Mathf.Min(1.25f, Screen.width / 550f, Screen.height / 390f);
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 510f * scale) / 2f,
                (Screen.height - 350f * scale) / 2f, 0f), Quaternion.identity, Vector3.one * scale);

            Fill(new Rect(0, 0, 510, 350), new Color(0.045f, 0.085f, 0.115f, 0.99f));
            Fill(new Rect(0, 0, 510, 4), new Color(0.25f, 0.84f, 0.76f));
            GUI.Label(new Rect(26, 18, 455, 36), "Garaj   /   Oyun duraklatıldı", _title);
            bool ready = stockFlow != null && stockFlow.CanSave &&
                (carryController == null || !carryController.IsCarrying);
            string hint = ready
                ? "İlk satış tamamlandı. Kaydedersen oyun bu garajda açılır."
                : "İlk satıştan sonra müşteri ayrılınca kaydedebilirsin. Montaj parçaları başlangıç yerlerinde olmalı.";
            GUI.Label(new Rect(26, 59, 458, 52), hint, _copy);
            string status = _confirmNewGarage
                ? "Kaydedilmemiş değişiklikler kaybolur. Önceki dosya yeni satış kaydedilene kadar korunur."
                : stockFlow?.SaveMessage ?? "Tek kayıt yuvası  •  Bu cihaz";
            GUI.Label(new Rect(26, 112, 458, 50), status, _copy);

            bool enabledBefore = GUI.enabled;
            GUI.enabled = enabledBefore && ready && !_confirmNewGarage;
            if (GUI.Button(new Rect(26, 175, 458, 46), "Garajı kaydet    [F5 / Y]", _button))
                SaveFromMenu();
            GUI.enabled = enabledBefore;
            if (GUI.Button(new Rect(26, 230, 458, 46), _confirmNewGarage
                ? "Vazgeç" : "Devam et    [Esc / Start]", _button))
            {
                if (_confirmNewGarage) _confirmNewGarage = false;
                else motor.SetPaused(false);
            }
            if (stockFlow != null && stockFlow.CanStartNewGarage &&
                GUI.Button(new Rect(26, 285, 458, 42), _confirmNewGarage
                    ? "Onayla ve yeni garaj aç" : "Yeni garaj", _button))
            {
                if (_confirmNewGarage) stockFlow.StartNewGarage();
                else _confirmNewGarage = true;
            }
            GUI.matrix = previous;
        }
    }
}
