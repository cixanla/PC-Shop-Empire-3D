# ADR-0083 — Kasadaki anakartın ve vida durumunun yüklenmesi

12 Aralık 2026. [Issue #157](https://github.com/cixanla/PC-Shop-Empire-3D/issues/157).

## Kayıt ve yükleme

Mevcut sürüm 1 anakart bölümü kasa, yuva, vida, eller, tezgâh ve takılı parçanın kimliğini saklar. Ayrı bir sürüm 1 geçmiş bölümü her takma, sökme, sıkma ve gevşetme işlemini montaj sırasıyla saklar. Her satır işlemi, seri parçayı, ürünü, önceki takma ve sıkma işlemlerine referansları ve stok revizyonunu taşır.

Yükleyici, güvenilen kasa tanımı ile dosyadan bağımsız olarak yüklenen stoğu kullanır. Eski işlemleri tekrar uygulamadan makbuzları kurar. Elde edilen anakart bölümünü dosyadaki baytlarla karşılaştırır. Uyumlu ürün, kayıttaki gerçek seri parça, her yuvanın kapasitesi ve doluluğu doğrulanınca yeni montaj nesnesine tezgâhın yönetimini bir kez verir. Geçersiz bir kayıttan sonra aynı stokla doğru kaydı yeniden denemek mümkündür.

İş fişine ayrılmış anakartta stok sisteminin kaydettiği her eller–tezgâh transferinin revizyonu, seri parçası, ürünü ve iki konumu montaj geçmişiyle eşleşmelidir. Vidası gevşetilmiş bir kart sonradan tekrar takılabilir. Eski işlemi tekrar isteyen çağrı ilk makbuzunu alır. Rezervasyondan önceki serbest hareketlerde bağımsız bir stok hareket defteri bulunmaz. Bu hareketler sıralı montaj makbuzları ve envanterdeki fiziksel parçayla doğrulanır.

## Kapsam

Bu bölüm boş kasayı ve anakarta kadar ilerlemiş montajı yükler. Sonraki parçaların, güç durumunun ve teslim edilmiş bitmiş bir kasanın kendi kayıt bölümlerine ihtiyacı vardır. Oyuncunun menüden bütün oturumu yüklemesi ayrı izlenir. Eski, geçmişsiz projeksiyon yalnız sıfır montaj işlemine ve boş tezgâha karşılık geliyorsa kabul edilir.

## Doğrulama

Teknik sürüm `8ba9a8d` için gerçek geçici kayıt dosyasıyla altı durum denendi. Hedefli Unity koşusunda 100/100, tam EditMode koşusunda 988/988 test geçti. Atlanan, başarısız veya kararsız test yoktu. Her koşunun başı ve sonu arasında Unity kaynakları aynı kaldı. Mac, Ubuntu ve Windows taşınabilir koşularında ayrı ayrı 567 test geçti. Her bulut işçisinde 193 kaynak dosyasının SHA-256 değeri Mac ile eşleşti. [Derleme ve test kayıtları](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48903346797).


Aynı teknik sürümde 198 benzersiz PlayMode testi beş grupta geçti. Universal macOS oyunu x86_64 ve arm64 içeren çalıştırılabilir dosyayla derlendi. İmza doğrulaması geçti. Otomatik teslim ve tahsilat senaryosu doğru müşteriyi, doğru tutarı, on parçanın stoktan düşmesini ve ödemenin tekrarında ikinci işlem oluşmamasını doğruladı. Oyun normal kapandı. Senaryo hazırlanmış önkoşullar ve sanal klavye/gamepad kullandı. ThinkPad donanım testi, insan oynanışı ve USB kontrolü açık.

Buluttan dönen üç regresyon `9cf2922` ile eklendi. Aynı ürünün farklı seri numaralı iki anakartında eski takma ve sökme istekleri depodaki ilk kartı veya takılı ikinci kartı hareket ettirmedi. Geçersiz anakart ve geçmiş sürümleri doğru kayıtla yeniden denemeye izin verdi. Bu test eklerinden sonra Mac'te 570/570 taşınabilir ve 103/103 hedefli Unity testi geçti. Tam EditMode, PlayMode ve native sonuçları yukarıdaki üretim sürümüne aittir.
