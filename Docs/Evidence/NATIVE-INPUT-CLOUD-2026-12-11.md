# Native başlangıç düzeltmesi ve bulut doğrulaması

Tarih: 11 Aralık 2026<br>
Oyun/test source: `526a722c00b3acf7c6b163cadb74f8ba3555448d`<br>
Bulut araçları source: `577abc4a6bed270a49e8da1a8a1d5a2f3dd37b9c`<br>
Branch: `codex/issue141-dispatch-bound-customer-handover`; draft PR #142, Issue #141 açık.

## Başlangıç hatasının kanıtı

Önceki `work-ticket-missing` hatası taze native çalıştırmada tekrar üretildi. Neutral/press/check tanısı sırasında `focused=False`, `device=False`, `key=False`, `action=False` ve `gate=ok` görüldü. Böylece etkileşim noktası uygunken sentetik klavyenin kapalı olduğu ayrıştırıldı. Kamera pivotunun sonraki frame'de sıfırlanması da görüldü; fakat motor pitch'i değiştirmek için nedensellik kanıtı oluşmadığından değiştirilmedi.

Yalnız native smoke'un ürettiği Keyboard/Mouse/Gamepad, `runInBackground=enabled` layout'uyla oluşturulur. `Application.runInBackground` tek başına yeterli değildir. Normal oyuncu odak politikası ve ProjectSettings değişmedi. Yeni regresyon testi, odaksız oluşturulan smoke aygıtlarının gerçek state event'lerini aldığını, normal klavye/farenin ise devre dışı kaldığını doğrular. Test fixture'ın runtime'ı açık Dynamic update ile sürülür; unfocused Editor update'in aygıtları editor UI için etkinleştirmesiyle karıştırılmaz.

Testin geliştirilmesi sırasında internal fixture erişimi, Editor/Dynamic update ayrımı ve derleme hatası içeren başarısız denemeler ayrı diagnostics altında korunmuştur. Bunlar başarılı test sayılmamıştır. Son hedefli ve tam koşular benzersiz sonuç yollarında üretilmiştir.

## Sonuçlar

| Kontrol | Gerçek sonuç |
|---|---|
| Hedefli WorkTicket PlayMode | 8/8 PASS; 21.1473477 s |
| Tam EditMode | 822/822 PASS; 139.3058345 s |
| Tam PlayMode | 198/198 PASS; 823.9753924 s |
| Yeni background regresyonu | Tam PlayMode XML'inde tek kez keşfedildi ve geçti |
| Test failure/skip/inconclusive | 0/0/0; iki tam süreç exit 0 |
| Mac build | Development/StrictMode, universal arm64+x86_64, 330944237 bayt; deep/strict codesign PASS |
| Native müşteri teslimi | Aynı yeni binary ile 3/3 PASS; 47.20, 43.56, 43.93 s; her biri exit 0 |
| Linux bulut domain | 436/436 PASS; 10 assembly, 33 mevcut test dosyası |
| Windows bulut domain | 436/436 PASS; 10 assembly, 33 mevcut test dosyası |
| İki bulut kaynağının readback'i | Her işçide 165/165 dosya SHA eşliği; mismatch 0 |
| Yerel runtime kaynak readback'i | 1104 tracked Assets/Packages/ProjectSettings yolu exact `526a722` ile aynı; kullanıcı ProBuilder ayarı ayrı korunur |
| Kaynak/diff guard | PASS; legacy 26/26 |

Native senaryo exact package/customer, dispatch pickup, altı custody kaydı, terminal hidden projection, replay ve upstream invariants markerını her koşuda bir kez verdi. Pencereye elle odak verme müdahalesi yapılmadı. Girdiler sentetiktir, prerequisite state hazırlanır; insan oynanışı veya bütün garaj döngüsünün insan kabulü değildir.

Executable SHA-256: `ec09f8dbd4736fb137cb21c07a0e7d1423856ad0fae026137dff94190f1336fb`.

## Bulut hattının gerçek sınırı

[Exact-head Linux/Windows CI 48758325858](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48758325858) ve [Repository Guard 48758325765](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48758325765) `577abc4` üzerinde başarılıdır. İki platformun artifact'leri indirildi, kaynak commit'leri ve TRX sayaçları doğrulandı; kaynak dosyaları yerelle karşılaştırıldı.

Önceki `e619e9e` koşusunda iki platformun testleri de geçmişti; Windows checkout'u yalnız Python yardımcı dosyasını CRLF'ye çevirdiği için byte readback'i aynı değildi. Fark yeniden üretildi; `.gitattributes` içine `*.py text eol=lf` eklenerek yeni exact-head koşuda her iki işçi için 165/165 byte eşliği doğrulandı. İlk mismatch kanıtı saklandı; semantik test başarısı byte eşliği gibi raporlanmadı.

Portable araç sabit allowlist/minimum 436 test, ayrı assembly referans sınırları, checkout dışı çıktı ve beş dakikalık process-tree deadline uygular. Yardımcı denetimin iki P2 bulgusu düzeltildi. Negatif kontrol, doğrudan PSE.Core referansı kaldırılan geçici Inventory derlemesinin dolaylı Catalog referansıyla gizlenmeden hata verdiğini doğruladı. Açık `--output` ve checkout içine yönlendirilmiş TMPDIR denemeleri dosya üretmeden reddedildi. CI işi sekiz dakika sınırlıdır; compiler server'ları açık bırakılmaz.

Bu CI, ayrı bir özerk bulut kodlama ajanı değildir. Otomatik Mac bağlantı-kopma devri bu oturumun erişilebilir görev oluşturma araçlarıyla kurulamadı. [Bulutta devam sözleşmesi](../CLOUD-CONTINUITY.md) bu sınırı, exact kaynak seçimini ve bağlantı dönüşünde yerel kirli ağacın korunmasını açıklar. Tam [Goal kopyası](../GOAL-OBJECTIVE.md), kullanıcının yeni attachment'ıyla byte-exact SHA `513f7834202d9227275db7e82f3ae51fce273cf0504fae07cb77f8d4bb864a5d` eşliğindedir.

## Kalıcı kanıt ve korunan durum

Ham çıktılar `/Users/cixanla/Developer/PCShopEmpire3D/TestResults/issue141-startup-cloud-2026-12-11-u4ehsf1_` altında saklanır. Kabul ve tanı çıktıları, buluttan geri indirilen sonuçlar, kaynak makbuzları ve manifest birlikte **45/45 SHA readback** geçti. `SHA256SUMS` SHA-256: `6d1314fd3bdac36a3158db258020159821cf50b02a1081eefa45989a4c10af97`.

`ProjectSettings.asset`: `b1b99a75273d4a1c7737da9cb5ab4fa8e0fc5a414b367c3506078584aeca0244`. Mevcut unstaged ProBuilder dosyası: `20e33f89c50cf395e10b9ec90ba16b027561a87de80917ae86baaa92fcea001b`. Kullanıcıya ait `TestResults/` korundu. Son süreç kontrolünde Unity Editor/player/compiler/dotnet kalıntısı yoktu; yalnız önceden açık Hub/licensing yardımcıları kaldı. Mac'te yaklaşık 53 GiB boş disk ve %44 sistem bellek boşluğu gözlendi.

`/Volumes/cixanla` USB bağlı görüldü; volume UUID `CB0AC8C9-4E97-3BE4-94AD-6406A057C00B`, 125821124608 bayt, SMART desteklenmiyor. Canonical checkpoint kimliği/sağlık kabulü tamamlandı sayılmadı; USB yazması yapılmadı. Fiziksel Windows bağlantısı ve native IL2CPP/D3D11/Iris Xe kapısı, insan girdisi ve USB checkpoint hâlâ açıktır.

## Sonraki uygulama

[Issue #143](https://github.com/cixanla/PC-Shop-Empire-3D/issues/143), Roadmap içinde Todo: exact-quote tahsilat + terminal stok geçmişi. [ADR-0076](../ADR-0076-CUSTOM-PC-SETTLEMENT-TERMINAL-HISTORY.md) minimum güvenli model ve adversarial testleri belirler. Bu hazırlık ödeme, stok kapanışı veya save/load uygulanmış demek değildir. Steam 1.0 Goal aktif kalır.
