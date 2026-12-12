# İlk satışta yön bulma ve ürün taşıma

[Issue #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162) · [Oyuncu rehberi](../ADR-0087-GARAGE-PLAYER-GUIDE.md) · [Önceki kasa ve kayıt kanıtı](GARAGE-FIRST-SALE-CONTINUE-2026-12-12.md)

## Yönlendirme ve kayıt menüsü

Teknik kaynak `993156b7f9d84063c2be9094746c07415a1aabd1`. Hedefli ve tam testlerde Assets, Packages ve ProjectSettings dosya özetlerinin aynı olduğu doğrulandı. Liste özeti `752608589b442d684ed1dff545f2ecf10208fe6f6376b952e95bef2f432db943`. Mac’te çalışma ağacında önceden bulunan ProBuilder kullanıcı ayarı korundu ve commit dışında kaldı.

| Koşu | Geçen | XML SHA-256 |
| --- | ---: | --- |
| hud-edit | 6 | `8b2cbeb8d23fb61af6362293f1d9f64515f60d301a7d8539cc4cc69e79c7d10b` |
| hud-play | 5 | `372fb415287dac3b67c32191e506537dd480abcb53c99b1005f6788664d987d0` |
| full-edit | 1045 | `6520dc4c0cc4edf13a6419720330a00d07a330cc1d8f2630943dd926f4ec09b6` |
| play-group-1 | 33 | `6af61ec7fcdbca6d461606cac86a97422589e5508d9a000f96bd74b69ce4b6e1` |
| play-group-2 | 43 | `f6951285574e540cebb75ab50f1d8cdc109c4f15574355942809c993da1276ce` |
| play-group-3 | 40 | `b94710e174bc0cc1265044d405226140fe8e9d3447053855f841dfe3a2c1eab7` |
| play-group-4 | 42 | `c1786b9626f1f66f942a526f89480239f571228d5c2aae5653ce1ea1c3ddd9c2` |
| play-group-5 | 41 | `e0359c92e0ea79e54447c98cb1de77624e6ce2e308d25ea2cd0eef137ff21228` |

Mac Universal uygulamasında bir satış ve iki ayrı yeniden başlatma yapıldı. Kasa 549,99 €, ürün maliyeti 420 €, brüt kâr 129,99 €. Yüklemeler sonunda bir tahsilat, on montaj parçası ve tamamlanmış müşteri korundu. İki yüklemede de anakart alınabildi. Ayrı geçici kayıtlarla menünün klavye ve fare yolları, satış öncesi kayıt engeli, önceki kopyayı koruma ve yeni garaj onayını iptal etme denendi. İlk pencere denemesinde yalnızca fareyle üzerine gelme gözlendi. Olumlu tıklama sonucu öndeki oyun penceresine gönderilen olaylardan alındı.

[Repository Guard](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48929258861) ve [Portable Domain Tests](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48929258681) geçti. Mac ile GitHub Ubuntu ve Windows test işçilerinde 616 testin tamamı geçti. 202 taşınabilir kaynak özeti karşılaştırıldı.

Ancak bu sürümde normal başlangıçtan mal kabule yürürken pano metni taşıyordu. Ürünü aldıktan sonra A rafına ilerleyince kartonun yüzeyi görüşü kapatıyordu. Bu iki gözlem otomatik satış rotasının dışında yapıldı.

## Elde ürün ve A rafı

Teknik kaynak `b6208064e608672b0d9064a4126f5923e143f9ac`. Yeniden derlenen Mac uygulamasında, hedefli testlerde ve tam koşuda kaynak listesinin SHA-256 değeri `08f959bf49c8fecc2e97e1f9f51f7eb1ad853ff3ac2e815e97ddaaa13b627312`. Git kaynaklarıyla karşılaştırmada ProBuilder yerel ayarı ve Finder'ın gizli dosyaları ayrı tutuldu. Tüm Unity işlemleri sıfır koduyla çıktı. EditMode'un tümü tek çalıştırmada, PlayMode ise önceki koşudaki 199 tam test adı ile beş ayrık grupta koştu. Yeni test, dar rafta kenar isabeti, 90 derece dönüş, engel ve rafı ıskalama durumlarını kapsar.

| Koşu | Geçen | XML SHA-256 |
| --- | ---: | --- |
| hud-edit | 29 | `628c9b9eb9043ca594b3cea9cdce372450c8989e3c5c459f4deb72006845a902` |
| hud-play | 14 | `2a905781891baca050e87b44ef267e575a1c4371aea24f88d94eb671705bca2a` |
| full-edit | 1046 | `e2a84de138e2a3690b8983090a51e91a2f301574a276db01f4e6502144de36e3` |
| play-group-1 | 33 | `1f34b19d445787600449618fff70af34f53a57e5cdfd4a1ec61890eedc368bbf` |
| play-group-2 | 43 | `b178afe5a419008f4c419a217376f39404949fd54df3b598c50a7728a7090ac3` |
| play-group-3 | 40 | `f24bfabf03b85d1c49c15ce938aabb8b0305d343c0cda53129576541218e7c61` |
| play-group-4 | 42 | `081a5802e3bc0edeac429fc96c9e9379047c7eb23f3ccc12c5ad34e381b9781d` |
| play-group-5 | 41 | `999c49365ef016c34a38b6a3b8b1052f674966b347b9ea10ce68e3c5249b7853` |

- Komutlar Unity 6000.3.21f1 için `-batchmode -nographics -projectPath <Game> -runTests -testPlatform EditMode|PlayMode -testResults <yeni.xml> -logFile <yeni.log>` biçiminde. Hedefli ve bölünmüş testler tam adları eşleyen `-testFilter` kullanır. Hedefli sonuçlar tam testlerin alt kümesidir. Aynı test iki kez toplama eklenmedi.
- Hedefli EditMode kapsamı kayıt yuvası, yön ve etiket, fiziksel taşıma, yerleştirme çözücüsü, dolu raf ve garaj sahnesi. PlayMode kapsamı satış ve yükleme, klavye, fare, sanal kumanda, taşıma arabası, engelli bırakma, raf, istif ve okunabilirlik.
- Unity derlemesi `StandaloneOSX` için 331.208.069 bayt bildirdi. Mac uygulamasının imzası ve iki mimarisi kontrol edildi. ZIP açılıp hem uygulama hem içerdiği dosyalar kaynaklarıyla karşılaştırıldı. Arşiv 111.572.164 bayt, SHA-256 `a87a8d36af3cced45f551278c5285aadaa3d6cf75de7ce5bcb63da3992b16dc0`.
- Otomatik satış ve iki yükleme için üç ayrı uygulama işlemi çalıştı. Her birinde 54.999 sent, tek işlem, on parça ve tamamlanmış ziyaret doğrulandı. İki yüklemede de anakart alınabildi. Ayrı geçici yuvalarda menüden kaydetme, yeni garajdan vazgeçme, kaydı koruyarak boş garaj açma, erken kaydı engelleme ve hasarlı ana dosyada önceki kopyayı salt okunur açma denendi.
- [Repository Guard](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48932401143) ve [Portable Domain Tests](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48932401163) başarılı. Windows ve Ubuntu işçilerinin TRX çıktıları indirildi. Mac'te daha önce çalıştırılan aynı 202 kaynak dosyasıyla SHA-256 eşliği ve üç ortamın her birinde 616 geçen test doğrulandı. GitHub işçilerinde Node 20 ile tanımlı eylem için sürüm uyarısı var.
- Otomatik şifreli [kaynak yedeği](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/releases/tag/source-20261212T044716Z-88665d4343) 1.472 dosya ve 53 Git referansı içeriyor.

## Mac üzerinde oyunun normal girişleriyle satış

1280 × 720 pencerede uygulama boş bir geçici kayıt yuvasıyla başlatıldı. Yuva seçimi için tek ek oyun seçeneği `-pse-garage-save-test=<benzersiz kimlik>` idi. Otomatik satış komutu, doğrudan oyun API'si ve konum atlama kullanılmadı. macOS girişleri yalnız ön plandaki test penceresine gönderildi. Fareyi çevirirken W basılı tutuldu. E ile teslim alma, açma ve alma, yürüyerek rafa gitme, sol tık ve G ile yerleştirme, E ile fiyatı yayınlama, müşteriye dönüp E ile görüşme, karta dönüp G ile rezervasyon, yürüyerek kasaya gitme ve iki sol tıkla ödeme tamamlandı. Esc ve F5 sonrasında uygulama işlemi sonlandırılarak aynı yuvayla yeni işlem açıldı. 7.565 baytlık dosyanın SHA-256 değeri yükleme öncesi ve sonrası `07a9a29154eae4af9eb8ac96c19ebd39e8ea8f3c5c3e0cb733586e324f3c1d2d`. Duraklatma ekranında 420,00 € maliyet ve 129,99 € brüt kâr görüldü.

| Mac pencere görüntüsü | PNG SHA-256 |
| --- | --- |
| Başlangıç | `68c2ffda4127cfb5d54b17e2b6cea8dbdb12b6f90f2ecd9513cf2ec5471187b4` |
| Mal kabul | `d7c7122ce36fd9587c29dee2142a63f08efb0f55caf3aa052bb917ea189a95b5` |
| Elde ürün | `cc21171cf1239e001a34f71da0e034cfb5a38b183d441ea7010cef607113444b` |
| Raf önizlemesi | `18f24af3e08132514e19409e00d948d2a1a85089fcf80499bcabb3dcd888d93d` |
| Fiyat yayını | `6a13aa79f1abcb16b3819b392b89639955f87fecfd4416c2d71b6fccf5eb0c90` |
| Sepet | `89cfbe860c6d81d8618ff9306843293011fc9859ef05e60eeee874159a4000cf` |
| Ödeme | `26d7fe271b45af4a60dfd248e3af16e4fc185c8ef1b8d180e4ead0516d5460e3` |
| F5 kaydı | `781ed7b5633622dd5d19c3acb8432e67fee7a28092ec176cac5a7b8404ee952e` |
| Yeni işlemde açılış | `f2718eac34ad4fa1f08fb61cc2589cecc131861947dc7c5305bddd34bd9f0996` |
| Kayıt menüsü | `f2bee9d573d4aa2a9325713f479ef180199fba57e21ab24276f454af82e68139` |

Bu sürümde kasanın arkasındaki müşteri durum yazısı panodan taşıyor ve tamamlanan satış için eski rezervasyon bilgisi görünebiliyor. İki elde henüz basit bloklar var. Yerel test klasöründe uygulama ve giriş kayıtları, XML, komutlar ve görüntüler ayrıdır. Yapay girişler insan kabulü sağlamaz. Fiziksel kumanda, temiz ThinkPad IL2CPP/D3D11 ve kimliği doğrulanmış USB kontrol noktası açık.

## Eldivenler, satış panosu ve paketlenmiş Mac uygulaması

Teknik sürüm `0dfd4560bf1beeb461a5ea659fcbaa92042a4793`. Testlerdeki kaynak listesinin SHA-256 değeri `cae7016633337375ca4dd855c5a40fcecbe46dd82b405abdd9dce22c699a6a41`. Başlangıç ve bitiş özetleri karşılaştırıldı. ProBuilder kullanıcı ayarı korundu ve değişiklik paketine alınmadı.

| Koşu | Geçen | XML SHA-256 |
| --- | ---: | --- |
| hud-edit | 30 | `1729fbdbf844d6710b674d26a52d30f9c624c5b221c167998c174dfd8270dd06` |
| hud-play | 19 | `00d9fac5dcc973bbf4978ea1113db6657896b40030047d1d2f197fd5165fa683` |
| full-edit | 1046 | `7a6d60356d4c7a8275d3b1d2862dcd41d3120424a1aa77e4a0664631e2fc05e1` |
| play-group-1 | 33 | `cbab4922c4a9c149c394007786ac8357f6e3f68a40c96ae47bae10c2b9a9b098` |
| play-group-2 | 43 | `d8fde32b32b32b259cccdfa33fc0f574277c5be256c017885202737254eb0d00` |
| play-group-3 | 40 | `6774f68a9a7b2465c1a4214998733dc51b3f86dfbfa2e14f63ea3a538ecf072e` |
| play-group-4 | 42 | `c21c7c566e6d021d466ccf1b608a8a5303007554443d4276f1ea739b712e3bc1` |
| play-group-5 | 41 | `c58e9b99aa036b7b81c282f21878f105c1aaf4abbfd135aaf8475a9446a39ae1` |

- Unity 6000.3.21f1 için `-batchmode -nographics -runTests -testPlatform EditMode` veya `PlayMode` kullanıldı. Hedefli 30 ve 19 test tam kümelerin içindedir. Hedefler taşıma, sahne, mal kabul, raf, sanal kumanda, müşteri kararı, satış, yeniden yükleme ve görünürlük. Tam EditMode filtrelenmedi. PlayMode gruplarında tam adla eşleşen 199 ayrı testin tümü çalıştı. Kaynak değişimi, eksik test, başarısızlık veya atlama görülmedi.
- Mac Universal uygulamasında bir satış, iki ayrı yükleme ve iki kez anakart alımı doğrulandı. Her yüklemede tek işlem, 549,99 € kasa, on parça ve tamamlanmış müşteri görüldü. Bu üç koşuda test kodu konumlanmayı kolaylaştırdı. Ayrı geçici kayıtlarda Esc ve F5, fareyle kaydetme, yeni garaj onayından vazgeçme, satış öncesi kayıt engeli ve önceki sağlam kayıt üzerinde yazma koruması da geçti.
- HUD kapalı üç sahne için `-pse-retail-checkout-hero-readability-smoke` parlayan piksel sayısını sıfır ölçtü. Müşteri, raf ve kasa karelerindeki kontrast oranları 1,338 / 1,800 / 2,069. Doğal rota görüntülerinde 1280 × 720 oyun alanının x %15–90 ve alttan y %15–80 kesitinde her üç kanalı da 250 üzerinde olan piksel sayısı, ürünü taşırken 864’ten 52’ye, kasa ekranında 929’dan 52’ye indi. Kamera hareketi zamanlamaya bağlı olduğundan bu ölçümler yaklaşık görsel karşılaştırmadır.
- [Repository Guard](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48935413046) ve [Portable Domain Tests](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48935413100) geçti. Windows ve Ubuntu TRX çıktıları ile Mac koşusunun her birinde 616 test geçti. 202 taşınabilir kaynak özeti aynıydı. [Şifreli kaynak yedeği](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/releases/tag/source-20261212T051914Z-7ff770a6a5) 1479 dosya ve 53 Git referansı içeriyor.

### Pencereden yürüyüş ve yeniden açılış

`PC-Shop-Empire-3D-macOS-0dfd456.zip` yerel geliştirme paketinin SHA-256 değeri `4f0358957420e5e6e2b51b11a6b29548620375c48497d5d90a9dc6a018f94c0a`. Paket yeniden açıldı ve dosyalar, imza bütünlüğü ve iki mimari doğrulandı. Steam dağıtım paketi henüz hazırlanmadı.

```bash
python3 Tools/check-garage-sale-macos.py --app "../Builds/Local/Garage-0dfd456/Prototip/PC Shop Empire 3D.app"
```

İlk denemede pencere içeriği hazır olmadan giriş başladı. Araç artık ilk oyun görüntüsünü bekliyor. Başarılı koşu `garage-window-wcby_bya` içinde 37 görüntü özeti doğrulandı. Yürüyüş doğal başlangıç konumundan, klavye ve fare olaylarıyla gerçekleşti. Geçici kayıt dizini dışında oyun içi kolaylaştırıcı kullanılmadı. Manuel kayıt öncesi dosya yoktu. On iki bölümlü 7565 baytlık dosyanın SHA-256 değeri yeniden açılıştan sonra aynı kaldı. Başlık, uzunluk, bölüm listesi, dosya sonu ve içerik özeti bağımsız kontrol edildi. Verilerin oyun kurallarına uygunluğunu yükleyici denetledi.

| Kontrol | SHA-256 |
| --- | --- |
| Satış kaydı | `67b60e272bd9f209f8efbc493b11ab058545fadd586b529828f392a8d1c1e9c1` |
| Eldeki ürün | `97df4986dc8c670af47df9f779f97a667637dd0733aada7010d72e39d94e1e6c` |
| Ödeme | `1303a26193a17882698d6651c06a6651178e94e8d1a8cec4395878995d259551` |
| Yeniden açılış | `1453d33b7e56f6ff6b80b36006512af8c5d62087f59cf833393c6b2e77ac39bd` |
| Yüklemeden sonra anakartı alma | `f0a94f1b065e7c7b6abccc5167eb63cdac439052559d74ee1139500b0d2fda2c` |
| Anakartı kasaya oturtma | `5ad5fc6005f9b4ea00d4121bcf91466a2103e1f3650a6070248cc2dc6c7295cf` |

Bu kaydın ayrı bir geçici kopyasında başlangıçtan tezgâha yüründü. İlk denemelerde kutu yolu kapattı veya nişangâh parçayı kaçırdı. Doğru yol ve görüntüden yön düzeltmesiyle E, sol tık ve G girişleri anakartı tezgâhtan alıp kasaya oturttu. Vida gevşek durumuna geçildi. Montaj kaydedilmedi. İki yazının ters göründüğü ve anakartın aşağı bakışta masa kenarının gerisinde kaldığı görüldü.

Otomatik pencere girişleri insan kabulü sağlamaz. Fiziksel kumanda, temiz ThinkPad IL2CPP/D3D11 ve kimliği doğrulanmış USB kontrol noktası açık.

## Anakartı tutma, takma ve sökme

Teknik sürüm `19d741d5f3ae8c4a60b5ee53137e6af179d594ae`. Testlerdeki kaynak dosyası listesinin SHA-256 değeri `998b82151113e5b0c30f0c06db7d072ecef82346649b0a4efa362e5afe118b4d`. Beş PlayMode grubunun tam test adları ile hedefli ve tam test kümeleri karşılaştırıldı. Kullanıcının ProBuilder ayarı yerel kaldı. Testler sırasında kaynak değişmedi.

| Koşu | Geçen | XML SHA-256 |
| --- | ---: | --- |
| hud-edit | 30 | `9be700cb77706c64ff7d6bfbcdcbc38f9ccd93001182611d0d38089cebf87f34` |
| hud-play | 22 | `b6e1eb4681116a249da5e26455e0d4878e4ce14ffd902931fbe21cadee003e45` |
| full-edit | 1046 | `9619ddcd8dafc8e53c711330b215261aff598cb83c8ff20062525563392b3cfe` |
| play-group-1 | 33 | `cfa37f4b60385618f1b3ff88c7b26616545611d4d61265c24ff612b632c5adb3` |
| play-group-2 | 43 | `86b03b1b66c28bfa65ec4bd48f98a8dfa1c1daa99b497778fac00a237fe2acd3` |
| play-group-3 | 40 | `8fc059cbeb2d1f37237f072a226e00d83f9ad4e8a428af985bed77b354c2aecd` |
| play-group-4 | 42 | `5aa2ce7cfe068bc9599122bdbebb20dbde4809ca04e1855e667572f8f98086f0` |
| play-group-5 | 41 | `e1150a83485633fd5137c6ebe7ea18cff4a9bdd91b85dc2e0457014581736822` |

- Unity 6000.3.21f1 için yukarıdaki test komutları kullanıldı. 30 EditMode ve 22 PlayMode hedefli test tam kümelerin içindedir. İki pano için yön ve renk, eldivenlerin karta göre konumu, tezgâh ve vidalama durumları kontrol edildi. Montajla ilgili üç ek hedef `KeyboardMouseSeatsDetachesAndRecoversSameMotherboardIdentity`, `KeyboardMouseFastenerGatesPhysicsAndConsumesOneSameFrameAction` ve `KeyboardMouseMovesExactReservedMotherboardIntoBuildKit`.
- Mac uygulamasında bir satış, iki yükleme ve iki kez anakart alımı geçti. Her defasında tek kasada 549,99 €, 10 parça ve tamamlanmış müşteri görüldü. Ayrı geçici kopyalarda tuşla ve fareyle kayıt, satış öncesi engel, kurtarılan kayıt koruması ve yeni garaj işlemleri geçti. Okunabilirlik kontrolünde üç görüntüde de parlama eşiğini aşan piksel yoktu.
- [Repository Guard](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48938104743) ve [Portable Domain Tests](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48938104741) başarılı. Mac, Ubuntu ve GitHub Windows işçisinde 616 test geçti ve 202 kaynak dosyasının özetleri eşleşti. [Şifreli yedek](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/releases/tag/source-20261212T054944Z-4a61e571c3) 1.481 dosya ile 53 Git referansı içeriyor.
- `PC-Shop-Empire-3D-macOS-19d741d.zip` yerel Mac paketinin SHA-256 değeri `f360cf8d7612db6e555749ec0391dec67304c949ff72a81e2755fd6952411632`. İki mimari, imza bütünlüğü, arşiv açma, uygulama ve rehber dosya eşliği doğrulandı. Yedi görüntü uygulama pencerelerinden değişmeden alındı. WebKit üzerinde 1390 ve 390 piksel genişliklerinde ileri, geri, klavye, bölüm seçimi ve büyütme çalıştı. Brave ile ilk otomatik açılış süre sınırına ulaştı.

### Kayıt ve tezgâh rotası

```bash
python3 Tools/check-garage-sale-macos.py --workbench --app "../Builds/Local/Garage-19d741d/Prototip/PC Shop Empire 3D.app"
```

Paketlenmiş uygulamada ilk satış rotası ayrı çalıştırıldı. Geçici kayıt kopyasıyla yapılan tezgâh denemesinde kart elde, kasada, sıkılı, gevşetilmiş ve sökülmüş olarak görüntülendi. Sonra yukarıdaki birleşik komutla baştan satış, yeniden açılış ve tezgâh denemesi üç ayrı işlemde tamamlandı. Test yuvası dışında başlangıç durumu değiştirilmedi. Tuş ve fare olayları işletim sisteminden verildi. Girişlerin hedefi pencerenin görüntüsünden hesaplandı. Bu bir otomatik testtir.

Araç `garage-window-6qpc1fry` altında 49 görüntüyü ve her açılışın günlüklerini üretti. Tüm görüntü özetleri bağımsız olarak yeniden hesaplandı. Türkçe eylem metinlerinin görünür genişliği ve eşleşmesi kontrol edildi. Yedi görüntü sırayla yanlış bir eylem görüntüsüyle değiştirildiğinde araç yedi hatayı da yakaladı. Bu deneme görüntülerin kopyalarında yapıldı. Yazı tanıma denemesi süre sınırını geçtiği için kabul kanıtına alınmadı.

| Kontrol | SHA-256 |
| --- | --- |
| Paket satışı ve yeniden açılış | `1d7be29e06c8325990727044f5da9701fcf922086dedd092437f572e7aac687c` |
| Birleşik rota boyunca değişmeyen satış kaydı | `192096412031f477c4ab91d01a8cc8863d1bbb29afdde6d888083211f6ad2347` |
| Kartın iki el arasında tutulması | `e2049ee1af0cf5f8a438ab83d5df0ad4a14d3561839765dd80bc01d96f74be21` |
| Kasaya oturmuş anakart | `86029ddf4f913e1d49c104c07beef89f59282acb03d3e6a8fcc5299e5e52f01c` |
| Sıkılı vidada sökme engeli | `34f4abb86d4dbcfe38120c7d2dd762ddf461de9af493d8d8aad0f19cc03c8c1c` |
| Gevşetme ve sökme sonrası eldeki anakart | `05557270bbaa0d89810b5d105740222542635e02e67276bff645e762ded6e9fe` |

Mevcut kayıt noktası ilk satıştır. Montajın kaydedilmesi, oyuncunun serbestçe bıraktığı parçalar ve özel siparişler bunun dışındadır. İnsan, fiziksel kumanda, temiz ThinkPad ve doğrulanmış USB kabulü açık.
