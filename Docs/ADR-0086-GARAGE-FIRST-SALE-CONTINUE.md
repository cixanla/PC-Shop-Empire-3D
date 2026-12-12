# ADR-0086 — Garajda ilk satıştan sonra devam etme

12 Aralık 2026. [Issue #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162).

## Oyuncunun göreceği akış

Teslimatı kabul et, koliyi aç, ürünü rafa koy ve fiyatı yayınla. Müşteriye danışmanlık ver, ürünü ayır ve kasada ödemeyi al. Müşteri çıktıktan sonra Esc veya Start ile oyunu duraklat. **Garajı kaydet** düğmesi, F5 ya da kumandanın üst yüz tuşu o anki satışı kaydeder. Oyunu kapatıp açtığında aynı garaj yüklenir. Yeni garaj iki adımlı onayla açılır ve eski kayıt yeni bir satış kaydedilene kadar durur.

İlk sürümde kayıt yalnız bu aşamada ve on montaj parçası başlangıç yerlerindeyken desteklenir. Hareket etmiş bir parçayı başlangıç noktasına döndürerek kaydetmek ilerleme kaybı yaratır. Bu nedenle serbest konum, açık montaj, eldeki parça, devam eden müşteri veya özel PC işi içeren kayıtlar kapsam dışıdır. Oyuncunun bakış yönü ve dekoratif kutuların konumları bu kayda dahil değildir.

## Dosya ve sahiplik

Tek yerel kayıt yuvasında stok, satın alma, raf, sepet, kasa, muhasebe, ziyaret ve danışmanlık, müşteri kararı, özel PC teklifi, iş fişi, kit ve montaj için on iki bölüm vardır. Her bölüm kendi sürümüne göre doğrulanır. Sahne başlamadan önce yalnız katalog, boş konteynerler ve montaj tanımı kurulur. Geçerli kayıtta başlangıç siparişi oluşturulmaz, stok eklenmez ve ödeme tekrar çağrılmaz.

İlk teslimatın seri numarası ile montaj için ayrılan aynı model ekran kartının seri numarası farklıdır. Satılmış ürünün fiziksel kökü kapatılır, açık koli kabuğu görünür kalır. Ayrılan müşteri için yeni ziyaret ve geriye doğru zaman adımı üretilmez. Kalan parçalar geri yüklenen stok ve montaj yetkileri üzerinden alınır.

Müşterinin kabul ettiği fiyat ve teklif sürümü, müşteri kararının özetiyle birlikte sepetten kasa satırına taşınır. Elle ayrılan ürünler kasa açıldığı andaki fiyatı kullanır. Eski v1 müşteri sepetinde karar geçmişi doğrulanmadan kasaya geçilemez. Açık v1 kasa varsa önce sepet ve karar, ardından kasa yüklenir. Kararsız eski ödenmiş satırlara tahmini müşteri bağlanmaz.

## Hata ve kurtarma

Yazmadan önce kaydın tamamı ayrı bir oturum olarak doğrulanır. Dosya mağazası beklenen sürümü kontrol eder ve yazılan dosyayı geri okur. Başka bir süreç aynı kaydı değiştirdiyse yeni yazma engellenir. Bozuk ana dosyadan önceki sağlam dosyaya dönüldüğünde iki dosya da korunur. Uyumsuz kayıt geçici bir garaj açar ve kayıt üzerine yazma kapalı kalır.

Unity testleri kendi geçici dizinini kullanır. Geliştirme uygulamasında ilk çalıştırmada `-pse-garage-sale-smoke`, sonraki iki ayrı çalıştırmada `-pse-garage-resume-smoke` kullanılır. Üç çağrı aynı rastgele 32 haneli `-pse-garage-save-test=<guid>` değerini alır. Otomatik klavye ve fare girişi ile konumlandırma yardımı, insan oynanışı veya fiziksel kumanda kabulü sağlamaz.

## Doğrulama

[Kayıt ve uygulama kanıtı](Evidence/GARAGE-FIRST-SALE-CONTINUE-2026-12-12.md) uygulamanın üç ayrı açılışını, önceki hataları ve insan kabulü sınırlarını içerir.
