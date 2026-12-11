# ADR-0077 — Sürümlü snapshot zarfı ve atomik kayıt deposu

Tarih: 11 Aralık 2026<br>
Durum: Issue #145 ilk dosya katmanı uygulandı; hedefli Unity 49/49, tam EditMode 911/911 ve Linux/Windows portable 505/505 geçti. Gerçek session capture/restore ve oyuncu arayüzü ayrı kabul bekler. [Kanıt](Evidence/SAVE-SNAPSHOT-STORE-2026-12-11.md).

## Sınır

`PSE.Save`, yalnız `PSE.Core` bağımlılığıyla açık dosya sözleşmesi ve yerel dosya adaptörü sağlar. Unity nesneleri, canlı authority/capability referansları ve reflection serializer içermez. Section payload'ları sahiplenilmiş değişmez byte dizileridir. Bölüm içindeki domain kayıtlarının semantik/çapraz referans kontrolü, ileride eklenecek açık DTO codec ve candidate-session restore katmanının sorumluluğudur. Dosyanın checksum/şema kontrolünü geçmesi oyunun yüklenebildiği anlamına gelmez.

Build/catalog fingerprint'leri çağıranın güvendiği içerik manifestinden alınır; ilk dilim bunların 64 karakter lowercase SHA-256 biçimini ve beklenen değerle tam eşliğini denetler. Katalog içeriğinden fingerprint üretimi henüz uygulanmadı. `SaveContract`, desteklenen snapshot sürümü ve tam bölüm kimliği/sürüm kümesini dosyanın dışında tanımlar. Dosya kendi gereksinim listesini azaltamaz; bilinmeyen, eksik, fazla veya sürümü farklı bölüm reddedilir.

## Dosya biçimi v1

Sabit little-endian binary envelope: sekiz byte `PSESAVE\0`, int32 format sürümü, int32 snapshot şeması, 16'şar byte `.NET Guid.ToByteArray()` düzeninde slot/snapshot kimliği, int64 pozitif sıra, int32 uzunluklu ASCII build/catalog fingerprint'leri, int32 bölüm adedi. Bölümler ordinal kimlik sırasındadır; her biri int32 uzunluklu ASCII kimlik, int32 sürüm, int32 payload boyutu ve payload içerir. Son 32 byte, kendisinden önceki **tüm** header/payload'ın SHA-256 digest'idir. Gizlilik/kimlik doğrulama imzası değildir. JSON sayısı veya kültüre bağlı metin dönüşümü kullanılmaz; 2^53 üzerindeki sayılar kaybolmaz.

Dosya üst sınırı 16 MiB, bölüm 4 MiB, bölüm sayısı 64, kimlik 64 ASCII karakterdir. Encode öncesi toplam payload için 8 KiB header alanı ayrılır. Dosya uzunluğu allocation'dan önce; iç uzunluklar kalan veri ve kendi sınırından önce denetlenir. Parser trailing byte'ları reddeder, checksum'ı yeniden hesaplanmış geçersiz yapı da kabul edilmez. Kopyalanmış giriş ve owned payload, checksum/parse arasında caller mutation'ını engeller. Sabit binary fixture bağımsız Python `struct`/UUID hesabıyla aynı hash'e sahiptir.

Bağımsız inceleme, dosyanın dışarıdan büyümesi sırasında ikinci `Length` okumasının kontrol edilmiş allocation sınırını aşabileceğini saptadı. Adaptör uzunluğu artık bir kez yakalar; dizi yalnız o sınırdan oluşturulur, sonradan eklenen veri kontrollü I/O hatası verir. Deterministik growing-stream ve short-read testleri bu pencereyi ve parça parça okuma davranışını doğrular.

## Yazma ve concurrency

Güvenilen mutlak yerel dizinde GUID'den üretilen slot dosyaları kullanılır; kullanıcı adı/path içeren kayıt anahtarı yoktur. Aynı dizinde benzersiz `CreateNew` temp dosyası yazılır, `Flush(true)` ve close sonrası yeniden okunur. Geri okunan dosyanın yalnız geçerliliği değil, yazılmak istenen exact byte hash'i karşılaştırılır.

İlk yayınlama non-overwrite `File.Move`, sonraki yayınlama `File.Replace(temp, active, previous)` kullanır. `Delete(active) → Move(temp)` gibi zayıf fallback yoktur. Yalnız doğrulanmış active, previous-good olabilir; bozuk/eksik active yanında sağlam yedek varsa yeni save `RecoveryRequired` verir. Recovery işlemi ayrı, açık politika gerektirir. Temp dosyaları committed sayılmaz; yalnız o çağrının kendi temp'i temizlenebilir.

Slot lease `FileShare.None` ile korunur; lock dosyası kapanınca silinmez, çünkü farklı inode'lar üzerinden ikinci lease oluşabilir. Çağıran önceki `SaveRevision` token'ını verir: slot/snapshot kimliği, sıra ve tüm dosya hash'i eşleşmelidir. Snapshot sıra değeri tam bir artar; overflow, aynı snapshot kimliği, eski token ve başka slot token'ı reddedilir. Yayınlamadan hemen önce active tekrar kontrol edilir. Bu yerel, iş birliği yapan tek yazar protokolüdür; Steam Cloud veya başka uygulamanın aynı dosyayı dışarıdan değiştirmesi için distributed lock değildir.

## Kesinti ve recovery sonuçları

- `Committed`: yayınlanan exact aday yeniden okunmuştur; makbuz yeni token'ı taşır.
- `NotCommitted`: işlem yayınlamadan reddedilmiştir veya yayınlama hatası sonrası eski active/missing-first-save doğrulanmıştır.
- `Unknown`: yayınlama denendi fakat disk sonucu kesin doğrulanamamıştır; çağıran yeniden okuyarak uzlaştırır, eski token ile üzerine yazamaz.

Publish tamamlandıktan sonra gelen I/O hatası, aktif aday geri okunabiliyorsa başarısız sayılmaz. Temp cleanup hatası başarılı save'i başarısızlığa çevirmez. Bütün I/O hataları “dosya yok” olarak maskelenmez.

Okuma yalnız gerçek `Missing` veya `Corrupt` active sonucunda previous'ı aynı sözleşmeyle doğrular. Makbuz `Source=Previous`, `RequiresRecovery=true` ve primary hata nedenini taşır; okuma hiçbir dosyayı onarmaz veya taşımadan yükseltmez. Gelecek format/şema, içerik/bölüm uyumsuzluğu, yanlış slot, boyut sınırı ve erişim hatasında sessiz rollback yoktur. Desteklenmeyen dosyaların üzerine yazılmaz. İki dosya da bozuksa yeni oyun oluşturulmaz.

## Kabul ve açık işler

Hata enjeksiyonu temp oluşturma, yarım yazma, flush sonrası kapanma, readback, başka geçerli dosya dönen readback, replace öncesi/sonrası, yayınlama sonrası okunamama ve cleanup aşamalarını kapsar. Gerçek dosya sistemi üzerinde ilk/üç ardışık kayıt, önceki sağlam kopya, exclusive slot lock, stale token, foreign slot ve orphan temp sınanır. Linux/Windows .NET sonuçları fiziksel Unity Windows IL2CPP/Steam Cloud sonucu değildir.

`Flush(true)` dosya verisini kalıcı ortama iletmeyi ister. Dizin fsync, elektrik kesintisi, antivirüs ve cloud müdahalesinin her kombinasyonunda kayıpsızlık bu dilimde kanıtlanmış değildir. Bir önceki sağlam snapshot tutulur; çoklu döner yedek, journal, migration, cloud conflict, domain DTO/restore ve save UI henüz yoktur. Önce ayrı candidate session bütün domain invariant'larını geçmeli; sonra aktif session atomik değişmelidir.
