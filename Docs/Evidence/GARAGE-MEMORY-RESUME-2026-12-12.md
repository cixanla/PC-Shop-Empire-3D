# Garajda takılı DDR5 bellekle devam etme

12 Aralık 2026 · [Issue #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162) · [Taslak PR #163](https://github.com/cixanla/PC-Shop-Empire-3D/pull/163) · [Oyuncu rehberi](../ADR-0087-GARAGE-PLAYER-GUIDE.md)

## Otomatik klavye ve fare denemesi

Mac geliştirme sürümü `98a6a244398a0234caa03b7a71b920b880bc3fab` ile `python3 Tools/check-garage-sale-macos.py --resume-memory` çalıştı. Araç, dokuz ayrı uygulama sürecine işletim sistemi üzerinden klavye ve fare girişi gönderdi. Geçici kayıt yuvasında bir satış, yedi yazma ve 95 pencere görüntüsü doğrulandı. Her kayıt bir önceki dosyayı aynı özetle sakladı. Araç her adımın sonunda kendi açık sürecine SIGTERM gönderdi. Dokuz çıkış kodu da −15 oldu. Normal menüden çıkış, fiziksel kumanda ve insan oynanışı ayrıca değerlendirilecek.

1. Koliyi teslim alıp açtı, kartı rafa yerleştirdi, fiyatı yayımladı, müşteriye danışmanlık verdi, ödemeyi aldı. Müşteri çıktıktan sonra Esc ve F5 ile kaydetti. İkinci açılışta garajı ve kasa özetini okudu.
2. Tezgâha yürüdü. Anakartı gevşek ve sıkılı vidayla, işlemciyi açık ve kapalı mandalla ayrı kayıtlardan açtı.
3. Kilitli işlemciye dokunmadan Northstar D5 belleği E ile aldı. A2 yuvasına sol tıkla hizalayıp G ile oturttu. İki mandal açıkken kaydetti. Sekizinci açılışta iki mandalı sol tıkla kapatıp tekrar kaydetti.
4. Dokuzuncu açılışta RAM yerindeydi. Kilitliyken E ile sökme engellendi. Sol tıkla mandalları açınca E ile belleği alabildi. Kaydetmeden çıkışta son dosyanın özeti değişmedi.

| Dosya sırası | Kaydetme anı | SHA-256 |
| --- | --- | --- |
| 1 | İlk satış | `18efca9dc73b768bbf62c68424060133c5aeb60b8a170588b81a01dfadf0cd1c` |
| 2 | Gevşek vida | `d9119939dcc04debd9541a171b8e66c948b09e3add716b736f53f80a6e0ee1ad` |
| 3 | Sıkılı vida | `3e8ad564ce4025facb377fa0f817b66c1369a4f115313642ddaf2afeb7352e69` |
| 4 | İşlemci mandalı açık | `471905a01b2a6a46be407ddc39b10b7af4491ca0da5398625c791f20d9170b91` |
| 5 | İşlemci mandalı kapalı | `a92fd0fe0589056eb8f26b8d9f3a26798478da140a8c7d942e139c5ef442f5fb` |
| 6 | RAM mandalları açık | `2e674a0d972c835a55f3372aaad88ecc419c216a39cf8e9b41385afbef6235da` |
| 7 | RAM mandalları kapalı | `49e84cfa0b6a2d1e631e7428cd730e042f7d5b5bba78e539a7781fd05279038b` |

Son kayıt 10.790 bayt. İki ayrı otomatik denemede paketten açılan uygulama, açık ve kapalı mandal kayıtlarını okudu. İkisinde de kasa 549,99 €, işlem sayısı 1, stok 10, müşteri çıkış nedeni `Fulfilled` olarak kaldı. İki denemede de E ile tezgâhtaki SSD alındı. Bu iki deneme konumlandırma yardımı kullandı ve iki kaynak dosya da değişmedi.

## Eski dosyalar ve hatalı durumlar

Üç eski Mac sürümünün gerçek geçici kayıtlarının kopyaları, yeni pakette önce yazma olmadan ayrı ayrı açıldı. Her birinin ilk açılışında ve menüye girildiğinde baytları korundu. F5 bir sonraki sıra numarasıyla v4 yazdı. `.previous` önceki dosyaya eş kaldı. Yükseltilmiş üç dosya da yeni bir süreçte tekrar açıldı. Bozuk ana kopya ve sağlam v3 yedeğiyle denendiğinde F5 iki dosyayı da değiştirmedi.

| Montaj bölümü | Özgün SHA-256 | F5 sonrası SHA-256 |
| --- | --- | --- |
| 1 | `192096412031f477c4ab91d01a8cc8863d1bbb29afdde6d888083211f6ad2347` | `a75920b925b7d1e65bb5d00f713b7c7b47124875ac14886561f354c2a83ddbd3` |
| 2 | `422f55de02ffbf6d595050e1ee8478dcb1371ba44aeed82e1d9ce8981f75173b` | `3af0fade370996c3e294cb9a7bbe3afc0373988fa4d1bc9e677f653ce4706f21` |
| 3 | `f6cac0efe5f1fff81fa56de8e543bd4083096cbeeac4114832ec0e4c829b4abb` | `3faebbff22161a325bcfd87d2490a583665022828217bba3c2ba056074f61937` |

- Önceki sürüm üzerinde 18 hedefli EditMode testinin yedisi başarısız oldu. v4 sonrası 18’i geçti. Ters çentik, sökülmüş RAM geçmişindeki bozuk yön, karışmış mandal geçmişi, hatalı uzunluklar, eski stok revizyonu ve desteklenmeyen M.2 işlemleri reddedildi.
- Ek sahne sınamasının ilk derlemesinde test değişkeni aynı adı taşıdığı için CS0136 oluştu. İsim düzeltildikten sonra RAM bağlantı noktası, konumu korunarak işlemci yuvasının altına alındı. Hatayı gösteren ilk testte kayıt düğmesi açık kaldı. Montaj kökü ve alt nesneler denetlendikten sonra aynı sınama geçti.
- İşlemcisiz RAM, kilitli işlemciyle RAM, tekrar yükleme, sökme ve yeniden takma sınandı. İki mandalın her birinin dönüşü ve bellek konumu bozulduğunda kayıt kapandı. Kilitleme ve açma hareketi bitmeden kayıt alınamadı.

M.2 sonrasında geriye uyumluluk denemeleri için `Garage-Test-Saves-v1-v4.zip` hazırlandı. Dört kayıt da izole otomasyon örnekleridir. Ödeme, sıkılı anakart, kilitli işlemci ve kilitli RAM ile ayrı ayrı devam etmeyi sınar. Dosyalar, bölüm sürümleri ve kaynak uygulama özetleriyle birlikte arşivden geri okundu. SHA-256 `10789e5b55f48d1337ac7c1d10bc7faadd2847c6709c90e6ede8d99daee0e96c`. Oyuncunun kayıt dizini kullanılmadı.

## Test kanıtı

Unity 6000.3.21f1 ile tek editör süreci kullanıldı. Mac kaynak dökümünün SHA-256 özeti `46e5a6b25218ed08e140bbf685617daf2a450340b88825811ca3d5490b56079d`. Derleme ile tam test başlangıcındaki dosyalar eş. Kullanıcının ProBuilder ayar farkı yerel koşularda mevcuttu ve Git sürümüne eklenmedi. XML’lerde başarısız, atlanmış veya sonuçsuz test yok. Hedefli koşular tam sayılara ikinci kez eklenmedi.

| Koşu | Geçen | XML SHA-256 |
| --- | ---: | --- |
| memory | 1 | `159e439c6bfa6f21b9fcb018fed58ee62d73abf61f2adb05d8799cb2cb40d15a` |
| socket-edit | 18 | `6aad7ae278d885513ee720c5ba98de9600f3428a45b5d7962fd29c38b895cfb8` |
| hud-play | 52 | `920dafc31a8882626a7635e1e8a51a60fba7b6ebe604c6f12c14882042b901f8` |
| full-edit | 1059 | `d4afd60dd26be4c35a99c72751b79dc319a8d0ab869eecf18e639359804debff` |
| play-group-1 | 36 | `2a0e4cbe869fd6e16820bff55c091adb15f80a5ee2ebdca8c4145dee2f0c7eb4` |
| play-group-2 | 43 | `fd4b70678d111ed6658a455b26582607313a75c224ed40469ed9b3b679da243d` |
| play-group-3 | 40 | `0c38315010d2cd302781ba005a9c05debc3eb000e626804d0363e40a3514534d` |
| play-group-4 | 42 | `8e589aadf3393ab63c0ed998b6caf64c36066b6212882b676a6ec7fca918ae67` |
| play-group-5 | 41 | `14441b3ba29be5c23abe36fb2dd88aaed214b3ad9721e3d6fcc58b377601a233` |

1.059 EditMode ve beş grupta 202 farklı PlayMode testi geçti. Çalışan PlayMode yöntemleri kaynakta bulunan yöntem listesiyle eşleşti. Satış ve iki ayrı yeniden açılış denemesi de sıfır çıkış koduyla tamamlandı.

Tezgâh ve satış için altı görüntü alındı. Tezgâh merkezinde ve satış sahnesinde ölçülen en yüksek parlama pikseli sıfırdı. Satışta en düşük kontrast oranı 1,338 oldu. On bir adımlık rehber 390 ve 1390 piksel genişliklerinde görüntü çözme, büyütme, klavye, bölüm seçimi ve taşma denetiminden geçti.

İlk pencere denemesinde otomasyon işlemciyi almaya çalışırken ekranda RAM istemi vardı. Yüklemede boş işlemci yuvası ve takılı RAM görüldü. Araç artık E tuşundan önce iki parça için de görünen eylem genişliğini sınar. İşlemci yerine RAM görünürse bir kez yönünü düzeltir ve beklenen istem yoksa durur. Önceki yanlış kare 324 piksel ölçüldü ve işlemci kontrolünden geçmedi. Bu deneme başarı sayısına dahil edilmedi. Oyuncunun fare hareketi bu düzeltmeden etkilenmez. Son denemede bu düzeltme devreye girdi ve araç işlemciyi aldı.

İkinci denemede kilitli RAM yerindeydi ve E ile alınamadı. Otomatik karşılaştırma, aynı yazının yatay kenarındaki dört bitişik pikselin 179’dan 178’e yuvarlanmasını hata saydı. Aynı satırda ve iki görüntüde de tam bir çizgiye yaslanan en çok dört bitişik piksel için bu tek ton farkına izin verildi. Dağınık üç piksel, beş bitişik piksel, iki düzeylik sapma, eksik harf pikseli ve yanlış mandal yazısı reddedildi. Sonuçlar yeni bir tam koşudan alındı.

## SSD odağı ve RAM tutuşu

Önceki `1f67ba9` sürümünde 1.059 EditMode ve 202 PlayMode testi ile dokuz açılış geçmişti. ZIP içinden tekrar açılan garajda takılı bellek kilitliyken SSD’yi alma kontrolü başarısız oldu. İşlem çıkış kodu 0 olsa da `stage=remaining-stock` başarısızlık kaydı kabulü durdurdu. PlayMode içinde aynı sorun açık mandalla da yeniden üretildi. Fiziksel seçim SSD’yi bulurken geniş mandal alanı E eylemini RAM’e yönlendiriyordu.

Doğrudan bakış ışını engellenmeden tezgâhtaki SSD’ye çarparsa ve normal nesne seçimi de aynı SSD’yi doğrularsa parça öncelik kazanır. Belleğe bakıldığında mandallar çalışmaya devam eder. İlk başarısız dosyanın kopyası ve açık mandal kaydıyla SSD alma denemesi geçti. Yeni satıştan ve ZIP’ten aynı iki durum tekrar sınandı. Eski sonuçlar yeni koşu sayılarına dahil edilmedi.

Önceki `ramheld-before.png` karesinde dik tutulan modül kameradan 1,35 m uzaktaydı. `ramheld.png` ve `ramaligned.png` yeni yatay tutuşu gösterir. Çipli yüz oyuncuya, çentik aşağıya bakar. 0,52 m mesafe, iki başparmağın kısa kenarlardaki konumu ve modülün yönü ilk alışta, hizalarken ve söktükten sonra kontrol edildi. Yuva, çarpışma geometrisi ve ortak taşıma noktası korunur.

## Paket ve açık kontroller

- Mac paketi `PC-Shop-Empire-3D-macOS-98a6a24.zip`, 120348861 bayt, SHA-256 `1ae4a80912d5d99dd37f20fbf2f6f2da586fba30a74d316f8c5e50c22973a628`. Paket geri açıldı. Dosya karşılaştırması ve imza denetimi geçti. `PSE.Presentation.dll` özeti `387ce54f3139d6a3cad488771fdeccf452c4675f298017ec457e987897d85df4`.
- [Repository Guard](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48960406124) ve [GitHub Windows ile Ubuntu](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48960406134) başarılı. Mac, Ubuntu ve Windows üzerinde 616 test geçti. 202 taşınabilir kaynağın özetleri eşleşti.
- Şifreli teknik kaynak yedeği geri okundu. 1486 dosya ve 53 Git referansı doğrulandı. USB ve belge sürümü için [Issue #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162) kaydına bakın.
- Windows x64 IL2CPP, D3D11, fiziksel kumanda, insan oynanışı ve Steam doğrulamaları açık. M.2, serbest konumlar ve özel PC işi bu kaydın dışında kalır.
