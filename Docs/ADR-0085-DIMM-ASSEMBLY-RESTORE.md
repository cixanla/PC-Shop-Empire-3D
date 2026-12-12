# ADR-0085 — RAM modülünün ve mandalların kayıttan yüklenmesi

12 Aralık 2026. [Issue #161](https://github.com/cixanla/PC-Shop-Empire-3D/issues/161).

İşlemci ve RAM aynı anakartın montaj geçmişini paylaşır. Üçüncü geçmiş biçimi RAM'in oturtulma yönünü, ilk oturtma işlemini ve mandalın hangi işlemle kapandığını saklar. Ayrı RAM bölümünde yuvanın, kanalın ve bankın kimlikleri, seri modül, parça ürünü ve geçerli mandal durumu yer alır. Yükleyici bu bölümü kasanın güvenilen parça tanımına ve bağımsız yüklenen envantere göre yeniden üretir. Aday tezgâh, karşılaştırmalar geçtikten sonra parça yuvalarının sahipliğini birlikte alır.

Gerçek dosyaya yazılan dokuz montaj anında işlemci ve RAM'in farklı sırada takılması, anakart vidasının gevşetilip yeniden sıkılması, mandalın açılması, modülün sökülmesi ve yeniden takılması sınanır. Eski bir istek tekrarlandığında stok ve montaj geçmişinin aynı kaldığı kontrol edilir. Önceki geçmiş biçimleri, RAM bölümünde boş yuva ile sınanır. Ayrıca zamanında RAM için ayrılmış stokta, sonuçta modül tekrar elde olsa bile kayıp oturtma ve sökme hareketlerinin yüklemeyi engellediği sınanır.

İlk yazıcı için 9.237 baytlık yama 582 test geçti. Yükleyiciyi de içeren 40.441 baytlık öneri iki bağımsız bulut çalışmasında 587 test geçti. Mac gelen kutusuna dönen yamanın SHA-256 değeri `1f41022f073a5fbd9fae1c1b9d34b7dcf0db04fc997129b6239f7ff6fc7aed5a`. [Bulut doğrulaması](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/actions/runs/48910726429).

RAM ve satın alma siparişi birlikte Mac'te 151/151 hedefli Unity EditMode ve 590/590 taşınabilir testi geçti. Aynı iki kod değişikliği özel bulut işçisinde de 590/590 geçti. [Bağımsız bütünleşik doğrulama](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/actions/runs/48912649475).

Teknik sürüm `62548eb` üzerinde Mac tam 1.012/1.012 EditMode, beş grupta 198/198 PlayMode ve iki mimarili macOS player doğrulaması geçti. Otomatik müşteri teslimi ve tahsilatta on parça stoktan düştü, eski ödeme isteği ikinci bir hareket üretmedi. Oyun kendi kendine başarıyla çıktı. Mac ve iki CI işçisinde 196 kaynak dosyasının içerik özetleri eşleşti. Her ortamda 590/590 taşınabilir test geçti. [Windows ve Linux CI](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48913877741).

Mac uygulaması ve testler özel depodan şifreli indirildi, açıldı ve 351 dosya geri okundu. [Kurtarma sürümü](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/releases/tag/validation-issue161-162-62548eb).
