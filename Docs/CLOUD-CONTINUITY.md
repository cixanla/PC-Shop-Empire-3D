# Bilgisayardan bağımsız devam

## Hedef ve tek kaynak

[Tam Steam 1.0 hedefi](GOAL-OBJECTIVE.md), kullanıcının 12 Aralık 2026'da güncellediği Goal dosyasının tam kopyasıdır. Bu kopya bulut ortamında yerel attachment yoluna erişim gerektirmeden okunabilir. Yeni kullanıcı kararı veya Goal değişirse ana görev bu kopyayı da günceller. Eski Issue numarası veya kısa checkpoint, ürün hedefinin yerine geçmez.

Kanonik çalışma hattı `Game` projesindeki ana görevdir. GitHub deposu `cixanla/PC-Shop-Empire-3D`; RAM ve garaj siparişi yüklemesinin geliştirme dalı `codex/garage-save-memory-and-purchases` (tabanı PR #160). `main`, mevcut geliştirme dalının tamamını içermez. Bulut görevi işe başlarken uzak dalın SHA'sını doğrulamalı; yalnız varsayılan dalı indirip güncel oyun sanmamalıdır.

## Şu anda kurulmuş olan

- Kaynak, asset, sahne, paket kilidi, proje ayarları ve sürümlenmiş tasarım/kanıt belgeleri Git'te bulunur. Gönderilmiş commit'ler bilgisayardan bağımsız erişilebilir. Commit edilmemiş dosyalar, dışarıdaki build/kanıt arşivleri ve ham sohbet geçmişi bunun kapsamına kendiliğinden girmez.
- `Portable Domain Tests` iş akışı, pull request değişiminde ve `main` push'unda GitHub'ın Ubuntu ve Windows işçilerinde çalışır. On bir Unity-bağımsız assembly gerçek kaynaklarıyla ayrı ayrı derlenir; depodaki güncel test listesinin asgari sayısına ulaşılmalı ve tüm testler geçmelidir. Unity yerine sahte sınıflar oluşturulmaz. Her işçi PR'ın exact head commit'ini kullanır. Issue #147 teknik source `2239b73` iki platformda 525/525 ve 182/182 kaynak SHA eşliğiyle doğrulandı. [Tam kanıt](Evidence/INVENTORY-SNAPSHOT-2026-12-11.md).
- Koşu beş dakikayla; CI işi sekiz dakikayla sınırlıdır. Yeni koşu eski aynı-dal CI işini iptal eder. Kaynak SHA dökümü ve TRX çıktısı 30 gün CI artifact olarak saklanır. Kalıcı kabul kanıtı ayrıca sürümlenmiş belge ve yerel arşivde tutulmalıdır.
- `Repository Guard` kaynak/legacy bütünlüğünü ayrıca denetler. Her iki kontrol de Mac kapandıktan sonra sunucuda tamamlanabilir.

Bu kontroller otomatik kod yazan bir ajan değildir. Unity PlayMode, sahne, fizik, gerçek grafik, Windows IL2CPP/D3D11 ve insan girdisi kapılarının yerine geçmez.

## Bulut ajanı sınırı ve devam sözleşmesi

11 Aralık 2026'da kurulu istemcinin `codex exec --cloud --env asenvcfg_base` seçeneğiyle ayrı sunucu görevi başlatıldı. Kayıtlı ortamın otomatik bağlanan depo listesi boş olduğundan göreve herkese açık oyun deposu ve tam teknik commit verildi. İlk incelemenin kapsamı #153 iş emri yüklemesi. Bulut görevi ayrı çalışma alanında öneri üretir. Mac'e dönüşte öneriyi ana görev inceler. Yeni görev başlatmak Mac'in kapanma anını algılayan bir mekanizma gerektirir. Mevcut beş dakikalık yerel hizmet kaynak yedeklemesini yapar.

Destekli bir Codex Cloud görevi başlatıldığında şu sözleşmeyle ilerler:

1. Aynı `Game` proje bağını kullan; tam hedefi, `DEVELOPER-HANDOFF.md`, güncel Issue/ADR ve bu belgeyi oku. Uzak geliştirme dalını ve son CI sonuçlarını doğrula.
2. Mac'in bağlantısının kesilmesini mevcut çalışma ağacının temiz olduğu şeklinde yorumlama. Ana dala veya Mac çalışma ağacına doğrudan yazma; bağımsız, kapsamı sınırlı bulgular ya da uygulanabilir patch/ayrı taslak PR üret. Kaynak SHA'yı ve değiştirilen dosyaları belirt. Uzak ana dalı force-push etme.
3. Başlangıç smoke düzeltmesi ve özel PC tahsilat/stok kapanışı Mac teknik kabulünü geçti; fiziksel Windows/insan/USB açık kalır. Issue #145 sürümlü kayıt dosyası katmanı da Unity/portable kabulünü geçti. Issue #147 Inventory canlı/tarihsel snapshot ve candidate restore katmanını ekler; hedefli Unity 20/20, tam EditMode 931/931, ilgili PlayMode 2/2 ve Linux/Windows portable 525/525 geçti. Issue #149 müşteri ziyareti ve danışmanlık kaydını ekler. Sonraki bağlantı yüklenen görüşmeye ve Inventory rezervasyonuna bağlı teklif geçmişidir. Mevcut kritik iş, kalan domain kayıtlarını ve tüm para/stok/operation geçmişini aynı candidate session'a doğrulanmış restore'dur. Save UI/journal/migration bundan sonra tamamlanacaktır. Aynı alan üzerinde iki ajanı yazara dönüştürme.
4. Kaynak ortamında `python3 Tools/run-portable-domain-tests.py` ve `bash Tools/verify-repository.sh` çalıştır. Unity yoksa bunu açıkça belirt. Çalışmamış bir testi, insan/Windows senaryosunu veya eski commit sonucunu geçerli kabul kanıtı sayma.
5. Sonucu kalıcı commit/PR veya indirilebilir patch olarak koru; yalnız konuşma belleğine ya da geçici ortamın kalıcılığına güvenme. Mac tekrar bağlandığında ana görev yerel değişiklikleri koruyarak farkı inceler, entegre eder ve yerel tam kapıları çalıştırır. Kör `pull`, `reset --hard` veya son-yazan-kazan eşitlemesi yoktur.

Teknik `2239b73` commit’inde GitHub’dan ayrı bir mirror indirildi. `fsck --full` geçti; 46 uzak dal/etiket, 276 commit ve güncel tree’de 1398 dosya doğrulandı. Yerel dal/etiket geçmişinden uzak kopyada eksik commit yoktu. Ana hedefin uzak kopyası yerel goal dosyasıyla byte düzeyinde aynıydı. Teknik kanıt belgesindeki sayılar bu tarihe aittir.

## Veri kapsamı

Depo inceleme tarihinde herkese açıktır. Ham özel sohbetler, hesap bilgileri, credential/licence dosyaları ve makinenin ilgisiz içeriği bu depoya eklenmez. `Library`, `Temp`, `Logs`, `obj/bin`, yeniden üretilebilir önbellekler oyun kaynak yedeği değildir. Geçmiş commit'ler, sürümlenmiş kaynaklar ve içerik korunur; bütün eski build'lerin ve dış arşivlerin buluta yüklendiği iddia edilmez.

Tam özel arşiv aktarımı ancak erişim sınırı ve byte/SHA readback'i doğrulanmış özel depolama üzerinde tamamlanmış sayılır. USB yoksa veya kimliği doğrulanmamışsa USB yazma kapısı açık kalır.

## Resmî çalışma modeli

[Codex Cloud](https://learn.chatgpt.com/docs/cloud) ayrı bir bulut görevinde bilgisayar uyurken çalışabilir. [Ortamların kalıcılık kuralları](https://learn.chatgpt.com/docs/environments/cloud-environments#reuse-and-update-saved-state), önemli çıktıları commit etmeyi önerir; kayıtlı ortam sürüm kontrolünün yerine geçmez. Bu ürün imkânı, yukarıda kurulamadığı belirtilen otomatik yerel→bulut devrinin bu projede gerçekleştiği anlamına gelmez.

## Mac üzerindeki değişikliklerin özel yedeği

11 Aralık 2026'da açılan özel `cixanla/PC-Shop-Empire-3D-Backup` deposunun erişim listesi yalnız depo sahibini içeriyordu. Kanonik oyun kodu aynı geliştirme deposunda kalır. Kurtarma deposu zaman damgalı paketler saklar. İlk kaynak paketinde 1.407 dosya ve 47 yerel dal/etiket indirildi, açıldı ve yeniden oluşturulan Git geçmişi `fsck` kontrolünü geçti. Pakette commit edilmemiş teklif taslağı da var.

`Tools/backup-game-source.py` sürümlenmiş dosyaları, kaynak klasörlerindeki henüz eklenmemiş dosyaları, değişiklikleri ve dal/etiket geçmişini yakalar. Her değişen dosya grubunu bir defa paketler. Geçici Unity test sahneleri hariçtir. Yedekleme önce hedefin özel olduğunu ve erişim listesini kontrol eder. Paketi age ile şifreler, yükler, yeniden indirir, çözer ve dosya özetlerini ve Git geçmişini kontrol eder. Başarılı sürümü ancak bu adımların ardından kaydeder. Bağlantı hatasında sonraki çalışmada yeniden denenir. Bağlantı kaybından önce henüz gönderilmemiş değişiklikler Mac'te bekler.

Yerel kurtarma araçları, özel anahtar ve son başarılı aktarım kaydı kullanıcının `~/Library/Application Support/PCShopEmpire3D/Recovery/` klasöründedir. Şifreli paketleri açmak için `keys/recovery.agekey` gerekir. Bu anahtarı Git'e veya aynı bulut deposuna koymayın. Mac yeniden bağlandığında paketi ayrı geçici dizinde açıp manifesti kontrol edin ve çalışma ağacıyla karşılaştırın. Kaynak aracı içerik karşılaştırması yapar ve birleştirme kararını ana göreve bırakır.

Mac oturumu açıkken kullanıcıya ait `com.cixanla.pcshop.source-backup` hizmeti değişiklikleri beş dakikada bir kontrol eder. İlk zamanlanmış işlem başarıyla bitti. Kaynak değişmediyse yeni paket oluşturmaz. Geçmiş arşivleri ayrıca alınır. Game projesine bağlı 91 sohbetin 92 yerel dosyası, daha eski kayıt ara noktalarındaki 26.247 dosya ve eski doğrulama çıktıları özel depodan indirilerek kontrol edildi. [Güncel teknik doğrulama](Evidence/CUSTOMER-VISIT-SNAPSHOT-2026-12-11.md).


11 Aralık tarihli tarihçe paketlerinde 3.355.581.124 şifreli bayt, dokuz dosya halinde indirildi ve doğrulandı. Bunlar eski kayıt ara noktalarını, konsolidasyon paketini, 91 Game sohbetinin kesitini, geliştirme çıktıları ve test kanıtlarını içerir. Paketin ayrı SHA-256 dökümü ve geri okuma sonuçları özel kurtarma dizinindedir. En son `089e0a6` teknik kaynak paketinde 1.415 dosya ve 48 dal/etiket doğrulandı.

Kurtarma anahtarının ikinci yerel kopyası kullanıcının paylaşılmayan iCloud Drive klasörüne yazıldı. Son kontrolde iCloud sunucusu yüklemeyi teyit etmemişti. Çalışan bulut görevi oyunun sürümlenmiş kaynağına GitHub üzerinden erişir.

## Bağımsız bulut çalışmasının ilk sonucu

11 Aralık'ta `6b1c4342-e1ac-83ed-89d4-ca43f2c7406a` görevinden sonuç alındı. Bulut görevi `089e0a65a44fb80e1768b6a66de884e2e16211c9` sürümünü doğruladı ve kendi çalışma alanında 549/549 taşınabilir testin ve depo denetiminin geçtiğini raporladı. #153 için ikinci iş emri bozukken tezgâhın ilk kayıt tarafından sahiplenilmesini önleyecek bir tekrar deneme testi tasarladı. Bu bulgu Mac'teki ana göreve aktarıldı. Aynı sunucu görevi `codex exec resume --cloud` ile sürdürülebilir. GitHub'ın iki CI işçisinden alınan TRX dosyaları ayrı kanıtlardır.

## Mac'e geri alınan ilk bulut yaması

Aynı bulut görevi #153 için çalışan bir NUnit regresyonu yazdı. Mac ana görevi yamayı inceleyip uyguladı. Bulut görevi ve Mac ayrı ayrı 550/550 taşınabilir testi geçti. Güncel dal `codex/issue153-work-order-restore`, teknik sürüm `e21ba840e5b6aa335e29c1acf69459cd9aede172`. [Buluttan dönen test](https://github.com/cixanla/PC-Shop-Empire-3D/pull/154). Yükleyici daha sonra tamamlandı. [İş fişi kaydı](ADR-0081-CUSTOM-PC-WORK-ORDER-RESTORE.md).

Otomatik devir denemesinde Mac deneme sinyalini özel depoya yazdı. Bulut oturumu bu depoyu ve sinyali okuyamadı. Oturumda çalışan zamanlama aracı belirli bir bulut ortamında gelecekte yürütmeyi doğrulayamadı. Deneme sinyali kaldırıldı. Ayrı sunucuda kod yazımı, test ve Mac'e yama dönüşü doğrulandı. Fiziksel bağlantıyı kesme deneyi yapılmadı. Bu ilk denemede otomatik devir kurulamadı.

## Mac bağlantısı kesilince çalışan doğrulama

Özel kurtarma deposundaki saatlik iş, Mac’in beş dakikada bir gönderdiği son uzak Git sürümünü ve zamanı okur. Son bildirimin üzerinden en az 20 dakika geçmişse o sürümün kaynaklarını indirir, depo denetimini ve taşınabilir testleri çalıştırır. Bağlantı sağlıklıysa test işi açılmaz. Aynı başarılı sürümün sonuç paketi sunucuda durduğu sürece tekrar çalıştırılmaz. Sonuç paketleri 90 gün saklanır. `PCSHOP_OFFLINE_CHECKS` değişkeni `enabled` değerinden çıkarılınca yeni denetimler durur.

Mac açıkken yapılan bağlantı denetimi gereksiz çalışmayı atladı. Ayrı bir kesinti tatbikatında sunucu `e8a497d` kaynağında 553 testi geçti. Mac’e indirilen TRX ile 190 kaynak özeti doğrulandı. [Çevrimiçi deneme](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/actions/runs/48854416039) ve [kesinti tatbikatı](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/actions/runs/48854503475).

Kaynak sürümüne bağlanmış bir ajan yaması varsa aynı sunucu yamayı geçici kopyaya uygular ve testleri yeniden çalıştırır. Sonuçta yama, kaynak özeti, test dosyası ve taban commit paketlenir. Mac hizmeti başarılı paketleri kendi kurtarma dizinindeki `cloud-inbox` klasörüne alır. Ana görev yerel oyun koduna uygulamadan önce sürüm ve içerik farkını inceler. Yeni bir Codex bulut görevini bağlantı kaybında kendiliğinden başlatacak zamanlama bu oturumda doğrulanamadı.


Montaj kiti için `e8a497d` tabanına bağlı 12.958 baytlık öneri iki kez elde edildi. Sunucu geçici kopyada 554/554 testi geçti. Mac hizmeti yama ile test sonucunu indirdi ve SHA-256 `7e0907cb1d084c2afee429dbed4dead67139c841af3929368c6214b8f8c53f43` eşliğini doğruladı. İstemcinin bulut sohbeti akışı kesildikten sonra aynı sohbet yeniden açılarak aynı yama geri alındı. Bu deney sırasında Mac’in ağ bağlantısı açık kaldı. [Yamayı sınayan koşu](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/actions/runs/48855923122).

## Bilgisayar olmadan yeni kayıt testi üretme

Aynı iş akışında çalışan küçük kod modeli, eksik sürüm veya revizyon testini seçen sınırlı bir iş kuyruğuyla çalışır. Sabitlenmiş Qwen2.5-Coder-1.5B modelinin ve çalıştırıcısının SHA-256 değerleri indirmeden sonra kontrol edilir. Model, dosya biçiminde değiştirilecek baytı önerir. İşçi bundan bir NUnit testi oluşturur ve geçici oyun kopyasında derler. İsimle bulunan yeni test ve bütün taşınabilir paket başarılı olunca öneri Mac’in inceleme klasörüne döner. İki kayıt testi ana kaynağa girdikten sonra bu kuyruk durur. Yeni oyun özellikleri için ana görev ve ayrıca başlatılan Codex bulut ajanı çalışır.

İlk serbest metin denemesi eksik metotla sonuçlandı. Daha dar denemede model geçerli onaltılık bayt yazdı ve ilk ayrıştırıcı bunu reddetti. Onaltılık biçim desteğinden sonra sunucu yeni testi çalıştırdı. Mac, 554 başarılı test içeren paketi doğruladı. Kod taslağı taban commit üzerinde otomatik derlendi. Mac’in bekleyen dosyalarıyla birleştirme ve Unity kontrolleri ana göreve aittir. [Başarılı kod üretme, test ve geri dönüş tatbikatı](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/actions/runs/48857257928).


## Commit öncesi oyun kodunu sunucuda sınama

Mac hizmeti, son uzak sürüme göre değişmiş C# kaynaklarını, Unity assembly tanımlarını ve taşınabilir test listesini özel kurtarma deposuna ayrıca yükler. Yeni ve silinen dosyaları da paket listesinde tutar. Şifreli tam kurtarma paketi ayrıca devam eder. Bulutun derlemesi için gereken bu dar kaynak paketi özel depoda okunabilir. Mac, paketi geri okuyup doğruladıktan sonra son bağlantı sinyaline içerik özetini ekler.

Kesinti denetimi bu özeti görürse geçici bir kopyada belirtilen Git sürümünü açar, bekleyen dosyaların her birini doğrular ve testleri çalıştırır. İlk tatbikatta son commit’in 558 testi geçtiği halde yayımlanmamış yeni test hata verdi. Testin eksik zemin tanımı düzeltildikten sonra sunucu 559 testi geçirdi. Mac dönüş hizmeti, sunucu çıktısının özetini, dosya listesini, taban sürümü ve test sayılarını doğruladı. Gerçek ağ bağlantısı açık kaldı. [Hatayı yakalayan koşu](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/actions/runs/48862955301). [Düzeltmeyi sınayan koşu](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/actions/runs/48863133292).

Gönderimler arasındaki yerel değişiklikler bir sonraki başarılı gönderimde ulaşır. Genel özellik geliştiren Codex görevi ayrıca başlatılmalıdır. Saatlik kesinti işçisi uzaktaki kodu derler ve tanımlı test kuyruğunu işler. Unity oynanışı ile fiziksel Windows doğrulaması uygun makinede yapılır.


## Buluttan dönen anakart kayıt kodu

Codex Cloud, `a9d5c1d` kaynağında boş, yerleştirilmiş ve vidalı anakart durumları için bir kayıt kesiti ve bir test geliştirdi. İstemcinin bağlantısı koptu. Aynı sunucu görevi yeniden açıldığında daha önce tamamlanmış olan 7.484 baytlık yama geri alındı. Ayrı bir sunucu işçisi yamayı taban sürüme uyguladı ve 560/560 testi geçti. Mac dönüş hizmeti paketi indirip `31db0a9b5cb9ca0d3a7244bc23d70a5fb090447e64f7ba9ba489f1675adb0077` özetiyle doğruladı. [Yamayı yeniden derleyen sunucu koşusu](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/actions/runs/48898550535).

12 Aralık yerel saatiyle yapılan kontrolde saatlik GitHub iş akışı etkindi. Koşu geçmişinde `schedule` olayı henüz görünmüyordu. Buradaki kesinti kanıtları elle başlatılan tatbikatlardan ve yeniden açılan sunucu görevinden alındı.

## 12 Aralık — Anakart kaydıyla kesinti ve dönüş

Mac hizmeti `8ba9a8d` sürümünde 1.432 dosya ile 51 Git dalı ve etiketini içeren şifreli paketi özel depoya gönderdi. Geri indirilen paketin SHA-256 değeri `a9440fb24f35fe518c21416f6ac8f0c4916effca1c9a38b6bcadafe770d67424`. [Özel kurtarma sürümü](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/releases/tag/source-20261212T000756Z-9fe5b30c9e).

Saatlik işçinin mevcut anakart yükleyicisine özel iki sıradaki işi var. Önce geçmiş bölümünün, ardından anakart bölümünün bilinmeyen sürümünü sınayabiliyor. İlk tatbikatta ilk eksik örneği seçti. İlk gerçek öneride sürüm baytını değiştirdi. Kayıt reddedildi, aynı stok doğru kayıtla yeniden yüklenebildi. Kesinti tatbikatında bağımsız işçi 568/568 testi geçti. Mac, yamayı ve test sonuçlarını indirip doğruladı. [Sunucu koşusu](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/actions/runs/48903958190).

İşçi Mac sinyalini saatte bir inceler. Son sinyal en az 20 dakika önce geldiyse yayımlanmış kaynağı ve varsa bekleyen kodu sınar. Üretilen yamalar Mac açılınca özel gelen kutusuna alınır. Mac ana görevi bunları inceleyip güncel oyuna uygular. Saatlik işin kendiliğinden tetiklenmesi ile elle başlatılan bağlantı kesintisi tatbikatları ayrı izlenir.


Aynı ürün koduna sahip iki anakartı ayırt eden ayrı bir regresyon Codex Cloud'da yazıldı. İlk kart sökülüp depoya taşındı, ikinci kart takıldı. Yüklemeden sonra eski işlemler tekrarlandığında ikinci kart kasada kaldı. Aynı yama bağımsız sunucuda 568/568 testten geçti. Mac gelen kutusuna dönen yama ile bulut görevinin verdiği 3.467 bayt birebir eşleşti. [Bağımsız doğrulama ve dönüş](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/actions/runs/48904170753).


İşçi, tek bir uzun kesinti sırasında aynı taban sürümde kalan kayıt testlerini birlikte üretecek şekilde güncellendi. Her yeni testin gerçekten çalıştığını isim ve sonuç üzerinden kontrol ediyor. İki farklı kayıt bölümünün sürümünü bozan iki yeni regresyon 569/569 testten geçti. Aynı çalıştırmada Codex Cloud'un seri numarası değiştirme yaması ayrıca 568/568 geçti. İki yama Mac'e ayrı ayrı indirildi ve doğrulandı. [Çoklu regresyon ve geri okuma](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/actions/runs/48904644125).


## İşlemci yüklemesi ve bulutta RAM geliştirmesi

`0a64e18` sürümünde 194 kaynak dosyasının SHA-256 değeri Mac, Windows ve Linux test çıktılarında eşleşti. Her ortamda 580 taşınabilir test geçti. Mac hizmeti 1.436 dosya ve 52 Git dalı/etiketi içeren özel kaynak paketini geri okuyarak doğruladı. [Teknik sürümün testleri](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48909097126).

Aynı sürümü temel alan Codex Cloud görevi RAM seri numarası, yuva ve mandal durumu için bir kayıt bölümü ve iki test yazdı. Kesinti tatbikatında ayrı sunucu, tabanı 580 testle, yamalı sürümü 582 testle doğruladı. Mac hizmetinin aldığı 9.237 baytın tamamı ilk yamayla eşleşti. SHA-256 değeri `345b3d2cec54f77a6125865374048af8096535d03835027d2f9035e9e55e2a6f`. RAM geçmişinin yüklenmesi ve oyun içine alınması [#161](https://github.com/cixanla/PC-Shop-Empire-3D/issues/161) altında izleniyor. [Tatbikat ve sonuç paketleri](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/actions/runs/48909723478).


Mac hizmeti bulutun yalnızca yayımlanmış kaynağı sınadığı koşularda da sonuçları alır. Özel gelen kutusuna kaynak imzası ve her testin sonucu birlikte kaydedilir. İlk geri okumada `0a64e18` sürümünün 580 ayrı test sonucu doğrulandı. Yanlış Git sürümü, eksik test sayısı, başarısız test ve boş sonuç dosyasıyla yapılan dört deneme reddedildi.


## Normal garaj oturumunun buluta aktarılması

`62548eb` kaynağının 1.441 dosyası ile 53 Git dalı ve etiketi kurtarma paketinden doğrulandı. RAM montajı ve garaj siparişi birlikte çalışan sürümde 590 test geçti. [Özel kaynak paketi](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/releases/tag/source-20261212T013610Z-a6beb133f6). [İki platformun test sonuçları](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48913877741).

Raf etiketlerini ve fiyat sürümlerini kaydeden dört dosyalık öneri bağımsız sunucuda 594 test geçti. Kesinti işçisi ayrıca iki farklı siparişin aynı teslimat kimliğini sahiplenmesini engelleyen bir regresyon üretti. Bu yeni test 591 testin içinde ayrıca çalıştı. Her iki yamanın içeriği ve kaynak sürümü Mac gelen kutusunda doğrulandı. [Raf ve sipariş için bağımsız sonuçlar](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/actions/runs/48915234675).

12 Aralık'ta saatlik denetimin kaydı yenilenip sunucudan etkin olarak geri okundu. Yerel saatle 03.14 kontrolünde otomatik zamanlama olayı henüz görünmüyordu. Yukarıdaki sonuçlar elle başlatılan kesinti tatbikatlarına aittir.

Mac ana görevi iki yamayı birlikte aldı. Hedefli 40 Unity testi ve 595 taşınabilir test geçti. Dört raf testi ve sunucunun hazırladığı çift teslimat sahipliği testi Unity çıktısında isimleriyle doğrulandı.

## İlk satıştan sonra devam

`bdbfe77` için şifreli paketten 1.466 dosya ve 53 Git referansı geri okundu. [Kaynak yedeği](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/releases/tag/source-20261212T033621Z-015353aab2). Ubuntu, Windows ve Mac üzerinde aynı 202 kaynak dosyasıyla 616 test geçti. [Kayıt ve uygulama kanıtı](Evidence/GARAGE-FIRST-SALE-CONTINUE-2026-12-12.md).


`b620806` için 1.472 kaynak dosyası ve 53 Git referansı şifreli yedekten doğrulandı. [İlk satış rotası](Evidence/GARAGE-PLAYER-GUIDE-2026-12-12.md) Mac girişlerinin, GitHub kontrollerinin ve yedek sürümünün kanıtını içerir.

`0dfd456` için 1.479 kaynak dosyası ve 53 Git referansı şifreli yedekten doğrulandı. [Mac kontrol aracı](../Tools/README.md) pencere girişlerini yerelde yeniden oynatır. Uygulama paketi ve geçici oyuncu kayıtları kaynak yedeğine dahil değildir.

`19d741d` için şifreli yedekten 1.481 dosya ve 53 Git referansı doğrulandı. [Mac uygulaması ve tezgâh denemesi](Evidence/GARAGE-PLAYER-GUIDE-2026-12-12.md) altında kaynak sürümü, kayıt, paket ve test özetleri bulunur. GitHub Windows işçisi yalnız taşınabilir oyun mantığını çalıştırdı.

`34d6802` için kayıt ve montaj kodu [aynı dalda](Evidence/GARAGE-MOUNT-RESUME-2026-12-12.md) yayımlandı. Şifreli yedekten 1.483 dosya ve 53 Git referansı doğrulandı. Windows ve Ubuntu işçilerinin 202 kaynak özeti Mac ile aynı. Her ortamda 616 taşınabilir test geçti. Oyuncu kayıtları ve geliştirme paketi kaynak yedeğinin dışında kalır.

[2064159 aydınlatma değişikliği](Evidence/GARAGE-BENCH-LIGHT-2026-12-12.md) aynı dalda yayımlandı. [GitHub Windows ve Ubuntu](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48946962927) üzerinde 616 test geçti. 202 taşınabilir kaynak Mac ile eşleşti. Mac uygulaması, rehber ve görüntüler yerel prototip dizinindedir. Temiz Windows oyuncu denemesi ayrıca gereklidir.

[İşlemci ve mandal kaydı](Evidence/GARAGE-PROCESSOR-RESUME-2026-12-12.md) için `f50ced6` şifreli kaynak yedeği 1.485 dosya ile 53 Git referansını içerir. [Windows ve Ubuntu testleri](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48951460540) ile Mac koşusunun her biri 616 test geçti. 202 taşınabilir kaynak özeti aynı. Gerçek Windows oyun testi ve insan kabulü açık.

[RAM ve çift mandal](Evidence/GARAGE-MEMORY-RESUME-2026-12-12.md) için `98a6a24` şifreli kaynak yedeği 1.486 dosya ve 53 Git referansıyla geri okundu. [GitHub Windows ve Ubuntu](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48960406134) ile Mac’te 616 test geçti. 202 taşınabilir kaynak özeti aynı. Windows oyun derlemesi, ekran kartı ve insan denemesi açık.

[M.2 montaj geçmişi](Evidence/M2-STORAGE-HISTORY-2026-12-12.md) `645350e` sürümünde 619 taşınabilir testle doğrulandı. [Windows ve Ubuntu](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48964801170) ile Mac’te 203 girdi özeti eşleşti. Şifreli kaynak yedeği 1.489 dosya ve 53 Git referansıyla geri okundu.

[Garaj kaydı v5](Evidence/GARAGE-STORAGE-RESUME-2026-12-12.md) `97f2187` sürümünde 619 taşınabilir testle doğrulandı. [Windows ve Ubuntu](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48968539895) ile Mac’te 203 girdi özeti eşleşti. Şifreli kaynak yedeği 1.491 dosya ve 53 Git referansıyla geri okundu. Mac yeniden bağlandığında yerel değişiklikleri koruyun.

[Northstar N4 ve soğutucu geçmişi](Evidence/GARAGE-N4-GRIP-2026-12-12.md) `3d52b90` sürümünde 620 taşınabilir testle doğrulandı. [Windows ve Ubuntu](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48976559353) ile Mac aynı 203 kaynak dosyasını kullandı. Şifreli yedek 1498 kaynak dosyası ve 53 Git referansı içeriyor. Tam Unity ve yerel uygulama sonuçları Mac üzerinde alındı.

[T-90 soğutucu kaydı](Evidence/GARAGE-COOLER-RESUME-2026-12-12.md) `dc5b153` sürümünde 621 taşınabilir test ve 204 ortak dosya ile doğrulandı. [Windows ve Ubuntu](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48982474217) sonuçları Mac ile karşılaştırıldı. Özel şifreli yedek `source-20261212T135650Z-f7e44ee9d2` üzerinden 1.501 dosya ve 53 Git referansı doğrulandı. Fiziksel Windows oyun denemesi açık.

## T-90 tutuşu ve macun uyarısı · 1ccf04f

[Mac kanıtı](Evidence/GARAGE-T90-GRIP-2026-12-12.md) ve [Windows ile Ubuntu](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48996305169) üzerinde 621 taşınabilir test geçti. 204 ortak kaynak özeti aynıydı. Teknik sürümde şifreli yedekten 1517 dosya ve 53 Git referansı doğrulandı. Gerçek Windows oyun testi ve USB aktarımı bekliyor.
