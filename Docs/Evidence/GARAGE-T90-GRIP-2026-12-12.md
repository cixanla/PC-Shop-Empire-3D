# T-90 tutuşu ve tek kullanımlık macun

12 Aralık 2026 · [Issue #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162) · [Kayıt ve sahne](../ADR-0089-GARAGE-COOLER-RESTORE.md) · [Kontroller](../ADR-0087-GARAGE-PLAYER-GUIDE.md)

## Oyuncunun gördüğü hata

Eski tutuşta fanın merkezi kameradan 1,272 m uzaktaydı. Parça söküldüğünde de ilk macunu varmış gibi görünüyordu. Yeni beş sınamanın dördü ilk denemede başarısız oldu. İlk düzeltmeden sonra önizlemede son işlemin hata kodunu bekleyen test hâlâ başarısızdı. Test artık önce anlık önizlemeyi, ardından G ile onay denemesinin hata kodunu ayrı denetliyor. Beş test geçti. İlk ve son XML özetleri `1e23a2d6fe3d7e8629208e5b5419f5b33099b842910c3ddddc72535fcb3dbaa8` ve `fab49807f7dbdc741c62b0497d71e2bb172e44c465e1404ee0f9a13d9be41479`.

İki el gövdeyi kenarlardan tutuyor. Bakış hareketinde fan derinliğinin 0,39–0,53 m, görüntü içindeki dikey konumunun alttan %20–34 aralığında kaldığı, bırakınca ilk konum ve dönüşün korunduğu denetlendi. Yedi kanat tek eğimli modeli paylaşıyor. Çerçeve, göbek ve köşe vidaları ayrı bir modelde birleşiyor. Eski yedi yerel örgünün tek kullanıcıları değiştirildikten sonra sahnedeki gereksiz verileri kaldırıldı. Fanın fiziğine yeni çarpışma yüzeyi eklenmedi.

## Kaynak ve test kapsamı

Teknik sürüm `1ccf04ff7673145c5b8f6e9e1c6144c2b449cfb6`. Unity 6000.3.21f1 ile Mac üzerinde önce beş hızlı PlayMode, ardından hedefli ve tam testler çalıştı. Sahne, kod ve proje ayarları her koşu öncesinde ve sonrasında aynıydı. Unity’nin on iki yeni dosyada boş alan değerlerinden sonra eklediği 56 boşluk temizlendi. Tablo, bu temizliğin ardından yenilenen derleme ve testlere aittir. Yerel ProBuilder tercihi ayrı tutuldu. Assets, Packages ve ProjectSettings dosya özetlerinin SHA-256 değeri `c653a827e9a91c86a9659ed41d0981cbae50099874d65383ff5fc1a19d38c3e5`.

| Koşu | Geçen | XML SHA-256 |
| --- | ---: | --- |
| grip-edit | 193 | `fd69e23fd65bc1ec10c0582c4ba7de2132f62a06e6977c61bc908f07e78f9ecb` |
| grip-play | 32 | `27c7dce8fbeb842f68f97439af3f0b5d2423f6823a8b2a93f898417e9410a9c2` |
| full-edit | 1070 | `8781538cf63be96985f157f35912119f547996fba8f6417963e9949d102413f8` |
| play-group-1 | 36 | `7beb099e47241a98f5f413a2259732e2b85a13650bbbb22257425134becb3a81` |
| play-group-2 | 43 | `70d7e428871159db1ac077c7520015710b1a451b52129bf70fa5e182c920dd8d` |
| play-group-3 | 40 | `30dea353549755d822c4c93432f7de2996dc259b491516f0233e546739dc7527` |
| play-group-4 | 42 | `4d694b35904eceb6db0846f85e3577cc9736684f197ac29e3df2be0fdc90b847` |
| play-group-5 | 46 | `5dc61cae551be6776a91b6170215dbcfaf09b12f43f5aa7d891b7cc4ed3127ca` |

Tam sayımda 1.070 EditMode ve 207 ayrı PlayMode testi var. Hedefli koşular bu sayıya tekrar eklenmedi. Tüm süreçler sıfırla kapandı. Hatalı, atlanan veya sonuçsuz test yok. PlayMode grupları önceki 206 testin tam adları ve yeni `CoolerGripKeepsFanClearAndOriginalWorldPoseAcrossCameraMotion` ile denetlendi.

## Garajda oynama ve geri yükleme

`python3 -B Tools/check-garage-sale-macos.py --resume-cooler` ile geçici bir yuvada Mac pencere olayları kullanıldı. 13 oturum, 11 farklı kayıt ve 134 görüntü denetlendi. Yürüyerek tezgâha dönüş, işlemci mandalı, bellek, M.2, fanı alma, yönünü değiştirme, oturtma, sıkma ve sökme oynandı. Sökümden sonra sol tık ve G ile eski macun kullanılamadı. İkinci sol tık parçayı ele getirdi. Kullanılan stok işareti diskten geri yüklenirken değişmedi. Son iki kayıt ayrı okundu. Her ikisinde de 549,99 € tek tahsilat, 420 € maliyet, 10 farklı stok kalemi ve 180° yön bulundu. Satılmış ürün stokta yoktu.

- Pencere sonucu `1e2257b7b2759ce90ca152d6cced47a8d481ea2183a2732b0415f1b0355b3ec3`
- Elde ve engelli önizlemede görüntüler `57003689a696278da56c760bc20fe9e9bac88d6f3b52d32cddf150024befe5a9` ve `f9005a10404c80a9c575132105c93c89d1199bd324b6d4c34c6a3e59f669ba7c`
- Son iki kayıt `9986b6119fd63a26571b74816f99a2cb1d9f2b6a83a7422a09fdcd9134134107` ve `51bf1f2daa87f22b03e940266d28e05ab055f2b70e5094a3d568a0e79346dab0`
- Uygulama sunum katmanı `a655801663313231326424326933e4d19946b739744fedbf15e65b273155fe23`

Ayrı otomatik denemede satış ve iki yeniden açılışta kasa ve stok değişmedi. Soğutucu testinde yön, çapraz sabitleme, tekrar oturtma, kilitli parça ve kimlik denetlendi. Beş eski kayıt önce olduğu gibi açıldı, açıkça kaydedildiğinde v6'ya geçti ve yeniden açıldı. Önceki dosyalar korundu. Bozuk ana kayıttan kurtarma sırasında sağlam yedeğin üzerine yazılmadı.

## Dağıtım ve açık kontroller

Mac geliştirme paketi `Garage-1ccf04f-T90Grip/PC-Shop-Empire-3D-macOS-1ccf04f.zip` · SHA-256 `50aca4d9fefb5088bc7f75bdde9dd838f59d18878e1eeeba0a920c4aec27e200`. ARM64 ve x86_64 arşivi açıldı, dosya karşılaştırması ve imza denetimi geçti. Ayrı v5 SSD kaydıyla hem derleme hem açılan kopya yedişer defa çalıştırıldı. 20 adımlı çevrimdışı rehberin görselleri ve geçişleri WebKit'te 390 ve 1390 piksel genişliklerinde doğrulandı. Önceki 7, 9, 11, 15 ve 18 adımlı sürümler korunuyor. Rehber yedi hatalı girdiyi, ekran denetimi on altı hatalı örneği reddetti.

[Depo denetimi](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48996305184) ve [Windows ve Ubuntu testleri](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48996305169) geçti. Üç platformda aynı 204 ortak dosya ve 621 test doğrulandı. Şifreli teknik yedekte 1517 dosya ve 53 Git referansı geri okundu.

Her pencere kapanışında sekiz `prematurely finalized` uyarısı sürüyor. Nedeni belirlenmedi. Pencere adımları otomatikti. İnsan oynanışı, fiziksel kumanda, gerçek Windows x64 IL2CPP/D3D11 ve Iris Xe, Steam ve tam arşiv doğrulamaları açık. Yeni macun sürme ve ekran kartıyla devam etme henüz bu kayıt akışında yok. Issue #162 açık, PR #163 taslak.

## USB üzerinde hızlı teslim

Mac'e bağlanan kayıtlı Intenso Alu Line bellekte N4 ve T-90 tarihsel paketleri ayrı ayrı yeniden okundu. Bu sürümün kaynak ZIP'i, Git paketi, Mac uygulamasının ZIP'i, çevrimdışı rehberi ve test dosyaları ayrı bir PC Shop Empire 3D dizinine yazılıp SHA-256 ile kontrol edildi. Tüm eski test arşivlerini kapsayan bir disk kopyası hazırlanmadı.
