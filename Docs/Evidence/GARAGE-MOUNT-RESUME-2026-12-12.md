# İlk satıştan sonra anakartı ve vidayı kaydetme

12 Aralık 2026 · [Issue #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162) · [Taslak PR #163](https://github.com/cixanla/PC-Shop-Empire-3D/pull/163) · [Kayıt biçimi](../ADR-0086-GARAGE-FIRST-SALE-CONTINUE.md)

Oyuncu, müşteri çıktıktan sonra anakartı kasaya oturtup vidayı açık bırakabilir veya sıkabilir. Esc ile duraklatıp F5 ile kaydeder. Yeni açılışta kasa aynı kartı ve vida durumunu gösterir. Sıkılı kart E ile çıkmaz. Vidayı sol tıkla gevşetince E aynı kartı ele alır. İşlemci takılıyken, önceki işlemci hareketi bulunduğunda, başka bir parça yerinden oynadığında veya özel sipariş açıkken bu kayıt desteklenmez.

## Kaynak ve sınamalar

Teknik kaynak [`34d6802f7ec4e4d329aff98fb8b87b5b9a768a34`](https://github.com/cixanla/PC-Shop-Empire-3D/commit/34d6802f7ec4e4d329aff98fb8b87b5b9a768a34). Unity 6000.3.21f1 hedefli ve tam koşularında başlangıç dosya listesinin SHA-256 değeri `8098d39acd5314ea334b97414abfff05b0204f6a59cdb1fba34638c18b207869` oldu. Assets, Packages ve ProjectSettings altındaki 1.216 takip edilen dosyanın tek yerel farkı kullanıcının önceden var olan `ProjectSettings/Packages/com.unity.probuilder/Settings.json` dosyasıydı. Ayar değişikliği commit dışında kaldı. Testler ve derleme boyunca dosya listesi ve içerikler değişmedi.

Önce dört mevcut EditMode testi geçti ve yeni beş senaryo başarısız oldu. İlk PlayMode denemesinde takılı anakart kaydedilemedi. İkinci denemede gevşek kart geri geldi, sıkılı kartta ekran kartı yuvası ve mandalı eksik raporlandı. Denetim her zaman gevşek vida bekliyordu. Sıkma durumunu montaj kaydından okuyunca iki yeniden açılışta da tüm yuvalar doğrulandı. Aynı kimlikle gizli ikinci kart ve bozulmuş vida konumu denemelerinde kayıt dosyası değişmedi.

Unity komutu `-batchmode -nographics -projectPath <Game> -runTests -testPlatform EditMode|PlayMode -testResults <yeni.xml> -logFile <yeni.log>` ile çalıştı. Hedefli EditMode filtresi `GarageSaveSlotTests`. Hedefli PlayMode grubu satış, kayıt, taşıma, tezgâh, montaj, giriş ve görsel kontrolleri kapsadı. Tam EditMode için filtre kullanılmadı. PlayMode beş ayrı tam ad filtresiyle çalıştı. Her birinin çıkışı sıfırdı. Başarısız, atlanan ve kararsız test yoktu. Kaynaktaki 200 PlayMode metodu test sonuçlarındaki 200 farklı tam adla eşleşti. Hedefli sayılar tam koşuya eklenmez.

| Koşu | Geçen | XML SHA-256 |
| --- | ---: | --- |
| garage-slot | 9 | `9eca2ba61b05de715880c6bc503bff79b49a77409706b656a479a86c526e9d23` |
| hud-play | 23 | `32549a9be4c59cedc8c21babeb4a29565cda5cc9456308cd041a2e29635013bb` |
| full-edit | 1051 | `55e44757aa545e20eecc0422bd05c07929932761925b35b8e47d3a945b6c77d2` |
| play-group-1 | 34 | `ade55dd64360ed9afad5a1364dc5089e0c8e286057d39ae91745df15710802b7` |
| play-group-2 | 43 | `83c0f00d087abcc29545a653bea871b1ca79f9fa4b5ca62b85b7b55afd89cb5e` |
| play-group-3 | 40 | `560db5bb5e8688e7348958061ffb8d405cb6fadb8363b79cb57869bff373a049` |
| play-group-4 | 42 | `4309c9e0422028b334b476cdb72458d80e2c61710721a1c29cc6dfa28ac3e237` |
| play-group-5 | 41 | `2add1c388ce3c696346bfae04510d22e0c49bed4d65274931cdffa08160a652b` |

## Mac geliştirme uygulaması

`PCShopEmpire3D.Editor.StageATechnicalChecks.BuildMacDevelopmentPlayer` 331.338.701 baytlık StandaloneOSX derlemesi bildirdi. `-pse-garage-sale-smoke` ve aynı geçici kimlikle iki `-pse-garage-resume-smoke` süreci sıfır çıkışla tamamlandı. Her birinde 54.999 sent, tek işlem, 10 parça ve tamamlanmış ziyaret doğrulandı. İki yüklemede de anakartı ele alma geçti. Bu üç koşu otomatik ve konum yardımlıdır.

### Pencereden satış, kayıt ve sökme

`python3 Tools/check-garage-sale-macos.py --resume-mount` 1280 × 720 oyun görüntüsünde, ayrı bir geçici yuvada beş işlem ve 61 pencere görüntüsü üretti. Araç oyuncu girişlerini etkin test penceresine gönderdi. Konum atlamadan yürüyüp siparişi teslim aldı, koliyi açtı, ürünü rafa koydu, fiyat yayınladı, müşteriyle görüştü ve tahsilat yaptı. İkinci açılışta satış, üçüncüde anakartın yerleşmesi, dördüncüde gevşek kart ve ardından sıkma, beşincide sıkılı kart, sökme engeli, gevşetme ve sökme doğrulandı. Araç her adımın sonunda kendi açık uygulamasını SIGTERM ile kapattı. Bu kapanışlar normal menüden çıkış kanıtı değildir.

| Kayıt | Montaj revizyonu | Dosya SHA-256 |
| --- | ---: | --- |
| Satış | 0 | `1533beb822c9e881eb3989ede3f0389e4f92b3bdc3103f878875087f5b82c198` |
| Gevşek | 1 | `44db64c86e533f9bcb43de2eedd718a8422e2e571c57019c113718baff1f45ec` |
| Sıkılı | 2 | `f1b18d9e0c1854efd24d3b540ac5500accfc76202fbee2c3709f3a63cd77ff3d` |

Her yeni yazmada önceki dosya korundu. Son sökme kaydedilmedi ve son dosyanın özeti değişmedi. Ayrıca ZIP'ten açılan uygulama ile `--workbench` rotası üç işlem ve 49 görüntüyle tekrarlandı. Kayıt almadan takıp söktükten sonra ilk satış dosyasının SHA-256 değeri `432dc89d149d597e3beb69e021c28d2b66b0b78ef78e66e5454cc5b2e60537dd` kaldı.

### Önceki sürüm ve kurtarma

Önceki uygulamanın otomatik satış denemesindeki 7.565 baytlık gerçek v1 dosyasının kopyası ayrı bir test yuvasında açıldı. Açılış ve duraklatma SHA-256 değerini değiştirmedi. F5 sonrası eski dosya önceki kopya olarak kaldı. Yeni uygulama v2 dosyasını da ayrı bir süreçte açtı.

- v1 SHA-256 `192096412031f477c4ab91d01a8cc8863d1bbb29afdde6d888083211f6ad2347`
- Yükseltilmiş kayıt SHA-256 `2bd3e35429c944f7bd843b0b2c44972b4448c80984abe4851cf61be99e39f061`

Bir başka geçici yuvada bozuk ana dosya ve sağlam sıkılı anakart yedeği kullanıldı. Uygulama anakartı sıkılı halde açtı. Esc ve F5'ten sonra hem bozuk ana kopya hem de sağlam yedek aynı kaldı. Oyuncu klasörü kullanılmadı.

### Paket ve görsel sınırlar

- Yerel `Garage-34d6802/PC-Shop-Empire-3D-macOS-34d6802.zip` 116.671.804 bayt. SHA-256 `cc133b8bc0fe963b4eaf655c756a205d65c134541ae37854a5fbafd9cfd233c4`.
- ZIP geri açıldı. 311 dosya paket diziniyle karşılaştırıldı. macOS uygulaması x86_64 ve arm64 içeriyor. `codesign --verify --deep --strict` başarılı. Geliştirme paketi Steam dağıtımı veya Apple noter onayı anlamına gelmez.
- Sunum derlemesi SHA-256 `2c3c96a305e7b282b8c3c013c8884485ef2450e40482102e18c5c20a70a3511d`. Çevrimdışı HTML rehberine eklenen yedi görsel, koşunun orijinal PNG dosyalarıyla eşleşti. Brave ile ilk otomatik açılış 45 saniyede zaman aşımına uğradı. WebKit ile 1390 ve 390 piksel genişliklerinde yedi adım, başlıklar, görüntü büyütme, ok tuşları ve taşma kontrolleri geçti.
- Pakette `-pse-assembly-workbench-hero-readability-smoke` ile üç tezgâh ve `-pse-retail-checkout-hero-readability-smoke` ile üç satış görüntüsü alındı. İki süreç de sıfır çıkışla tamamlandı. Ölçülen merkezi tezgâh parlaması ve satış alanı parlaması sıfır pikseldi. Kasanın içi oyuncu açısından hâlâ karanlık görünüyor. Parlama sınırını geçmek bu bölgenin yeterince aydınlık olduğunu göstermez.
- Tezgâh görüşünden 1280 × 776 pencere görüntüsünün sol üstüne göre x ∈ [617, 674), y ∈ [394, 457) alanını ölçtük. `secured.png` için her iki rotada da ortanca parlaklık 5/255 çıktı. `tight-return.png` için de 5/255. Ölçüm, her pikselde yuvarlanmış `0,2126 R + 0,7152 G + 0,0722 B` değerini kullanır. Bu değer yalnız aynı pozdaki görsel karşılaştırmaya yarar. Fiziksel aydınlık veya ekran kalibrasyonu ölçümü değildir.

## Depo, bulut ve açık kabuller

[Repository Guard](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48942063427) ve [Portable Domain Tests](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48942063423) teknik kaynak için başarılı. Mac, GitHub Windows ve Ubuntu üzerinde 616/616 taşınabilir test geçti. 202 dosyanın SHA-256 değerleri üç ortamda aynı. Şifreli kaynak yedeği `source-20261212T063413Z-3d7700e30b` geri okunarak 1.483 dosya ve 53 Git referansı doğrulandı. Yerel paket ve geçici kayıtlar bu kaynak yedeğinin dışında.

İnsan oynanışı, fiziksel kumanda, temiz Windows ThinkPad üzerinde IL2CPP/D3D11 ve Intel Iris Xe performansı, Steam kabulü ve doğrulanmış USB kontrol noktası açık. [Sonraki çalışma](../ProjectBible/10_DEVAM_CHECKPOINT.md).
