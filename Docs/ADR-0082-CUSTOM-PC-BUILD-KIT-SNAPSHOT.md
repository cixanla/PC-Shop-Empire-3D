# ADR-0082 — Yarım montajda parça hareketini kaydetme

Oyuncu parçayı eline alıp kit yuvasına bırakabilir ve daha sonra montaja teslim edebilir. Ele alma ve bırakma aynı işlem kimliğini paylaşır. Bunların ayrı stok hareketleri olarak korunması gerekir.

Sürüm 1, bir iş tezgâhına ait hareketleri stok revizyonuna göre sıralar. Her adımda iş emri, sipariş satırı, kaynak konumu, eller, kit yuvası ve parçanın aşaması saklanır. Montaja teslim ayrıca kendi işlem kimliği ile hedef tezgâhı taşır. Hareketlerin sayısı kit revizyonuna eşit olmalıdır. Geriye giden veya aynı stok revizyonunu paylaşan iki hareket kayıt oluşturmayı engeller.

İlk gerçek test, anakart eldeyken ve on parça kitteyken alınan kayıtları inceler. Ardından anakart montaja teslim edilir ve aynı stok geçmişindeki teslim kaydı doğrulanır. İkinci test bozuk iş fişi kayıt sürümünü reddedip aynı oturumda sağlam dosyayla yüklemeyi tekrarlar. Bu test bulutta üretildi ve Mac'teki değişikliklerle birleştirildi.

Teknik commit `222b967a315d29661129df080f13c8549bc63470`. Hedefli Unity koşusunda 12 test ve tam EditMode koşusunda 974 test geçti. Atlanan, başarısız veya kararsız test yoktu. Mac, Linux ve Windows üzerinde 555 taşınabilir test geçti. İki uzak işçide 191 dosyanın SHA-256 değerleri Mac ile eşleşti. [CI çıktıları](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48858092378).

İlk öneri birleştirildikten sonra kesinti işçisi sıradaki eksik vakayı seçti. Tezgâhın yayımlanmış iş sayısını bozan testi sunucuda çalıştırdı ve Mac’e gönderdi. Bu ek testten sonra Mac hedefli Unity sonucu 13/13, taşınabilir paket 556/556 oldu. Tam 974 EditMode sonucu önceki teknik commit’e aittir. [İkinci kesinti tatbikatı](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/actions/runs/48858907245).

## Yükleyicide kalan iş

Yüklenen stok sistemi her kit yuvasının taşıma yetkisi ile ele alma, bırakma ve teslim makbuzlarını zaten içeriyor. Yükleyici bu nesneleri ve yüklenen iş fişinin stok tahsisini kullanmalı. Her görünen satırı doğrulamanın yanında stokta kanıtı olan fakat kit bölümünden silinmiş bir hareketi de yakalamalı. Ayrı adayda kurulan geçmiş doğrulanınca yarım montaj oyuncuya açılabilir. [Issue #155](https://github.com/cixanla/PC-Shop-Empire-3D/issues/155).
