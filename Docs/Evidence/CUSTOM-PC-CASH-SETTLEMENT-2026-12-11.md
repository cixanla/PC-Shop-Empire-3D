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
- Son kaynakta `accepted-edit`: **862/862**, failed/skipped/inconclusive **0**, exit **0**, XML **141.2039935 saniye**, süreç **153.631794 saniye**. Yirmi yeni terminal/tahsilat testi bu tam koşuda keşfedildi. Tam PlayMode tek koşusu `accepted-play`, 900 saniyelik denetimli sınırda exit -9 ile durdu; XML kabul sonucu yoktur ve başarı sayılmaz. Mevcut 198 senaryonun tam kümesi beş ayrı bounded koşuya dağıtıldı (32/43/40/42/41). Her grup kendi taze XML/process makbuzuyla, exact isim kümesi eşliğiyle ve aynı source SHA'larıyla doğrulanır; birleşik kapsamda eksik veya yinelenen test olamaz. Plan için önceki tam 198 isim envanteri kullanıldı; mevcut PlayMode diff'i test metodu eklemiyor/çıkarmıyor, yalnız handover senaryosunu genişletiyor.

## Sınırlar

InputSystem sanal keyboard/gamepad ve assisted setup otomatik kanıttır; insan oynanışı değildir. Windows fiziksel x64 IL2CPP/D3D11, insan input ve doğru USB checkpoint/readback bekler. CI Windows portable testi bu kapıları kapatmaz. Otonom bulut kodlama devri kurulmuş değildir. Mevcut ProBuilder kullanıcı değişikliği commit dışındadır.

## Teknik kaynak ve bulut makbuzu

Teknik source: `9fa263af1190144c8866c23624b42e0ff3fcdc3e`; bu checkpoint PlayMode/native kabulü beklerken güvenli uzak kaynak sağlamak için gönderildi. [Portable Domain Tests 48814327851](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48814327851) Linux ve Windows üzerinde **456/456** geçti. İki artifact exact source commit'i ve temiz checkout'u bildirir; her platform **169/169 SHA-256** eşleşti. [Repository Guard 48814327578](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48814327578) geçti.

Yerel Unity disk source **1124/1124** test öncesi/sonrası aynı kaldı. Git'e karşı **1120** source dosyası eşleşti; üç `.DS_Store` sürümlenmez. Tek bilinen Git/disk farkı korunmuş kullanıcı ProBuilder ayarıdır (`20e33f89c50cf395e10b9ec90ba16b027561a87de80917ae86baaa92fcea001b`); test/build kodu veya oyuncu ProjectSettings değişikliği değildir. `ProjectSettings/ProjectSettings.asset`: `b1b99a75273d4a1c7737da9cb5ab4fa8e0fc5a414b367c3506078584aeca0244`.

## Son PlayMode kapsamı

Beş yeni süreçte **32/32 + 43/43 + 40/40 + 42/42 + 41/41 = 198/198** geçti. Her süreç exit 0; failed/skipped/inconclusive 0. `play-suite-coverage.json` tam isim kümesi eşliğini, **198 benzersiz**, eksik **0**, tekrar **0** ve her grup sonunda **1124 source dosyasının SHA/boyut eşliğini** kaydeder. `play-test-shape.diff` ve readback, planın dayandığı önceki tam envanterden bu source'a test metodu/fixture/attribute eklenmediğini veya çıkarılmadığını doğrular. Bu sonuç beş grupta tam kapsamdır; süre sınırına ulaşan tek-süreç denemesi PASS olarak sunulmaz.

## Mac build ve native ödeme kabulü

Aynı teknik source ile `StageATechnicalChecks.BuildMacDevelopmentPlayer`, **27.334696 saniyede exit 0** verdi. Universal `x86_64 + arm64` uygulama **306 dosya / 330991245 bayt**; deep/strict codesign geçerli. Native oyuncu **79.923272 saniyede exit 0** ile tamamlandı. Tek başarı markerı:

```text
GARAGE_CUSTOM_PC_CUSTOMER_HANDOVER_RUNTIME_SMOKE prerequisite-setup=assisted quality-release=current review=keyboard seal=gamepad package=one physical=large-box source-projections=10 hidden-after-seal=true pickup=ok cart=hands-cart-hands dispatch=staged custody=append-only handover-review=keyboard delivery=gamepad customer=exact package-terminal=hidden custody-receipts=6 replay=ok handover-upstream=unchanged payment-review=keyboard payment-confirm=gamepad cash=exact stock-consumed=10 assembly=terminal replay-payment=ok invariants=ok
```

Son readback, **1124/1124** source dosyasında değişme/eklenme/silinme **0**, build **306/306** dosyada değişme **0** doğruladı. Bitmiş bu build'in tek sahipsiz Roslyn compiler süreci kimlik/komut kontrolünden sonra kapatıldı; player/Unity aktif kalmadı. 52 GiB boş disk ve %55 kullanılabilir bellek vardı; USB kabul kimliği yoktu, yazılmadı. Fiziksel Windows çalıştırılmadı.

## Mühürlü yerel kanıt

Yukarıdaki ham kanıt dizini **98/98** dosya SHA-256 readback ile mühürlendi; payload **9628018 bayt**. `MANIFEST.sha256`: `28efeee94bfed52e1ce8ebf3087281a7f594571b110b7c186d94f5c77fccfac2`. `READBACK.json` manifest hash'ini, source commit'i ve eşlik sayısını bağlar. Sonraki belge/CI çıktıları bu mühürlü dizini değiştiremez.
