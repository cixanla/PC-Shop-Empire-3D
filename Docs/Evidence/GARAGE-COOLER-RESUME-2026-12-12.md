# T-90 soğutucuyla satış kaydına dönme

12 Aralık 2026 · [Issue #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162) · [Kayıt sözleşmesi](../ADR-0089-GARAGE-COOLER-RESTORE.md) · [Oyuncu rehberi](../ADR-0087-GARAGE-PLAYER-GUIDE.md)

## Hata ve düzeltme

İlk iki denemede takılı soğutucu için yazma reddedildi ve sahne açılınca dört vida tek konuma düştü. Aynı iki test düzeltmeden sonra geçti. Ek kontrollerde sahne dört defa yeniden yüklendi. Sırasıyla gevşek, sabit, yeniden gevşek ve sökülmüş parça ile kullanılmış macun durumu denetlendi. Geçersiz köşe, braket, işlemci bağlantısı, sahte macun bilgisi ve ekran kartı geçmişi denemeleri de kapsandı.

## Unity ve uygulama

Teknik kaynak `dc5b153244a38322af4e2e107bd8703ebe5f29ea`. Mac üzerindeki hedefli test, tam test ve uygulama derlemesinde Assets, Packages ve ProjectSettings dosya özetlerinin listesi aynı kaldı. SHA-256 `f44cd7b043d36b1953d5a07bc7ed46aa0f18c4d824fc1bdd598dd8c1f7fad482`. Önceden mevcut yerel ProBuilder tercihi Git’e alınmadı. 1.070 EditMode ve 206 ayrı PlayMode testi geçti. Hedefli koşular bu sayılara ikinci kez eklenmedi. Bu sekiz test sürecinin tamamı sıfır çıkış koduyla kapandı. Hatalı, atlanan veya sonuçsuz test yoktu.

| Koşu | Geçen | XML SHA-256 |
| --- | ---: | --- |
| tim-edit | 193 | `8ea795eee66a983d61d51e7df46bbf4122b03a7abca35f1f472dc9685d5a8862` |
| tim-play | 31 | `7e74e997f46c36aa13fe691217459d4b97aba0d6e8870681bd307ff6df28aa57` |
| full-edit | 1070 | `26bfe03b5b792712b048063b992bc983453820e7ac0418c5946a02a79f87cad0` |
| play-group-1 | 36 | `b1fe63d4c0ace38b12f1f9d9c07b5d088005b6b95623cd59be44d0bd38164c74` |
| play-group-2 | 43 | `a75ecb7dd761c6be2a87541ada686f898febfc555a71dade0a31aa145ff6fc05` |
| play-group-3 | 40 | `819b7f23e048d7c285fca73fe262717922a5c8d234b691fd75e72286cdea0c5a` |
| play-group-4 | 42 | `2f2a4f1d22f849f9440c9334b374caa026c94eb13941a2500d894d003c5d10f2` |
| play-group-5 | 45 | `c42beb818ad9eed8ec2e35577c00e1462a88afeb1fbb362f92b7168d356298a1` |

Mac geliştirme uygulamasında bir ilk satış ve iki yeniden açılış tamamlandı. `-pse-cooler-smoke` çapraz sıkma sırası, işlemciye bağlantı, yön kontrolü, ikinci oturtma engeli, sabitken sökme engeli ve kurtarma kontrollerinden geçti. Yardımlı konumlandırma kullanılan bu denemeler ayrı tutuldu.

## Oyunun kendi penceresinde otomatik deneme

`python3 -B Tools/check-garage-sale-macos.py --resume-cooler` yalnız geçici kayıt kimliğiyle başladı. Mac klavye ve fare olaylarıyla yürüyerek mal kabulden raf ve kasaya, oradan anakart, işlemci, RAM, M.2 SSD ve T-90 montajına ilerledi. Her parçada gevşek ve sabit durumları açıldı. 13 uygulama süreci normal kapandı. 11 ayrı kaydın ve 131 görüntünün özetleri doğrulandı. Sonuç dosyasının SHA-256 değeri `cb25d7acbd3a4313bd335ffe06d3b40d6a9da044fc9c0dafb3cbb185dd523d10`.

- Gevşek soğutucu kaydı `26ffdc044bba61156c31d65506f3aaafeb03c89963cd6ec88d8f65aa8d3df262`.
- Sabit soğutucu kaydı `3dc0484e380a36c7899174a04e88225666d1898dd8217a9ff1f9a174ee705290`.
- İki dosya oyun dışında da okundu. Aynı on seri numarası ve aynı ödeme bulundu. Satılmış ürün stokta yoktu. Maliyet 420,00 €, tek ödeme 549,99 €, brüt sonuç 129,99 €. Soğutucu 180° yönünde ve macun kullanılmıştı. Sabitken E ile sökme engellendi. Sol tıkla gevşetip E ile alma çalıştı.

## Eski kayıtlar ve arşiv

İlk uyumluluk denemesinde üçüncü uygulama kapatılırken test aracı ön plandaki pencereyi doğrulayamadı. Oturum zorunlu sonlandırıldı ve başarılı sayılmadı. Sonraki koşuda doğru pencere beklenerek beş eski sürümün her biri önce değiştirilmeden açıldı, açık kaydetme komutuyla v6’ya taşınıp tekrar yüklendi. Önceki dosyalar bire bir korundu. Bozuk ana dosya kopyasında yedekten dönüş ve yazma engeli doğrulandı.

Mac ARM64 ve x86_64 geliştirme paketi `Garage-dc5b153-T90/PC-Shop-Empire-3D-macOS-dc5b153.zip`. SHA-256 `d676324c6b944ed3d57fe2e8fa89577a2862639dc7f24f3b4129dbe98dd6ffb2`. Arşiv açıldı, dosyalar karşılaştırıldı ve imza denetlendi. Açılan kopyada ayrı v5 kaydından başlayan yedi yardımlı oturumda soğutucu takıldı, sıkıldı, gevşetildi ve ekran kartı ele alınabildi. 18 adımlı çevrimdışı rehber 390 ve 1390 piksel genişliklerinde sınandı. Beş rehber kapsamı ve altı hatalı girdi, dört geçerli ve on iki değiştirilmiş ekran ipucu denetlendi.

[Repository Guard](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48982474234) ve [taşınabilir testler](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48982474217) geçti. Mac, GitHub Ubuntu ve Windows sonuçlarında aynı 204 dosya ve 621 geçen test doğrulandı. Özel şifreli yedekten 1.501 dosya ve 53 Git referansı denetlendi. Yedek sürümü `source-20261212T135650Z-f7e44ee9d2`.

## Açık kalanlar

Eldeki T-90 eldivenlerden uzak görünüyor. Her normal pencere kapanışında önceki sürümde de görülen sekiz `prematurely finalized` uyarısı var. Nedeni belirlenmedi. Fiziksel oyuncu ve kumanda, gerçek Windows x64 IL2CPP/D3D11 ve Iris Xe, Steam, USB doğrulamaları açık. Issue #162 sürüyor.
