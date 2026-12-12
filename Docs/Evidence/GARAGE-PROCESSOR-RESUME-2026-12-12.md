# Garajda işlemci ve mandal ile devam

12 Aralık 2026 · [Issue #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162) · [Taslak PR #163](https://github.com/cixanla/PC-Shop-Empire-3D/pull/163) · [Oyun kodu f50ced6](https://github.com/cixanla/PC-Shop-Empire-3D/commit/f50ced6ba9679eb3173dfe2734f1a9c9c8c94c6f)

## Oyuncu akışı

Mac üzerinde \`python3 Tools/check-garage-sale-macos.py --resume-processor\` ayrı bir geçici dosyayla yedi uygulama açtı. Normal doğma noktasından yürüme, bakış, mal kabul, raf, müşteri, kasa, ödeme, müşterinin çıkışı ve Esc ile F5 kullanıldı. İkinci açılışta satış incelendi. Üçüncü ve dördüncü açılışta anakart gevşek ve sıkılı kaydedildi. Beşincide işlemci oturtuldu. Altıncı açılışta mandal kapatılıp kaydedildi. Yedincide E kilidi aşamadı. Mandalı açtıktan sonra E ile işlemci ele alındı. Bu son deneme kaydı değiştirmedi.

Test macOS pencere girişleri gönderdi. Konum atlaması ve oyun içi komut kullanılmadı. Her pencere deneme sonunda test aracı tarafından kapatıldı. Bu yedi sürecin çıkışı SIGTERM (-15) olarak kaydedildi. Menüden normal çıkış sınanmadı. 78 pencere görüntüsünün SHA-256 değerleri doğrulandı. Kapalı mandalla açılışta 549,99 EUR, 10 parça, sıkılı vida ve kapalı mandal bildirimi aynı ekrandaydı. Her yazma sonrasında bir önceki dosya doğrulandı. Son dosya 9395 bayt.

| Dosya sırası | Kaydedilen durum | SHA-256 |
| --- | --- | --- |
| 1 | İlk satış | `7da7c23785e9ab78bbf9d1e8f400907b8c1a3f28b3933e625ca966a06b8e9153` |
| 2 | Gevşek vida | `42f1a65bc70e3f096c29ac1855bafa15aeb0c91515f80d0550ac3ee9f1fcb827` |
| 3 | Sıkılı vida | `3a316dbe56aa944b1fa141f11b89158c657b5f1f7836a5bedb1fe973df158e0f` |
| 4 | Açık mandal | `8840804637c82540a3df78729d778a0954eb02bc6342e966db61ff778dae81b1` |
| 5 | Kapalı mandal | `f6cac0efe5f1fff81fa56de8e543bd4083096cbeeac4114832ec0e4c829b4abb` |

| Görüntü | SHA-256 |
| --- | --- |
| cpufocus.png | `c703c7ea1f0de6d8070080c52a6acdf2a5fea3ebca7d1dc8af52774b74631f9c` |
| cpualigned.png | `5f0c6552cfa28d34f2f0b7214ebdd411df7d70408927e1a4cbd6781c75786bec` |
| cpuseated.png | `e8f1ff5744506b7c5861845e35b8e2cee37024cb20ec5a80b07642eb4a68ec6d` |
| open-return.png | `d03dc0edf55d555dd296928bbcc5f8a99330818033419d7d1c2a9e9cb16aedb2` |
| cpuretained.png | `eb455a2965a44a79edad09703ebc48aa2d29f883d2aeb30fd6a9c4742afb83f0` |
| closed-opening.png | `882c227c98adf545ce5fd50a9612dfec7e14af46fbd93ab09a6b0d6b1aa948b2` |
| closed-return.png | `16b244ff0062cccbbedfa7ea69dce4548dbb14eb0a2a57436f9e65e1846ae292` |
| blocked.png | `00ff4ec31fa2f72ebfa7dc93bb84e9acf3959d31f8d58038a1047b4a5003266e` |
| unlatched.png | `e4cb3f35034185faaed0c3081c08c976d4f0ec55020322765ed7661e4216a90d` |
| cpuremoved.png | `adb757845278adf461bbca97b590d84c46f80566e04105820be8a7ebf5b08c9d` |

Eylem metni karşılaştırması iki kenar pikselinde bir tonluk farkı kabul etti. Üçüncü kenar, iki tonluk fark, eksik dolu harf pikseli veya yanlış mandal bildirimi reddedildi. Bu test yalnız standart Türkçe arayüzü, varsayılan fare ayarını ve 1280 × 720 oyun görüntüsünü kapsar.

## Kayıt güvenliği

İlk değişiklik öncesinde 12 hedefli testten 5'i beklenen biçimde başarısız oldu. Önceki envanter sözleşmesinin boş parametreyle kurulması ilk bağımsız koşuda 615/616 verdi. Önceki sürümün belirtilmediği çağrılar korundu. Başlangıç konumu, bileşenlerin açılış sırasından bağımsız olarak işlemci taşınmadan önce yakalandı. Yeniden yüklenen kartın vidası gevşekken işlemci kurtarıldığında aynı parça ilk konumuna döndü ve kayıt yeniden etkinleşti.

Kayıt otoritesi v3 içinde stok revizyonunu, anakartı, soketi ve ortak geçmişi eşler. Stok revizyonu farklı anlardan yanlışlıkla birleştirilmiş bölümleri saptar. Kriptografik bir imza sağlamaz. Elle değiştirilen konum, mandal, geçersiz uzunluklar, eksik veya yanlış geçmiş, eldeki işlemci ve sökülmüş olsa bile RAM montaj geçmişi sınandı. [Dosya sözleşmesi](../ADR-0086-GARAGE-FIRST-SALE-CONTINUE.md).

ZIP'ten çıkarılan uygulama, iki eski gerçek pencere kaydının geçici kopyalarını ayrı ayrı açtı. Duraklatma menüsüne girene kadar baytlar sabit kaldı. F5 sonrası eski dosya birebir korundu ve yeni sürüm başka bir işlemde açıldı. Bozuk ana dosyadan sağlam yedeğe dönüşte F5 iki dosyayı da değiştirmedi.

| Kaynak | Önceki SHA-256 | Açık kayıt sonrası v3 SHA-256 |
| --- | --- | --- |
| v1 satış | \`192096412031f477c4ab91d01a8cc8863d1bbb29afdde6d888083211f6ad2347\` | \`c19afbe59cbfc35551e9134a0aea3877f30860a2d4d67a5300da1f075aaa21cf\` |
| v2 sıkılı anakart | \`422f55de02ffbf6d595050e1ee8478dcb1371ba44aeed82e1d9ce8981f75173b\` | \`a2ea778864477083759617ddb3e9863c71eb83a1d6a81d32006c81857ee8eba3\` |

## Unity ve uygulama

Unity 6000.3.21f1 ile tek editör süreci kullanıldı. Kaynak ve ayar dosyalarının özetleri koşulardan önce ve sonra aynı kaldı. Kaynak listesi özeti \`6fcd9a6d8ca11df0b0ecdf095d1f9c40128a45ab765b2a5da35d527f4af2740d\`. Başlangıçtaki yerel ProBuilder farkının yama özeti \`e032307683a65e875e865a504ceba46042522caa443c1ef16bb095461c7870af\`. Fark Git'e eklenmedi.

- Hedefli 14 EditMode ve 37 PlayMode geçti. Tam EditMode 1.055/1.055, PlayMode 201/201. Beş ayrık grup kaynakta bulunan tüm PlayMode test metotlarıyla birebir eşleşti. Süreç çıkışları sıfır. Başarısız, atlanan ve kararsız test yok.
- Ayrı ve konum yardımlı üç açılışta satış ve iki yüklemede bir tahsilat, 54.999 sent, on parça ve ayrılmış müşteri doğrulandı. Ayrıca paketteki uygulama hem açık hem kilitli işlemci kaydını açıp kalan RAM'i alabildi. İşlemci takılıyken kartı çekmeyi denemedi.
- Üç tezgâh ve üç perakende görüntüsünde ölçülen en yüksek parlama pikseli sıfır. Perakende testinde en düşük yerel kontrast 1,338. Bu ölçüm yalnız bu testin seçili yüzeyleri içindir.

| Unity sonuç dosyası | Geçen | XML SHA-256 |
| --- | ---: | --- |
| socket-edit | 14 | `2b35bd09273b50d2289730ee63a331978b34858a27487057e900357874ed8a2a` |
| hud-play | 37 | `695dc57534e0f6402b9bbb83b39c87a08c1d10bf6dbde7aa69c93775aaefe812` |
| full-edit | 1055 | `dc5431b0757b7b99bbaa48b2107a47a3f39977c5b1322e47e1d009aaaed65fbb` |
| play-group-1 | 35 | `5344ea1b45882be5bf303e3c85d9eeb91cc5ea635e2bc630676ac1a5739d2f36` |
| play-group-2 | 43 | `4a6c85d7101219aab4bc1d9eb6ab3b58a15e033b94da2dfbdd37316140cac1d2` |
| play-group-3 | 40 | `5d86aecf2878015a2aaa724f2ba5fbb2026cabcf53ec52950aa4e86bd1423667` |
| play-group-4 | 42 | `34ff2c804ecdab2d1fa4cfc8df9112d0a27f6fd2c132942d0a2d53c87f0651d2` |
| play-group-5 | 41 | `a4fd70a780577849c2d7e951f583d66793f8e478f13a73b0c2e6fe8c2a85bd0d` |

## Dağıtım ve sınırlar

- [Repository Guard](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48951460553) ve [Windows ile Ubuntu](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48951460540) geçti. Mac ile iki uzaktaki koşuda 616/616 taşınabilir test ve 202/202 aynı kaynak özeti doğrulandı. Bunlar Unity sahnelerini çalıştırmaz.
- Mac geliştirme paketi \`PC-Shop-Empire-3D-macOS-f50ced6.zip\` SHA-256 \`05a23e90672298552e15aed1aa28d5b69723115179fc0a6821fcc114cf2bc647\`. Paket açılıp dosya karşılaştırması ve imza denetimi yapıldı. Sunum modülü \`a310e685e0b528268615a547a91f4a9d88233053168f7ae314a7e28803f84053\`. Çevrimdışı dokuz adımlı rehber 1390 ve 390 piksel genişliklerinde ileri, geri, klavye, büyütme ve ekran taşması açısından doğrulandı. Eski kayıt çıktılarından yedi görüntülü rehber hâlâ üretilebiliyor.
- Yerel kanıt dizini \`TestResults/garage-socket-MnQniwKJ\`, pencere denemesi \`TestResults/garage-window-lijt2zzr\`. Testler otomatik. İnsanla klavye ve fare, fiziksel kumanda, temiz Windows x64 IL2CPP / D3D11, Iris Xe ve Steam doğrulaması açık. Özel siparişler, serbest konumlar ve RAM ya da sonraki montaj adımları bu garaj yuvasının dışında.
