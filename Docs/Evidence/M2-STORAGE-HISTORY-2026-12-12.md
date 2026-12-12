# SSD montajının diskten okunması ve sahnede vida konumu

12 Aralık 2026 · [Issue #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162) · [Karar](../ADR-0088-M2-STORAGE-RESTORE.md) · [Taslak PR #163](https://github.com/cixanla/PC-Shop-Empire-3D/pull/163)

Oyun sürümü `645350ebcfe8c9a5a9eebb091903b92d2b30b6d7`. Unity 6000.3.21f1 ile hedefli sınamalar, derleme ve tam testler aynı kaynak dökümünü kullandı. Dökümün SHA-256 değeri `8e5f95a1e0ed4ae669d10c4dd66afc33a2df032b3312f965f008db1d81c020fe`. Mevcut yerel ProBuilder ayarı ayrı tutuldu.

## Sınamalar

- İlk taşınabilir derleme, yeni testlerde henüz bulunmayan üç kayıt işlevi için CS1061 verdi. Uygulama eklenince üç test de geçti. Gerçek dosyaya sekiz farklı montaj anı yazıldı. Her açılışta eski komutlar tekrarlandı ve aynı işlem kayıtları döndü. Stok ikinci kez değişmedi. Sıkılı SSD sökülemedi. Sökülüp tekrar takılan diskin yeni takma işlemi korundu.
- Bozuk yükseltici, vida, seri kimlik, farklı anahtar yönü, eski sürüm, geçersiz oturtma veya gevşetme bağlantıları reddedildi. Boş yuvada da eski takma yönü kontrol edildi. Hatalı verinin ardından aynı stok kopyasıyla sağlam veri yüklendi.
- Önce 138 EditMode ve 18 PlayMode sınaması geçti. Konum denetimi eklenen `KeyboardMouseCompletesKeyedM2CaptiveScrewCycle`, sahne yüklendikten sonra M.2 vidasında 42,38 mm sapma buldu. Düzeltmeden sonra aynı test açık konumu, 4 mm hareketi, 120 derece dönüşü ve ilk konuma geri gelişi doğruladı.
- Son hedefli grupta montaj, M.2 geometrisi ve garaj kaydı için 144 EditMode, depolama ve kayıt için 18 PlayMode geçti. Tam taramada 1.062 EditMode ve birbirinden farklı 202 PlayMode geçti. Kaynakta tanımlı tüm PlayMode yöntemleri sonuçlarda görüldü. Atlanan, belirsiz veya başarısız test yok. Hedefli sayılar bu toplamlara eklenmedi.

| Test grubu | Geçen | XML SHA-256 |
| --- | --- | --- |
| screw | 1 | `e720fe80062cff3b03fab9bb7012a00ddb603a092bc4ce2eab6cbc064db1814f` |
| m2-edit | 144 | `a51be233974e7042908684e337517b792d1cf15ba419eaa9b7b9dea194cbcdbc` |
| m2-play | 18 | `28501368723de47ba7a26d84ab25df0bf03c7369ebb608a77444842f08ee6d27` |
| full-edit | 1062 | `52253adb73a463edd8f0acc45114ba76a68f655a3db01ab9a755ce4752069823` |
| play-group-1 | 36 | `287c3dcb20899b059d3a4d4f68d83825b4b0f824b1220fed4d0ddc2899e3fe55` |
| play-group-2 | 43 | `c5c008fc0f5b98370ace6b662f8217de7d44ac2507125f123de581115b86a1da` |
| play-group-3 | 40 | `a2fca2a5a35a381a6a24e39cbcf72ee9a17e11ac76ee2b585ae481036f0c93b2` |
| play-group-4 | 42 | `b2f96118962eaea573a6eec4731cd3c0cb09d7b6edfd1a6eef3fb4fa752e4893` |
| play-group-5 | 41 | `7923b95e498fc5d1b2298c3d055bb49e472bc9e1b1ea6b8ca85d966fae8f1f70` |

## Uygulama

`-pse-storage-smoke` ile yön, giriş açısı, vida, tekrar takma engeli, sıkılıyken sökme, anakartı ayırma engeli, işlem tekrarı, kimlik ve kurtarma geçti. Sonuç işareti kaydedilince yalnızca test uygulamasına ⌘Q gönderildi. `-pse-garage-sale-smoke` ardından iki ayrı `-pse-garage-resume-smoke` ile kasa 549,99 €, işlem sayısı 1, stok 10 kaldı. Bunlar otomatik denemelerdir.

`PC-Shop-Empire-3D-macOS-645350e.zip` dosyası 120350339 bayt, SHA-256 `da4ede7ca0d4ed887367860875988ba35d94e9dc4747606265dcb99dd8a23cf1`. Paket geri açıldı, dosyaları karşılaştırıldı ve imzası denetlendi. Rehber [98a6a24 sürümündeki](GARAGE-MEMORY-RESUME-2026-12-12.md) satış ve RAM rotasını gösterir. ZIP’ten açılan uygulamada açık ve kapalı RAM mandalı kayıtlarının her birinden tezgâhtaki SSD alınabildi. Ayrı bir v4 kopyası F5 ve ⌘Q ile kaydedilip yeni süreçte tekrar açıldı. İki çıkış kodu 0 oldu ve son dosya ile yedeği korundu.

## Platformlar

[Repository Guard](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48964801176) ve [GitHub Windows ile Ubuntu](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48964801170) geçti. `Tools/run-portable-domain-tests.py` ile Mac dahil üç ortamda 619 testin tamamı geçti. 203 girdi dosyasının özetleri eşleşti. Şifreli teknik yedekte 1.489 dosya ve 53 Git referansı doğrulandı.

İnsan oynanışı, fiziksel kumanda, gerçek Windows x64 IL2CPP, D3D11 ve Steam doğrulamaları açık. Garaj menüsü henüz takılı SSD kaydetmiyor.
