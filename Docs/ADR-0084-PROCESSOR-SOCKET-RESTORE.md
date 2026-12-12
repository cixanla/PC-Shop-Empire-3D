# ADR-0084 — Yarım montajda işlemci ve mandalın yüklenmesi

12 Aralık 2026. [Issue #159](https://github.com/cixanla/PC-Shop-Empire-3D/issues/159).

İşlemci ve anakart aynı kasaya ait tek bir montaj geçmişi paylaşır. Yeni geçmiş bölümünün sürümü 2'dir. Anakart ve işlemci durum bölümlerinin sürümü 1'dir. İşlemci satırları, anakartın takma ve sıkma işlemlerine ek olarak işlemciyi oturtan ve mandalı kapatan işlemleri saklar. Geçmiş işlemcisizse önceki sürüm 1 de aynı yükleyiciyle okunabilir.

Yükleyici, güvenilen kasa tanımı ile bağımsız yüklenen envanteri kullanır. Önce aday kasayı kurar, geçmişi sırasıyla okuyarak makbuzları oluşturur ve son montaj durumundan durum bölümlerini yeniden üretir. Bu sırada serili parçalar yer değiştirmez. İş fişine ayrılmış işlemcinin stok makbuzları ile montaj geçmişinde aynı seri parça, ürün, stok revizyonu ve eller–soket hareketi bulunmalıdır. Kasa, işlemci ve bağlı yuvalar doğrulandıktan sonra aday tek seferde tezgâhın yönetimini alır. Hatalı veriden sonra aynı envanterle sağlam kaydı tekrar yüklemek mümkündür.

Anakart vidası işlemci oturtulduktan sonra gevşetilip yeniden sıkılabilir. Mandal ve sökme makbuzları, işlemcinin oturtulduğu andaki anakart ve sıkma işlemlerine bağlı kalır. Sonradan kullanılan geçerli bir vida işlem kimliğinin eski makbuzlara yazılması, güncel mekanik durum aynı görünse bile yüklemede reddedilir.

## Doğrulama

Teknik sürüm `0a64e18`. Gerçek dosyaya yazılıp geri okunan yedi kontrol noktası boş soketi, oturtulmuş işlemciyi, kapalı mandalı, gevşetilmiş ve yeniden sıkılmış anakart vidasını, açılmış mandalı ve sökülmüş işlemciyi kapsar. Eski işlemlerin tekrarında montaj makbuzu ve envanter baytları korundu. Ayrı bir iş fişi testinde işlemci elde olduğu halde aradaki oturtma ve sökme geçmişi eksikse yükleme reddedildi. Aynı envanterle doğru kayıt yüklendi ve işlemci tekrar sokete takıldı.

Mac'te hedefli 114/114 ve tam 1.002/1.002 EditMode testi geçti. Beş PlayMode grubunda 32 + 43 + 40 + 42 + 41 farklı test çalıştı. 198 testin tümü geçti. İki pakette başarısız, atlanan veya belirsiz sonuç yoktu. Unity uygulaması güncel kaynakla Mac üzerinde arm64 ve x86_64 için derlendi. İmza doğrulaması geçti. Otomatik klavye ve gamepad rotasında doğru müşteriye teslim, tam tahsilat, on stok kaleminin kapanışı ve aynı ödeme isteğini ikinci kez işleme koruması çalıştı. Oyuncu uygulaması kendi kendine başarıyla kapandı.

Mac, Linux ve Windows üzerinde 580/580 taşınabilir test geçti ve içerik özetleri karşılaştırılan 194 kaynak eşleşti. [İki sunucu sonucu](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48909097126). [Depo bütünlüğü](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48909097420).

Fiziksel Windows oyun çalıştırması, insan oynanışı ve USB kontrolü açık. Bütün garajı bir menüden yükleme [#162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162) altında izleniyor.

Universal Mac uygulaması ile test çıktıları özel depoya şifreli kaydedildi. Geri indirilip açılan pakette 354 dosya içerik özetiyle karşılaştırıldı. [Uygulama ve test arşivi](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/releases/tag/validation-issue159-0a64e18).
