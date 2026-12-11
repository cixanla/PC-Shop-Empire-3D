# ADR-0082 — Yarım montajda parça hareketini kaydetme

Oyuncu parçayı eline alıp kit yuvasına bırakabilir ve daha sonra montaja teslim edebilir. Ele alma ve bırakma aynı işlem kimliğini paylaşır. Bunların ayrı stok hareketleri olarak korunması gerekir.

Sürüm 1, bir iş tezgâhına ait hareketleri stok revizyonuna göre sıralar. Her adımda iş emri, sipariş satırı, kaynak konumu, eller, kit yuvası ve parçanın aşaması saklanır. Montaja teslim ayrıca kendi işlem kimliği ile hedef tezgâhı taşır. Hareketlerin sayısı kit revizyonuna eşit olmalıdır. Geriye giden veya aynı stok revizyonunu paylaşan iki hareket kayıt oluşturmayı engeller.

İlk gerçek test, anakart eldeyken ve on parça kitteyken alınan kayıtları inceler. Ardından anakart montaja teslim edilir ve aynı stok geçmişindeki teslim kaydı doğrulanır. İkinci test bozuk iş fişi kayıt sürümünü reddedip aynı oturumda sağlam dosyayla yüklemeyi tekrarlar. Bu test bulutta üretildi ve Mac'teki değişikliklerle birleştirildi.

Teknik commit `222b967a315d29661129df080f13c8549bc63470`. Hedefli Unity koşusunda 12 test ve tam EditMode koşusunda 974 test geçti. Atlanan, başarısız veya kararsız test yoktu. Mac, Linux ve Windows üzerinde 555 taşınabilir test geçti. İki uzak işçide 191 dosyanın SHA-256 değerleri Mac ile eşleşti. [CI çıktıları](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48858092378).

İlk öneri birleştirildikten sonra kesinti işçisi sıradaki eksik vakayı seçti. Tezgâhın yayımlanmış iş sayısını bozan testi sunucuda çalıştırdı ve Mac’e gönderdi. Bu ek testten sonra Mac hedefli Unity sonucu 13/13, taşınabilir paket 556/556 oldu. Tam 974 EditMode sonucu önceki teknik commit’e aittir. [İkinci kesinti tatbikatı](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/actions/runs/48858907245).

## Yarım montajı geri yükleme

Garaj, yeni oyunda kullandığı tezgâh ve yuva kimliklerini yükleyiciye verir. Yükleyici stok geçmişinden her parça için ele alma, yuvaya bırakma ve montaja teslim makbuzlarını yeniden kurar. Her makbuz yüklenen iş emrine, sipariş satırına ve envanterin kendi taşıma yetkisine bağlıdır. Geçmişin tamamı yeniden kodlanır ve diskteki kit bölümüyle bayt bayt karşılaştırılır. Karşılaştırma geçtikten sonra kit, kaydedilmiş yuvaları bir kez devralır. Hatalı adayın ardından aynı envanterle sağlam dosyayı yüklemek mümkündür.

Envanter bir teslimi işlemiş fakat iş emri tarafı henüz makbuzunu yayımlamamışsa sürüm 1 dosyası bu farkın nedenini saklayamaz. Bu aralıkta kayıt işlemi başarısız döner. Mevcut teslim aynı işlem kimliğiyle tamamlandıktan sonra kayıt alınabilir. Test bu yeniden denemede parçanın iki kez taşınmadığını kontrol eder.

Gerçek dosya testinde açık sipariş, tahsil edilmiş sipariş ve aynı tezgâhta sonraki sipariş doğrulandı. İkinci siparişin anakartı oyuncunun elindeki seri numarasıyla geri döndü. Bozuk ikinci kaydın reddedilmesi ilk siparişin tahsilatını veya ikinci parçanın konumunu değiştirmedi. Sonraki oynanış işi kasaya fiilen takılı parçaların mekanik durumunu ve ardından oyuncu menüsünden bütün oturumu yüklemeyi kapsar. [Issue #155](https://github.com/cixanla/PC-Shop-Empire-3D/issues/155).

[Montaj kiti yükleme doğrulaması](Evidence/BUILD-KIT-RESTORE-2026-12-11.md).
