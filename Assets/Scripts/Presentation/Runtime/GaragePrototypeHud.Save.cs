using PCShopEmpire3D.Actors;
using PCShopEmpire3D.Presentation.Interaction;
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

        // IMGUI textures are tinted in linear space in the garage player.
        private static readonly Color Panel = new Color(0.005f, 0.013f, 0.021f, 0.95f);
        private static readonly Color Mint = new Color(0.10f, 0.81f, 0.64f);

        private GUIStyle _caption;
        private GUIStyle _heading;
        private GUIStyle _prompt;
        private GUIStyle _controls;

        private static GUIStyle Label(int size, Color ink, bool bold = false, bool center = false)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft,
                padding = new RectOffset(), wordWrap = true
            };
            style.normal.textColor = ink;
            return style;
        }

        private void PrepareStyles()
        {
            if (_title != null) return;
            _title = Label(25, Color.white, true);
            _heading = Label(21, Color.white, true);
            _caption = Label(12, new Color(0.43f, 0.94f, 0.84f), true);
            _copy = Label(15, new Color(0.85f, 0.91f, 0.94f));
            _prompt = Label(16, Color.white, true, true);
            _controls = Label(12, Color.white, true, true);
            _button = Label(15, Color.white, true);
            _button.padding = new RectOffset(16, 16, 0, 0);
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
            _measure.text = stockFlow.SaveMessage;
            float width = Mathf.Min(510f, Screen.width - 32f, _copy.CalcSize(_measure).x + 32);
            float height = WrappedHeight(stockFlow.SaveMessage, width - 28, _copy);
            bool narrow = Screen.width < 1000;
            var box = new Rect(narrow ? 16 : Screen.width - width - 16,
                narrow ? 177 : 62, width, height + 24);
            Fill(box, Panel);
            Fill(new Rect(box.x, box.y, 3, box.height), Mint);
            GUI.Label(new Rect(box.x + 14, box.y + 12, width - 28, height), stockFlow.SaveMessage, _copy);
        }

        private bool MenuButton(int y, string text, string shortcut = null, bool primary = false)
        {
            var area = new Rect(28, y, 454, 45);
            bool hover = GUI.enabled && area.Contains(Event.current.mousePosition);
            bool accent = GUI.enabled && primary;
            var ink = accent ? new Color(0.015f, 0.09f, 0.12f) : Color.white;
            Fill(area, accent ? (hover ? new Color(0.32f, 0.97f, 0.83f) : Mint)
                : hover ? new Color(0.038f, 0.094f, 0.12f) : new Color(0.018f, 0.043f, 0.061f));
            bool pressed = GUI.Button(area, GUIContent.none, GUIStyle.none);
            _button.normal.textColor = ink;
            GUI.Label(area, text, _button);
            if (shortcut != null)
            {
                _controls.normal.textColor = ink;
                GUI.Label(new Rect(area.xMax - 105, y, 96, area.height), shortcut, _controls);
                _controls.normal.textColor = Color.white;
            }
            return pressed;
        }

        internal string PauseHint(bool ready)
        {
            if (_confirmNewGarage) return "Kaydedilmemiş değişiklikler kaybolur. Yeni bir satışı kaydedene kadar eski kayıt korunur.";
            if (stockFlow == null) return "Garaj yükleniyor.";
            if (stockFlow.SaveLocked) return "Kayıt dosyası koruma altında. Bu oturumda üzerine yazılamaz.";
            if (ready && stockFlow.Session.TryGetPrototypeCheckoutSettlement(out var sale))
            {
                string cost = GarageStockFlowRuntime.FormatMoney(sale.Currency, sale.CostOfGoodsSoldMinorUnits);
                long margin = sale.GrossMarginMinorUnits;
                string result = GarageStockFlowRuntime.FormatMoney(sale.Currency, System.Math.Abs(margin));
                return $"Ürün maliyeti  {cost}    /    {(margin < 0 ? "Brüt zarar" : "Brüt kâr")}  {result}";
            }
            if (carryController != null && carryController.IsCarrying)
                return "Parçayı ilk yerine bırak veya anakart, işlemci, RAM, M.2 SSD ya da soğutucu tak.";
            if (stockFlow.MemoryLatchesMoving)
                return "RAM mandallarının hareketi bitince kaydedebilirsin.";
            if (customerFlow != null && customerFlow.CustomPcRequestAccepted)
                return "Özel PC siparişleri henüz kaydedilemiyor. Bu sürüm ilk raf satışını destekliyor.";
            if (stockFlow.ItemBinding != null && stockFlow.ItemBinding.IsCheckoutSettled &&
                customerFlow?.CurrentVisit?.State == CustomerVisitState.Exited)
                return "Anakart, işlemci, RAM, M.2 SSD ve soğutucu takılı olabilir. Diğer parçaları ilk yerine bırak.";
            return "İlk satıştan sonra müşteri ayrılınca kaydedebilirsin. Vida ve mandallar da kaydedilir.";
        }

        private void DrawPauseMenu()
        {
            PrepareStyles();
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.001f, 0.003f, 0.006f, 0.66f));
            float scale = Mathf.Min(1.18f, Screen.width / 550f, Screen.height / 390f);
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 510f * scale) / 2f,
                (Screen.height - 350f * scale) / 2f, 0f), Quaternion.identity, Vector3.one * scale);

            Fill(new Rect(0, 0, 510, 350), Panel);
            Fill(new Rect(0, 0, 510, 3), Mint);
            GUI.Label(new Rect(28, 17, 454, 18), "GARAJ     /     YEREL KAYIT", _caption);
            GUI.Label(new Rect(28, 38, 454, 34), _confirmNewGarage
                ? "Yeni garaj açılsın mı?" : "Oyun duraklatıldı", _title);
            bool ready = stockFlow != null && stockFlow.CanSave &&
                (carryController == null || !carryController.IsCarrying);
            GUI.Label(new Rect(28, 74, 454, 49), PauseHint(ready), _copy);
            GUI.Label(new Rect(28, 123, 454, 44),
                stockFlow?.SaveMessage ?? "Tek kayıt yuvası  /  Bu cihaz", _copy);

            bool enabledBefore = GUI.enabled;
            GUI.enabled = enabledBefore && ready && !_confirmNewGarage;
            if (MenuButton(175, "Garajı kaydet", "F5  /  Y", true)) SaveFromMenu();
            GUI.enabled = enabledBefore;
            if (MenuButton(228, _confirmNewGarage ? "Vazgeç" : "Devam et",
                _confirmNewGarage ? null : "Esc  /  Start", !ready || _confirmNewGarage))
            {
                if (_confirmNewGarage) _confirmNewGarage = false;
                else motor.SetPaused(false);
            }
            if (stockFlow != null && stockFlow.CanStartNewGarage &&
                MenuButton(281, _confirmNewGarage ? "Onayla ve yeni garaj aç" : "Yeni garaj"))
            {
                if (_confirmNewGarage) stockFlow.StartNewGarage();
                else _confirmNewGarage = true;
            }
            GUI.matrix = previous;
        }
    }
}
