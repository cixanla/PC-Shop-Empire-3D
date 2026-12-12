# Garajda M.2 SSD ile kaldığın yerden devam

12 Aralık 2026 · [Issue #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162) · [Taslak PR #163](https://github.com/cixanla/PC-Shop-Empire-3D/pull/163) · [Montaj kararı](../ADR-0088-M2-STORAGE-RESTORE.md) · [Oyuncu rehberi](../ADR-0087-GARAGE-PLAYER-GUIDE.md)

Oyun sürümü `97f21877f0122967a3a169f681cf1d3fb2fd98db`. Unity 6000.3.21f1 hedefli EditMode, hedefli PlayMode, Mac derlemesi ve tam testler için aynı kaynak dökümünü kullandı. Dökümün SHA-256 değeri `a8064387c1129e6664270b6053b24eaa64bc801ea37d8a7fa64641df7d776d5a`. Yerel ProBuilder ayarı ayrı tutuldu.

## Disk ve fiziksel düzen

- 20 garaj testinin ilk çalışmasında önceki uygulamada 7 hata görüldü. Yeni yazıcı ve yükleyici ile 20 test geçti. Dört eski montaj biçimi okundu. Montaj bölümünün yeni sürümü v5, ortak geçmiş v4 ve disk yuvası v1’dir. Bozuk uzunluk, farklı stok sürümü, eski geçmiş veya başka sıkma geçmişi reddedildi. Soğutucunun takılıp çıkarılması desteklenmeyen geçmişi ortadan kaldırmadı. Son geçerli dosya değişmedi.
- İlk sahne denemesi, anakart sabitken kurtarmanın SSD’yi masaya bırakacağını varsaydı. Değişmeyen kural SSD’yi tekrar oturtur. Test, sabit kartta yuvaya ve kart vidası gevşekken ilk masa konumuna dönüşü ayrı ayrı sınadı. İlk toplu çalışmada 18 test geçti. Yeni testte yüklenen dünya konumunun kayan nokta bileşenlerini birebir karşılaştırmak aralıklı hata verdi. Yeniden yüklenen konum için 0,01 mm’den az mesafe arandı. Oyunun fizik toleransı değişmedi.
- Son grupta 147 EditMode ve 19 PlayMode geçti. `SavedStorageReopensLooseTightAndRemovedWithOneDriveAndOnePayment` üç durumun tamamında sahneyi yeniden yükledi. Yanlış yuvaya taşınan bağlantı noktası, kapalı çarpışma bileşeni ve yanlış vida pozu yazmayı engelledi. Stok, kasa, işlem geçmişi ve bir sonraki parçanın alınabilmesi doğrulandı.
- Tam taramada 1.065 EditMode ve beş ayrık grupta 203 farklı PlayMode geçti. Başarısız, atlanan veya belirsiz sonuç yok. Tüm PlayMode yöntemleri sonuç dosyalarıyla karşılaştırıldı. Hedefli sayılar bu toplamlara dahil.

| Test grubu | Geçen | XML SHA-256 |
| --- | --- | --- |
| v5-edit | 147 | `ac998e3b8db5d18cce126ac3eb49db56d3f85d2b26e50ac8a87432930b19e21b` |
| v5-play | 19 | `dd353faca23ddfdac6791b553018484d7ff8480e2e1670f2988ffbdb4bf129cf` |
| full-edit | 1065 | `c3d96f6d32d7bc1761a9dc40694b59965bd8a2c42d5da6ec4b649e543055041a` |
| play-group-1 | 36 | `fbdfe2a544a0ec307c4892d978cf027582d3832d2f730aa30d903b349424e166` |
| play-group-2 | 43 | `be274a5b2a3e035a1f07d7c44a214f6ae24f6580e7bb07dedb5b097af2533873` |
| play-group-3 | 40 | `0d9e7c54099f30cd32f7b7d87f7e07f3dfb368be98d7820ace08baebae6f2d93` |
| play-group-4 | 42 | `b5d48385b8418dc287a6e74145e25410dcdff21ace2fdae404461a13f4083faa` |
| play-group-5 | 42 | `4a9e1b2d7121b1a06a239fd09f53adc6f16644601425fd007256c1213886b7a0` |

## Ayrı Mac uygulama oturumları

- Geçici `-pse-garage-save-test=<GUID>` ile `-pse-garage-sale-smoke` ve iki ayrı `-pse-garage-resume-smoke` çalıştı. Tahsilat 549,99 €, işlem sayısı 1, stok 10 kaldı. `-pse-storage-smoke` yön, açı, vida, sökme engelleri, kimlik, tekrar ve kurtarmayı doğruladı.
- Kilitli işlemci ve RAM içeren bir v4 test kopyasıyla yedi açılış yapıldı. İlkinde SSD tezgâhtan alındı. 2, 4 ve 6. açılışta devam komutuna `-pse-garage-advance-storage` eklenerek E, sol tık, G, Esc ve F5 eylemleriyle sırasıyla oturtma, sıkma ve gevşetme kaydedildi. Aradaki üç açılışta menüden kaydetmeden soğutucu alınabildi. Her açılış doğru ilk durum, tek tahsilat ve on seri parça ile bitti. Bu otomatik rota kamera konumuna yardımcı olur. İlk açılışta yalnız test penceresinin öne alınması gerekti.
- Oyuncu klasörü yerine geçici kopyalarla v1, v2, v3 ve v4 ayrı ayrı açıldı. İlk yazma denemesinde pencere doğrulanamadığından Esc iletilmedi. Yalnız hedef uygulamanın işlem kimliği, yolu ve penceresi kontrol edilerek yeniden denendi. Açılışlar dosyayı değiştirmedi. Açıkça F5 ile kayıt sonrası önceki baytlar `.previous` içinde kaldı. Dört v5 çıktısı yeniden açıldı. Bozuk ana kopya ve sağlam yedek durumunda F5 ikisini de değiştirmedi.
- Sıkılı SSD kaydıyla F5, ⌘Q, yeniden açma ve ikinci ⌘Q denendi. İki çıkış kodu 0, dosya SHA-256 `81d516d2726271dec1a6244fed60381a76624a5eb791275df81bfc6c7268de83`. Her normal çıkışta önceki geliştirme paketlerinde de görülen sekiz `prematurely finalized` iş parçacığı uyarısı tekrarlandı. Kapanış kodu ve kayıt sağlamlığı doğrulandı. Uyarıların nedeni henüz doğrulanmadı.
- Ek üç açılışta normal oyuncu penceresine macOS klavye ve fare girdileri gönderildi. Geçici v4 dosyasından yürüyerek tezgâha gidildi. Northstar N4 seçildi, 18° ile hizalandı ve oturtuldu. F5 ile kaydedilen gevşek vidaya ikinci açılışta dönüldü. Vida sıkılıp tekrar kaydedildi. Üçüncü açılışta E ile sökme engellendi, sol tıkla gevşetilince E diski aldı. Önceki dosya korundu. 28 pencere görüntüsü kaydedildi. Bu kontrol otomatik olup insan kabulü açık kalır. Gevşek diski hedeflemenin hassas olması ve SSD’nin elde eldivenlerden uzak görünmesi sonraki görsel çalışmaya alındı.

## Paket ve platformlar

`PC-Shop-Empire-3D-macOS-97f2187.zip` dosyası 122965203 bayt, SHA-256 `eb78d336b8a10f502d666501ccfe6c156c34ea12bfb0f3bc046335088661851e`. Uygulama arm64 ve x86_64 içeriyor. İlk arşiv geri açıldı, imzası ve dosyaları doğrulandı. Çevrimdışı rehbere güncel pencere görüntüleriyle üç M.2 adımı eklendi. 390 ve 1390 piksel genişliklerinde 14 görsel, gezinme ve büyütme kontrolleri geçti. Güncel arşiv tekrar açıldı. Uygulama önceki arşivle birebir eşleşti. Yedi açılış güncel arşivde de geçti.

[Repository Guard](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48968539889) ve [GitHub Windows ile Ubuntu](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48968539895) geçti. Mac dahil her ortamda `Tools/run-portable-domain-tests.py` ile 619 test ve 203 ortak kaynak özeti doğrulandı. Şifreli teknik yedek 1.491 dosya ve 53 Git referansı içeriyor.

İnsan oynanışı, fiziksel kumanda, gerçek Windows x64 IL2CPP, D3D11 ve Steam testleri açık. Soğutucu, termal macun ve sonraki adımlar için kayıt desteği henüz yok.
