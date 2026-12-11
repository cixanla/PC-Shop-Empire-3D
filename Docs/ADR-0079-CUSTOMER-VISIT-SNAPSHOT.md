# ADR-0079 — Kayıt yüklenince müşteri ziyaretini ve görüşmesini koruma

11 Aralık 2026 · Issue #149 · Inventory kaydı için ADR-0078 üzerine kurulur.

Bir müşteri ödeme yapıp dükkândan ayrıldığında güncel ziyareti kapanır. O müşterinin özel PC talebi ise raf başındaki görüşmeye bağlı kalır. Aynı kayıt bölümü hem güncel ziyareti hem görüşmenin ait olduğu ziyareti geri kurar. Her iki nesne yüklenen oturumun müşteri kimliğine bağlanır.

`CustomerVisitAuthority.CaptureSnapshot()` ve `RestoreSnapshot(catalog, payload)` Actors bölümünün v1 biçimini kullanır. Şema, ziyaret zaman aşımı, rota deneme sınırı, revizyon ve son gözlenen simülasyon saati önce yazılır. Ardından sıralı ziyaretler, isteğe bağlı danışmanlık otoritesi ve görüşmeler gelir. Saatin iki bileşeni de 64 bit tamsayıdır. Görüşmelerde kaynak ziyaret kimliği, görüşme anındaki son ziyaret güncellemesi ve kaydın kendi saati tutulur. Bölüm 4 MiB ile sınırlıdır. Inventory ile Actors aynı sınırlı temel okuyucuyu ve yazıcıyı kullanır.

Ziyaret sırasında `AdvanceTime` birden fazla müşterinin durumunu tek revizyonla değiştirebilir. Çağrı komut makbuzu üretmediğinden geçerli ziyaretin zamanı, durumu, rota sayaçları ve son gözlenen saat ayrıca saklanır. Yükleyici komutların sırasını ve kaydedilmiş durumu karşılaştırır, süre bitişini kaydedilmiş zaman aşımıyla hesaplar. Tamamlanmamış kayıt, geçersiz zaman, yanlış kimlik veya katalog ve imkânsız revizyon ayrı oturum kurulurken reddedilir.

Bir ziyarette `Browsing` durumuna tek giriş vardır. Görüşmenin kaynağı ilk raf varışına kadarki komutları, o noktadaki giriş rotası hatalarını ve aynı niyeti taşır. Müşteri hâlâ raftaysa görüşme güncel ziyaret nesnesine bağlanır. İlerlemişse o anın ayrı, değişmez ziyaret nesnesi kurulur. Görüşmenin kendi saati ziyaret otoritesinin saatini ilerletmediğinden sonraki bir ziyaret komutunun zamanı, görüşmenin kayıt saatinden küçük olabilir.

Sıradaki bağlantı kayıtlı talep ve teklifleri bu görüşmelere, teklif satırlarını da Inventory'nin koruduğu seri parça rezervasyonlarına bağlamaktır. Oyuncu arayüzünden tüm oturumu yüklemek için kalan sistemlerin aynı aday oturumu paylaşması gerekir.

Güncel sürümde 950/950 EditMode, 198/198 PlayMode ve iki bulut işçisinde ayrı ayrı 544/544 test geçti. Mac uygulamasında teslim, on parçanın stoktan düşmesi ve tek tahsilat doğrulandı. [Tam doğrulama](Evidence/CUSTOMER-VISIT-SNAPSHOT-2026-12-11.md).
