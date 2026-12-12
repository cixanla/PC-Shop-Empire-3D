# Garajda satış ve kayıttan devam

[Issue #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162) için otomatik doğrulama. [Kayıt sözleşmesi](../ADR-0086-GARAGE-FIRST-SALE-CONTINUE.md).

## Menü öncesindeki kasa ve stok sürümü

Kaynak `49859ad4f23c90311593981525ddd274073c7993`. Unity 6000.3.21f1 ile Mac üzerinde 1.037 EditMode testi ve beş grupta 198 benzersiz PlayMode testi geçti. Hata, atlama ve belirsiz sonuç yok. Her grubun komutu, PID, çıkış sonucu ve kaynak karşılaştırması yerel test dizininde saklandı.

| Koşu | Geçen | XML SHA-256 |
| --- | ---: | --- |
| full-edit | 1037 | `cf3e8286cc2e8988b1bb27cf00ea55c7f5536e612c88bb0146846a4b61d801bb` |
| play-group-1 | 32 | `53ccb45b6969bdc503d636875dbdf3df79de3438ed552d03f16910d5dd5dad27` |
| play-group-2 | 43 | `9db926515ed7e08792252d5634cba80d3860dbb07648e61ce9d41d5946ef5572` |
| play-group-3 | 40 | `baac5fb35230ae9d2e8ea875f9cda245faadaff614b022aa6e446979445bb868` |
| play-group-4 | 42 | `f4ee2977e0a80dde778b58bda62c1a954311e7c1bb9650347e1220d45de3f84a` |
| play-group-5 | 41 | `f59d78797e2e516c3012c79b11acac2111cd16b6ce87efad733baa1664227f41` |

Mac geliştirme uygulamasında özel PC teslimi, nakit tahsilat, on parçanın stoktan düşmesi ve ödeme tekrarının etkisiz kalması doğrulandı. Bu test yeni kayıt menüsünü kapsamıyor. [Bulut doğrulaması](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48922438306) aynı sürümün taşınabilir oyun mantığını Ubuntu ve Windows üzerinde çalıştırdı.

## Duraklatma menüsü ve ilk satıştan devam

Teknik sürüm `bdbfe77e156d14554d45c9989d37787fcb33aa34`. Mac geliştirme uygulaması, hedefli testler ve tam Unity koşusu aynı 1209 yerel girdiyle yapıldı. `Assets`, `Packages` ve `ProjectSettings` için dosya yolu ve SHA-256 listesinin özeti `80fec57584ddf282691b55c820ac1a3b6d462298d273e3cf04aa2fa001fa1f24`. Başlangıçta var olan yerel ProBuilder ayarı korundu ve commit'e eklenmedi. Hiçbir koşu girdileri değiştirmedi.

Unity 6000.3.21f1 için `-batchmode -nographics -runTests -testPlatform EditMode` ve aynı komutun PlayMode karşılığı kullanıldı. Hedefli EditMode filtresi `GarageSaveSlotTests;CustomerOfferDecisionActionSnapshotTests;RetailCheckoutAuthorityTests;RetailBasketAuthorityTests;CheckoutSettlementAuthorityTests`. İlk PlayMode liste denetimi dosya adıyla sınıf adını karıştırdığı için Unity başlamadan durdu. Düzeltilen listede paketleme, devir, klavye, kumanda ve yeniden başlatma için dokuz tam ad doğrulandı.

Tam EditMode 1.043/1.043. Önceki 198 PlayMode senaryosuna `SavedSaleReopensTwiceWithoutRestockingAndMotherboardCanBePickedUp` eklendi. Beş ayrı süreçte tam ad filtreleriyle 199/199 benzersiz sonuç var. Her XML, beklenen ad kümesi ve süreç çıkışı ile doğrulandı. Sıfır hatalı, atlanan veya belirsiz sonuç. Hedefli koşular bu toplama eklenmedi.

| Koşu | Geçen | XML SHA-256 |
| --- | ---: | --- |
| garage-edit | 70 | `ec3b3377d791155f764912e8fa6393de8882cf605e51cf5e6c00b6c62669d8cc` |
| full-edit | 1043 | `4b2e0eb8973b6817a4997a9ae4d712344ce5e21d6e1ec0d72aecb0b4b0d5a658` |
| garage-play | 9 | `1ce6dec75e3129e89ea3e5be3183cc1f3efd3c0561814fa9b37cfa8e55ec8ac8` |
| play-group-1 | 33 | `8a5f48fa4b50cc890ca0e84330b819c16ba15cd34319681a33c566d4dd0f914e` |
| play-group-2 | 43 | `d6659d836b596f249dbbd188a07bb0652184a3ab5844ab98c74da97ba4c244eb` |
| play-group-3 | 40 | `c83fe3c443b364d6f3bcb43072ec11f39d7ff4bee4210d7aded00760dd4862f0` |
| play-group-4 | 42 | `3c52b7cd4ec914223229d902f9eba17abb57f6e633c445c3b8d78d878bc58019` |
| play-group-5 | 41 | `e9282755de4f301f650769cf57223617cda4017182b26c83dc85eb9cbb3d3a06` |

### Uygulama

`PCShopEmpire3D.Editor.StageATechnicalChecks.BuildMacDevelopmentPlayer` ile 331.192.405 baytlık x86_64 ve arm64 geliştirme sürümü üretildi. İlk üç denemede uygulama çalışıyor ama teslimat kabulü ilerlemiyordu. Klavye, odak ve duraklatma kaydı doğruydu. Müşteri teslim alanı elde paket yokken kolinin E girdisini işliyordu. Bu durumda E artık koliye ulaşır. İlk başarısız denemelerin uygulama günlükleri aşağıdadır.

- Deneme 1 — `c6e91f95efc22fc1b28c992ef482b27a151e2aa9a43a4a87f5bd4364506f08be`
- Deneme 2 — `9ce598e02f58721d7c4529dc77a10e4a084ef312a333a752fcdccd34c3fcf18a`
- Deneme 3 — `b57a67d611390f9dc6ebfe51d8792ba3ea49d4cf07a5cf9981ad59c283c27c39`

Düzeltme sonrası tek geçici kayıt kimliğiyle bir satış ve iki ayrı yeniden başlatma yapıldı. [Çalıştırma seçenekleri](../ADR-0086-GARAGE-FIRST-SALE-CONTINUE.md). Her seferinde tek tahsilat, 549,99 EUR, on seri parçalık stok ve müşterinin tamamlanmış ziyareti doğrulandı. Her yeniden açılışta anakart alınabildi. Üç süreç de kod 0 ile çıktı.

| Günlük | SHA-256 |
| --- | --- |
| garage-build | `bf2d7d84917a4b4e96fac7f463304c675eda8a9861788697441a507d29c297fa` |
| sale | `aac8ca87a32c4a55e375c1aa9779db7781f71b7345617ed57f594b60489a0699` |
| resume | `f2b826e71092c62fb06530c3c1c0d2452bd9ca645236ac59e2086ed051d43dbc` |
| resume-2 | `0ed84933f2f887576321b3a968027c09a2b5c11c40ba3f27a6044a2c5a603b01` |

Ek pencere kontrolünde tamamlanmış satışın bağımsız kopyası kullanıldı. macOS üzerinden yalnız oyunun işlemine gönderilen Esc menüyü açtı, F5 dosyayı yeniledi. Önceki kopya ile ilk kayıt bayt bayt aynı. Kayıt mesajı görüntüsünün SHA-256 değeri `af14439b12ad9032542e3bcbba6fd6c9bc09e8f9357b549c7e899b9d3d5a5483`. Bu pencere ölçümden sonra test aracıyla kapatıldı. Açılış görüntüsünde muhasebe satırı kesiliyordu ve kutuların arkasındaki istasyon metinleri üst üste geliyordu. Bu iki sorun bir sonraki arayüz değişikliğinin konusu.

### Bağımsız doğrulama ve sınırlar

[Repository Guard](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48926022392) ve [oyun mantığı testleri](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48926022487) geçti. Mac ile GitHub Ubuntu ve Windows işçilerinde 202 kaynak dosyasının içeriği eşleşti. Her ortamda 616/616 test geçti. Şifreli kaynak yedeği geri okundu. Yerel Mac geliştirme uygulamasının arşivi açıldı, dosyaları karşılaştırıldı ve imzası doğrulandı.

Bu sonuçlar otomatik giriş ve konum yardımı içeriyor. Gerçek oyuncu rotası, fiziksel gamepad, ThinkPad üzerinde Windows IL2CPP/D3D11 ve USB kontrolü açık. #162 devam ediyor.
