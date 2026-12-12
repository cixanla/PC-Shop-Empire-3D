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
