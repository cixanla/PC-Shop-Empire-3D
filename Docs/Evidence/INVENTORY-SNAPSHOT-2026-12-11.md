# Inventory kayıt/yükleme doğrulaması — 11 Aralık 2026

[Issue #147](https://github.com/cixanla/PC-Shop-Empire-3D/issues/147), [taslak PR #148](https://github.com/cixanla/PC-Shop-Empire-3D/pull/148), teknik commit `2239b733de0b4c34ee0d2cd8b0775fd35e9364a6`, tree `c92e5636c66e4f03c82e95d5a749ae30b0f7696f`. [Kayıt sözleşmesi](../ADR-0078-INVENTORY-SNAPSHOT-RESTORE.md).

| Denetim | Sonuç |
| --- | --- |
| Yeni Inventory senaryoları, Unity EditMode | 20/20; süreç 17,09 saniye |
| Tam Unity EditMode | 931/931; XML 250,39 saniye, süreç 260,19 saniye |
| Teslim/tahsilat, hedefli Unity PlayMode | 2/2; süreç 50,52 saniye |
| Yerel, Linux, Windows taşınabilir mantık testleri | Her biri 525/525; 11 assembly, 38 test/destek dosyası |

Unity'de başarısız/atlanan/belirsiz test yok, üç süreç çıkışı sıfır. EditMode çalışırken alınan kısa süreç örneği ham kanıttadır; tüm süre farkının kök sebebi olarak yorumlanmaz. [GitHub Linux ve Windows koşusu](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48838457558) ve [Repository Guard](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48838457706) geçti. İki işçinin TRX ve kaynak makbuzları indirildi; her birinde 182/182 hash teknik kaynakla eşleşti, checkout temizdi.

Canlı/tüketilmiş 1 ve 10 parçalı siparişler ile gerçek kayıt dosyası yüklenerek sınandı. Eski erişim nesneleri reddedildi; terminal kimlikler tekrar kullanılamadı; aynı tezgâh ve kit yeni işte çalışırken kapanmış işin geçmişi korunabildi. Batch miktarları, dondurulmuş maliyet, bozuk/kısmi dosya, farklı katalog, canonical sıralama ve yaşamayan stokta yanlış reservation policy ayrıca sınandı.

İlk diagnostic portable 513/517: dört bozuk veri denemesi `InvalidDataException` ile sonuç sözleşmesinden çıkıyordu; düzeltildi. Ara TRX’ler 521/521 ve 523/523 olup son kaynak kanıtı değildir. İnceleme sonrası kırmızı regresyon 523/525: `ConsumeOnly` terminal managed satırı ve eski ledger owner kabul ediliyordu. İkisi düzeltildikten sonra son portable 525/525. Başarısız ve ara sonuçlar ayrı saklandı.

Teknik koşuların öncesi ve sonrası 1153/1153 kaynak aynı. Git'teki 1149 dosya birebir; geri kalanlar kullanıcının korunmuş ProBuilder ayarı ve üç sürümlenmeyen `.DS_Store` dosyası. Unity, player veya gözlenen derleyici kalıntısı yok. Yerel ham dizin `../TestResults/issue147-inventory-76l9fwir` (Game checkout'unun kardeşi): 37/37 dosya, 7097922 byte, SHA-256 readback farkı sıfır; manifest `76974837732b9c74f4f99f2a25ca3e28ea48f220de38a66d533ec94f56eb924d`.

Uzak GitHub kopyası ayrı temiz mirror'a indirilip `git fsck --full` ile doğrulandı. Teknik commit anında 46 uzak dal/etiket, 276 erişilebilir commit, teknik tree'de 1398 dosya vardı. Yalnız yerel dal/etikette kalan commit sıfır; GitHub'dan okunan Goal SHA-256 `513f7834202d9227275db7e82f3ae51fce273cf0504fae07cb77f8d4bb864a5d`. Bu bir sürüm geçmişi kontrolüdür; özel ham sohbetler, bütün eski binary'ler veya dış kanıt arşivleri için bulut yedeği iddiası değildir.

Tam oturum/yükleme UI, tam PlayMode, yeni native build, insan oynanışı, fiziksel Windows IL2CPP ve USB bu commit için kanıtlanmadı. 2/2 PlayMode var olan teslim/tahsilatın regresyon kontrolüdür; oyuncunun bütün oturumu yüklediği bir senaryo değildir. Sıradaki bağımlılık: müşteri ziyareti/danışmanlığı → talep/teklif → iş emri/kit; hepsi aynı Inventory candidate ve tarihsel reservation set'e bağlanmalıdır.
