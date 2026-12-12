using PCShopEmpire3D.Actors;
using PCShopEmpire3D.Presentation.Interaction;
using PCShopEmpire3D.Retail;
using UnityEngine;

namespace PCShopEmpire3D.Presentation
{
    public sealed partial class GaragePrototypeHud
    {
        internal readonly struct Guide
        {
            internal readonly string Section;
            internal readonly string Task;
            internal readonly string Detail;
            internal readonly Transform Target;

            internal Guide(string section, string task, string detail, Transform target = null)
            {
                Section = section;
                Task = task;
                Detail = detail;
                Target = target;
            }
        }

        // Keep the accepted amount separate from the current shelf price.
        internal Guide CurrentGuide
        {
            get
            {
                var session = stockFlow.EnsureInitialized();
                if (session.TryGetPrototypeCheckoutSettlement(out var sale))
                    return PaidGuide(session, "Satış tamamlandı",
                        GarageStockFlowRuntime.FormatMoney(sale.Currency, sale.GrossMinorUnits));
                if (session.TryGetPrototypeCustomPcSettlement(out var pc))
                    return PaidGuide(session, "Bilgisayar teslim edildi",
                        GarageStockFlowRuntime.FormatMoney(pc.Currency, pc.GrossMinorUnits));

                var item = stockFlow.ItemBinding;
                if (item == null)
                    return new Guide("GARAJ", "Teslimat bulunamadı", "Teslim alanını kontrol et.");
                var shelf = stockFlow.ShelfOfferText != null ? stockFlow.ShelfOfferText.transform : null;
                var register = checkoutStation != null && checkoutStation.InteractionCollider != null
                    ? checkoutStation.InteractionCollider.transform : null;
                if (item.RequiresAcceptance)
                    return new Guide("TESLİMAT", "Koliyi teslim al", "Mal kabul alanındaki Northstar A60 kolisini bul.", item.transform);
                if (item.RequiresUnpacking)
                    return new Guide("TESLİMAT", "Koliyi aç", "Ekran kartını koliden çıkar.", item.transform);
                if (item.RequiresShelfOffer)
                    return new Guide("RAF A", "Fiyatı yayınla", "Raftaki ekran kartına bak ve fiyatı onayla.", item.transform);

                var visit = customerFlow != null ? customerFlow.CurrentVisit : null;
                if (customerFlow != null && customerFlow.CustomPcRequestAccepted)
                {
                    var handover = customPcCustomerHandover != null
                        ? customPcCustomerHandover.HandoverAnchor : null;
                    if (session.TryGetPrototypeCustomPcDelivery(out _))
                        return new Guide("ÖZEL PC", "Teslimat tamamlandı", "Ödemeyi teslim noktasında al.", handover);
                    if (session.TryGetPrototypeCustomPcPackage(out _))
                        return new Guide("ÖZEL PC", "Siparişi teslim et", "Paketi müşteri teslim noktasına götür.", handover);
                    if (session.TryGetPrototypeCustomPcWorkTicket(out _))
                        return new Guide("ÖZEL PC", "İş fişi açıldı", "Atölyede siparişe ayrılan parçaları kullan.");
                    return customerFlow.CustomPcQuoteReady
                        ? new Guide("ÖZEL PC", "İş fişini aç", "Teklif hazır. İş fişi istasyonuna git.")
                        : new Guide("ÖZEL PC", "Teklifi hazırla", "Müşteriyle konuş ve gerekli parçaları ayır.");
                }

                if (visit?.State == CustomerVisitState.Exited || visit?.State == CustomerVisitState.Exiting)
                    return new Guide("MAĞAZA", "Ziyaret sona erdi", customerFlow.StateText);
                if (item.IsCustomerReserved || item.IsCheckoutStarted)
                {
                    if (visit?.State == CustomerVisitState.NavigatingToCheckout)
                        return new Guide("KASA", "Kasaya geç", "Müşteri ayrılan ürün için kasaya geliyor.", register);
                    return item.IsCheckoutStarted
                        ? new Guide("KASA", "Ödemeyi al", stockFlow.CheckoutStatusText, register)
                        : new Guide("KASA", "Satışı başlat", "Müşterinin sepetini kasada aç.", register);
                }

                if (!session.TryGetItem(out var card) || card.ContainerId != session.ShelfContainerId)
                {
                    bool held = carryController != null && carryController.IsCarrying &&
                        carryController.HeldItem == item.Projection;
                    if (!held)
                        return new Guide("RAF A", "Ekran kartını al", "Northstar A60 kartını A rafına taşı.", item.transform);

                    string detail = !carryController.IsPlacementMode
                        ? "Rafa yaklaş, mavi tablaya dön ve önizlemeyi aç."
                        : carryController.PlacementValid
                            ? "Yer hazır. Kartı yerleştirmeyi onayla."
                            : "Mavi tablaya yaklaş ve boş bir yere dön.";
                    return new Guide("RAF A", "Kartı rafa yerleştir", detail, shelf);
                }

                if (visit == null || visit.State == CustomerVisitState.Entering)
                    return new Guide("RAF A", "Müşteriyi bekle", "Northstar A60  /  " + stockFlow.ShelfOfferPriceText);
                if (!customerFlow.ConsultationCompleted)
                    return new Guide("MAĞAZA", "Müşteriyle konuş", "A rafındaki müşteriye ne aradığını sor.",
                        customerFlow.CustomerVisualRoot != null ? customerFlow.CustomerVisualRoot.transform : null);
                var decision = customerFlow.CurrentOfferDecision;
                if (decision == null)
                    return new Guide("MAĞAZA", "İhtiyaç kaydedildi", "Müşterinin kararını bekle.");
                return decision.DecisionKind == CustomerOfferDecisionKind.Buy
                    ? new Guide("RAF A", "Kartı müşteriye ayır", "Satış için raftaki kartı sepete ekle.", item.transform)
                    : new Guide("RAF A", "Teklif reddedildi", "Raftaki karttan görüşmeyi sonlandır.", item.transform);
            }
        }

        private static Guide PaidGuide(GarageStockFlowSession session, string task, string amount)
        {
            return new Guide("GARAJ", task,
                $"Tahsilat  {amount}    /    Envanter  {session.Inventory.SerializedItemCount} parça");
        }

        private void DrawGarageGuide()
        {
            Guide guide = CurrentGuide;
            float width = Mathf.Min(420f, Screen.width - 32f);
            float height = WrappedHeight(guide.Detail, width - 36f, _copy);
            bool bearing = guide.Target != null && customerFlow != null && customerFlow.PlayerCamera != null;
            var area = new Rect(16, 16, width, 76f + height + (bearing ? 30f : 0f));
            Fill(area, Panel);
            Fill(new Rect(area.x, area.y, 3f, area.height), Mint);
            GUI.Label(new Rect(34, 26, width - 36, 19), guide.Section, _caption);
            GUI.Label(new Rect(34, 45, width - 36, 30), guide.Task, _heading);
            GUI.Label(new Rect(34, 79, width - 36, height), guide.Detail, _copy);
            if (bearing)
                DrawBearing(new Vector2(44, area.yMax - 23), customerFlow.PlayerCamera.transform, guide.Target.position);
            if (Screen.width < 800) return;
            bool pad = customerFlow != null && customerFlow.PlayerInput != null &&
                customerFlow.PlayerInput.UsesGamepadPrompts;
            const float controlsWidth = 336;
            var hint = new Rect(Screen.width - 16 - controlsWidth, 16, controlsWidth, 36);
            Fill(hint, Panel);
            GUI.Label(hint, pad ? "Sol çubuk  Yürü    Sağ çubuk  Bak    Start  Menü"
                : "WASD  Yürü    Fare  Bak    Shift  Koş    Esc  Menü", _controls);
        }

        internal static float Bearing(Vector3 forward, Vector3 offset)
        {
            forward.y = offset.y = 0f;
            return Vector3.SignedAngle(forward, offset, Vector3.up);
        }

        private void DrawBearing(Vector2 center, Transform view, Vector3 destination)
        {
            Vector3 offset = destination - view.position;
            offset.y = 0f;
            float angle = Bearing(view.forward, offset);
            float distance = offset.magnitude;
            bool close = distance < 0.35f;
            string direction = close ? "Burada" : Mathf.Abs(angle) <= 25f ? "Önünde"
                : Mathf.Abs(angle) > 145f ? "Arkanda" : angle > 0 ? "Sağında" : "Solunda";
            string text = close ? direction : $"{direction}    /    {distance:0.0} m".Replace('.', ',');
            GUI.Label(new Rect(center.x + 19, center.y - 10, 248, 20), text, _caption);
            if (close)
            {
                Fill(new Rect(center.x - 3, center.y - 3, 6, 6), Mint);
                return;
            }

            var previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, center);
            Fill(new Rect(center.x - 1, center.y - 7, 2, 15), Mint);
            var tip = new Vector2(center.x, center.y - 7);
            var shaft = GUI.matrix;
            GUI.matrix = shaft * ArrowHead(tip, 45f);
            Fill(new Rect(tip.x - 1, tip.y - 1, 2, 10), Mint);
            GUI.matrix = shaft * ArrowHead(tip, -45f);
            Fill(new Rect(tip.x - 1, tip.y - 1, 2, 10), Mint);
            GUI.matrix = previous;
        }

        private static Matrix4x4 ArrowHead(Vector2 tip, float angle) =>
            Matrix4x4.TRS(tip, Quaternion.Euler(0, 0, angle), Vector3.one) * Matrix4x4.Translate(-tip);

        private readonly GUIContent _measure = new GUIContent();

        private float WrappedHeight(string text, float width, GUIStyle style)
        {
            _measure.text = text;
            return Mathf.Ceil(style.CalcHeight(_measure, width));
        }

        private void DrawPrompt(string prompt)
        {
            if (string.IsNullOrEmpty(prompt)) return;
            float maxWidth = Mathf.Min(UsesCompactAssemblyUi ? 680 : 820, Screen.width - 32);
            _measure.text = prompt;
            float width = Mathf.Min(maxWidth, Mathf.Ceil(_prompt.CalcSize(_measure).x) + 40);
            float height = WrappedHeight(prompt, width - 32, _prompt);
            var area = new Rect((Screen.width - width) / 2f, Screen.height - height - 50, width, height + 20);
            Fill(area, Panel);
            GUI.Label(new Rect(area.x + 16, area.y + 10, width - 32, height), prompt, _prompt);
        }
    }
}
