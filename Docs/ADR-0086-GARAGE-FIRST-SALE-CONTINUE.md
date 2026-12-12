# ADR-0086 — Garajda ilk satıştan sonra devam etme

12 Aralık 2026. [Issue #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162).

## Oyuncunun göreceği akış

Teslimatı kabul et, koliyi aç, ürünü rafa koy ve fiyatı yayınla. Müşteriye danışmanlık ver, ürünü ayır ve kasada ödemeyi al. Müşteri çıktıktan sonra Esc veya Start ile oyunu duraklat. **Garajı kaydet** düğmesi, F5 ya da kumandanın üst yüz tuşu o anki satışı kaydeder. Oyunu kapatıp açtığında aynı garaj yüklenir. Yeni garaj iki adımlı onayla açılır ve eski kayıt yeni bir satış kaydedilene kadar durur.

İlk biçim on montaj parçasının ilk konumlarında kalmasını gerektiriyordu. [İkinci montaj bölümü](Evidence/GARAGE-MOUNT-RESUME-2026-12-12.md) aynı ilk satışın ardından kasaya takılan anakartı da destekler. Üçüncü sürüm işlemciyi ve mandalını da korur. Dördüncü sürüm DDR5 belleği ve mandallarını da korur. Beşinci sürüm M.2 SSD ve vidasını korur. Soğutucu ve devamındaki montaj, eldeki parça, serbest konumlar, devam eden müşteri ve özel PC işi henüz bu yuvaya yazılmaz. Oyuncunun bakış yönü ve dekoratif kutuların konumları kapsam dışıdır.

## Montaj kaydı ve geriye uyumluluk

Dosyanın on iki bölümü, kayıt yuvası ve katalog kimliği değişmedi. İkinci sürümde yalnız `assembly` bölümü değişti. Bu sürümde ilk dört bayt anakart durumunun little-endian uzunluğudur. Ardından durum ve kalan tüm baytlarda sıralı işlem geçmişi bulunur. Durum veya geçmiş boşsa, sondaki veri artarsa ya da geçmişten hesaplanan durum kaydedilen durumla uyuşmazsa yükleme reddedilir. Envanter transferleri, montaj konumu, parça kimliği ve montaj işlem numaraları birlikte doğrulanır.

v1 yalnız hiç kullanılmamış montaj masasıyla okunur. Oyun açılışta kendiliğinden sürüm yükseltmez. v1, v2, v3 ve v4 yalnızca okunur. Oyuncu yeni bir kayıt aldığında v5 yazılır ve önceki dosya `.previous` olarak korunur. Önceki uygulamaların v5 açması desteklenmez.

v3 bölümü sırayla 64 bit stok revizyonu, 32 bit anakart uzunluğu ve anakart verisi, 32 bit soket uzunluğu ve soket verisi ile kalan baytlarda ortak işlem geçmişini içerir. Sayılar little-endian kodlanır. İki görünüm de v1, geçmiş v2 olmalıdır. Stok revizyonu kontrolü, parça sökülüp ilk yerine döndükten sonra farklı stok revizyonuna ait eski bir montajın yanlışlıkla eşlenmesini önler. Sürüm istisnası yalnız `assembly` bölümü içindir. Başka bir bölüme örtülü izin verilmez.

Soket boş, işlemci oturmuş ve mandal açık, ya da işlemci kilitli olabilir. İşlemci takılıyken kart vidasının sonradan gevşetilmesi eski kilitleme kaydını bozmaz. İşlemci sökülmüşse ancak ilk yerinde ve geçmişi tamken kaydedilebilir.

[Montaj v4](Evidence/GARAGE-MEMORY-RESUME-2026-12-12.md) soket verisinin arkasına 32 bit uzunluk ve RAM yuvası v1 verisini ekler. Kalan baytlar ortak işlem geçmişi v3’tür. Oturmuş belleğin çentiği, kanal, sıra, yuva ve mandal kimlikleri, önceki takma ve sıkma işlemleri doğrulanır. İşlemci takılı olmadan da bellek kaydedilebilir. Bellek sökülmüşse yön sıfır, etkin takma kimlikleri boş olmalı ve bellek başlangıç yerine dönmelidir. v4 biçiminde M.2 geçmişi bulunamaz.

[Montaj v5](ADR-0088-M2-STORAGE-RESTORE.md) RAM verisinin arkasına 32 bit uzunluk ve M.2 yuvası v1 verisini ekler. Kalan baytlar ortak işlem geçmişi v4’tür. SSD takılı veya sökülmüş olabilir. Yuva boşken de önceki işlemler doğrulanır. İşlemci soğutucusuna ait bir işlem bulunduğunda soğutucu sökülse bile yazma engellenir.

Yükleme sırasında iki mandal kaydedilen konuma doğrudan döner. Oyuncu sol tıkladığında ikisi sırayla hareket eder. Hareket sürerken, yuva farklı bir karta bağlıyken veya fiziksel bağlantı noktaları başka bir yuvaya taşındığında kayıt kapalıdır.

Açılışta kayıtlı anakart, işlemci, RAM ve M.2 SSD sahnedeki özgün nesnelerden kurulur. Parçaların ilk konumları önceden saklanır. Yükleme reddedilirse taşınan parçalar, vida ve mandallar başlangıç düzenine döner. Fizik için güvenli konum, vida, soket, mandallar ve yuvalar yüklenen durumla eşleşir. Yeniden montaj işlemi yapılmaz. Aynı kimlikle ikinci nesne, yeri değişen başka parça, bozuk vida konumu veya desteklenmeyen işlem geçmişi bulunursa kayıt engellenir.

## Bellek ve SSD odağı

Eldeki DDR5 modülü iki kısa kenarından yatay tutulur. Çipli yüz oyuncuya, çentik aşağıya bakar. A2 mandallarının etkileşim alanı tezgâhtaki SSD’ye kadar uzanabilir. Normal nesne seçimi ve nişangâhtan çıkan engelsiz ışın aynı serbest SSD’yi gösterdiğinde E ile SSD alınır. Yalnız geniş hedefleme alanına girmek mandalları devre dışı bırakmaz.

## Dosya ve sahiplik

Tek yerel kayıt yuvasında stok, satın alma, raf, sepet, kasa, muhasebe, ziyaret ve danışmanlık, müşteri kararı, özel PC teklifi, iş fişi, kit ve montaj için on iki bölüm vardır. Her bölüm kendi sürümüne göre doğrulanır. Sahne başlamadan önce yalnız katalog, boş konteynerler ve montaj tanımı kurulur. Geçerli kayıtta başlangıç siparişi oluşturulmaz, stok eklenmez ve ödeme tekrar çağrılmaz.

İlk teslimatın seri numarası ile montaj için ayrılan aynı model ekran kartının seri numarası farklıdır. Satılmış ürünün fiziksel kökü kapatılır, açık koli kabuğu görünür kalır. Ayrılan müşteri için yeni ziyaret ve geriye doğru zaman adımı üretilmez. Kalan parçalar geri yüklenen stok ve montaj yetkileri üzerinden alınır.

Müşterinin kabul ettiği fiyat ve teklif sürümü, müşteri kararının özetiyle birlikte sepetten kasa satırına taşınır. Elle ayrılan ürünler kasa açıldığı andaki fiyatı kullanır. Eski v1 müşteri sepetinde karar geçmişi doğrulanmadan kasaya geçilemez. Açık v1 kasa varsa önce sepet ve karar, ardından kasa yüklenir. Kararsız eski ödenmiş satırlara tahmini müşteri bağlanmaz.

## Hata ve kurtarma

Yazmadan önce kaydın tamamı ayrı bir oturum olarak doğrulanır. Dosya mağazası beklenen sürümü kontrol eder ve yazılan dosyayı geri okur. Başka bir süreç aynı kaydı değiştirdiyse yeni yazma engellenir. Bozuk ana dosyadan önceki sağlam dosyaya dönüldüğünde iki dosya da korunur. Uyumsuz kayıt geçici bir garaj açar ve kayıt üzerine yazma kapalı kalır.

Unity testleri kendi geçici dizinini kullanır. Geliştirme uygulamasında ilk çalıştırmada `-pse-garage-sale-smoke`, sonraki iki ayrı çalıştırmada `-pse-garage-resume-smoke` kullanılır. Üç çağrı aynı rastgele 32 haneli `-pse-garage-save-test=<guid>` değerini alır. Otomatik klavye ve fare girişi ile konumlandırma yardımı, insan oynanışı veya fiziksel kumanda kabulü sağlamaz.

[İşlemci ve mandal denemesi](Evidence/GARAGE-PROCESSOR-RESUME-2026-12-12.md) ile ilk satış, iki vida ve iki mandal durumu farklı uygulama açılışlarında sınandı. [Etkileşim adımları](ADR-0087-GARAGE-PLAYER-GUIDE.md).

## Doğrulama

[Kayıt ve uygulama kanıtı](Evidence/GARAGE-FIRST-SALE-CONTINUE-2026-12-12.md) uygulamanın üç ayrı açılışını, önceki hataları ve insan kabulü sınırlarını içerir.
