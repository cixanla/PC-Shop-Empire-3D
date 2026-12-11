# Özel PC nakit tahsilatı ve terminal kapanışı — 11 Aralık 2026

Branch: `codex/issue143-custom-pc-settlement`; Issue #143 açık, PR #144 draft. Parent `c981b823551da8f6aff296e5be8ab57bff404bb7`. Bu belge yeni kaynak için geçerlidir; önceki Inventory-only checkpoint kabulüyle karıştırılmaz.

## Davranış

Teslim → teklif tutarını incele → yeni klavye/gamepad etkileşimiyle nakit tahsil et. Mevcut kasa dört dengeli ledger satırı üretir; on serialized item ve rezervasyon tek kez tüketilir; Assembly terminal kapanır; upstream geçmişler geçerli kalır. Frozen fiyat/maliyet esas alınır; katalogdan yeniden fiyatlandırılmaz.

Aynı Inventory için ikinci ledger, aynı teslimin ikinci ödemesi, retail/custom transaction çakışması, yanlış müşteri/tutar/currency/zaman/revision, bozulmuş cost/snapshot/posting geçmişi reddedilir. UI odak/pause/hands/revision değişiminde eski review'ı temizler. Kayıt/yükleme ayrı yapılacaktır.

## Koşular

Yerel ham kanıt: `/Users/cixanla/Developer/PCShopEmpire3D/TestResults/issue143-terminal-iuwem7sw`.

- Domain/terminal ilk hedefli koşu 15/15; bağımsız audit sonrası beş regresyon ve mevcut perakende testleriyle `settlement-b` 29/29, exit 0.
- Portable domain: 456/456, 10 ayrı Unity-bağımsız assembly; yeni Presentation tabanlı 20 test bu allowlist'e dahil değildir.
- İlk oyuncu koşusu 1/2: `before-checkout` tarih hatası. İş-emri ile monoton simulation time alt sınırı eşlendi; başarısız XML/log saklandı.
- Oyuncu hedefli tekrar `payment-play-b`: 2/2, failed/skipped/inconclusive 0, exit 0; karma perakende ödeme, stale review, hold-input, pause, focus, busy hands, custom ödeme ve exact replay aynı akışta doğrulandı.
- İlk tam EditMode koşusu 408.88 saniyede kontrollü durduruldu; başarı sayılmaz. Her Quality satırında tüm iş/teklif setinin yeniden taranması ve canlı quote satırlarında yeniden tam-set taraması kaldırıldı. Tam sahiplik/set doğrulaması döngü dışında korunur. Tanı çağrı yığını ve abort makbuzu saklandı.
- İlk tamamlanan tam koşu `final-edit`: 861/862; tek hata Economy→Orders eski sınır beklentisiydi. Yeni doğrudan domain bağları asmdef DAG ile doğrulandı; Unity/Presentation yasağı korunarak test güncellendi.
- Son kaynakta `accepted-edit`: **862/862**, failed/skipped/inconclusive **0**, exit **0**, XML **141.2039935 saniye**, süreç **153.631794 saniye**. Yirmi yeni terminal/tahsilat testi bu tam koşuda keşfedildi. `accepted-play` ve build/native sonucu aşağıda tamamlanır.

## Sınırlar

InputSystem sanal keyboard/gamepad ve assisted setup otomatik kanıttır; insan oynanışı değildir. Windows fiziksel x64 IL2CPP/D3D11, insan input ve doğru USB checkpoint/readback bekler. CI Windows portable testi bu kapıları kapatmaz. Otonom bulut kodlama devri kurulmuş değildir. Mevcut ProBuilder kullanıcı değişikliği commit dışındadır.
