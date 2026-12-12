# İlk satıştan Northstar N4’ü sökmeye kadar

12 Aralık 2026 · [Issue #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162) · [Taslak PR #163](https://github.com/cixanla/PC-Shop-Empire-3D/pull/163) · [Oyun kodu 3d52b90](https://github.com/cixanla/PC-Shop-Empire-3D/commit/3d52b90e0bb8bd6a7aeb53059b8b384b9fb69257)

## Oyuncunun göreceği değişiklikler

Tezgâhta küçük M.2 diskinin üzerine doğrudan bakıldığında yakındaki RAM veya ekran kartı E tuşunu almıyor. Önü kapalıysa öndeki nesne seçiliyor. Disk eldivenler arasında iki ucundan tutuluyor. Oyuncu turkuaz çizgili N4 ve 1 TB baskısını görürken anakartın yuvasını da görebiliyor. [Montaj ve kayıt kararı](../ADR-0088-M2-STORAGE-RESTORE.md).

## Hataları yeniden üretme ve düzeltme

- İlk iki sahne denemesi yanlış tutuşu (1,35 m derinlik) ve nişangâhın yanındaki RAM’in seçilmesini gösterdi. İlk düzeltmede ekran kartı yine E tuşunu alabiliyordu. Doğrudan, engelsiz vuruşu diğer gevşek parçalardan önce çözmek sorunu giderdi. Test artık gerçek engeli, yan taraftaki iki bileşeni ve alınan parça kimliğini denetliyor.
- İlk materyalin ışık yayma seçeneği Unity tarafından yeniden yazıldı. O koşu kanıt olarak kullanılmadı. Son dokunun renk ve ışık haritaları aynı. Etikette yeni bir çarpışma bileşeni yok. Klavye ve sanal kumanda testleri elde tutma mesafesini ve başparmakların iki kısa kenardaki konumunu sınıyor.
- Soğutucuyu kaldırma işlemi sonradan yapılmış gibi düzenlenen bir işlem geçmişi, ilk bağımsız denemede hatalı biçimde kabul edildi. Son durum ve stok aynı kalsa bile soğutucu altındaki işlemci mandalı açılıp kapatılamaz. `ReceiptHistoryRejectsReopeningAndRelatchingProcessorBeneathCooler` önce geçerli sırayı kabul eder, sonra değiştirilmiş sırayı reddeder. Canlı işlem kuralları değişmedi. Bu kontrol garaj kaydına soğutucu desteği eklemez.
- İlk otomatik rotada sıkılı vida mesajı, beş kenar pikselinde 178 ile 179 arasındaki fark yüzünden reddedildi. Diskte ve açılış günlüğünde vida sıkılıydı. Karşılaştırma yalnız bir yanında koyu zemin ve öbür yanında iki görüntüde de dolu çizgi bulunan en çok beş eşik pikseline izin verir. Üç eski görüntü dizisi geçti. Yanlış eylemler, eksik dolu piksel, iki ton fark ve tek başına kalan piksel dahil yedi olumsuz örnek reddedildi. Son deneme sıfırdan yapıldı.
- Üretilen varlıklardaki satır sonu boşluklarını temizlemek ve daha sonra soğutucu düzeltmesini eklemek için iki eski tam tarama XML üretilmeden durduruldu. Bu çalışmalar sayılmadı.

## Son kaynakla çalışan testler

Unity 6000.3.21f1, macOS, `-batchmode -nographics -runTests`. İlk beş PlayMode testi, ardından hedefli 173 EditMode ve 20 PlayMode testi geçti. Tam taramada 1.066 EditMode ve beş ayrık grupta 204 PlayMode geçti. Hedefli sonuçlar toplamın içinde. Başarısız, atlanan ve belirsiz sonuç yok. Her PlayMode yönteminin adı XML kayıtlarıyla karşılaştırıldı. Derleme, hedefli ve tam testlerde aynı kaynak listesi kullanıldı. Mevcut yerel ProBuilder tercihi ayrı saklandı.

| Test grubu | Geçen | XML SHA-256 |
| --- | --- | --- |
| quick | 5 | `ab7833e356dafc698391351f316b990540c9b965c739f3101408cd7f4c028929` |
| v5-edit | 173 | `400c3b04295b79a8a7ffd5245b932bd3a7a7f9cd1abd8988c35e47bcf41a6cb6` |
| v5-play | 20 | `b4d305296a169cdb66a7713f31e4a32266514ffc72257bdca3edc28983ac4908` |
| full-edit | 1066 | `3a76c2ea2d1f900ab0106d68b3508cf05a4a52928eed4de929aa2dc9bcc1c54a` |
| play-group-1 | 36 | `ecf9e7571f5df794e129db08525edbb9d01b7b495fd971330ad80f8b5b7a0882` |
| play-group-2 | 43 | `53eae9de31533363e3e2b1abbe78b4bc98814d3475dd321732586cfd49c3936b` |
| play-group-3 | 40 | `8fccdc78cdc170c917c05fdf3ada9a29151a5a8f31433aab201f8e72f76945e7` |
| play-group-4 | 42 | `b4b9a4e4fd88c88241c5d067cfe13270407040f984f0707f64396a31d5e4776b` |
| play-group-5 | 43 | `4eb995432a4874bec1a14d58280b40d8398c2e094418ae3de7af30142e5dbca5` |

## Gerçek Mac uygulamasında otomatik giriş

`python3 Tools/check-garage-sale-macos.py --resume-storage` boş bir test yuvasında başladı. Pencereye gönderilen klavye ve fare olaylarıyla koli kabul edildi, raf satışı tamamlandı ve menüden kaydedildi. Anakart vidası, işlemci mandalı, iki RAM mandalı ve M.2 vidası açık ve kapalı durumlarda geri yüklendi. Son açılışta sıkılı vidayla sökme engellendi. Vida gevşetilince aynı disk ele alındı. Bu rotada teleport, hazır satış veya hazır kayıt kullanılmadı.

- 11 ayrı açılış ve normal çıkış, dokuz farklı kayıt özeti, 112 oyun görüntüsü. Otomatik denemedir. İnsan kabulü açıktır.
- Son iki dosya bağımsız olarak okundu. Aynı işlem, tek 549,99 € tahsilat, 420,00 € maliyet, satılan parçanın yokluğu ve 10 farklı seri parça doğrulandı. SSD’nin tutucu vidası gevşek durumdan sıkılı duruma geçti.
- Ayrı otomatik denemede ilk satış ve iki soğuk açılış, ardından `-pse-storage-smoke` ile 13 M.2 kontrolü geçti. ZIP içinden tekrar açılan uygulamada eski v4 dosyasının kopyasıyla yedi destekli oturumda oturtma, sıkma ve gevşetme doğrulandı.
- ZIP sürümüyle yapılan 13 ek açılışta v1, v2, v3 ve v4 dosyaları okundu. İlk açılışta özgün dosyalar değişmedi. F5 ile v5 kopyası yazıldı ve önceki dosyalar korundu. Bozuk ana dosyayla açılan yuvada sağlam yedeğe yazma engellendi.
- `python3 Tools/make-garage-guide.py <deneme-dizini>` aynı kayıttan 15 adım üretir. Daha eski 7, 9 ve 11 adımlı sonuçlar okunur. Beş geçersiz örnek reddedildi. WebKit’te 390 ve 1390 piksel genişliklerinde ileri, geri, klavye, adım seçimi, büyütme ve görseller denendi.

| Dosya | SHA-256 |
| --- | --- |
| `PC-Shop-Empire-3D-macOS-3d52b90.zip` | `578cdc9e8c4a23732ba2e777b061583bbee731e8df1b14158c433f05fa592008` |
| `Garaj-Rehberi.html` | `4e34335c0bbf0a116f1deeb9da521ed4cf6925db831ccf59fb02c1cc14a3e76a` |
| `result.json` | `f5cc20d007792f46f74d49c04daf4a0aefe28f4948d49d680f63ca6ec2d53529` |
| `ssd-held.png` | `e8b5112e30d61620fa032c6cdaa6cbeb32a5eab8e1038fe737d870d84ba4a7ba` |
| Gevşek vidalı kayıt | `6be7ae52cae6c9649c011efdb517acec7db99715cc51e4ed63a9e484e8d28384` |
| Sıkılı vidalı kayıt | `606f3a6723d4e1f109a14cf1f840c048b0deed1001aa8fd994d61ca5d73982bb` |

## Depo ve açık kontroller

[Repository Guard](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48976559368) ile [Windows ve Ubuntu taşınabilir testleri](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48976559353) geçti. Mac dahil her ortamda 620 test ve 203 aynı kaynak dosyası karşılaştırıldı. Şifreli teknik yedekte 1498 dosya ve 53 Git referansı doğrulandı. USB ve belge sürümü [Issue #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162) üzerinde ayrıca izlenir.

Oyun penceresindeki 11 normal kapanışın her birinde 8 adet `prematurely finalized` uyarısı kaydedildi. Aynı uyarı önceki prototiplerde de görülüyor. Nedeni henüz belirlenmedi. Gerçek oyuncu ve fiziksel kumanda, Windows x64 IL2CPP/D3D11, Iris Xe performansı ve Steam kabulü açık. Soğutucu ve termal macun geçmişinin diske yazılması sonraki adımdır.
