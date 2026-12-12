# ADR-0088 — M.2 SSD montaj geçmişi ve tutucu vidası

12 Aralık 2026 · [Issue #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162) · [Doğrulama](Evidence/M2-STORAGE-HISTORY-2026-12-12.md)

[Mevcut M.2 montajı](ADR-0035-DETERMINISTIC-SINGLE-M2-NVME-SEATING-AND-CAPTIVE-SCREW-RETENTION.md) tek bir 2280 yuvasını kullanır. SSD’nin oturtulması ve sökülmesi seri parçanın yerini değiştirir. Anakartın tutucu vidasını sıkmak veya gevşetmek stok hareketi oluşturmaz.

## Kalıcı veriler

M.2 durumu v1 içinde yapının ve kasanın kimliği, montaj sıra numarası, anakart ve önceki montaj işlemleri, yuva, yükseltici, tutucu vida, kap, desteklenen tip, takılı parça ve ürün, yön ve etkin takma ile sıkma işlemleri yer alır. Yuva boşken vida anakartta kalır. Önceden sökülmüş bir diskin kimliği boş yuvaya taşınmaz.

Ortak işlem geçmişi v4, her M.2 işlemi için kaynak oturtma ve sıkma kimliklerini ve anahtar yönünü saklar. Yükleyici güvenilen kasa düzeninden geçici bir montaj kurar. Her takma işleminde parçayı, o sıradaki anakartı ve yönü tekrar sınar. Bütün işlemler yeniden kurulduğunda anakart, işlemci, RAM ve M.2 durumlarının baytları, stok miktarları ve varsa ayrılmış parçaların hareketleri eşleşmelidir. Ancak bundan sonra yüklenen stoğun montaj kapları bağlanır. Geçersiz veriyle başarısız bir denemenin ardından sağlam geçmiş aynı stok kopyasıyla yüklenebilir.

## Sahne ve sınır

Sahne açıldığında Unity, düzenleyicideki kurulum çağrısını yeniden çalıştırmaz. Vidanın açık konumu ve dönüşü ilk eşitlemeden önce mevcut bağlantı noktasından bir kez okunur. Aynı işlem tekrarlandığında başlangıç konumu kaymaz.

## Garaj menüsünden devam

[Garaj v5](Evidence/GARAGE-STORAGE-RESUME-2026-12-12.md) stok revizyonu ve dört uzunluklu bölümün ardından ortak işlem geçmişi v4’ü taşır. Bölümler sırasıyla anakart, işlemci, RAM ve M.2 yuvasıdır. Dördünün de geçerli sürümü v1’dir. Birleştirilmiş geçmiş ve envanter aynı parçayı aynı kapta göstermelidir. M.2 sürücüsü çıkarıldığında geçmiş korunduğu için yeniden takmak yeni bir işlemdir. Soğutucu veya sonraki montaj işlemlerini içeren geçmiş yazılmaz.

Yükleme sırasında ilk serbest konum, diğer bileşenlerin açılış sırasından bağımsız olarak SSD yerleştirilmeden önce saklanır. Takılı sürücü doğrudan `SeatedPose` konumuna döner. Eğik önizleme kalıcı konum değildir. Vida açısı ve konumu, SSD ve yuva çarpışma bileşenleri, özgün kart bağlantıları ve seri kimliği doğrulanır. Geçersiz düzen son sağlam kaydı değiştirmez. Tamamlanmamış yüklemede taşınan parçalar ve görseller ilk durumlarına döner.

## Elde tutuş ve hedef seçimi

Küçük kart, geniş hedef yardımı alanına sığabiliyor. Elde parça yokken, araba ve kablo işlemleri ayrıldıktan sonra doğrudan görüş çizgisindeki ilk katı yüzey serbest M.2 diskiyse E bu diske gider. Yardım alanındaki yan parça öncelik alamaz. Önü kapalı diske erişim verilmez. Baskı mevcut yüzeyin materyalindedir. Kaydı veya çarpışma alanını değiştirmez. [Sahne ve oyun penceresi denemeleri](Evidence/GARAGE-N4-GRIP-2026-12-12.md).
