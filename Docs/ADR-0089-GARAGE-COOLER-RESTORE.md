# ADR-0089 — Soğutucu ve tek kullanımlık macunla garajı yükleme

12 Aralık 2026 · [Issue #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162) · [Doğrulama](Evidence/GARAGE-COOLER-RESUME-2026-12-12.md)

İlk satıştan sonra aynı T-90 işlemcinin üzerinde gevşek veya dört noktadan sıkılmış hâlde kalabilir. [Fiziksel montaj kuralları](ADR-0036-DETERMINISTIC-SINGLE-AIR-COOLER-SEATING-AND-FOUR-POINT-RETENTION.md) geçerlidir. Sökülmüş bir soğutucunun kutudan yeni çıkmış gibi görünmesini önlemek için ilk oturtma işlemi ile stoktaki tüketim işareti birlikte doğrulanır.

## Kayıt sözleşmesi

Garajın `assembly` bölümü v6, stok sıra numarasıyla başlar. Aynı montaj sırasını taşıyan beş uzunluk önekli bölüm anakartı, işlemciyi, RAM’i, M.2 SSD’yi ve soğutucuyu tanımlar. Ardından ortak işlem geçmişi v5 gelir. Önceki beş garaj biçimi okunabilir. Yeni biçim yalnız oyuncu açıkça kaydettiğinde yazılır. Bozuk ana kayıttan yedeğe dönüldüğünde kayıt engeli sürer.

Soğutucu bölümü, seri numarası ve ürünle birlikte anakart ve işlemciyi bağlayan işlemleri, yuva ve braket kimliklerini, dört köşenin sırasını, 0° veya 180° yönü ve macun durumunu saklar. Geçmişte oturtma, sıkma, gevşetme ve sökme hareketlerinin işlem kaynakları, önceki ve sonraki macun durumları doğrulanır. Hareketleri yeniden okurken stok taşınmaz ve macun tekrar harcanmaz. Sökme yuvayı boşaltır. Aynı parçanın stok kaydındaki kullanılmış macun işareti kalır.

## Sahne

Sahne dosyasından oluşturulan bileşenler, düzenleyicideki kurulum metodunu yeniden çağırmaz. İlk eşitlemeden önce dört vidanın ayrı konumu ve dönüşü saklanır. Sıkılı görünüm her vidanın kendi başlangıcına göre 3 mm hareket ve 90° dönüş kullanır. Kayıt öncesinde gerçek parça, bağlantılar, temas alanı, yön ve vida konumları denetlenir. Yükleme başarısız olursa sahne ilk duruma döner.

## Elde tutuş ve macun uyarısı

T-90 eldeyken gövdesini iki el destekler. Yedi kanat aynı modeli paylaşır. Sahneyi değiştirmeden modelleri yeniden üretmek için düzenleyicide `PC Shop Empire/Prototype/Rebuild Northstar T-90 fan` komutunu kullan. Kaydedilecek dosyalarda Unity'nin eklediği satır sonu boşluklarını denetle.

Tüketim bilgisinin kaynağı envanterdeki seri parçadır. Kayıt şeması değişmedi. Geçerli hedef ve boşluk denetiminden sonra macun kullanılmışsa önizleme kırmızıdır. Montaj onayı aynı hata koduyla reddedilir. Sol tıkla çıkılınca eldeki uyarı ve güvenli bırakma seçeneği görünür. [Denemeler](Evidence/GARAGE-T90-GRIP-2026-12-12.md).

## Sınır

Yeni macun uygulama, serbest bırakılmış parça konumları, ekran kartı montaj geçmişi ve özel PC siparişi bu yuvanın dışında kalır. Desteklenmeyen montaj geçmişi, parça sonradan sökülse bile kaydın üzerine yazamaz.
