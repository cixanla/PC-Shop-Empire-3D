# PC Shop Empire 3D — Yaşayan Proje Bible ve Ana Handoff

**Belge rolü:** Projenin ana fikrini, güncel durumunu, teknik sınırlarını, yapılmış ve yapılacak işleri tek giriş noktasında tutar.  
**Son kapsam güncellemesi:** 12 Aralık 2026
**Authoritative ayrıntılar:** [`Docs/ProjectBible/`](Docs/ProjectBible/) ve tarihli ADR'ler.  
**Güncelleme kuralı:** Her GitHub checkpoint/pull request, etkilediği durum ve sıradaki işi bu belgede güncellemek zorundadır.

Tam güncel [Steam 1.0 hedefi](Docs/GOAL-OBJECTIVE.md) ve [bilgisayardan bağımsız devam sözleşmesi](Docs/CLOUD-CONTINUITY.md) depoda saklanır. Taşınabilir oyun mantığı paketi Mac’te 621 test içeriyor. GitHub işçileri aynı paketi Ubuntu ve Windows üzerinde çalıştırıyor.

## Garaj kaydı ve montaja devam

[T-90 tutuşu ve macun uyarısı](Docs/Evidence/GARAGE-T90-GRIP-2026-12-12.md) · `1ccf04f`. #162 kapsamında soğutucu iki el arasında tutuluyor. Kullanılmış macunla montaj kırmızı önizleme veriyor. 1.277 Unity testi ve 13 otomatik Mac oturumu geçti. Fiziksel oynanış, Windows, Steam ve USB kontrolleri bekliyor.

[T-90 ve dört vida](Docs/Evidence/GARAGE-COOLER-RESUME-2026-12-12.md) · `dc5b153`. Satıştan sonra gevşek veya sabit soğutucu, yönü ve tek kullanımlık macunuyla yükleniyor. İlk beş garaj biçimi açılabiliyor. Ekran kartı montajına geçmeden önce kaydet. Sökülmüş soğutucuya yeni macun uygulama açık. [Kayıt kararı](Docs/ADR-0089-GARAGE-COOLER-RESTORE.md).

[Northstar N4 ve satıştan montaja dönüş](Docs/Evidence/GARAGE-N4-GRIP-2026-12-12.md) · `3d52b90`. SSD iki elin arasında tutulur. Üzerine doğrudan bakıldığında yan parçalar seçimi devralmaz. Aynı garaj kaydıyla 11 otomatik açılışta ödeme ve envanter denetlendi. Tam Mac taramasında 1.066 EditMode ve 204 PlayMode geçti. İnsan ve Windows oyuncu kabulü açık.

[M.2 SSD ve vidası](Docs/ADR-0088-M2-STORAGE-RESTORE.md) garaj menüsünde kaydediliyor. [Mac uygulamasında](Docs/Evidence/GARAGE-STORAGE-RESUME-2026-12-12.md) SSD’nin takılı, vidası sıkılı ve sökülmüş durumları sınandı. Eski kayıtlar yalnız oyuncu açıkça kaydedince yeni biçime geçer. Soğutucu ve devamındaki montaj henüz bu yuvaya kaydedilmez.

RAM yuvası ve mandallar diskten yüklenebiliyor. Garaj siparişi yerleştirmeden fiziksel teslime kadar beş aşamada aynı kimlik ve geçmişle devam edebiliyor. Tüketilmiş parça stokta yeniden oluşmuyor. Raf etiketi ve fiyatın hangi sürümde olduğu kayıtla korunuyor. Aynı fiyata geri dönülse bile önceki müşteri kararı geçerli hale gelmiyor. Açık sepet yüklenince aynı ürün yeniden ayrılmıyor. İlk satışın kasa fişi ve dört muhasebe hareketi diskten dönüyor. İlk satıştan sonra müşteri ayrıldığında oyuncu duraklatma menüsünden garajını kaydedebilir. Kayıt, sonraki açılışta aynı siparişi, kasa fişini, müşteriyi ve on montaj parçasını geri getirir. Anakartın vidası, işlemci mandalı ve A2 yuvasındaki RAM’in iki mandalı aynı garaj kaydında korunur. M.2 SSD de takılı olabilir. Diğer altı parça başlangıç yerlerinde kalmalıdır. [`98a6a24` sürümünde RAM kaydı](Docs/Evidence/GARAGE-MEMORY-RESUME-2026-12-12.md) dokuz ayrı Mac açılışında denendi. [Kayıt sınırları ve hata yönetimi](Docs/ADR-0086-GARAGE-FIRST-SALE-CONTINUE.md). [RAM kararı](Docs/ADR-0085-DIMM-ASSEMBLY-RESTORE.md). [Garaj kaydı #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162).

İlk satıştan devam eden `bdbfe77` sürümünde 1.043 EditMode ve 199 PlayMode testi geçti. Bir Mac uygulama oturumunda satış yapıldı, sonraki iki açılışta kasa ve kalan parçalar doğrulandı. [Kayıt ve uygulama kanıtı](Docs/Evidence/GARAGE-FIRST-SALE-CONTINUE-2026-12-12.md).

Sıradaki iş, yatay mesafe ve kameraya göre yön fiziksel satış boyunca güncellenir. Satış sonunda fişteki tahsilat ve kalan seri parça sayısı görünür. Ürün maliyeti ile brüt sonuç duraklatma menüsündedir. [Garaj yönlendirmesi](Docs/ADR-0087-GARAGE-PLAYER-GUIDE.md).

[İlk satış rotası](Docs/Evidence/GARAGE-PLAYER-GUIDE-2026-12-12.md) ile `b620806` sürümünde mal kabul, sabit elde taşıma, dar rafa yerleştirme, müşteri kararı, tahsilat ve yeniden açılış tek rotada doğrulandı. `0dfd456` sürümünde eldivenler ve kasa panosu yenilendi. Paketlenmiş oyunda ilk satış kaydı açıldıktan sonra tezgâhtaki anakart kasaya takılabildi. İnsan oynanışı ve Windows kabulü açık.

### 12 Aralık 2026 · Satıştan tezgâha

`19d741d` sürümünde paketlenmiş Mac uygulaması, ilk satış kaydını açıp kalan anakartı tutma, oturtma, sıkma ve sökme adımlarından geçti. Sıkılı vidada sökme engellendi. Tek satış dosyası değişmeden kaldı. [Doğrulama sonuçları](Docs/Evidence/GARAGE-PLAYER-GUIDE-2026-12-12.md) ve [oyuncu adımları](Docs/ADR-0087-GARAGE-PLAYER-GUIDE.md) ayrı tutulur.

[`34d6802` sürümünde](Docs/Evidence/GARAGE-MOUNT-RESUME-2026-12-12.md) müşteri çıktıktan sonra kasaya takılan anakart ve vidası kaydedilebilir. Gevşek ve sıkılı durumlar ayrı açılışlarda doğrulandı. Diğer dokuz parça ilk yerlerinde kalmalıdır. [Güncel devam kaydı](Docs/ProjectBible/10_DEVAM_CHECKPOINT.md).

[Tezgâh ışığı 2064159](Docs/Evidence/GARAGE-BENCH-LIGHT-2026-12-12.md) ile satıştan sonra geri yüklenen kartın soketi, mandalı ve bağlantıları kasa açıklığından aydınlanır. Altı montaj noktasına ulaşan ışık, satışı ve vida durumlarını içeren Mac rotasında sınandı. Bu sürümde garaj kaydı anakart ve vidasına kadar ilerliyordu.

[`f50ced6` işlemci kaydı](Docs/Evidence/GARAGE-PROCESSOR-RESUME-2026-12-12.md) satış, anakart, vida, işlemci ve mandalı yedi Mac açılışında aynı garajda korudu. Önceki iki dosya biçimi açıkça kaydedilene kadar değişmeden kaldı. 1.055 EditMode ve 201 PlayMode testi geçti. Sonraki montaj adımı RAM yuvasını ve mandallarını aynı kayda bağlamak.

## Issue #159 — İşlemci yuvasının kaydı

Kasa artık oturtulmuş, mandalla sabitlenmiş ve sökülmüş işlemciyi gerçek kayıt dosyasından aynı seri parçayla yükleyebiliyor. Yüklenen soket, iş fişinin stok hareketleri ve anakartın işlem geçmişiyle birlikte doğrulanıyor. [İşlemci kaydı ve doğrulama](Docs/ADR-0084-PROCESSOR-SOCKET-RESTORE.md).

## Issue #157 — Kasadaki anakartın kaydı

Altı montaj anı gerçek kayıt dosyasıyla sınandı. Eski bir takma veya sökme isteği yüklendiğinde aynı işlem makbuzunu döndürüyor. İş fişine ayrılmış parçanın stok hareketiyle uyuşmayan montaj geçmişi reddediliyor. Oyuncu menüsünden tüm garajın yüklenmesi ayrı bir entegrasyon adımı. [Kayıt kararı ve test kapsamı](Docs/ADR-0083-MOTHERBOARD-ASSEMBLY-RESTORE.md).

## Issue #155 yarım montaj kaydı

Yarım montaj kayıttan yüklendiğinde oyuncunun elindeki, kitteki ve montaja teslim edilmiş seri numaralı parçalar aynı iş fişine yeniden bağlanır. Tahsil edilmiş siparişten sonra aynı tezgâhta açılan yeni iş de gerçek dosyayla doğrulandı. Kasaya takılmış parçaların mekanik durumunu ve tüm oturumu oyuncu menüsünden yükleme işleri ilerideki dilimlerdir. [Montaj kiti kaydı](Docs/ADR-0082-CUSTOM-PC-BUILD-KIT-SNAPSHOT.md).

## Önceki geliştirme — Issue #153 iş emri ve fiziksel fiş

Oyuncunun özel PC fişi, kayıttan açıldığında aynı teklif ve seri numaralı parçalarla tezgâhına döner. Ödenmiş eski iş ile aynı tezgâhtaki yeni iş birlikte korunur. Mac üzerinde 10 hedefli test ve 972 EditMode testi geçti. Sonraki oynanış bağlantısı, yarım montajın parça konumlarını ve teslim kayıtlarını geri yüklemektir. [Karar ve testler](Docs/ADR-0081-CUSTOM-PC-WORK-ORDER-RESTORE.md).

## Önceki geliştirme — Issue #151 özel PC teklif kaydı

Ödeme öncesinde ve sonrasında on parçalı teklif dosyadan doğru stok ve görüşmeye bağlanır. Kaynağın nesneleri ve yanlış ziyaret, revizyon veya maliyet reddedilir. İş emri bağının geri yüklenmesi sıradadır. [Karar kaydı](Docs/ADR-0080-CUSTOM-PC-QUOTE-SNAPSHOT.md).

## Önceki geliştirme — Issue #149 müşteri ziyareti ve danışmanlık kaydı

Güncel sürümde 950/950 EditMode, 198/198 PlayMode ve iki bulut işçisinde ayrı ayrı 544/544 test geçti. Mac uygulamasında teslim, on parçanın stoktan düşmesi ve tek tahsilat doğrulandı. [Doğrulama kaydı](Docs/Evidence/CUSTOMER-VISIT-SNAPSHOT-2026-12-11.md).

Kapanmış ziyaret ve teklifin dayandığı önceki görüşme gerçek dosyadan birlikte yükleniyor. Yeni oturum görüşmeyi kullanarak özel PC talebi açabiliyor. Eski oturumun görüşme nesnesi reddediliyor. 19 yeni Unity testi ve 544 taşınabilir test geçti. [Kayıt sözleşmesi](Docs/ADR-0079-CUSTOMER-VISIT-SNAPSHOT.md).

## Önceki checkpoint — Issue #147 gerçek Inventory kayıt/yükleme

Canlı stok ve terminal tüketim geçmişi açık v1 binary bölüm olarak yakalanıp ayrı bir Inventory candidate'ına geri kuruluyor. Container/item/batch/reservation, managed capability, allocation, pickup/placement/handoff/transfer ve kimlik tekrarını önleyen terminal kayıtlar korunuyor. Eski oturum yetkileri yeni oturumda kullanılamıyor; canonical olmayan veya bozuk kayıt yaşayan oyuna dokunmadan reddediliyor. [ADR-0078](Docs/ADR-0078-INVENTORY-SNAPSHOT-RESTORE.md).

Yeni hedefli Unity **20/20** ve yerel portable **525/525** geçti. İki bağımsız inceleme bulgusu gerçek başarısız regresyonla yeniden üretildi ve kapatıldı: terminal reservation policy ve yanlış Inventory'ye bağlı muhasebe owner'ı. Tam EditMode **931/931**, teslim/tahsilat PlayMode **2/2** ve Linux/Windows portable ayrı ayrı **525/525** geçti. [Teknik kanıt](Docs/Evidence/INVENTORY-SNAPSHOT-2026-12-11.md). Bu henüz bütün oyun oturumunun yüklenmesi değildir; sonraki iş Orders/BuildKit/Assembly ve üst katmanların aynı canonical Inventory'ye, para/işlem geçmişini koruyarak bağlanmasıdır. Save UI, tam içerik fingerprint'i, world/time/RNG ve fiziksel Windows/insan/USB kapıları açıktır.

## Önceki checkpoint — Issue #145 sürümlü oyun kayıt dosyası

Unity-bağımsız `PSE.Save` ilk katmanı eklendi: sürümlü ve boyutu sınırlı binary snapshot zarfı, tüm header/payload checksum'ı, çağıranın sağladığı build/catalog fingerprint eşliği ve tam bölüm kümesi denetimi. Aynı dizinde temp→flush→readback→atomik yayınlama; önceki sağlam kopya ve eski yazıcıyı reddeden sıra/hash token'ı bulunur. Bozuk/eksik dosya için yedek sonucu açıkça belirtilir; uyumsuz yeni sürüm sessizce geri alınmaz. [ADR-0077](Docs/ADR-0077-VERSIONED-SNAPSHOT-ATOMIC-STORE.md), [tam kanıt](Docs/Evidence/SAVE-SNAPSHOT-STORE-2026-12-11.md).

Teknik source `72ba9cf11a5adc9ef2663045ce554973c76081b9`: **49/49** yeni Unity hedefli test, tam EditMode **911/911**, Linux ve Windows portable ayrı ayrı **505/505** geçti. Kaynakların **179/179** hash eşliği her iki bulut işçisinde doğrulandı; yerel **1147/1147** source değişmedi, kanıt **44/44** readback ile mühürlendi. Bu henüz oyunun kaydedilip devam edilebildiği anlamına gelmez: domain DTO/capture, katalog fingerprint üretimi, candidate-session restore, journal/migration ve oyuncu arayüzü sıradaki işlerdir. Ana Steam 1.0 hedefi değişmedi.

## Önceki checkpoint — Issue #143 müşteri tahsilatı ve terminal geçmiş

Özel PC müşteriye teslim edildikten sonra aynı teslim noktasında ilk etkileşim kabul edilmiş teklif tutarını gösterir, ikinci etkileşim exact nakit ödemeyi alır. Perakende ve özel PC tek ledger/transaction sırasını paylaşır. On parça ve rezervasyon tek Inventory revision'ı ile tüketilir; montaj terminal kapanır; teklif, iş, kit, montaj, kalite, paket ve teslim geçmişi korunur. Para üstü/kart/borç ayrı kapsamdır.

Ödeme review'ı odak, duraklatma, dolu eller veya Inventory/Economy revision değişiminde sıfırlanır. Aynı işlem tekrar para/stok oluşturmaz. Aynı Inventory için ikinci ledger açılamaz; karışık perakende/özel-PC geçmişi her iki girişte doğrulanır. [Güncel teknik kanıt ve açık kapılar](Docs/Evidence/CUSTOM-PC-CASH-SETTLEMENT-2026-12-11.md).

Teknik kaynak `9fa263af1190144c8866c23624b42e0ff3fcdc3e` üzerinde tam EditMode **862/862**, beş süreçte eksiksiz PlayMode **198/198**, universal Mac build **330991245 bayt**, codesign ve native teslim→tahsilat testi geçti. Linux/Windows bulut testleri ayrı ayrı **456/456** geçti. Tek süreç PlayMode denemesi süre sınırına ulaştı; başarılı sonuç beş grubun toplamıdır. Fiziksel Windows, insan girdisi ve kimliği doğrulanmış USB kabulü hâlâ açıktır; Issue #143 tamamlandı sayılmaz. Sıradaki ürün işi gerçek, sürümlü oyun kayıt/yüklemedir. Bulutta çalışan CI, otomatik bilgisayar-kopması kodlama devri değildir.

## Önceki checkpoint — Issue #143 stok kapanışı temeli

`codex/issue143-custom-pc-settlement` dalında Inventory'nin terminal tüketim planı ve değişmez geçmiş makbuzu eklendi. Tam allocation tek revision ile kapanır; stok ve rezervasyon kimlikleri yeniden kullanıma kapatılır. İş/kit tarihçesi korunurken aktif tezgâh ve kit bağlantıları serbest kalır. Canlı işlem yetkisi kapalı kalır; genel managed-claim tüketimine izin verilmez.

20 yeni Inventory senaryosu dahil taşınabilir testler **456/456**, tam Unity EditMode **842/842** geçti. Paralel incelemede bulunan yanlış satır/custody eşleştirmesi, null transfer geçmişi ve kaynak/eller kabının sonradan yetkilendirilmesi hataları testlerle kapatıldı. [Kapsam ve kanıt](Docs/Evidence/INVENTORY-TERMINAL-CONSUMPTION-2026-12-11.md).

Bu API henüz oyuncu tahsilatına bağlanmadı. Sonraki kritik iş, Orders/Assembly/Quality/Fulfillment geçmişini terminal kanıta bağlamak ve mevcut tek ledger üzerinden exact-quote tahsilatı atomik tamamlamaktır. UI ödeme özeti ve oyun save/load hâlâ açıktır; Issue #143 kapatılmadı. Önceki Mac native/build sonuçları aşağıdaki source'a aittir ve bu yeni değişiklik için yeniden çalışmış sayılmaz.

## Önceki geliştirme checkpoint'i — Issue #141 r69 ve başlangıç düzeltmesi

Mühürlü özel PC paketi dispatch alanından alınır, müşteri dosyası incelenir ve ikinci etkileşimle doğru müşteriye teslim edilir. `CustomPcDeliveryAuthority`, aynı paket/müşteri/iş zincirine bağlı değişmez terminal kayıt üretir. Yanlış müşteri, tekrar teslim, eski revision, geçersiz fiziksel poz ve işlem kimliği çakışması durumu bozmadan reddedilir.

Son oyun/test source `526a722c00b3acf7c6b163cadb74f8ba3555448d`, branch `codex/issue141-dispatch-bound-customer-handover`, draft PR [#142](https://github.com/cixanla/PC-Shop-Empire-3D/pull/142). Native başlangıçtaki `work-ticket-missing` hatasında odaksız sanal klavyenin kapalı olduğu kanıtlandı. Yalnız smoke-owned Keyboard/Mouse/Gamepad aygıtlarının background yeteneği düzeltildi; normal oyuncu odak politikası ve ProjectSettings değişmedi.

Taze hedefli PlayMode **8/8**, tam EditMode **822/822**, tam PlayMode **198/198**, universal Mac build **330944237 bayt**, deep/strict codesign ve art arda üç native teslim senaryosu geçti. Yeni background regresyon testi tam koşuda keşfedildi ve geçti. [Son kanıt ve sınırlar](Docs/Evidence/NATIVE-INPUT-CLOUD-2026-12-11.md); [teslim davranışının önceki kanıtı](Docs/Evidence/DISPATCH-BOUND-CUSTOMER-HANDOVER-2026-12-11.md).

GitHub Linux ve Windows işçileri ayrıca 436 oyun mantığı testini çalıştırır. Bu Unity/Windows grafik veya insan kabulü değildir; otomatik bulut kodlama devri de kurulmuş sayılmaz. Fiziksel Windows, insan girdisi ve USB kapıları açık kaldığından Issue #141/PR #142 kapatılmadı. ProBuilder kullanıcı değişikliği unstaged korunur.

Sıradaki ürün adımı [Issue #143](https://github.com/cixanla/PC-Shop-Empire-3D/issues/143): kabul edilmiş teklif ve teslim kaydına bağlı özel PC tahsilatı, tarihçeyi koruyan exact stok/rezervasyon kapanışı ve görünür ödeme özeti. [ADR-0076](Docs/ADR-0076-CUSTOM-PC-SETTLEMENT-TERMINAL-HISTORY.md) uygulama öncesi sözleşmedir; ödeme henüz uygulanmış sayılmaz. Ardından gerçek oyun save/load zinciri gerekir.

## Önceki geliştirme checkpoint'i — Issue #139 r68 quality-bound physical packaging ve dispatch custody Mac teknik kapıları tamamlandı; fiziksel Windows ve USB bekliyor

Issue #139 technical head `79ea367af67549592a6ba58acd53afa74e7f25cb`, tree `12dabe0220ffe759750d73cc25e96e2c6774221d` üzerindedir; draft PR #140 açıktır. Unity-independent `PSE.Fulfillment` içindeki ayrı `CustomPcPackageAuthority`, exact current owner `CustomPcQualityReleaseAuthority` ile exact work order/ticket/claim evidence chain'ine bağlıdır. İkinci Inventory, Orders, Assembly, Quality, power veya Economy gameplay authority yoktur.

Immutable package receipt stable package/seal identity, exact current `ReadyForPackaging` release ve monotonik package revision'ını taşır. Exact on serialized reservation'daki yedi component ve üç typed cable source projection'ı seal sonrasında gizlenir; upstream item/receipt/history değişmez. İş, dünyada tek fiziksel `LargeBox` package custody nesnesiyle devam eder.

Allowed custody transitions PackagingWorkbench → ActorHands; ActorHands → WorldFloor/TransportCart/DispatchStaging; floor/cart/staging → ActorHands'tir. Exact operation replay same-instance, changed reuse conflict'tir. History fold replay lookup'tan önce çalışır; foreign/stale/revision/overflow/tamper input'ları fail-closed reddedilir. Side-effect-free preflight sonrasında physical move ve domain commit birlikte yürür; commit reddedilirse parent/pose/state rollback edilir.

Existing player path keyboard ile package review, gamepad ile seal, carry/cart/drop/recovery ve DispatchStaging handoff akışını çalıştırır. Packaging workbench r68 scene'de açık koridora alınmıştır. Final targeted `4/4 + 13/13 + 4/4 + 2/2 + 2/2`, final full EditMode `815/815`, PlayMode `195/195`; failed/skipped/inconclusive `0`. Universal Mac report `330891503` bayt, app `306` dosya ve deep/strict-valid `x86_64 + arm64`; Apple M1/Metal 1280×720 exact r68 native smoke `package=one physical=large-box source-projections=10 hidden-after-seal=true pickup=ok cart=hands-cart-hands dispatch=staged custody-receipts=4 replay=ok upstream=unchanged invariants=ok` markerını verdi. Observed exit ve PC Shop process residue `0`dır. Technical Repository Guard `33417330365` ve docs checkpoint `a2f74ec118b8de9021f4e400c1de961af0478ff7` Repository Guard `33418499473` geçti.

Bu bounded sonuç courier handoff, customer delivery, settlement, fault/repair, save/load veya warranty değildir. Fiziksel Windows clean exact-source x64 IL2CPP/only-D3D11 Intel Iris Xe gate ve USB checkpoint/readback cihazlar dönene kadar ertelenmiştir; UTM yerine geçmez. PR #140 draft, Issue/Roadmap `In Progress`, claim `human=false`; ProBuilder user-setting diff'i commit dışıdır ve `ProjectSettings/ProjectSettings.asset` byte-exact kalmıştır. Mac tek authoritative write/Git lane olarak Steam 1.0 Goal'ı DispatchStaging custody'sini delivery/courier/settlement zincirine bağlayan sıradaki dilime taşır.

## Önceki geliştirme checkpoint'i — Issue #137 r67 validation-bound quality release Mac teknik kapıları tamamlandı; fiziksel Windows ve USB bekliyor

Issue #137 technical head `b6c0f629b78566d743dbb041bfaf792f7c0164c8`, tree `36f8cb6cec9340966181511a18f3caa276eb12f2` üzerindedir; draft PR #138 açıktır. Unity-independent `PSE.Quality` içindeki ayrı `CustomPcQualityReleaseAuthority`, exact owner work order/ticket ile exact owner `PcValidationAuthority` ve matching `PcPowerStateAuthority` evidence chain'ine bağlıdır. İkinci Inventory, Orders, Assembly, power, validation veya Economy gameplay authority yoktur.

Immutable `CustomPcQualityReleaseReceipt`, request/quote/customer binding/inventory claim/workbench; exact on serialized reservation satırı; passed/stable validation; matching safe power-off; validation source electrical readiness ve deterministic score/stress/thermal/power/quality provenance'ını taşır. Yedi component item/product ile typed ATX24/EPS12V/PCIe-GPU cable item'ları exact reservation'a bağlıdır. Current Assembly bütün retain/secure/route operation ve cable revision'larıyla validation source snapshot'ına exact eşit kalmalıdır.

Exact command replay same-instance, changed reuse conflict'tir; distinct operation controlled rerun üretir. Receipt-history fold replay lookup'tan önce çalışır ve tamper edilmiş history replay'i dahi reddeder. New power cycle veya Assembly/cable drift historical receipt'i korur fakat current evaluation'ı `NotCurrent` yapar.

Existing station validation sonrasında strict-priority `E / A` safe shutdown, ilk `LMB / RT` quality dosyası review'ı ve ikinci `LMB / RT` `ReadyForPackaging` release'i çalıştırır. Pause/raw Pause, range/focus/LOS, busy hands, competing owner veya exact context drift review'ı input tüketmeden sıfırlar. Workbench authority yaratmadan `WaitingForValidation / AwaitingSafeShutdown / ReadyForReview / Reviewing / ReadyForPackaging / Rejected / NotCurrent` durumlarını ve exact failure code/metrics'i gösterir. Malformed quality history normal player power-on yolunu softlock etmez.

Final targeted `12/12 + 5/5 + 4/4 + 6/6`, final full EditMode `810/810`, PlayMode `191/191`; failed/skipped/inconclusive `0`. Universal Mac report `330776338` bayt, app `304` dosya ve deep/strict-valid `x86_64 + arm64`; Apple M1/Metal 1280×720 exact r67 native smoke `validation=passed stress=stable safe-shutdown=exact line-lineage=10 result=ready-for-packaging score=401 quality=good` markerını bir kez verdi. Observed exit ve PC Shop process residue `0`dır; docs checkpoint Repository Guard `33401676887` geçti.

Bu bounded sonuç fiziksel package item/workcell/custody, shipping/delivery, fault/repair, save/load, warranty veya final settlement değildir. Fiziksel Windows clean exact-source x64 IL2CPP/only-D3D11 Intel Iris Xe gate ve USB checkpoint/readback cihazlar dönene kadar ertelenmiştir; UTM yerine geçmez. PR #138 draft, Issue/Roadmap `In Progress`, claim `human=false`; ProBuilder user-setting diff'i commit dışıdır ve `ProjectSettings/ProjectSettings.asset` byte-exact kalmıştır. Mac tek authoritative write/Git lane olarak Steam 1.0 Goal'ı `ReadyForPackaging` receipt'ini fiziksel paketleme ve teslim custody zincirine bağlayan sıradaki dilime taşır.

## Önceki geliştirme checkpoint'i — Issue #135 r66 driver-bound deterministic validation Mac teknik kapıları tamamlandı; fiziksel Windows ve USB bekliyor

Issue #135 technical head `f082ef5df913ce6a4664cdda5eb64d1b26f007d6`, tree `c387100c6dd7e314768756ebfb78104f6557081d` üzerindedir; draft PR #136 açıktır. Exact current `PcFictionalDriverInstallationAuthority`, `PcPowerStateAuthority`, `AssemblyBuildAuthority` ve `PcPowerBudgetAuthority` owner chain'ine bağlı ayrı `PcValidationAuthority`, exact current driver/OS/storage, firmware → POST → power-on → preflight, electrical readiness, power budget ve bütün component/cable lineage'ını immutable `PcValidationReceipt` ledger'ına bağlar. İkinci Assembly, power, driver, Economy veya benchmark gameplay authority yoktur.

Immutable fictional `PcPerformanceCatalog` ile bounded integer-only `PcValidationProfile`, yedi exact component product metadata'sından deterministic score/stress/thermal/power/quality sonucu üretir. Prototype sonucu `401` aggregate score, `300` fixed stress step / `Stable`, CPU/GPU peak `67/64 °C`, `380 W` draw, `500 W` minimum, `550 W` installed, `+50 W` margin ve `Good` quality'dir. Wall-clock, frame timing, FPS, random, floating performance truth, host hardware probe veya gerçek sensor kullanılmaz.

Aggregate `EvaluateBenchmarkReadiness()` tam 10-parça/üç-kablo build için doğru `Success`, missing route için `PowerCableMissing`, incomplete tanım için `BuildIncomplete` döndürür. Validation current electrical/power/driver lineage'ını ayrıca fail-closed doğrular. Exact command replay same-instance, changed reuse conflict'tir; distinct operation controlled rerun üretir. Receipt-history fold replay lookup'tan önce çalışır, tamper edilmiş history replay'i dahi reddeder. Power-off history'yi korur fakat current result `NotCurrent` olur.

Existing station ilk Primary Action ile review, ikinciyle run çalıştırır; Interact strict-priority explicit power-off'tur. Pause/raw Pause, range/focus/LOS, busy hands, competing owner veya exact context drift review'ı input tüketmeden sıfırlar. Workbench authority yaratmadan `Waiting / Reviewing / Passed / Rejected / NotCurrent` durumları ile score/stress/thermal/power/quality ve exact failure code'u gösterir. Malformed validation history normal player power-off yolunu softlock etmez.

Accepted targeted `5/5 + 125/125 + 6/6 + 12/12 + 29/29`, final full EditMode `804/804`, PlayMode `187/187`; failed/skipped/inconclusive `0`. Universal Mac report `330709325` bayt, app `302` dosya ve deep/strict-valid `x86_64 + arm64`; Apple M1/Metal 1280×720 exact r66 native smoke `score=401 stress-steps=300 cpu-peak=67C gpu-peak=64C power-draw=380W minimum-psu=500W installed-psu=550W quality=good` markerını bir kez verdi. Exit ve PC Shop process residue `0`dır; Repository Guard `33389640619` geçti.

Bu bounded sonuç gerçek benchmark binary/process, internet download, wall-clock endurance, physical sensor/telemetry, fan/airflow/noise, overclock/fault/damage, repair/save/load, packaging veya delivery değildir. Fiziksel Windows clean exact-source x64 IL2CPP/only-D3D11 Intel Iris Xe gate ve USB checkpoint/readback cihazlar dönene kadar ertelenmiştir; UTM yerine geçmez. PR #136 draft, Issue/Roadmap `In Progress`, claim `human=false`; ProBuilder user-setting diff'i commit dışıdır ve `ProjectSettings/ProjectSettings.asset` byte-exact kalmıştır. Mac tek authoritative write/Git lane olarak Steam 1.0 Goal'ı validation receipt'ini tüketen fault/quality/servis karar dilimine taşır.

## Önceki geliştirme checkpoint'i — Issue #133 r65 installed-OS-bound fictional driver installation Mac teknik kapıları tamamlandı; fiziksel Windows ve USB bekliyor

Issue #133 technical head `b144a3ef1a0ac5fcbd9704c850426baa9a727044`, tree `271bf53012e44e5162cdc5bdd2f41fa2cbbd3052` üzerindedir; draft PR #134 açık/clean/mergeable ve technical Repository Guard `33378476265` başarılıdır. Exact `PcFictionalOsInstallationAuthority`, `PcPowerStateAuthority` ve `AssemblyBuildAuthority` owner chain'ine bağlı ayrı `PcFictionalDriverInstallationAuthority`, exact current installed OS/storage ile current completion firmware → POST → power-on → preflight zincirini immutable `PcFictionalDriverInstallationReceipt` ledger'ına bağlar. İkinci OS, power, firmware, Assembly veya benchmark authority yoktur.

Completion bütün component item/product, retain/secure operation ve ATX24/EPS12V/PCIe-GPU item/route/revision lineage'ını exact current snapshot üzerinden fail-closed doğrular. Product, retain-operation ve cable-revision drift receipt üretmeden reddedilir; driver revision/count ile upstream gameplay state değişmez. Exact same-command replay same-instance, changed reuse conflict'tir. Completion sonrasında Installed sonucu exact current OS/storage'a aittir; aynı OS/storage üzerinde non-storage hardware değişimi sonucu gizlemez, storage/OS değişimi current evaluation'ı reddeder ve history immutable kalır.

Existing player station ilk Primary Action ile review, ikinciyle bounded fictional Workshop Driver Bundle install çalıştırır; Interact strict-priority explicit power-off'tur. Motor pause, raw Pause edge, range/focus/LOS kaybı, busy hands ve competing owner açık review'ı input tüketmeden sıfırlar. Workbench authority yaratmadan `Waiting / Reviewing / Installed / Rejected` durumlarını ve exact failure code'u ayırır. Malformed driver history normal player power-off yolunu softlock etmez.

Önceki bounded denetimde bulunan iki production P1 ve iki acceptance açığı final kapılardan önce düzeltildi; final high-effort re-audit P0/P1 bulmadı. Targeted `5/5 + 6/6 + 1/1 + 23/23`, full EditMode `793/793`, PlayMode `181/181`; failed/skipped/inconclusive `0`. Universal Mac report `330641904` bayt, app `302` dosya ve deep/strict-valid `x86_64 + arm64`; Apple M1/Metal 1280×720 exact r65 native smoke player-triggered power-on/POST/firmware/OS/driver review/install/power-off, keyboard+mouse+virtual-gamepad, OS/storage persistence, immutable replay ve untouched benchmark/invariants markerını bir kez verdi. Exit ve PC Shop process residue `0`dır.

Bu bounded sonuç gerçek vendor driver/download/installer/kernel/device enumeration/update/reboot, benchmark/stress/thermals/quality, fault/damage, packaging veya delivery değildir. Fiziksel Windows clean exact-source x64 IL2CPP/only-D3D11 Intel Iris Xe gate ve USB checkpoint/readback cihazlar dönene kadar ertelenmiştir; UTM yerine geçmez. PR #134 draft, Issue/Roadmap `In Progress`, claim `human=false`; ProBuilder user-setting diff'i commit dışıdır ve `ProjectSettings/ProjectSettings.asset` byte-exact kalmıştır. Mac tek authoritative write/Git lane olarak Steam 1.0 Goal'ı benchmark/stres/ısı/kalite hazırlama dilimine taşır.

## Önceki geliştirme checkpoint'i — Issue #131 r64 active-UEFI-bound fictional OS installation Mac teknik kapıları tamamlandı; fiziksel Windows ve USB bekliyor

Issue #131 technical head `9e6a2334a3d6d778b97ebb9ee6d43e7cd8dbc31f`, tree `dd06f64f295f17d7285938845217e19b9e30fe57` üzerindedir; draft PR #132 açık/clean/mergeable ve technical Repository Guard `33372528502` başarılıdır. Existing `PcPowerStateAuthority` ile `AssemblyBuildAuthority` üzerine bağlı ayrı `PcFictionalOsInstallationAuthority`, exact current firmware → POST → power-on → preflight zincirini exact storage item/product, source secure operation, full Assembly revision ve source receipt lineage'ı ile immutable `PcFictionalOsInstallationReceipt` ledger'ına bağlar. İkinci power, firmware, Assembly veya gameplay authority yoktur.

Exact same-command replay aynı receipt instance'ını döndürür; changed reuse conflict ve null/foreign/stale/off/historical inputs fail-closed'dur. Installed result power-off sonrasında exact storage identity üzerinde kalır; storage removal current sonucu `NotCurrent` yapar, aynı item reseat/resecure edilince `Installed` geri gelir, farklı item installed kabul edilmez. Existing player station ilk Primary Action ile review, ikinciyle bounded fictional Workshop Standard install çalıştırır; Interact strict-priority explicit power-off'tur. Pause, raw Pause edge, range/focus/LOS kaybı, busy hands ve competing owner review'i input tüketmeden sıfırlar; Workbench observer-only'dir.

İki independent review'daki exact storage-lineage ve interaction-context-reset P1 bulguları final kapılardan önce düzeltildi; final re-audit production P0/P1 bulmadı. Targeted `4/4 + 1/1 + 6/6 + 17/17`, full EditMode `788/788`, PlayMode `175/175`; failed/skipped/inconclusive `0`. Universal Mac report `330604881` bayt, app `302` dosya ve deep/strict-valid `x86_64 + arm64`; Apple M1/Metal 1280×720 exact r64 native smoke player-triggered power-on/POST/firmware/review/install/power-off, keyboard+mouse+virtual-gamepad, identity-bound persistence, immutable replay ve untouched benchmark/invariants markerını bir kez verdi. Exit ve PC Shop process residue `0`dır.

Bu bounded sonuç gerçek Microsoft Windows/başka lisanslı OS, network download, boot media/partition/format/data-loss, product key/licensing, driver/firmware install, benchmark/thermals/damage, packaging veya delivery değildir. Fiziksel Windows clean exact-source x64 IL2CPP/only-D3D11 Intel Iris Xe gate ve USB checkpoint/readback cihazlar dönene kadar ertelenmiştir; UTM yerine geçmez. PR #132 draft, Issue/Roadmap `In Progress`, claim `human=false`; ProBuilder user-setting diff'i commit dışıdır ve `ProjectSettings/ProjectSettings.asset` byte-exact kalmıştır. Mac tek authoritative write/Git lane olarak Steam 1.0 Goal'ı installed-OS-bound fictional driver hazırlama/kurulum dilimine taşır.

## Önceki geliştirme checkpoint'i — Issue #129 r63 deterministic UEFI baseline Mac teknik kapıları tamamlandı; fiziksel Windows ve USB bekliyor

Issue #129 technical head `86df0bc236e2bf90bfc3fa0482715f06242e6f13`, tree `953a09fd3c462e387229a78148c8b28040d797f3` üzerindedir; draft PR #130 açık/mergeable ve Repository Guard `33367768909` başarılıdır. Existing `PcPowerStateAuthority`, exact current POST → power-on → preflight lineage'ına bağlı ayrı immutable `PcFirmwareBaselineReceipt` ledger'ı taşır. Stable operation ID, expected power/firmware revisions ve bounded `OptimizedDefaults / SavedAndExited` sonucu bağlanır; ikinci firmware/gameplay authority yoktur.

Exact command replay aynı receipt instance'ını döndürür; changed reuse conflict, null/foreign/stale/off/historical POST fail-closed ve aynı POST'taki ikinci distinct completion blocked'dır. Power-off active firmware pointer'ını temizler fakat historical receipt/replay'i immutable korur; sonraki power cycle yeni POST, operation ID ve firmware revision ister.

Existing Workbench ilk `LMB / RT` ile `UEFI SETUP • OPTIMIZED DEFAULTS` review açar, ikinci Primary Action ile `KAYDET VE ÇIK` yapar; `E / A` her aşamada explicit power-off'tur. Same-frame Interact strict priority taşır, co-edge Primary Action'ı tüketir ve save üretmez. Pause/competing owner input'u consume etmez; exact context kaybında review sıfırlanır. P0 malformed-history testi downstream firmware ledger invalid olsa bile görünür prompt ve normal Interact power-off yolunun makineyi Off'a getirdiğini kanıtlar.

Targeted `3/3 + 1/1 + 5/5 + 10/10`, full EditMode `784/784`, PlayMode `169/169`; failed/skipped/inconclusive `0`. Universal Mac report `330573681` bayt, app `302` dosya ve deep/strict-valid `x86_64 + arm64`; Apple M1/Metal 1280×720 exact r63 readiness ile keyboard+mouse+virtual-gamepad review→save/exit→power-off markerı birer kez geçti, exit/residue `0`. Inventory, Assembly, cable, power/POST ve benchmark state untouched; benchmark `BuildIncomplete` kalır.

Bu bounded sonuç gerçek firmware flashing/vendor BIOS, XMP/EXPO, boot/security settings, hardware fault, OS/driver, benchmark/thermals/damage, packaging veya delivery değildir. Fiziksel Windows clean exact-source x64 IL2CPP/only-D3D11 Intel Iris Xe gate ve USB checkpoint/readback cihazlar dönene kadar ertelenmiştir; UTM yerine geçmez. PR #130 draft, Issue/Roadmap `In Progress`, claim `human=false`; Mac tek authoritative write/Git lane olarak Steam 1.0 Goal'ı sürdürür.

## Önceki geliştirme checkpoint'i — Issue #127 r62 deterministic baseline POST Mac teknik kapıları tamamlandı; fiziksel Windows ve USB bekliyor

Issue #127 technical head `30ca892c4c3411b8771c10a39856089ecc5cd3f1`, tree `eaf87358b42f96beb4f5b62d2bf65af78484d03b` üzerindedir; draft PR #128 açık/clean/mergeable'dır. Existing `PcPowerStateAuthority`, exact active power-on ve onun exact preflight lineage'ına bağlı ayrı immutable `PcPostStartupReceipt` ledger'ı taşır. Receipt stable POST operation ID, expected/current power-state revision ve bağımsız monotonik POST revision'ını bağlar; ikinci gameplay authority değildir.

Exact command replay aynı receipt instance'ını döndürür; changed reuse conflict, foreign/stale/off inputs fail-closed ve aynı active cycle'daki ikinci distinct completion blocked'dır. Power-off active POST pointer'ını temizler fakat historical receipt ve replay'i immutable korur; old cycle current evaluation `NotCurrent` olur. Sonraki power cycle ayrı operation ID ve sonraki POST revision'ı kullanır.

Existing station accepted player-triggered power-on'dan hemen sonra aynı consumed Interact path'inde baseline POST completion çağrısını yapar. Domain seviyesinde power-on ve POST iki açık command olarak kalır; POST failure accepted Energized state'i gizlemez ve sonraki Interact explicit power-off'a erişir. Existing Workbench `GÜCÜ KAPAT • POST GEÇTİ`, `GÜÇ AÇIK • POST GEÇTİ` ve `FIRMWARE BEKLİYOR • BAKIM KİLİDİ AKTİF` gösterir; presentation reads side-effect-free'dir.

Final-source targeted EditMode `3/3`, full EditMode `781/781`, PlayMode `164/164`; failed/skipped/inconclusive `0`. Universal Mac report `330548985` bayt, app `302` dosya ve deep/strict-valid `x86_64 + arm64`; Apple M1/Metal 1280×720 exact r62 readiness ile `post=passed benchmark=untouched invariants=ok` markerı birer kez geçti. Repository Guard `33364272612` başarılıdır; ProBuilder user-setting diff'i commit dışındadır.

Bu bounded sonuç gerçek hardware POST code/fault, connector pinout/polarity/rail/short-circuit fiziği, firmware/BIOS/UEFI, OS, driver, benchmark, thermals, damage, packaging veya delivery değildir. Fiziksel Windows clean exact-source x64 IL2CPP/only-D3D11 Intel Iris Xe gate ve USB checkpoint/readback cihazlar dönene kadar ertelenmiştir; UTM yerine geçmez. PR #128 draft, Issue/Roadmap `In Progress`, claim `human=false`; Mac tek authoritative write/Git lane olarak Steam 1.0 Goal'ı sürdürür.

## Önceki geliştirme checkpoint'i — Issue #125 r61 safe power-state interlock Mac teknik kapıları tamamlandı; fiziksel Windows ve USB bekliyor

Issue #125 technical head `01b89e21e4329489b9a3c666edf5391710eb9c2f`, tree `bc1e5a8ec2e9852dd6d0b32c08b514bbd2c224a4` üzerindedir; draft PR #126 açıktır. Exact current Issue #123 preflight receipt'i ve canonical Assembly instance'ına reference-bound ayrı `PcPowerStateAuthority`, stable operation/revision ve immutable same-instance replay receipt'leriyle deterministic `Off → Energized → Off` döngüsünü yönetir.

Energized durumda motherboard/component/fastener removal/unretain/unsecure ve ATX24/EPS12V/PCIe-GPU unroute girişimleri central Assembly maintenance interlock'ta domain/world mutation öncesinde `ElectricalPowerOnMaintenanceBlocked` olur. Historical exact replay korunur; distinct bakım command'ı çalışmaz. Native smoke routed PCIe/GPU cable pickup'ını gerçek `PlayerCarryController` yolundan deneyerek item ownership, route ve revision zincirinin değişmediğini kanıtlar.

Existing Workbench focus/status ve normal Interact yolu reused. Keyboard/mouse ile Input System virtual-gamepad aynı single-consumer path'te preflight, `GÜCÜ AÇ` ve `GÜCÜ KAPAT • POST BEKLİYOR` akışını çalıştırır; concurrent same-frame input tek transition, pause fail-closed'dur. Prompt/readiness/gate optional authority yaratmaz. İki bounded independent review turundaki supported-failure, presentation side-effect/state, player-path proof ve coroutine cleanup P1/P2 bulguları final kapılardan önce düzeltildi; son review yeni somut P0/P1/P2 bulmadı.

Mac targeted `6/6 + 4/4`, full EditMode `778/778`, PlayMode `164/164`; failed/skipped/inconclusive `0`. Universal Mac report `330540613` bayt, app `302` dosya ve deep/strict-valid `x86_64 + arm64`; Apple M1/Metal exact r61 player smoke ve Repository Guard `33361533350` geçti. ProBuilder user-setting diff'i commit dışındadır.

Bu dilim connector pinout/polarity/short-circuit/rail/transient fiziği, fault/damage, POST, BIOS/UEFI, OS, driver, benchmark, packaging veya delivery üretmez. Fiziksel Windows clean exact-commit x64 IL2CPP/only-D3D11 Intel Iris Xe gate ve USB checkpoint/readback cihazlar dönene kadar ertelenmiştir; UTM yerine geçmez. PR #126 draft, Issue/Roadmap `In Progress`, claim `human=false`; Mac tek authoritative write/Git lane olarak Steam 1.0 Goal'ı sürdürür.

## Önceki geliştirme checkpoint'i — Issue #123 r60 player-triggered power-test preflight Mac teknik kapıları tamamlandı; fiziksel Windows ve USB bekliyor

Issue #123 technical head `3c26ce0d6de80c975b064f2dff68d96fbd4378bc`, tree `58dd983e314ecb78d94b3871dc672641e0a87b5d` üzerindedir; draft PR #124 açıktır. Exact electrical readiness ve `380 W / 500 W / 550 W` budget lineage, ayrı reference-bound `PowerTestAttemptAuthority` üzerinden oyuncunun existing Assembly Workbench'te normal Interact action'ıyla istediği tek immutable preflight receipt'ine bağlandı. Receipt exact build/chassis, component/cable items, retain/route operations, revisions, products ve policy kimliğini taşır.

Same-operation exact replay aynı receipt instance'ını döndürür; changed lineage conflict, ikinci completion blocked'dır. Cable/Assembly lineage değişirse historical replay immutable kalır, current evaluation `ContextStale` olur. Inventory, BuildKit, reservation, custody, Assembly, cable, Economy ve benchmark state değişmez. Workbench `ÖN KONTROL GEÇTİ • POWER-ON BEKLİYOR` veya stale durumda `ÖN KONTROL GEÇERSİZ` gösterir; gerçek power-on başlamaz.

Keyboard/mouse ve Input System virtual-gamepad aynı single-consumer Interact yolunu kullanır. Range/focus/LOS, pause/co-edge, busy hands, cart/Assembly/competing owner ve same-frame replay fail-closed'dur. Existing focus/status surface reused; yeni gameplay collider, renderer, light, camera, NavMesh obstacle, item veya second authority yoktur. Bağımsız review'un bir P1 replay-order ve iki P2 invariant/allocation bulgusu final kapılardan önce düzeltildi.

Mac targeted `6/6 + 3/3`, full EditMode `773/773`, PlayMode `161/161`; failed/skipped/inconclusive `0`. Universal Mac report `330507808` bayt, deep/strict-valid `x86_64 + arm64`; Apple M1/Metal exact r60 player smoke ve Repository Guard `33357285973` geçti. ProBuilder user-setting diff'i commit dışındadır.

Bu dilim power-on, connector pinout/polarity/short-circuit/rail/transient fiziği, fault/damage, POST, BIOS/UEFI, OS, driver, benchmark, packaging veya delivery üretmez. Fiziksel Windows clean exact-commit x64 IL2CPP/only-D3D11 Intel Iris Xe gate ve USB checkpoint/readback cihazlar dönene kadar ertelenmiştir; UTM yerine geçmez. PR #124 draft, Issue/Roadmap `In Progress`, claim `human=false`; Mac tek authoritative write/Git lane olarak Steam 1.0 Goal'ı sürdürür.

## Daha önceki geliştirme checkpoint'i — Issue #121 r59 exact power budget Mac teknik kapıları tamamlandı; fiziksel Windows ve USB bekliyor

Issue #121 technical head `57e6b54883ef6756c5522d1de9c17479e7cda481`, tree `8652882bb5e791c969b9c8648cfe7e242a5a92d7` üzerindedir; draft PR #122 açıktır. Canonical component catalog'a exact bağlanan immutable electrical metadata, mevcut exact electrical-readiness lineage'ını salt-okunur PSU budget assessment'ına taşır. Legacy-v1 policy `35 W` platform + `4 W` chassis + CPU/GPU/DDR5/NVMe/cooler yüklerinden `380 W` draw, yüzde 30 headroom ve 50 W ceiling ile `500 W` minimum PSU üretir; installed `550 W` PSU margin'i `+50 W`dır.

Her assessment canonical `EvaluateElectricalReadiness()` sorgusunu yeniden çalıştırır; UI boolean veya stale caller snapshot kullanmaz. Missing/foreign/mismatched profile fail-closed, undersized PSU exact blocked assessment'tır. Inventory, Assembly, BuildKit, reservation, custody, receipt, replay ve benchmark state değişmez. Workbench presentation ready durumda `GÜÇ BÜTÇESİ UYGUN / 380W / EN AZ 500W / PSU 550W / GÜÇ TESTİ BEKLİYOR` gösterir; yeni input, collider, renderer, light, camera veya authority eklenmez.

Mac targeted `15/15`, full EditMode `768/768`, PlayMode `158/158`; failed/skipped/inconclusive `0`. Universal Mac report `330465045` bayt, deep/strict-valid `x86_64 + arm64`; Apple M1/Metal exact power-budget marker ve three-state Assembly readability smoke geçti. Assembly budget `479/470`, üç 1280x720 capture byte-distinct, central glare `0`; complete settings manifesti byte-exact ve ProBuilder user-setting diff'i commit dışındadır.

Bu dilim power-test/power-on, connector pinout/polarity/short-circuit fiziği, fault/damage, POST, BIOS/OS, driver, benchmark, packaging veya delivery üretmez. Fiziksel Windows clean exact-commit x64 IL2CPP/only-D3D11 Intel Iris Xe gate ve USB checkpoint/readback cihazlar dönene kadar ertelenmiştir; UTM yerine geçmez. PR #122 draft, Issue/Roadmap `In Progress`, claim `human=false`; Mac tek authoritative write/Git lane olarak Steam 1.0 Goal'ı sürdürür.

## Önceki geliştirme checkpoint'i — Issue #119 r58 exact electrical readiness Mac teknik kapıları tamamlandı; fiziksel Windows ve USB bekliyor

Issue #119 technical head `f33a052d3f3ef25d48ff8b5d5f4d4a149f414fdc`, tree `986ff174209dc55bb98cf7f1151fc8cc480384fc` üzerindedir; draft PR #120 açıktır. Canonical seven-component retained Assembly ve exact routed ATX24/EPS12V/PCIe-GPU zinciri artık tek salt-okunur `EvaluateElectricalReadiness()` sözleşmesine sahiptir. Başarılı snapshot exact build/chassis, on stable item, yedi retain/secure ve üç route operation kimliği ile Assembly+üç cable revision'ı bağlar. Eksik/loose/unsupported/invariant drift fail-closed kalır; sorgu hiçbir authority state'ini değiştirmez.

GarageGraybox `garage-electrical-readiness-r58-v1`; existing Workbench üzerindeki presentation-only projection ready durumda `ELEKTRİK HAZIR / 10/10 PARÇA • 3/3 KABLO / GÜÇ TESTİ BEKLİYOR`, unroute sonrasında exact blocker ve `GÜÇ HAZIR DEĞİL` gösterir. Projection initialized canonical session'ı yalnız okur; collider, NavMesh obstacle, waypoint, item, input owner veya ikinci authority üretmez. İki dekoratif Ignore Raycast renderer ile authored scene `483→485`; retail runtime `488/464`, Assembly runtime `479/470`; light/camera değişmez.

Final Mac EditMode `758/758`, PlayMode `158/158`; failed/skipped/inconclusive `0`. Universal Mac report `330441141` bayt; deep/strict-valid `x86_64 + arm64` app, Apple M1/Metal exact route→ready→unroute smoke ve üç-state Assembly readability smoke geçti. Üç 1280x720 Assembly capture byte-distinct ve central glare `0`dır. ProjectSettings ve build boyunca korunan ProBuilder user-setting hashleri byte-exact kaldı; ProBuilder diff'i commit kapsamı dışındadır.

Benchmark readiness hâlâ blocked'dır; power-on, POST, BIOS/OS, driver, benchmark, packaging veya delivery state üretilmez. Fiziksel Windows yokken clean exact-head x64 IL2CPP/only-D3D11 Intel Iris Xe gate ertelenmiştir; UTM bunun yerine geçmez. USB bağlı değildir ve checkpoint/readback yapılmadı. PR #120 draft, Issue/Roadmap `In Progress`; merge/closure ve physical-human HID/endurance iddiası yoktur. Mac tek authoritative write/Git lane olarak Steam 1.0 Goal'ı sürdürür.

## Önceki geliştirme checkpoint'i — Issue #115 r57 Mac teknik kapıları tamamlandı; fiziksel Windows ve USB kapıları bekliyor

Issue #115 technical head `96d72d5202cdb72b1c017ce5e063948c892ce88d`, tree `fb8821c2dc84d887e5ef9c1940d2bef255258d3c` üzerindedir; draft PR #118 açıktır. Legacy `StarterShelf` hiyerarşisi (`17` child object, `16` renderer, `10` collider) sahneden kaldırıldı. `AuthoritativeRetailShelfA` artık exact tek retail placement/inventory authority'dir: `5` child collider, tek `PlacementSurface` (`prototype.retail-shelf-a`) ve tek shelf `InventoryPlacementZone`. İkinci shelf, surface, zone veya gameplay authority yoktur.

GarageGraybox `garage-retail-shelf-authority-r57-v1`; authored MeshRenderer `499→483` (`-16`), light/camera `5→5 / 1→1`; retail runtime total/active renderer `486/462`, Assembly regression runtime `477/468`dir. Accepted r56 customer approach→offer/basket→checkout/payment/receipt görsel zinciri ve r55 Workbench composition korunur. Retail native marker `shelf-authority=single legacy-starter-shelf=absent`; glare `0`, minimum contrast `1.348`dır. Customer NavMesh/route failure veya fallback üretilmez; existing reservation, checkout, cash, receipt, stable identity ve input authorities yeniden yazılmaz.

Mac scene contracts `11/11`, retail/Assembly targeted PlayMode `1/1 + 1/1`, keyboard/mouse + virtual-gamepad retail flow `2/2`, full EditMode `754/754`, full PlayMode `158/158`; accepted failed/skipped/inconclusive `0`dır. Universal Mac report `330421709` bayt; deep/strict-valid universal app, Apple M1/Metal r57 retail ve r55 Assembly native smoke geçti. `ProjectSettings/ProjectSettings.asset` byte-exact kaldı. Technical-baseline'ın kanıtladığı pre-existing yanlış Version Control mode repository baseline'a döndürüldü; ayrı ProBuilder ayarı unstaged ve untouched kaldı.

Issue #115 strict acceptance henüz tamamlanmış sayılmaz: fiziksel Windows makinesi yokken clean exact-head x64 IL2CPP/only-D3D11 Intel Iris Xe gate ertelendi; UTM bunun yerine geçmez. USB bağlı değildir ve immutable checkpoint/readback yapılmadı. Draft PR #118, Issue ve Roadmap `In Progress`; merge/closure yoktur. Mac tek authoritative write/Git lane olarak ana Steam 1.0 Goal'ı sürdürür. Physical-human keyboard/gamepad/endurance yayın sertifikasyonu ayrıca açık, claim `human=false`tır.

## Önceki geliştirme checkpoint'i — Issue #114 r56 kabul edildi ve PR #116 ile `main`e entegre edildi; Issue #115 bounded scene işi açıldı

Issue #114'ün bounded customer-facing retail/checkout hero-readability dilimi technical head/main `0ea82e826aff9d245e0d4002386193278f25b483`, tree `8cbe7bd7c7628d923930213de30e1bda73cb7619` üzerindedir. GarageGraybox r56; customer approach, gerçek `AuthoritativeRetailShelfA` offer/reserved-basket durumu ve gerçek checkout/payment/receipt durumunu üç karşılaştırılabilir 1280x720 composition'a taşır. `RetailCheckoutHeroProjection` yalnız mevcut authority state'ini sunuma yansıtır; ikinci item, reservation, placement, payment veya receipt authority üretmez.

Base→r56 authored MeshRenderer `490→499` (`+9`), light/camera `4→5 / 1→1`; runtime total/smoke-active renderer `502/478`dir. Dokuz ek hero renderer Ignore Raycast, no-collider/no-shadow/no-motion-vector presentation geometry'sidir. Tek soft fill spot light `0.42 / 4.4 / 110°`, shadow `off`tur. Existing customer route, retail/checkout authority, collider, NavMesh, waypoint, input ve stable serialized identity değiştirilmemiştir. Pre-existing legacy `StarterShelf` collider hacmi #114 içinde sessizce değiştirilmemiş, Issue #115'e taşınmıştır.

Mac retail hero P1 `2/2`, full EditMode `754/754`, PlayMode `158/158`; Windows full EditMode `754/754`, PlayMode `158/158`; accepted failed/skipped/inconclusive `0`dır. Universal Mac report `330481405` bayt ve strict/deep-valid `x86_64 + arm64`; clean Windows x64 IL2CPP/only-D3D11 report `1351471280` bayt ve fatal-token `0`dır. Apple M1/Metal ile Intel Iris Xe/D3D11 üçer native screenshot verdi; glare her karede `0`, minimum contrast `1.348`dır. Windows runtime `27/27`, graceful exit ve final task/firewall/process/temp residue `0` ile geçti; evidence Mac'te bağımsız hash/dimension/metric readback aldı.

Technical Guard `33109651186`, PR #116 fast-forward merge ve main Guard `33127652290` geçti; Issue #114 `CLOSED`, Roadmap `Done`dur. ADR-0013 addendum'u ve tarihli Evidence exact zinciri bağlar. USB bağlı olmadığı için #114 immutable USB checkpoint'i yazılmadı ve ayrı fiziksel teslim kapısı olarak bekliyor; bu durum teknik acceptance ile karıştırılmaz. Claim `human=false`; fiziksel HID/gamepad/endurance yayın sertifikasyonunda kalır. Parent visual Epic #18 ve ana Steam 1.0 Goal açıktır. Sıradaki bounded iş Issue #115 ile legacy `StarterShelf` collider/NavMesh hacmini tek authoritative shelf ve çakışmasız customer route sözleşmesine dönüştürmektir. Mac tek authoritative write lane'dir; UTM yardımcı taşınabilirlik kontrolü olabilir fakat fiziksel Windows/Iris Xe release kanıtının yerine geçmez.

## Önceki geliştirme checkpoint'i — Issue #111 r55 kabul edildi ve PR #112 ile `main`e entegre edildi; Epic #18 ve Steam 1.0 Goal açık

Issue #111'in bounded Assembly Workbench hero-readability dilimi technical head `1e2106a822b36f888cb9ad53ee22054ae991cda2`, tree `540992d186ff6e670569ee3cee51807798ffa427` üzerindedir. GarageGraybox r55, açık chassis/motherboard/GPU/PSU ile loose/preview/routed cable durumlarını karşılaştırılabilir 1280x720 composition'a taşır. `CableConnectorPolymer` ve `WorkshopMatteHardware` exact glare kaynaklarını non-emissive matte sunuma çeker; existing task light `0.4 / 2.8 / 62°` olarak odaklanır. Gameplay authority, collider, anchor, waypoint, route topology, stable serialized identity ve input değişmez; ProjectSettings byte-exact kalır.

Base→r55 authored MeshRenderer `486→490` (`+4`), light/camera `4→4 / 1→1`; runtime total/initial-active/smoke-active renderer `493/473/484`dür. Dört ek hero renderer Ignore Raycast, no-collider/no-light/no-shadow/no-motion-vector presentation geometry'sidir. Mac work-ticket P1 `7/7`, full EditMode `753/753`, PlayMode `157/157`; Windows full EditMode `753/753`, PlayMode `157/157`; failed/skipped/inconclusive `0`dır. Universal Mac report `330428946` bayt ve strict/deep-valid `x86_64 + arm64`; clean Windows x64 IL2CPP/only-D3D11 report `1350529280` bayt ve fatal-token `0`dır.

Apple M1/Metal ve Intel Iris Xe/D3D11 loose/preview/routed screenshot setleri üçer unique kare verdi; kritik merkez glare her karede `0/64`dır. Windows runtime final `26/26`, exit `0`, graceful shutdown; evidence Mac'e exact readback edildi. Disposable validation root, iki exact executable-path firewall rule ve beş temp dosya kaldırıldı; final process/task/firewall/temp residue `0/0/0/0`. USB Windows `D:` üzerinde Intenso Alu Line / serial `900B00076010` / `Healthy/OK` olarak yalnız okundu, yazılmadı. Claim `human=false`; fiziksel keyboard/gamepad/endurance Steam 1.0 yayın kapısındadır.

Technical Guard `33089682114`, docs Guard `33093360490`, PR #112 merge `d20d5bc9fa1a67bf0e9441253834a9de962046e8` ve main Guard `33093461437` geçti. Issue #111 `CLOSED/COMPLETED`, Roadmap `Done`; parent visual Epic #18 ve ana Steam 1.0 Goal açıktır. ADR-0013 addendum'u ve tarihli Evidence exact zinciri bağlar. Bu ilk production baseline grafiklerin tamamlandığı iddiası değildir; sıradaki bounded görsel iş müşteri-facing retail floor/checkout alanının okunabilirlik ve materyal/ışık dilini aynı ölçülü native kapılarla yükseltmektir. Mac tek authoritative write lane, Windows clean IL2CPP/D3D11 worker'dır.

## Önceki geliştirme checkpoint'i — Issue #109 r54 teknik kabul edildi; PR #110 entegrasyon kaydıdır; Epic #10 ve Steam 1.0 Goal açık

Epic #10'un onuncu ve mevcut BuildKit→Assembly kurulum dilimi technical head `1acba166855efffa906112e2df24b9b5cef550a7`, tree `eb40a392169e5288e29bc59ae75367029cc00f57` üzerindedir. Canonical reserved PCIe/GPU 6+2 cable yalnız exact owned work-order/ticket/allocation line/kind/`ModularPcie8PinPsuToGraphicsCard` family/product/serialized-item/reservation/staging-receipt tuple'ıyla; historical `10/10` aggregate, live Issue #89/#91/#93/#95/#97/#99/#102 seven-component Assembly receipt zinciri ve exact routed #105 ATX24 + #107 EPS12V sonrasında çözülür. Oyuncu aynı Unity cable instance'ını keyboard/mouse veya Input System virtual gamepad ile exact PCIe/GPU BuildKit'ten ActorHands'e alır; existing Issue #63 guided typed 8-pin + 6+2 connector/three-waypoint route'unda canonical orientation ile route eder; generic drop ve dependent PSU/GPU removal'ı bloklar; doğrudan focus edilen routed cable önceliğiyle aynı instance'ı exact lineage üzerinden unroute edip tekrar ellerine alır.

Live reservation/allocation ve immutable `10/10` staging history korunur; installed motherboard/CPU/DDR5/M.2/cooler/GPU/PSU ile exact-routed ATX24/EPS12V lineages yerinde kalır. Existing Issue #63 endpoint/waypoint/orientation/clearance/obstruction/route/unroute/replay authority tek PCIe/GPU gerçeğidir; authored route-collider allowlist narrow, foreign obstruction fail-closed'dur. Generic transfer/drop/box/stack/cart/raw Inventory ve receipt-free route bypass'ları kapalıdır. Üç cable routed olsa da bu bounded dilim electrical power-on üretmez; assembly `BuildIncomplete` kalır. ProjectSettings değiştirilmemiştir.

Targeted Mac domain EditMode `87/87`, scene contract `9/9`, P1 PlayMode `4/4`; full Mac EditMode `752/752`, PlayMode `156/156`; full Windows EditMode `752/752`, PlayMode `156/156` geçmiştir. Universal Mac report `330366591` bayt, Apple M1/Metal exact r54 smoke ve executable `x86_64 + arm64`/deep-strict codesign kapıları başarılıdır. Clean Windows x64 IL2CPP/only-D3D11 report `1349053878` bayt; Intel Iris Xe/D3D11 interactive runtime host/readiness/success `1/1/1`, forbidden `0`, graceful shutdown ve scoped process/task/firewall residue `0` ile geçti. Foreground Session-2 Win32 OS input W/A/S/D, relative mouse ve W+D-held + mouse delta zincirini exact r54 player penceresinde foreground guard ile kanıtladı.

Technical Repository Guard `33054757532` geçti. Windows final audit `28/28` check pass; validation-created exact temp-player firewall rules guarded temizlendi; evidence Mac'e exact `4599837` bayt / `924792e2…74e4` tar readback ile döndü, `30/30` manifest evidence ve üç native record plus iki self-referential audit/manifest dosyası eşleşti. Exact Windows geçici clone/build kökü Mac readback sonrasında kaldırıldı; final process/task/firewall residue `0/0/0`dır. Claim `human=false`; fiziksel keyboard/gamepad ve endurance Steam 1.0 yayın sertifikasyonunda kalır. Kabul sırasında USB yoktu; sonrasında Windows'ta `D:`/Intenso Alu Line/seri `900B00076010`/`Healthy` olarak yalnız okundu, yazılmadı. ADR-0063 ve tarihli Evidence exact hash zincirini bağlar; PR #110 integration record'dur. Ana Steam 1.0 hedefi ve Epic #10 açık kalır. Canonical on parçanın BuildKit→installed/routed fiziksel zinciri tamamlandığı için sıradaki bounded ürün işi yeni foundation genişletmesi değil, Assembly Workbench hero readability görsel kalite dilimidir; elektrik/POST/BIOS/OS/benchmark zinciri sonrasında ayrı authority paketleriyle ilerler. Mac tek authoritative write lane, Windows clean IL2CPP/D3D11 worker'dır.

## Önceki geliştirme checkpoint'i — Issue #107 r53 teknik kabul edildi ve PR #108 ile entegre edildi; Epic #10 ve Steam 1.0 Goal açık

Epic #10'un dokuzuncu BuildKit→Assembly kurulum dilimi technical head `9cd3276d60c03cec1b5b15049027523dddbee8b6`, tree `01f3edc99dd94aeeb125323048bf8532891c028a` üzerindedir. Canonical reserved EPS12V cable yalnız exact owned work-order/ticket/allocation line/kind/`ModularEps12v8PinPsuToMotherboard` family/product/serialized-item/reservation/staging-receipt tuple'ıyla; historical `10/10` aggregate, live Issue #89/#91/#93/#95/#97/#99/#102 seven-component Assembly receipt zinciri ve exact routed #105 ATX24 sonrasında çözülür. Oyuncu aynı Unity cable instance'ını keyboard/mouse veya Input System gamepad ile exact EPS12V BuildKit'ten ActorHands'e alır; existing Issue #62 guided two-endpoint/three-waypoint route'unda canonical orientation ile route eder; generic drop ve dependent removal'ları bloklar; empty-hands focus ile aynı instance'ı exact lineage üzerinden unroute edip tekrar ellerine alır.

Live reservation/allocation ve immutable `10/10` staging history korunur; installed motherboard/CPU/DDR5/M.2/cooler/GPU/PSU, exact-routed ATX24 ve staged PCIe/GPU lineages yerinde kalır. Existing Issue #62 endpoint/waypoint/orientation/clearance/obstruction/route/unroute/replay authority tek EPS12V gerçeğidir; yalnız exact chassis-right-rail/GPU/PCIe-connector colliders narrowly authored obstruction exclusion olabilir. Generic transfer/drop/box/stack/cart/raw Inventory ve receipt-free route bypass'ları fail-closed'dur. EPS12V route tek başına electrical readiness üretmez; PCIe eksikken `BuildIncomplete`, EPS12V unroute sonrasında `PowerCableMissing` kalır. ProjectSettings değiştirilmemiştir.

Targeted Mac domain EditMode `83/83`, scene contract `9/9`, P1 PlayMode `4/4`; full Mac EditMode `748/748`, PlayMode `152/152`; full Windows EditMode `748/748`, PlayMode `152/152` geçmiştir. Universal Mac report `330340220` bayt, Apple M1/Metal exact r53 smoke ve executable `x86_64 + arm64`/deep-strict codesign kapıları başarılıdır. Detached-clean Windows x64 IL2CPP/only-D3D11 report `1348030823` bayt; Intel Iris Xe/D3D11 interactive runtime host/readiness/success `1/1/1`, forbidden `0`, graceful shutdown ve scoped process/task/firewall residue `0` ile geçti. Foreground Session-2 Win32 OS input W/A/S/D, relative mouse ve W+D-held + mouse delta zincirini exact r53 player penceresinde foreground guard ile kanıtladı.

Technical Repository Guard `33044086315` geçti. Windows final audit `28/28` check pass; validation-created exact temp-player firewall rules guarded temizlendi; evidence Mac'e exact `3146658` bayt / `239614d2…525` tar readback ile döndü ve `32/32` manifest artifact plus iki self-referential audit/manifest dosyası eşleşti. Claim `human=false`; fiziksel keyboard/gamepad ve endurance Steam 1.0 yayın sertifikasyonunda kalır. Windows'ta USB/removable volume bulunmadı ve yazılmadı. ADR-0062 ve tarihli Evidence exact hash zincirini bağlar; PR #108 source/docs entegrasyonu ve ardından Issue/Roadmap kapanışı kalır. Ana Steam 1.0 hedefi ve Epic #10 açık kalır; sıradaki bounded ürün işi PCIe/GPU BuildKit→route köprüsüdür. Mac tek authoritative write lane, Windows clean IL2CPP/D3D11 worker'dır.

## Önceki geliştirme checkpoint'i — Issue #105 r52 kabul edildi ve PR #106 ile `main`e entegre edildi; Epic #10 sürüyor

Epic #10'un sekizinci BuildKit→Assembly kurulum dilimi technical head `5d6a39892cf3c585abd1046cc799a93418329cd0`, tree `263307821aeba8df6648a39756bec431e548938f` üzerindedir. Canonical reserved ATX24 cable yalnız exact owned work-order/ticket/allocation line/kind/`ModularAtx24SplitPsuToMotherboard` family/product/serialized-item/reservation/staging-receipt tuple'ıyla; historical `10/10` aggregate ve live Issue #89/#91/#93/#95/#97/#99/#102 seven-component Assembly receipt zinciri sonrasında çözülür. Oyuncu aynı Unity cable instance'ını keyboard/mouse veya Input System gamepad ile exact ATX24 BuildKit'ten ActorHands'e alır; existing Issue #61 guided endpoint/waypoint route'unda canonical orientation ile route eder; generic drop ve routed-cable PSU unretain'i bloklar; empty-hands focus ile aynı instance'ı exact lineage üzerinden unroute edip tekrar ellerine alır.

Live reservation/allocation ve immutable `10/10` staging history korunur; installed motherboard/CPU/DDR5/M.2/cooler/GPU/PSU ile EPS12V ve PCIe/GPU cable item/container/state/revision/receipt/operation lineages untouched kalır. Existing Issue #61 endpoint/waypoint/orientation/clearance/obstruction/route/unroute/replay authority tek ATX24 gerçeğidir; yalnız exact installed cooler/GPU/chassis-right-rail roots authored obstruction exclusion olabilir. Generic transfer/drop/box/stack/cart/raw Inventory ve receipt-free route bypass'ları fail-closed'dur. ATX24 route tek başına electrical readiness üretmez; EPS12V/PCIe eksikken `BuildIncomplete`, ATX24 unroute sonrasında `PowerCableMissing` kalır. ProjectSettings değiştirilmemiştir.

Targeted Mac EditMode `79/79`, P1 PlayMode `4/4`; full Mac EditMode `744/744`, PlayMode `148/148`; full Windows EditMode `744/744`, PlayMode `148/148` geçmiştir. Universal Mac report `330311979` bayt, Apple M1/Metal exact r52 smoke ve executable `x86_64 + arm64`/deep-strict codesign kapıları başarılıdır. Detached-clean Windows x64 IL2CPP/only-D3D11 report `1347195309` bayt; Intel Iris Xe/D3D11 interactive runtime host/readiness/success `1/1/1`, forbidden `0`, graceful shutdown ve scoped process/task/firewall residue `0` ile geçti. Foreground Session-2 r2 Win32 OS input W/A/S/D, relative mouse ve W+D-held + mouse delta zincirini exact r52 player penceresinde foreground guard ile kanıtladı.

Technical Repository Guard `33038180913` geçti. Windows final audit `33/33` check pass; validation-created exact temp-player firewall block rules temizlendi; evidence Mac'e exact `6091832` bayt / `5e3674de…0c21` tar readback ile döndü ve `36/36` taşınan dosya hash'i eşleşti. Claim `human=false`; fiziksel keyboard/gamepad ve endurance Steam 1.0 yayın sertifikasyonunda kalır. Windows'ta USB/removable volume bulunmadı ve yazılmadı. ADR-0061 ve tarihli Evidence exact hash zincirini bağlar; PR #106 merge `00a3f545fa7db0b08f5f4337e8229d0f69cb7781` sonrasında Issue #105/Roadmap kapandı. Ana Steam 1.0 hedefi ve Epic #10 açık kalır; sıradaki bounded ürün işi EPS12V BuildKit→route köprüsüdür. Mac tek authoritative write lane, Windows clean IL2CPP/D3D11 worker'dır.

## Önceki geliştirme checkpoint'i — Issue #102 r51 kabul edildi ve PR #103 ile `main`e entegre edildi; Epic #10 sürüyor

Epic #10'un yedinci BuildKit→Assembly kurulum dilimi technical head `740a8869e2efc1f525b9560d4d5638343c957eb5`, tree `d64e70bb6bd2d7f0d8583555146050f7060db0f2` üzerindedir. Canonical reserved ATX PS/2 power supply yalnız exact owned work-order/ticket/allocation line/product/serialized-item/reservation/staging-receipt tuple'ıyla; historical `10/10` aggregate, live Issue #89 secured motherboard, #91 retained CPU, #93 retained A2 DDR5, #95 secured primary M.2, #97 retained processor cooler ve #99 retained graphics-card receipt zinciri sonrasında çözülür. Oyuncu aynı Unity PSU instance'ını keyboard/mouse veya gamepad ile PowerSupply BuildKit'ten exact ActorHands'e alır; existing PSU-bay guided preview'da iki keyed fan orientation arasında döner; invalid orientation'ı bloklar; seat, stable four-fastener retain, retained-remove block, reverse unretain, detach ve same-instance reseat döngüsünü tamamlar. Current obstruction recovery'yi fail-closed tutar; clear sonrasında aynı instance exactly once recover olur.

Live reservation/allocation ve immutable `10/10` staging history korunur; motherboard/CPU/DDR5/M.2/cooler/GPU ve üç cable item/container/receipt/revision untouched kalır. Generic transfer/drop/box/stack/cart ve receipt-free Assembly bypass'ları fail-closed'dur; existing Issue #60 compatibility/orientation/support/rear-plane/seat/four-fastener/replay authority tek PSU Assembly gerçeğidir. Issue #61/#62/#63 cable authority exact untouched kalır, routed cable unretain/remove'u bloklar ve bu handoff route/electrical-ready state üretmez. Lower PSU chamber authored tray/status geometry ile fiziksel açılmış, ProjectSettings değiştirilmemiştir.

Targeted Mac EditMode `6/6`, PlayMode `5/5`, scene/readiness/recovery `1/1`; full Mac EditMode `739/739`, PlayMode `144/144`; full Windows EditMode `739/739`, PlayMode `144/144` geçmiştir. Universal Mac report `330279904` bayt, Apple M1/Metal exact r51 smoke ve executable `x86_64 + arm64`/deep-strict codesign kapıları başarılıdır. Detached-clean Windows x64 IL2CPP/only-D3D11 report `1346115186` bayt; Intel Iris Xe/D3D11 interactive runtime host/readiness/success `1/1/1`, forbidden `0`, graceful shutdown ve scoped residue `0` ile geçti. Foreground Session-2 Win32 OS input W/A/S/D, relative mouse ve W+D-held + mouse delta zincirini gerçek r51 player penceresinde kanıtladı.

Technical Repository Guard `33027397901` geçti. Windows final audit `27/27` check pass; evidence Mac'e exact `6587392` bayt / `c15e21ff…44a0` tar readback ile döndü. Claim `human=false`; fiziksel keyboard/gamepad ve endurance Steam 1.0 yayın sertifikasyonunda kalır. USB bulunmadı ve yazılmadı. ADR-0060 ve tarihli Evidence exact hash zincirini bağlar; source/docs `988591c18dd5fbbdcb2f16146cc1330daec87657`/Guard `33029851072`, final PR head `7ee80bba8964ccfb8edf1c3f06d89ac293fdc1a0`/Guard `33029974821`, PR #103 merge `a66c19be79b9265d1a01ff1127373136146fcd1e` ve main Guard `33030020415` geçti. Acceptance `27/27`, Issue `CLOSED`, Roadmap `Done`; ana Steam 1.0 hedefi ve Epic #10 açık kalır. Mac tek authoritative write lane, Windows clean IL2CPP/D3D11 worker'dır.

## Önceki geliştirme checkpoint'i — Issue #99 exact `034f862` kabul edildi ve PR #100 ile `main`e entegre edildi; Epic #10 sürüyor

Epic #10'un altıncı BuildKit→Assembly kurulum dilimi exact hardening head `034f862cfdc85b93e44cc0c9dded26aafdffbee6`, tree `191e9e1bfd85ef20c000fc171523c1861f3ecb21` üzerindedir. Canonical reserved graphics card yalnız exact owned work-order/ticket/allocation line/product/serialized-item/reservation/staging-receipt tuple'ıyla; historical `10/10` aggregate, live Issue #89 secured motherboard, #91 retained CPU, #93 retained A2 DDR5, #95 secured primary M.2 ve #97 retained processor-cooler receipt zinciri sonrasında çözülür. Oyuncu aynı Unity GPU instance'ını keyboard/mouse veya gamepad ile Graphics Card BuildKit'ten exact ActorHands'e alır; existing PCIe x16 guided preview'da invalid orientation'ı bloklar; seat, slot-latch + rear-bracket retain, retained-remove block, unretain, detach ve same-instance reseat döngüsünü tamamlar. Current obstruction recovery'yi fail-closed tutar; clear sonrasında aynı instance exactly once recover olur. Focus recovery ve fresh-input kapıları, WASD basılıyken mouse-look ile assembly edge'lerinin aynı frame'de güvenli çalışmasını korur.

Live reservation/allocation ve immutable `10/10` staging history korunur; motherboard/CPU/DDR5/M.2/cooler ve diğer dört item/container/receipt/revision untouched kalır. Generic transfer/drop/box/stack/cart ve receipt-free Assembly bypass'ları fail-closed'dur; existing Issue #59 compatibility/orientation/seat/latch/rear-bracket/replay authority tek GPU Assembly gerçeğidir. Issue #63 PCIe power-cable item/product/container/state/revision/receipt/operation authority exact untouched kalır, routed cable removal'ı bloklamaya devam eder ve bu handoff route üretmez.

Taze exact-head Mac kritik PlayMode `8/8`, full EditMode `733/733` ve dış etkisiz full PlayMode `140/140` geçmiştir. Universal Mac report `330252284` bayt, Apple M1/Metal exact r50 smoke ve executable `x86_64 + arm64`/deep-strict codesign kapıları başarılıdır. Clean Windows aynı committe kritik PlayMode `8/8`, full EditMode `733/733`, full PlayMode `140/140`; x64 IL2CPP/only-D3D11 report `1350304438` bayt; Intel Iris Xe/D3D11 interactive runtime host/readiness/success `1/1/1`, exit `0`, graceful shutdown ve exact player/Unity/task/PowerShell residue `0` ile geçti. Foreground Session-2 Win32 scan-code kabulü ayrı S/D hareketi, relative mouse-look ve W+D held + mouse delta zincirini gerçek player penceresinde kanıtladı.

27 Ağustos exact closure addendum'u bütün test/build/runtime/OS-input hashlerini ve ilk transient scene-import `137/140` koşusunun ardından exact isolation `3/3` + temiz full `140/140` tekrarını bağlar. Kabul `human=false`; fiziksel keyboard/gamepad ve 15 dakikalık insan dayanıklılığı test edilmiş gibi gösterilmez. v2 politika bounded Issue #99'u bu gerçek OS-input kanıtıyla kapatır; gerçek insan/fiziksel cihaz sertifikasyonu nihai Steam 1.0 yayın kapısında kalır. Önceki `d5532bb`/`0f25960` local ve sağlıklı `Alu Line` USB checkpoint geçmişi korunur, ancak exact `034f862` USB'si diye sunulmaz ve bu kapanışta USB'ye yazılmaz. Closure docs `ba07775fa1ee7dadd0a7485533b80fa7f6eaf125`, PR Guard `33021624279`, PR #100 merge `9b3d2f22b20bc04159236f2571bfe2c6b6471886` ve `main` Guard `33021671295` ile authoritative Git zincirine girdi; bounded Issue #99 Issue/Roadmap geçişi bu kaydın ardından yapılır. Ana Steam 1.0 hedefi, Epic #10 ve sonraki ürün P1'leri açık kalır. Mac tek authoritative write lane, Windows clean IL2CPP/D3D11 doğrulama worker'ıdır.

## Önceki geliştirme checkpoint'i — Issue #97 r49 teknik ve exact-head Mac/Windows native tamamlandı; source-docs/local/USB/insan/idari kapanış sürüyor

Epic #10'un beşinci BuildKit→Assembly kurulum dilimi technical head `b45806f5a584d219de74be33ed97a580af59fd68`, tree `6f62c8653ad2c8505e2927ecc80ac6987399e232` üzerindedir. Canonical reserved processor cooler yalnız exact owned work-order/ticket/allocation line/product/serialized-item/reservation/staging-receipt tuple'ıyla; historical `10/10` aggregate, live Issue #89 secured motherboard, #91 retained CPU, #93 retained A2 DDR5 ve #95 secured primary M.2 receipt zinciri sonrasında çözülür. Oyuncu aynı Unity cooler instance'ını keyboard/mouse veya gamepad ile ProcessorCooler BuildKit'ten exact ActorHands'e alır; existing guided LGA1700 slotta iki 180° orientation'dan biriyle oturtur; pre-applied TIM'i bir kez tüketir; `1→3→2→4` retain, retained-remove block, `4→2→3→1` unretain ve same-instance detach döngüsünü tamamlar. Fresh TIM olmadan reseat `ProcessorCoolerTimConsumed` ile atomik reddedilir ve cooler ellerde kalır.

Live reservation/allocation ve immutable `10/10` staging history korunur; motherboard/CPU/DDR5/M.2 ve diğer beş item/container/receipt/revision untouched kalır. Generic transfer/drop/box/stack/cart ve receipt-free Assembly bypass'ları fail-closed'dur; existing Issue #58 compatibility/seat/TIM/four-point authority tek gerçektir. Bounded fiziksel denetimin bulduğu M.2/cooler kesişmesi authored M.2 plane düzeltilerek giderilmiş, geçici collision exemption kaldırılmış ve her iki cooler orientation'ı gerçek collider ayrılığıyla doğrulanmıştır.

Full EditMode `726/726` ve full PlayMode `133/133` geçmiştir. Universal Mac report `330220810` bayt, Apple M1/Metal exact r49 smoke ve technical Repository Guard [32973861692](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32973861692) başarılıdır. Complete bundle `7630681` bayt / `2751e62e…3537` ile collision-free detached-clean Windows `issue97-b45806f5a584-r1` x64 IL2CPP/only-D3D11 report `1344385080` bayt ve fatal-token `0` verdi; Intel Iris Xe/D3D11 exact r49 runtime host/readiness/success `1/1/1`, forbidden `0`, exit `0`, graceful shutdown, deleted task ve exact residue `0` ile geçti. ADR-0058, tarihli Evidence ve `issue97` verifier contract'ı exact kanıtları bağlar; canonical teknik evidence `13/14`dür. Source/docs Guard, final receipt `14/14`, immutable local/sağlıklı fiziksel USB ve exact-r49 gerçek insan oturumu bekler; strict acceptance `29/30`, Issue #97/Roadmap ve draft PR #98 açık In Progress kalır.

Ana ürün hedefi fiziksel 3D teknoloji mağazası/servis/montaj döngüsünü legacy Dashboard parity, küçükten büyüğe mağaza, personel/müşteri, işlevsel mahalle, kişisel ev, araç/kargo/lojistik, dünya NPC ekolojisi, mekânsal ses/zaman/hava ve güvenli offline Local Advisor/Guardian sınırlarıyla birleştirir. İçerik boyutu kalite ve ölçüme bağlıdır; retail oyun OpenAI/ChatGPT/Codex/internet/model indirme bağı taşımaz ve kontrolsüz kendi kendini kodlayan sistem içermez. Mac tek authoritative write lane, Windows exact detached-clean IL2CPP/D3D11 worker'dır.

## Önceki geliştirme checkpoint'i — Issue #95 r48 teknik ve exact-head Mac/Windows native tamamlandı; source-docs/local/USB/insan/idari kapanış sürüyor

Epic #10'un dördüncü BuildKit→Assembly kurulum dilimi technical head `42c1ae4dff2421b38879c0bfc82b4bf52522be1e`, tree `16304340da0ae7e42d8e7dd1ea6aef66ffe27efc` üzerindedir. Canonical reserved M.2 2280 NVMe yalnız exact owned work-order/ticket/allocation line/product/serialized-item/reservation/staging-receipt tuple'ıyla; historical `10/10` aggregate, live Issue #89 secured-motherboard, Issue #91 retained-CPU ve Issue #93 retained-A2-DDR5 receipt zinciri sonrasında çözülür. Oyuncu aynı Unity SSD instance'ını keyboard/mouse veya gamepad ile Storage BuildKit'ten exact ActorHands'e alır, existing primary M-key slota 18° guided girişle oturtur, flat seat'e bastırır, motherboard-owned captive screw'u sıkar, secured remove block'unu doğrular, gevşetir, detach→same-instance hands→reseat döngüsünü tamamlar. Live reservation/allocation ve immutable `10/10` staging history korunur; motherboard/CPU/DDR5 ve diğer altı item/container/receipt/revision untouched kalır.

Pickup atomikliği Issue #95'te açık biçimde iki güvenli aşamadır: physical projection önce reversibly stage edilir, fakat held-input state yayınlanmaz; exact authority commit sonrasında item elde görünür. Authority reddederse aynı instance exact BuildKit safe pose'una geri alınır. Physical-stage failure ve authority-rejection rollback testleri duplicate/ghost/loss olmadığını kanıtlar. Generic transfer/drop/box/stack/cart ve receipt-free Assembly bypass'ları fail-closed'dur; existing Issue #57 M.2 topology/seat/press/captive-screw authority tek gerçektir.

Pause/focus-regain de continuous input için fail-safe sınırdır: held keyboard/gamepad Move ve gamepad Look, tüm resolved controls neutral olmadan resume sonrasında hareket/look üretemez. `W+S` / `A+D` gibi karşıt tuşlar aggregate olarak sıfır olsa bile latch'i erken çözmez; rebind ve çoklu cihazlar korunur, fresh mouse delta duyarlı kalır.

Full EditMode `722/722` ve full PlayMode `130/130` geçmiştir. Universal Mac report `330195891` bayt, Apple M1/Metal exact r48 smoke ve technical Repository Guard [32962078481](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32962078481) başarılıdır. Complete bundle `7626490` bayt / `f11c846b…3748` ile collision-free detached-clean Windows `issue95-42c1ae4-opposing-neutral-v3` x64 IL2CPP/only-D3D11 report `1343654204` bayt ve fatal-token `0` verdi; Intel Iris Xe Direct3D 11.0 level 11.1 exact r48 runtime host/readiness/success `1/1/1`, forbidden `0`, exit `0`, graceful shutdown, deleted task ve player/Unity/task residue `0` ile geçti. ADR-0057, tarihli Evidence ve `issue95` verifier contract'ı exact kanıtları bağlar; canonical teknik evidence `13/14`dür. Source/docs Guard, final receipt `14/14`, immutable local/sağlıklı fiziksel USB ve exact-r48 gerçek insan oturumu bekler; strict acceptance `26/27`, Issue #95/Roadmap ve draft PR #96 açık In Progress kalır. Windows D: volume `Warning / Full Repair Needed` olduğu için USB checkpoint yazımı yasaktır.

Ana ürün hedefi fiziksel 3D teknoloji mağazası/servis/montaj döngüsünü legacy Dashboard parity, küçükten büyüğe mağaza, personel/müşteri, işlevsel mahalle, kişisel ev, araç/kargo/lojistik, dünya NPC ekolojisi, mekânsal ses/zaman/hava ve güvenli offline Local Advisor/Guardian sınırlarıyla birleştirir. İçerik boyutu kalite ve ölçüme bağlıdır; retail oyun OpenAI/ChatGPT/Codex/internet/model indirme bağı taşımaz ve kontrolsüz kendi kendini kodlayan sistem içermez. Mac tek authoritative write lane, Windows exact detached-clean IL2CPP/D3D11 worker'dır.

## Önceki geliştirme checkpoint'i — Issue #93 r47 teknik ve exact-head Mac/Windows native tamamlandı; source-docs/local/USB/insan/idari kapanış sürüyor

Epic #10'un üçüncü BuildKit→Assembly kurulum dilimi technical head `0caca090d2859dfb78219abb089274fe599eaca2`, tree `e52c75872a8ec59a98b63c0c46d5e3f6f9c5e084` üzerindedir. Canonical DDR5 UDIMM yalnız exact owned work-order/ticket/allocation line/product/serialized-item/reservation/staging-receipt tuple'ıyla; historical ten-receipt `10/10` aggregate, live Issue #89 secured-motherboard ve Issue #91 retained-CPU receipt zinciri sonrasında çözülür. Oyuncu aynı Unity DIMM instance'ını keyboard/mouse veya gamepad ile BuildKit'ten exact ActorHands'e alır, existing keyed A2 MemorySlot'a oturtur, iki mandalı kapatıp açar, detach→same-instance hands→reseat döngüsünü tamamlar. Live reservation/allocation ve immutable `10/10` staging history korunur; secured motherboard, retained CPU ve diğer yedi item/container/receipt/revision untouched kalır. Generic transfer/drop/box/stack/cart ve receipt-free Assembly bypass'ları fail-closed'dur; domain commit physical mutation'dan önce gelir.

Full EditMode `718/718` ve full PlayMode `125/125` geçmiştir. Universal Mac report `330173019` bayt, Apple M1/Metal exact r47 smoke ve technical Repository Guard `32946849858` başarılıdır. Complete bundle üzerinden collision-free detached-clean Windows `issue93-0caca09-hardened-v1` x64 IL2CPP/only-D3D11 report `1342974093` bayt ve fatal-token `0` verdi; Intel Iris Xe Direct3D 11.0 level 11.1 exact r47 runtime, graceful exit, task deletion ve player/Unity/task residue `0` ile geçti. ADR-0056, tarihli Evidence ve `issue93` verifier contract'ı mevcut exact Mac/Windows hashlerini bağlar; canonical teknik evidence `13/14`dür. Source/docs Guard, final receipt `14/14`, immutable local/sağlıklı fiziksel USB ve exact-r47 gerçek insan oturumu bekler; strict acceptance `25/26`, Issue #93/Roadmap ve draft PR #94 açık In Progress kalır. Windows D: volume Dirty/`Full Repair Needed` olduğu için USB checkpoint yazımı yasaktır.

Ana ürün hedefi fiziksel 3D teknoloji mağazası/servis/montaj döngüsünü legacy Dashboard parity, küçükten büyüğe mağaza, personel/müşteri, işlevsel mahalle, kişisel ev, araç/kargo/lojistik, dünya NPC ekolojisi, mekânsal ses/zaman/hava ve güvenli offline Local Advisor/Guardian sınırlarıyla birleştirir. İçerik boyutu kalite ve ölçüme bağlıdır; retail oyun OpenAI/ChatGPT/Codex/internet/model indirme bağı taşımaz ve kontrolsüz kendi kendini kodlayan sistem içermez. Mac tek authoritative write lane, Windows exact detached-clean IL2CPP/D3D11 worker'dır.

## Önceki geliştirme checkpoint'i — Issue #91 r46 teknik/source-CI ve exact-head Mac/Windows native tamamlandı; source-docs/local/USB/insan/idari kapanış sürüyor

Epic #10'un ikinci BuildKit→Assembly kurulum dilimi technical head `003c93f2de191ff3b295a8a88454e74617521970`, tree `1e46049a9a253559b2f9f4ab41524e8be5e0f9ab` üzerindedir. Canonical CPU yalnız exact owned work-order/ticket/allocation line/product/serialized-item/reservation/staging-receipt tuple'ıyla; historical ten-receipt `10/10` aggregate, live Issue #89 motherboard handoff, exact Workbench custody, `SeatedSecured` ve attach/secure receipts sonrasında çözülür. Oyuncu aynı Unity CPU instance'ını keyboard/mouse veya gamepad ile BuildKit'ten exact ActorHands'e alır, existing keyed ProcessorSocket'e oturtur, retention'ı kapatıp açar, detach→same-instance hands→reseat döngüsünü tamamlar. Live reservation/allocation ve immutable `10/10` staging history korunur; secured motherboard ve diğer sekiz item/container/receipt/revision untouched kalır. Generic transfer/drop/box/stack/cart ve receipt-free Assembly bypass'ları fail-closed'dur; domain commit physical mutation'dan önce gelir.

Full EditMode `715/715` ve full PlayMode `122/122` geçmiştir. Universal Mac report `330127900` bayt, Apple M1/Metal exact r46 smoke ve technical Repository Guard `32937325469` başarılıdır. Detached-clean Windows `issue91-hardened-v2` x64 IL2CPP report `1342422475` bayt; Intel Iris Xe Direct3D 11.0 level 11.1 exact r46 runtime, graceful exit, task deletion, player/Unity/build-task residue `0` ve exact-head clean checkout ile geçti. ADR-0055 ve tarihli Evidence mevcut exact hashleri bağlar; canonical teknik evidence `13/14`dür. Source/docs Guard, final source receipt `14/14`, immutable local/sağlıklı fiziksel USB ve exact-r46 gerçek insan oturumu bekler; strict acceptance `24/25`, Issue #91/Roadmap ve draft PR #92 açık In Progress kalır.

Ana ürün hedefi fiziksel 3D teknoloji mağazası/servis/montaj döngüsünü legacy Dashboard parity, küçükten büyüğe mağaza, personel/müşteri, işlevsel mahalle, kişisel ev, araç/kargo/lojistik, dünya NPC ekolojisi, mekânsal ses/zaman/hava ve güvenli offline Local Advisor/Guardian sınırlarıyla birleştirir. İçerik boyutu kalite ve ölçüme bağlıdır; retail oyun OpenAI/ChatGPT/Codex/internet/model indirme bağı taşımaz ve kontrolsüz kendi kendini kodlayan sistem içermez. Mac tek authoritative write lane, Windows exact detached-clean IL2CPP/D3D11 worker'dır.

## Önceki geliştirme checkpoint'i — Issue #89 r45 teknik/source-CI ve exact-head Mac/Windows native tamamlandı; source/docs/local/USB/insan/idari kapanış sürüyor

Epic #10'un ilk BuildKit→Assembly kurulum dilimi technical head `2fdf371206bc58c32e1c20d471f4abe7c0bfba01`, tree `c5e6de5942993a98735984caca4a04fd396105f6` üzerindedir. Accepted work-order/ticket/allocation içindeki canonical motherboard yalnız exact line/product/serialized-item/reservation tuple'ıyla ve authoritative historical ten-receipt `10/10` aggregate ile çözülür. Oyuncu aynı Unity motherboard instance'ını keyboard/mouse veya gamepad ile BuildKit'ten exact ActorHands'e alır, existing guided seat üzerinden açık kasadaki exact Assembly Workbench'e oturtur, canonical fastener ile secure eder, sonra unsecure→detach→same-instance hands→reseat döngüsünü tamamlar. Live reservation/allocation ve immutable `10/10` staging history korunur; diğer dokuz item/container/receipt/revision untouched kalır. Generic transfer/drop/box/stack/cart ve receipt-free Assembly bypass'ları fail-closed'dur; domain commit physical mutation'dan önce gelir.

Full EditMode `712/712` ve full PlayMode `119/119` geçmiştir. Universal Mac report `330104684` bayt, Apple M1/Metal exact r45 smoke ve technical Repository Guard `32930403290`; detached-clean Windows Unity 6000.3.21f1 x64 IL2CPP/only-D3D11 report `1340592635` bayt, Intel Iris Xe feature level 11.1 exact runtime, graceful exit, deleted task ve player/Unity/task residue `0` başarılıdır. ADR-0054 ve tarihli Evidence exact hashleri bağlar; canonical teknik evidence `13/14`dür. Source/docs Guard, final source receipt `14/14`, immutable local/sağlıklı fiziksel USB ve exact-r45 gerçek insan oturumu bekler; strict acceptance `22/25`, Issue #89/Roadmap ve draft PR #90 açık In Progress kalır.

Ana ürün hedefi fiziksel 3D teknoloji mağazası/servis/montaj döngüsünü legacy Dashboard parity, küçükten büyüğe mağaza, personel/müşteri, işlevsel mahalle, kişisel ev, araç/kargo/lojistik, dünya NPC ekolojisi, mekânsal ses/zaman/hava ve güvenli offline Local Advisor/Guardian sınırlarıyla birleştirir. İçerik boyutu kalite ve ölçüme bağlıdır; retail oyun OpenAI/ChatGPT/Codex/internet/model indirme bağı taşımaz ve kontrolsüz kendi kendini kodlayan sistem içermez. Mac tek authoritative write lane, Windows exact detached-clean IL2CPP/D3D11 worker'dır.

## Önceki geliştirme checkpoint'i — Issue #81 r41 teknik/native, immutable local/physical-USB ve metadata CI tamamlandı; exact-build insan oturumu/idari kapanış sürüyor

Epic #10'un yedinci fiziksel BuildKit component dilimi technical head `f3d80629e09c05afde97fa778c4b220ca456c5f0`, tree `851954879c1ff1e2ef98bc9a7a8469750304d992` ile [PR #82](https://github.com/cixanla/PC-Shop-Empire-3D/pull/82)'ye ulaştı. Accepted work-order/ticket/allocation içindeki canonical power supply yalnız exact PowerSupply role ve tam line/product/item/reservation tuple'ıyla çözülür. Staged motherboard, CPU, DDR5, M.2, processor cooler ve graphics card kendi slotlarında kalırken oyuncu aynı Unity PSU instance'ını gerçek keyboard/mouse veya gamepad pickup, carry, keyed `0° ↔ 180°` preview ve placement akışıyla ayrı capacity-one Power Supply BuildKit'e taşır. Domain commit world mutation'dan önce gelir; generic transfer/drop/box/stack/cart, Issue #60 PSU-bay Assembly ve Issue #61–#63 cable-route bypass'ları fail-closed'dur. PSU BuildKit receipt'i primary/rotate/interact/drop input'unun tek sahibidir; receipt'siz normal Assembly/cable yolları değişmez. Work ticket authoritative aggregate `6/10 → 7/10` olurken reservation/allocation canlı, önceki altı BuildKit state'i ve bütün PSU-bay/cable-route/electrical/quote/diğer-item state'leri untouched kalır. Native prerequisite harness production Update order'ını atlayan same-frame input/station kısayolundan neutral → pressed → released gerçek player frame lifecycle'ına geçirilmiştir. Exact final EditMode `697/697`, PlayMode `105/105`; Universal Mac report `329907140` bayt ve Apple M1/Metal r41 exact smoke başarılıdır. Collision-free detached-clean Windows exact head Unity 6000.3.21f1 x64 IL2CPP/only-D3D11 report `1335888266` bayt ve `issue81-hardened-v1` fatal-token `0` verdi; Intel Iris Xe/Direct3D 11.0 feature level 11.1 runtime exact host/readiness/success `1`, forbidden `0`, exit `0`, graceful shutdown, deleted task ve player/Unity/task residue `0` ile geçti. Source/docs `dc118bf0d26a11f3937cb114ef12f85666facc48`, tree `ac9fcb5d38855ed37f2ee36449100b5094287cb8` ve [Guard 32896033674](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32896033674) başarılı; canonical evidence exact `14/14`dır. Immutable local final ve doğru Windows-attached physical USB incoming/final readback'leri aynı `1002/1002` payload, `987/987` exact Git source, `14/14` evidence, `19368668` bayt ve `69cc892b…06ab` manifest sonucunu verdi; incoming/AppleDouble/final-sidecar ve Windows işlem artığı `0`dır. Fiziksel metadata `ff935452c68bc77e66eb0742e0c3e6c0eb2894c7`, tree `e4f03fc3c2d6dfd44da61eaae3a161af4f104eae` ve [Guard 32897672990](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32897672990) başarılıdır. Exact r41 gerçek insan oturumu kaydedilmediği için acceptance `23/24`, Issue #81 açık/In Progress ve PR #82 taslak kalır; geçince Roadmap `Done` idari kapanışı yapılır. Parent Epic #10 açık/In Progress kalır.

## Önceki geliştirme checkpoint'i — Issue #79 r40 teknik, fiziksel USB ve lifecycle kapıları tamamlandı

Epic #10'un altıncı fiziksel BuildKit component dilimi technical head `f40ef21058caf1a2aca3054218abfc1dd7305c01`, tree `c7500e7300f75f5d9b089bf23657750dccc5ffed` ile [PR #80](https://github.com/cixanla/PC-Shop-Empire-3D/pull/80)'e ulaştı. Accepted work-order/ticket/allocation içindeki canonical graphics card yalnız exact GraphicsCard role ve tam line/product/item/reservation tuple'ıyla çözülür. Staged motherboard, CPU, DDR5, M.2 ve processor cooler kendi slotlarında kalırken oyuncu aynı Unity GPU instance'ını gerçek keyboard/mouse veya gamepad pickup, carry, keyed 180° half-turn preview ve placement akışıyla ayrı capacity-one Graphics Card BuildKit'e taşır. Domain commit world mutation'dan önce gelir; generic transfer/drop/box/stack/cart, Issue #59 GPU seat/retention ve Issue #63 PCIe route bypass'ları fail-closed'dur. GPU BuildKit receipt'i primary/rotate/interact/drop input'unun tek sahibidir; receipt'siz normal Assembly yolları değişmez. Work ticket authoritative aggregate `5/10 → 6/10` olurken reservation/allocation canlı, önceki beş BuildKit state'i ve bütün GPU-seat/PCIe-route/electrical/quote/diğer-item state'leri untouched kalır. Exact final EditMode `690/690`, PlayMode `100/100`; Universal Mac report `329839788` bayt ve Apple M1/Metal r40 exact smoke başarılıdır. Collision-free detached-clean Windows exact head Unity 6000.3.21f1 x64 IL2CPP/only-D3D11 report `1334256694` bayt ve `issue79-hardened-v3` fatal-token `0` verdi; Intel Iris Xe/Direct3D 11.0 feature level 11.1 runtime exact host/readiness/success `1`, forbidden `0`, exit `0`, graceful shutdown, deleted task ve residue `0` ile geçti. Source/docs `dd607d0af346bd1f0e28449f606761bc97e1495c`, tree `010b3a460c3241ed69d315bfb44047c1be82cb10` ve [Guard 32874685021](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32874685021) başarılı; canonical evidence exact `14/14`dır. Immutable local final ve doğru Windows-attached physical USB incoming/final readback'leri aynı `990/990` payload, `975/975` exact Git source, `14/14` evidence, `20086932` bayt ve `d2d399fa…b324` manifest sonucunu verdi; incoming/AppleDouble/final-sidecar `0`dır. Fiziksel metadata `880523fcb71208796cce96564556a2170363c92a`, tree `448052665c3b64b1c565d460de6c648c498b698d` ve [Guard 32876194890](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32876194890) başarılıdır. Acceptance `24/24`, Issue #79 `CLOSED`, Roadmap `Done`; PR #80 integration aracıdır, Issue #77 ve parent Epic #10 açık/In Progress kalır.

## Önceki geliştirme checkpoint'i — Issue #77 r39 teknik ve Mac/Windows native kapıları tamamlandı

Epic #10'un beşinci fiziksel BuildKit component dilimi technical head `197233688c4fe587097dbfc1cbee843cfc78603e`, tree `58458f400a7efaa68e452a0e85e35d6d7eb5a3ab` ile private branch'e push edildi. Accepted work-order/ticket/allocation içindeki canonical processor cooler yalnız exact ProcessorCooler role ve tam line/product/item/reservation tuple'ıyla çözülür. Staged motherboard, CPU, DDR5 ve M.2 kendi slotlarında kalırken oyuncu aynı Unity cooler instance'ını gerçek keyboard/mouse veya gamepad pickup, carry, keyed 90° quarter-turn preview ve placement akışıyla ayrı capacity-one Processor Cooler BuildKit'e taşır. Domain commit world mutation'dan önce gelir; generic transfer/drop/box/stack/cart ve Issue #58 cooler-seat/four-point-retention/TIM Assembly bypass'ları fail-closed'dur. Cooler BuildKit receipt'i primary/rotate/interact/drop input'unun tek sahibidir; normal receipt'siz cooler Assembly davranışı değişmez. Work ticket authoritative aggregate `4/10 → 5/10` olurken reservation/allocation canlı, önceki dört BuildKit state'i ve bütün cooler/Assembly/TIM/electrical/quote/diğer-item state'leri untouched kalır. Exact final EditMode `686/686`, PlayMode `96/96`; Universal Mac report `329787583` bayt ve Apple M1/Metal r39 exact smoke başarılıdır. Collision-free detached-clean Windows exact head Unity 6000.3.21f1 x64 IL2CPP/only-D3D11 report `1333221634` bayt ve fatal-token `0` verdi; Intel Iris Xe/Direct3D 11.0 feature level 11.1 runtime exact host/readiness/success `1`, forbidden `0`, exit `0`, graceful shutdown, deleted task ve residue `0` ile geçti. ADR-0048 ve tarihli Evidence, diğer 13 canonical artifact'ı ve `issue77` verifier contract'ını bağlar. Source/docs commit/Repository Guard, final receipt, immutable local package, doğru fiziksel USB incoming/final çift readback, final metadata/Guard ve acceptance `24/24` henüz bekliyor; Issue #77 açık/Roadmap `In Progress` ve parent Epic #10 açık/In Progress kalır.

## Önceki geliştirme checkpoint'i — Issue #75 r38 teknik, fiziksel USB ve lifecycle kapıları tamamlandı

Epic #10'un dördüncü fiziksel BuildKit component dilimi technical head `646e66cfa269a217ecb1f6942f9accb77f9e463c`, tree `ee9b0b2c0bb5e1fb07de397da222d00a7480b23c` ile [PR #76](https://github.com/cixanla/PC-Shop-Empire-3D/pull/76)'ya ulaştı. Accepted work-order/ticket/allocation içindeki canonical M.2 NVMe yalnız exact StorageDevice role ve tam line/product/item/reservation tuple'ıyla çözülür. Staged motherboard, CPU ve DDR5 kendi slotlarında kalırken oyuncu aynı Unity NVMe instance'ını gerçek keyboard/mouse veya gamepad pickup, carry, 180° keyed preview ve placement akışıyla ayrı capacity-one Storage BuildKit'e taşır. Domain commit world mutation'dan önce gelir; generic transfer/drop/box/stack/cart ve M.2 guided-insertion/captive-screw Assembly bypass'ları fail-closed'dur. Storage BuildKit receipt'i primary/rotate/interact/drop input'unun tek sahibidir; normal receipt'siz M.2 Assembly davranışı değişmez. Work ticket authoritative aggregate `3/10 → 4/10` olurken reservation/allocation canlı, önceki üç BuildKit state'i ve bütün M.2/Assembly/electrical/quote/diğer-item state'leri untouched kalır. Exact final EditMode `683/683`, PlayMode `90/90`; Universal Mac report `329735698` bayt ve Apple M1/Metal r38 exact smoke başarılıdır. Collision-free detached-clean Windows exact head Unity 6000.3.21f1 x64 IL2CPP/only-D3D11 report `1332182927` bayt ve fatal-token `0` verdi; Intel Iris Xe/Direct3D 11.0 feature level 11.1 runtime exact host/readiness/success `1`, forbidden `0`, exit `0`, graceful shutdown, deleted task ve residue `0` ile geçti. Source/docs `af6578aa224b931fdcfdd6293dccfcfd77a29eac`, tree `39ec1c0573223899d2982f72fb877dbea58306ba` ve [Guard 32849988087](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32849988087) başarılı; canonical evidence exact `14/14`dır. Immutable local final ve doğru Windows-attached physical USB incoming/final readback'leri aynı `966/966` payload, `951/951` exact Git source, `14/14` evidence, `19598907` bayt ve `958ba6bc…f9d2b` manifest sonucunu verdi; incoming/AppleDouble/final-sidecar `0`dır. Fiziksel metadata `b113c86f5c2b375b0bc31081a5764fe264c2af9d`, tree `9b7e7a7689ceb6fc8955d4de7a2cbdaa713722bd` ve [Guard 32851553662](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32851553662) başarılıdır. Acceptance `23/23`, Issue #75 `CLOSED`, Roadmap `Done`; PR #76 integration aracıdır ve parent Epic #10 açık/In Progress kalır.

## Önceki geliştirme checkpoint'i — Issue #73 r37 teknik, fiziksel USB ve lifecycle kapıları tamamlandı

Epic #10'un üçüncü fiziksel BuildKit component dilimi technical head `a2df663d6fa0e9d2004697bfb038a65a5e6c3d81`, tree `e32a8e143049c4059e402bafbfcd39b9760cd025` ile [PR #74](https://github.com/cixanla/PC-Shop-Empire-3D/pull/74)'e ulaştı. Accepted work-order/ticket/allocation içindeki canonical DDR5 DIMM yalnız exact MemoryModule role ve tam line/product/item/reservation tuple'ıyla çözülür. Staged motherboard ve CPU kendi slotlarında kalırken oyuncu aynı Unity DIMM instance'ını gerçek keyboard/mouse veya gamepad pickup, carry, 180° keyed preview ve placement akışıyla ayrı capacity-one memory BuildKit'e taşır. Domain commit world mutation'dan önce gelir; generic transfer/drop/box/stack/cart ve A2/dual-latch Assembly bypass'ları fail-closed'dur. Memory BuildKit receipt'i primary/rotate/interact/drop input'unun tek sahibidir; normal receipt'siz A2 Assembly davranışı değişmez. Work ticket authoritative aggregate `2/10 → 3/10` olurken reservation/allocation canlı, motherboard/CPU BuildKit state'i ve bütün A2/Assembly/electrical/quote/diğer-item state'leri untouched kalır. Exact final EditMode `680/680`, PlayMode `86/86`; Universal Mac report `329681642` bayt ve Apple M1/Metal r37 exact smoke başarılıdır. Collision-free detached-clean Windows exact head Unity 6000.3.21f1 x64 IL2CPP/only-D3D11 report `1330930513` bayt ve fatal-token `0` verdi; Intel Iris Xe/Direct3D 11.0 feature level 11.1 runtime exact host/readiness/success `1`, forbidden `0`, exit `0`, graceful shutdown, deleted task ve residue `0` ile geçti. Source/docs `e45f6e1b463cbe9686a9c349d0c6912a9657a28e`, tree `16f014a807a7733210bc9197981b4a8608c3d687` ve [Guard 32841321015](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32841321015) başarılı; canonical evidence exact `14/14`dır. Immutable local final ve doğru Windows-attached physical USB incoming/final readback'leri aynı `954/954` payload, `939/939` exact Git source, `14/14` evidence, `19379146` bayt ve `912e35ff…e9cc8` manifest sonucunu verdi; incoming/AppleDouble/final-sidecar `0`dır. Fiziksel metadata `28df8283b7fa5187fa1a0dd6ec72acebd6d539d4`, tree `2b31cb1cb79eaca78c08feb6a6943c610cf3ee25` ve [Guard 32842669488](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32842669488) başarılıdır. Acceptance `23/23`, Issue #73 `CLOSED`, Roadmap `Done`; PR #74 integration aracıdır ve parent Epic #10 açık/In Progress kalır.

## Önceki geliştirme checkpoint'i — Issue #71 r36 teknik, fiziksel USB ve lifecycle kapıları tamamlandı

Epic #10'un ikinci fiziksel BuildKit component dilimi technical head `11683c8b567ad6edcd6777610875aeebd0e509ef`, tree `6890157f3f3625661314b34700259e0933ff2677` ile [PR #72](https://github.com/cixanla/PC-Shop-Empire-3D/pull/72)'ye ulaştı. Accepted work-order/ticket/allocation içindeki canonical CPU yalnız exact Processor role ve tam line/product/item/reservation tuple'ıyla çözülür. Staged motherboard kendi slotunda kalırken oyuncu aynı Unity CPU instance'ını gerçek keyboard/mouse veya gamepad pickup, carry, 90° preview ve placement akışıyla ayrı capacity-one CPU BuildKit'e taşır. Domain commit world mutation'dan önce gelir; generic transfer/drop/stack/cart ve ProcessorSocket/Assembly bypass'ları fail-closed'dur. CPU BuildKit receipt'i primary/rotate/interact/drop input'unun tek sahibidir; normal receipt'siz ProcessorSocket davranışı değişmez. Work ticket authoritative aggregate `1/10 → 2/10` olurken reservation/allocation canlı, motherboard BuildKit state'i ve bütün Assembly/electrical/quote/diğer-item state'leri untouched kalır. Exact final EditMode `677/677`, PlayMode `81/81`; Universal Mac report `329627927` bayt ve Apple M1/Metal r36 exact smoke; collision-free detached-clean Windows `hardened-v2` x64 IL2CPP/Direct3D11 report `1329802474` bayt, geniş Burst/native-link fatal-token `0` ve Intel Iris Xe interactive exact smoke başarılıdır. İlk recovered-import evidence provisional geçmiş olarak izole edilmiştir. Technical [Guard 32827174483](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32827174483) geçti. ADR-0045 ve tarihli Evidence exact procedure-bound `14/14` kanıtı `/Users/cixanla/Developer/PCShopEmpire3D/TestResults/issue71-11683c8b567a/canonical-evidence` kaynağına bağlar. Source/docs/provenance head `7501fa74335ca977364033025eb51f4f4fc7bebf`, tree `0fcfd59000cc5cdca915d86d4854862c3879f435` ve [Guard 32833455406](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32833455406) başarılıdır. Canonical local ve doğru Windows USB milestone'u incoming tam readback → aynı-filesystem atomik final → ikinci tam readback zincirinde aynı `942/942` payload, `927/927` exact Git source, `14/14` evidence, `19.139.923` bayt ve `f38ae282a13e5cb070c633386f4118811e2554d61ba84875b407e208dd3cb8ed` manifest sonucunu verdi; exact-target/internal AppleDouble ve incoming residue `0`dır. Acceptance `22/22`, Roadmap `Done`; PR #72 hazır integration aracıdır ve parent Epic #10 açık/In Progress kalır.

## Önceki geliştirme checkpoint'i — Issue #68 r35 teknik, fiziksel USB ve lifecycle kapılarıyla tamamlandı

Epic #10'un sıradaki fiziksel dilimi technical head `480874191ee2c950e046ab2aee8be92d61d79fe4`, tree `e229788741df4c456840d356633e2a4bc1702516` ile [PR #69](https://github.com/cixanla/PC-Shop-Empire-3D/pull/69)'a ulaştı. Exact work-order/ticket/allocation `LineId/ProductId/ItemId/ReservationId` tuple'ıyla seçilen canonical reserved motherboard, domain-first source → ActorHands → capacity-one dedicated BuildKit custody zincirinde taşınır. Stable operation/receipt replay-safe'tir; live reservation/allocation korunur, generic transfer/world drop/stack/cart/Assembly bypass'ları fail-closed kalır. Aynı Unity component ve stable ItemId pickup, carry, 90° rotation, preview, placement ve recovery boyunca korunur; world projection yalnız domain commit'ten sonra değişir. Work ticket `0/10 → 1/10` ilerlerken diğer dokuz item/reservation, quote price ve bütün Assembly state/receipt'leri untouched kalır. Exact detached-clean `4808741/e2297887` clone üzerinde EditMode `675/675`, PlayMode `73/73`; Universal Mac `329571495` report baytı ve Apple M1/Metal r35 exact smoke; Windows x64 IL2CPP/Direct3D11 `1327308678` report baytı ve Intel Iris Xe/feature level 11.1 interactive exact smoke başarılıdır. Technical-source [Guard 32744068996](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32744068996) geçti. Exact source/docs `374094ceda9f8f65991e3906c62e1e4ba768b134`, tree `65418d089bc88c9f3dd435b93536c754fd4fef41` ve [Guard 32750065918](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32750065918) başarılıdır. ADR-0044 ve tarihli Evidence, task-cleanup receipt dahil procedure-bound canonical `14/14` kanıtı `/Users/cixanla/Developer/PCShopEmpire3D/TestResults/issue68-4808741` kaynağına bağlar. Collision-free yerel immutable package ile doğru fiziksel USB'nin incoming ve atomik final hedefleri dört tam doğrulamada aynı `929/929` payload, `914/914` exact Git source, `14/14` evidence, `18.882.211` bayt ve `6d59ddb9…112a9` manifest sonucunu verdi; AppleDouble ve incoming residue `0` bulundu, USB final readback sonrasında güvenle eject edildi. Fiziksel metadata `3e1de005bfb7662ca74a00809a14810f45286c12`, tree `0973c18e1b09f01043737935564d57d01dc84730` ve [Guard 32751777063](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32751777063) başarılıdır. Acceptance `20/20`; Issue #68 `CLOSED/COMPLETED`, Roadmap `Done` ve PR #69 merge commit `f60464db00bfa7262648248aebb18bfc6558ccb1` ile birleşmiştir. Parent Epic #10 açık/In Progress kalır.

## Önceki geliştirme checkpoint'i — Issue #66 r34 teknik, fiziksel USB ve lifecycle kapılarıyla tamamlandı

Epic #10'un accepted quote/reservation → immutable build order → physical work ticket dilimi core feature `f9545605baff423f05615e7326902e24dc82aeeb`, technical source `f8afd62326c74aff23fa10bb33ef79ecb9a656b6`, tree `69ea366cc49e99b653f5d02d9c0f238b4906de69` ile [PR #67](https://github.com/cixanla/PC-Shop-Empire-3D/pull/67)'ye ulaştı. Exact customer/request/quote/claim/workbench ve on line/item/reservation identity tek immutable BuildOrder + WorkTicket içinde donar; Inventory aynı managed set için bir terminal operation-keyed allocation receipt'i exactly-once yayınlar. On reservation ve serialized item canlı, yerinde ve değişmeden kalır; move/delete/release/consume, second allocation, orphan recovery ve mismatched replay fail-closed'dur. GarageGraybox r34 canonical workbench'te job identity, `10/10` ve `MONTAJA HAZIR • HENÜZ BAŞLAMADI` gösteren collider-safe physical ticket taşır. Range/focus/LOS/empty-hands/fresh Interact, pause/co-edge/competing-target ve gerçek keyboard/mouse/gamepad customer→workbench rotası testlidir; physical ticket/carry/cart same-frame Interact ownership'i deterministic, customer-reserved shelf stock istisnası bounded ve Quote/Assembly authority'leri izoledir. EditMode `661/661`, PlayMode `66/66`; Universal Mac `329478891` bayt ve Apple M1/Metal exact r34 smoke, clean Windows x64 IL2CPP `1328828053` report baytı ve Intel Iris Xe/Direct3D 11.0 feature level 11.1 exact r34 smoke başarılıdır. Technical-source [Guard 32721069982](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32721069982), exact source/docs `4e1ef4322d9ef049e3aac915c611474f6bee92fd` / tree `4df76fb1b50da53bdee7e65cb64acf0e73a5c018` için [Guard 32723213686](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32723213686) ve current pre-USB head `6752927` için [Guard 32724718603](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32724718603) başarılıdır. Yerel immutable milestone incoming ve final adlarında `906/906` manifest, `896/896` exact Git source, `9/9` evidence, `17.330.935` bayt ve `1514481a…4121` manifest ile geçti. External physical USB `/Volumes/cixanla/CIXANLA`, `90_BACKUPS/PCShopEmpire3D` ve önceki Issue #62 milestone zinciri salt-okunur doğrulandı; collision-free `.incoming-issue66-6752927` ilk tam readback'i geçtikten sonra atomik final adına taşındı ve final dizin aynı tam readback'i ikinci kez geçti. İki fiziksel okuma da `906/906`, `896/896`, `9/9`, `17.330.935` bayt ve `1514481a…4121` verdi; internal/sibling AppleDouble ile kalan incoming `0`dır. Fiziksel metadata `a80e325`, [Guard 32726202296](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32726202296) ve acceptance `18/18` başarılıdır; [Issue #66](https://github.com/cixanla/PC-Shop-Empire-3D/issues/66) `CLOSED/COMPLETED`, Roadmap `Done`, parent Epic #10 açık/In Progress durumundadır. Fiziksel component transfer/build-kit completion, montaj, power-on/POST/OS, benchmark/QA, paketleme/teslim, final settlement, Save/Guardian ve Steam sonraki bağımlı kapılardır.

## 1. Kuzey yıldızı

PC Shop Empire 3D, oyuncunun küçük bir garajda başlayıp fiziksel olarak büyüyen bir teknoloji perakende ve servis işletmesi kurduğu birinci şahıs 3D simülasyondur.

Oyunun ayırt edici birleşimi:

> **Fiziksel teknoloji perakendesi + teknik PC ustalığı + uzun vadeli müşteri güveni.**

Oyuncu yalnız menülerde sayı yönetmez. Siparişi terminalden verir; teslimatı fiziksel olarak kabul eder, kutuyu taşır, ürünü depoya veya rafa yerleştirir, müşteriye danışmanlık yapar, kasayı işletir ve özel PC'yi tezgâhta parça parça toplar. Dashboard yönetim katmanıdır; fiziksel işi sihirli biçimde tamamlamaz.

## 2. Ürün hedefi ve platform sırası

| Alan | Kilit karar |
|---|---|
| Ana platform | Windows x64 ve Steam zorunlu |
| Geliştirme bilgisayarı | Apple Silicon MacBook günlük geliştirme/prototip için uygun |
| Windows doğrulaması | İlk oynanabilirden önce gerçek Windows x64 PC; vertical slice sonrası düzenli native test |
| macOS | Windows/Steam 1.0 tamamlandıktan ve bütçe uygun olduktan sonra ayrı port, imzalama, notarization ve QA |
| Linux | Zorunlu değil; düşük maliyetle mümkünse daha sonra değerlendirilebilir |
| Kamera | Birinci şahıs; görünür eller ve fiziksel iş animasyonları |
| İş modeli | Öncelik premium tek oyunculu Steam oyunu; manipülatif monetization yok |
| Motor | Unity 6000.3.21f1 + URP başlangıç tabanı; alpha öncesi kontrollü LTS yükseltme kapısı |
| Sanat yönü | Okunaklı yarı gerçekçilik: gerçek oran/PBR malzeme/zemine oturan ışık/doğal ağırlık, hafif stilize okunabilirlik; fotogerçekçilik veya gerçek marka/asset kopyası yok ([ADR-0013](Docs/ADR-0013-READABLE-SEMI-REALISTIC-VISUAL-DIRECTION.md)) |
| Araç bütçesi | Ücretsiz araçlar varsayılan; yalnız büyük ve ölçülebilir etki sağlayan düşük maliyetli araç ayrı onay kapısı |

## 3. Oyuncu fantezisi

Oyuncu üç rolü aynı işletmede birleştirir:

1. **Mağaza sahibi:** nakit, kira, fiyat, stok, tedarikçi, itibar ve büyümeyi yönetir.
2. **Saha operatörü:** teslimat, kutu, raf, kasa, temizlik, güvenlik ve mağaza düzeniyle fiziksel olarak ilgilenir.
3. **PC uzmanı:** ihtiyacı dinler, uyumlu sistem tasarlar, parça parça toplar, test eder, paketler, teslim eder ve satış sonrasını yürütür.

Uzun vadeli bağ yalnız daha büyük sayılar değildir. Oyuncu garajdan mahalle dükkânına, gelişmiş teknoloji mağazasına ve çok bölümlü profesyonel işletmeye geçerken operasyon, müşteri beklentisi, risk ve uzmanlık da değişir.

## 4. Ana oyun döngüleri

### Günlük mağaza döngüsü

`Planla → sipariş ver → teslimatı kabul et → taşı/depolandır → rafla/fiyatlandır → müşteriye hizmet et → kasa/teslim → kapanış ve analiz`

Her aşama aynı authoritative stok ve para gerçeğini kullanır. Ürün hem ekonomide satılmış hem rafta fiziksel olarak var olamaz.

### Özel PC işi

`İhtiyaç görüşmesi → bütçe/öncelik → teklif → parça rezervasyonu → fiziksel montaj → kablo/soğutma → kurgusal OS → test/benchmark → kalite kapısı → paketleme → teslim/satış sonrası`

Uyumsuz, eksik veya kalitesiz montaj; yeniden iş, gecikme, masraf, müşteri memnuniyetsizliği veya arıza riski doğurur. Sistem gerçekçilik uğruna yorucu vida grind'ına dönüşmez; ustalıkla güvenli hızlandırmalar açılır.

### Servis ve yenileme döngüsü

`Cihaz kabulü → görünür kondisyon/veri izni → belirti → teşhis hipotezi → müşteri onayı → onarım/parça → test → temizlik → teslim/garanti`

İkinci el alım-satım, refurbish ve parça geri kazanımı aynı seri/kondisyon/maliyet kayıtlarına bağlanır.

### Büyüme döngüsü

`Kârlı ve güvenilir işletme → yeni kapasite → daha karmaşık müşteri/ürün → çalışan ve uzmanlık → yeni hizmet → bölge/şube`

Büyüme yalnız alan açmaz; kira, stok riski, hizmet standardı, rekabet, çalışan koordinasyonu ve tedarik ilişkisi de zorlaşır.

## 5. Dünya ve fiziksel oynanış

### Oyuncu

- Birinci şahıs hareket, hassasiyet/FOV ve yeniden atanabilir kontroller.
- Görünür eller; alma, bırakma, inceleme, kutu açma ve araç kullanma.
- Küçük nesnede elde taşıma; büyük kutuda görüş/hız kısıtı; ağır işte taşıma arabası.
- Serbest rigidbody kaosu yerine hassas görevlerde yönlendirilmiş snap ve doğrulanmış etkileşim.
- Erişilebilir hedef büyütme, hold/toggle seçenekleri, renk dışı işaretler ve hareket rahatsızlığı ayarları.

### Mağaza

- Raf, vitrin, kasa, depo, atölye, ofis, servis kabulü, teslimat alanı, güvenlik ve dekorasyon.
- Yerleştirme; serbest önizleme + grid/snap + erişim/nav doğrulaması.
- Raf planogramı bir zorunlu puzzle değil; okunabilirlik, kapasite ve müşteri bulma süresini etkileyen yönetim aracıdır.
- Fizik projeksiyonu bozulsa bile ekonomik ürün silinmez; son güvenli konum/karantina mekanizması kullanılır.

## 6. Ürün ve PC sistemi

İlk ürün aileleri; CPU, GPU, anakart, RAM, SSD/HDD, PSU, kasa, soğutucu, fan, monitör, klavye, mouse, kulaklık, webcam, oyun kolu, kablo, termal macun ve hazır sistemleri kapsar.

Her ürün tanımı şunları ayırır:

- Kurgusal marka, model, nesil ve kategori.
- Teknik özellik/uyumluluk.
- Performans, kalite, garanti ve arıza profili.
- Alış maliyeti, piyasa/talep ve önerilen fiyat sinyali.
- Fiziksel boyut, kutu/raf davranışı ve görsel varlık bağlantısı.

Her fiziksel ürün örneği ayrıca instance/batch kimliği, maliyet, tedarikçi, kondisyon, garanti, rezervasyon, konum ve test/hasar geçmişi taşır.

Uyumluluk tek bir yeşil/kırmızı sonuç değildir. Soket, chipset/BIOS, RAM nesli/kapasitesi, form factor, PSU güç/connector/headroom, GPU/soğutucu fiziksel açıklığı, depolama bağlantısı, termal yük ve müşteri gereksinimi ayrı neden kodlarıyla değerlendirilir.

## 7. Müşteriler ve çalışanlar

### Müşteri modeli

Müşteriler; bütçe, amaç, teknik bilgi, sabır, zaman baskısı, kalite/garanti hassasiyeti, marka eğilimi, pazarlık, sadakat ve geçmiş deneyim bakımından ayrılır.

Davranış zinciri:

`Giriş → yön bulma → göz atma → ürün/yardım → değerlendirme → kasa/teklif → çıkış → yorum/iade/takip`

AI sonsuza kadar aynı hedefe yürüyemez; her durumda timeout, yeniden çözümleme ve güvenli fallback vardır. Müşteri kararı anlaşılır nedenlere dayanır; gizli hileyle stok veya para üretilmez.

### Çalışan rolleri

- Satış danışmanı
- Kasa görevlisi
- PC teknisyeni
- Depo/raf çalışanı
- Temizlik görevlisi
- Yönetici
- Güvenlik görevlisi

Hız, uzmanlık, hata riski, maaş, eğitim, memnuniyet, güvenilirlik ve uzmanlık alanı farklıdır. Oyuncu her hareketi tek tek söylemek yerine görev ve politika verir; kritik kalite kapıları yetkin kişi onayı ister.

## 8. Ekonomi ve işletme

- Tek authoritative stok, rezervasyon ve transaction gerçeği.
- Nakit, gelir, COGS, kira, maaş, vergi karşılığı, fatura, kredi ve vadeli ödeme ayrımı.
- Talep, yeni ürün çıkışı, değer kaybı, tedarik kıtlığı, kampanya ve müşteri trendi.
- Fiyat değişimi işlem ortasında satış sonucunu değiştiremez.
- Tedarikçi; fiyat, minimum sipariş, kalite, teslim süresi, vade, hasar/eksik risk ve ilişki bakımından ayrılır.
- Şoklar bounded ve önceden sinyallidir; save reload ederek reroll yapılamaz.
- İflas ani ekran değildir: uyarı → nakit baskısı → kısıtlı seçenek → yeniden yapılandırma → kontrollü başarısızlık. Oyuncu isterse daha düşük zorlukla veya yeni şirket koşuluyla yeniden başlayabilir.

Gelir çeşitleri mağaza satışı dışında özel PC, servis, ikinci el/refurbish, online sipariş, kurumsal/okul/ofis anlaşması, e-spor sistemi ve ileride uygun kiralama modellerini içerir.

## 9. Dashboard

Dashboard fiziksel ofis bilgisayarı/tablet/terminal üzerinden açılır. Varsayılan olarak zamanı durdurabilir; isteyen oyuncu canlı simülasyonu seçebilir.

Ana modüller:

- Özet/KPI ve operasyon uyarıları
- Parça pazarı ve tedarikçi siparişi
- Stok ve seri/kondisyon takibi
- Fiyatlandırma ve kampanya
- Finans/muhasebe ve rapor
- Personel, vardiya, maaş ve görev
- Müşteri/özel PC/servis siparişleri
- Mağaza yükseltmeleri ve yerleşim planı
- Reklam, itibar ve müşteri yorumları
- Anlaşmalar ve tedarikçi ilişkileri
- Borç, vergi, kira ve faturalar
- Pazar trendleri ve rakip sinyalleri
- Garanti, iade, RMA ve servis
- Kariyer/hedef/başarım geçmişi

Dashboard sipariş verir ama kutuyu rafa ışınlamaz; PC işi kabul eder ama montaj/test/teslimi otomatik üretmez.

## 10. PSE Guardian sınırı

PSE Guardian, yayınlanan oyunun içinde oyuncuya kapalı çalışan bir tanı ve bütünlük katmanıdır; ChatGPT/OpenAI bağımlılığı değildir.

Yapabilecekleri:

- Olay zinciri ve invariant ihlali kaydetmek.
- Duplicate event, stok–dünya uyuşmazlığı, negatif para/quantity, takılmış görev ve bozuk save sinyali bulmak.
- Yalnız önceden tanımlı güvenli toparlamaları uygulamak.
- Offline ayrıntılı yerel rapor üretmek; açık opt-in ile online olduğunda pseudonymous rapor göndermek.

Yapamayacakları:

- Kendi kendine kaynak kodu değiştirmek.
- Codex/insan onayı olmadan patch indirmek veya oyun kuralı yazmak.
- Oyuncuya gizli avantaj/dezavantaj sağlamak.
- Para, ürün veya karar sonucu uydurmak.
- Kullanıcı dosyalarını ya da kişisel veriyi izinsiz toplamak.

Hard/native crash aynı proses içinden her zaman yakalanamaz; breadcrumb ve sonraki açılışta unclean-shutdown tespiti kullanılır. Crash SDK/online telemetry ayrı lisans, gizlilik ve onay kapısıdır.

## 11. Teknik mimari

Alan mantığı Unity nesnelerinden ayrıdır. Unity; input, fizik, animasyon, ses ve sunum adaptörüdür. Para, stok, uyumluluk ve iş kuralları saf C# modüllerinde test edilir.

| Modül | Sorumluluk |
|---|---|
| `PSE.Core` | Stable ID, sonuç/failure, deterministik zaman, sürümlü PRNG, event sözleşmeleri, temel invariant |
| `PSE.Catalog` | Ürün tanımı, teknik özellik, kalite, garanti |
| `PSE.Inventory` | Instance/batch, konteyner, konum, rezervasyon, kondisyon |
| `PSE.Orders` | Satın alma, satış, özel PC, servis ve kurumsal iş emirleri |
| `PSE.Economy` | Ledger, nakit, COGS, borç ve ödeme takvimi |
| `PSE.Retail` | Fiyat, sepet, checkout, kampanya, iade/garanti |
| `PSE.Assembly` | Build graph, uyumluluk, montaj, kalite ve benchmark |
| `PSE.Service` | Intake, teşhis, onarım, RMA ve refurbish |
| `PSE.Actors` | Müşteri/çalışan profili, ihtiyaç ve görev durumu |
| `PSE.World` | 3D etkileşim, placement, station ve nav rezervasyonu |
| `PSE.Dashboard` | Salt-okunur view model ve yetkili komutlar |
| `PSE.Save` | Sürümlü snapshot, journal, migration ve recovery |
| `PSE.Guardian` | Gözlem, invariant, anomali ve güvenli toparlama |
| `PSE.Presentation` | Unity sahne, prefab, animasyon, VFX, ses ve UI |
| `PSE.Platform` | Dosya sistemi, Steam, cloud ve izinli telemetry adaptörleri |

Bağımlılık yönü sunumdan alana doğrudur; `PSE.Core` Unity/Editor referansı taşımaz. Dairesel bağımlılık ve Dashboard'un sahne nesnesini doğrudan authoritative state olarak düzenlemesi kabul edilmez.

## 12. Determinizm, kayıt ve güvenlik

- Oyun zamanı integer ve açık fixed-step clock üzerinden ilerler; pause sırasında ilerlemez.
- Eventler stable ID/type, one-based sequence, schema, simulation timestamp ve zorunlu correlation/direct-causation bağlamı taşır; in-memory dispatcher global FIFO, breadth-first nested enqueue, duplicate/conflict ve handler hata izolasyonu uygular.
- Temel PRNG `pcg32-xsh-rr-64-32-v1` kimliğiyle sürümlüdür; raw state+odd increment snapshot/restore ve bias üretmeyen bounded integer davranışı testlidir.
- Root RNG seed save-safe canonical hex taşır; sürümlü SHA-256 framed domain/context türetmesi çağrı sırasından bağımsız PCG32 akışı üretir. Eksik veya bilinmeyen save metadata'sı sessiz fallback yapmaz; reload-reroll çekirdek testleriyle engellenir.
- Save; sürümlü snapshot, sınırlı journal, checksum, katalog fingerprint ve döner sağlam kopyalar kullanır.
- Yazma geçici dosya → flush/doğrulama → atomik replace yaklaşımıyla yapılır; gerçek platform fault-injection testi olmadan “kayıp olmaz” iddiası kurulmaz.
- Steam Cloud çatışması kullanıcıdan habersiz son-yazan-kazan yapmaz.
- Secret, token, sertifika, kişisel telemetry ve build cache Git'e girmez.

## 13. Kapsam ve tekrar önleme

Vertical slice'ın kilit çekirdeği:

- Tek garaj ve teslimat önü.
- Birinci şahıs hareket, görünür eller ve hibrit taşıma.
- Sipariş → fiziksel teslimat → depo/raf → fiyat → müşteri → kasa.
- Baştan sona tek özel PC işi.
- Temel Dashboard, ekonomi, save/recovery ve Guardian olay zinciri.
- Yaklaşık 50–80 anlamlı SKU; teknik prototipte daha az.

Vertical slice'a çalışan ordusu, şube ağı, yüzlerce ürün, geniş servis, tam online satış ve final sanat yığılmaz. Önce zincirin doğruluğu ve eğlencesi kanıtlanır.

Monotonluğu azaltma ilkeleri:

- Ustalıkla güvenli otomasyon; ayrıntılı moda geri dönüş.
- Toplu ama açıklanabilir görev/politika atama.
- Aynı fiziksel işi amaçsız tekrar ettirmeyen ergonomik etkileşim.
- Kriz ve trendlerin önceden sinyalli olması.
- İçerik sayısının değil yeni karar üretmesinin ölçülmesi.
- Zorlayıcı fakat adım adım, kurtarılabilir finansal başarısızlık.

## 14. Yol haritası ve güncel durum

| Faz | Hedef | Durum |
|---:|---|---|
| 0 | Keşif, ortak anlayış, kaynak güvenliği | Tamamlandı |
| A | Unity/paket/build/VCS teknik kurulum | Tamamlandı; GitHub authoritative, UVCS beklemede |
| 1 | Proje temeli ve graybox etkileşim | Devam ediyor; hareket, küçük kutu pickup/drop/placement/rotation/istif, güvenli büyük-kutu taşıma, yüklü platform arabası ve ilk görsel benchmark tamam |
| 2 | Temel mağaza döngüsü | Tamamlandı; Catalog/Inventory, purchase-order receiving, fiziksel teslimat/raf, offer, basket, deterministic müşteri ziyareti + runtime NavMesh, consultation-gated stale-safe `Buy/Leave` ve `AwaitingCheckout`-gated fiziksel kasa üzerinden exact-cash `PSE.Economy` settlement kaynak/test/build/runtime/CI/USB kapılarıyla kapandı; Epic #9 Done |
| 3 | PC toplama teknik prototipi | Devam ediyor; anakart/fastener, CPU, DIMM, M.2, cooler, GPU, PSU, ATX24, EPS12V ve PCIe/GPU 6+2 fiziksel authority akışları ile accepted request→immutable quote/BOM→10 exact reservation→immutable build order/physical work ticket sınırı uygulandı. BuildKit component staging r44'te canonical PCIe/GPU cable ile `10/10` oldu ve exact technical source Guard + Mac/Windows test/build/native kapılarından geçti; component installation/retention ve electrical readiness henüz ayrı bağımlı işlerdir. Issue #87 source/docs/Guard/USB/insan/idari, Issue #77/#81/#83/#85 ayrı insan/lifecycle ve Issue #63–#64 tarihsel fiziksel lifecycle kapıları ayrı izleniyor |
| 4 | Vertical slice entegrasyonu | Planlandı |
| 5 | Çalışanlar ve gelişmiş müşteri AI | Planlandı |
| 6 | Servis, iade, garanti, ikinci el | Planlandı |
| 7 | Dinamik ekonomi ve tedarik | Planlandı |
| 8 | İtibar, büyüme, reklam, rekabet | Planlandı |
| 9 | İçerik, sanat, ses ve kariyer | Planlandı |
| 10 | Alpha, denge, optimizasyon, erişilebilirlik | Planlandı |
| 11 | Demo/Steam Playtest | Planlandı |
| 12 | Beta ve Windows/Steam 1.0 | Planlandı |
| 13 | Ayrı macOS portu ve QA | Windows 1.0 + bütçe sonrası |

Ayrıntılı bağımlılık, zorluk, risk ve kabul ölçütleri: [`Docs/ProjectBible/05_GELISTIRME_YOL_HARITASI.md`](Docs/ProjectBible/05_GELISTIRME_YOL_HARITASI.md).

## 15. Bugüne kadar tamamlanan teknik işler

| Checkpoint | Kanıt |
|---|---|
| Legacy keşif | Electron + düz JS/HTML/CSS; 14 Dashboard alanı haritalandı |
| Canonical legacy | USB ile yerel ayna 26/26 yol/boyut/SHA-256 eşleşti |
| Unity Stage A | Unity 6000.3.21f1 URP, paket kilidi, macOS Universal smoke ve Windows x64 Mono cross-build |
| VCS | Private [`cixanla/PC-Shop-Empire-3D`](https://github.com/cixanla/PC-Shop-Empire-3D), `main` ve Stage A etiketi; UVCS ikinci authoritative sistem değil |
| İş birliği/devir | Yaşayan Bible, governance, issue/PR şablonları, repo guard, 22 epic ve [private Project](https://github.com/users/cixanla/projects/2) |
| Legacy repository referansı | 26 canonical dosya Git deposunda byte-exact snapshot + SHA-256 manifest olarak korunuyor |
| Core assembly | `PSE.Core` `noEngineReferences`; Unity/Editor bağımlılık testi |
| Kimlik/sonuç | `StableId<TScope>`, `Failure.Code`, `OperationResult` |
| Zaman/olay | Integer açık-adımlı `SimulationClock`, pause güvenliği, event ID/type/sequence/schema zarfı |
| Rastgelelik | Sürümlü PCG32, 63-bit benzersiz stream selector, snapshot/restore, official golden vector ve bias'sız bounded integer |
| Bağlamsal stream | Canonical root seed, SHA-256 framed domain/context derivation, iki golden vector ve reload-reroll engeli |
| Event dispatch | Correlation/causation, global FIFO, breadth-first nested enqueue, duplicate/conflict, bounded drain ve handler hata izolasyonu |
| Catalog çekirdeği | Unity bağımsız `PSE.Catalog`; stable ürün/kategori kimliği, serialized/batch tracking policy, doğrulanmış görünür ad, bounded garanti ve immutable sıralı katalog |
| Inventory authority | Unity bağımsız `PSE.Inventory`; serialized item, bölünebilir batch position, unit-capacity container, atomik transfer, claim reservation, consume/release, revision ve invariant audit |
| Purchase order receiving | Unity bağımsız `PSE.Orders`; stable order/supplier/delivery, monotonik lifecycle, exact manifest, immutable unit-cost provenance ve tek-revision Inventory intake |
| Authoritative dünya/stok projection'ı | Görünür teslimat kabulü; aynı serialized item için Receiving→ActorHands→Shelf/WorldFloor domain-first transfer, rollback ve recovery |
| Fiziksel teslimat kolisi açma | Kapalı dış parcel → idempotent exact ürün reveal; opening domain revision/quantity değiştirmez, açık kabuk Receiving'de kalır |
| Authoritative RAF A teklifi | Unity bağımsız `PSE.Retail`; stable offer/product/shelf kimliği, 3 harf currency, pozitif integer minor-unit fiyat, idempotent publish/update revision ve failure no-mutation |
| Customer basket rezervasyonu | Stable customer/basket/line, exact offer + serialized item + Inventory claim; duplicate engeli, idempotent reserve, release, cross-authority no-mutation ve reserved pickup kilidi |
| Immutable checkout başlangıcı | Stable checkout/basket/customer ve deterministic line snapshot; exact offer/item/reservation preflight, integer minor-unit currency/total, idempotent begin, fiyat güncellemesine karşı immutable kayıt ve aktif checkout release/pickup kilidi |
| Atomik checkout fulfillment | Owner/revision-bound Inventory/Basket/Checkout prepared planı; side-effect-free tam preflight, tek Inventory/Basket/Checkout revision, public completion bypass'ı kapalı, exact repeat idempotency ve drift no-mutation |
| Atomik nakit ve ilk Economy settlement | Downstream Unity bağımsız `PSE.Economy`; immutable checkout fiyatı + alış maliyeti, exact cash, stable receipt, dengeli Cash/SalesRevenue/COGS/InventoryAsset postingleri, replay/conflict/no-mutation ve receipt-gated müşteri çıkışı |
| Deterministic müşteri ziyareti | Unity bağımsız `PSE.Actors`; stable customer/intent/visit, monotonik state + bounded receipt ledger, iki denemeli route fallback, patience/exit timeout ve Inventory/Retail/Orders izolasyonu |
| Bounded tek-müşteri danışmanlık/öneri kapısı | Unity bağımsız `CustomerConsultationAuthority`; current canonical `Browsing` ziyareti için tek immutable customer/visit/intent/need/product/timestamp provenance'ı, exact replay idempotency ve foreign/stale/non-browsing/conflict yollarında no-mutation |
| Runtime NavMesh müşteri projection'ı | Offer sonrası giriş→RAF A ve görünür yardım bekleme; odaklı `E / Gamepad South` danışmanlığı sonrası karar, Buy reservation sonrası checkout, Economy receipt sonrası çıkış; pause güvenli simulation clock, görünür durum/neden ve güvenli terminal gizleme |
| Fiziksel checkout station | Stable `world.checkout-station.garage-001`; `2,75 m` range, `24°` focus, LOS ve pause gate'i; RAF A ödeme bypass'ı kapalı; ilk `Mouse Left / Gamepad RT` immutable checkout, release/repress sonrası ikinci edge exact-cash settlement; canonical receipt-gated stock/customer completion |
| İlk authoritative PC assembly dilimi | Unity bağımsız `PSE.Assembly`; mevcut Catalog/Inventory ile tek serialized `MicroAtx` anakartın ActorHands↔managed Workbench transferi, immutable attach/detach receipt'i, stable identity/replay ve GarageGraybox'ta range/focus/LOS/support/obstruction gated `SeatedUnsecured` fiziksel slot akışı |
| Deterministic motherboard fastener | Assembly-owned stable fastener ID, exact secure/unsecure receipt ve historical replay; secured detach kilidi, Inventory-isolated revision, NonAlloc range/focus/LOS/pause/obstruction solver, gerçek keyboard/gamepad input ownership'i ve görünür screw/screwdriver/status-plate projection'ı |
| Deterministic CPU socket ve retention | Tek canonical serialized CPU için capacity-1 managed socket; `EmptyOpen → ProcessorSeatedOpen → ProcessorRetained` reversible authority, keyed 90° orientation, secured-host close gate'i, exact four-operation replay/lineage, aynı fiziksel instance recovery'si, gerçek keyboard/gamepad input ve r24 yarı-gerçekçi LGA package/load-plate/lever projection'ı |
| Deterministic single DIMM ve dual-latch retention | Tek canonical serialized DDR5 UDIMM, immutable A2/Channel A/Bank 2 topology, atomik managed triple claim; `EmptyOpen → MemoryModuleSeatedOpen → MemoryModuleRetained`, yalnız 0°↔180° keyed input, sol→sağ close/sağ→sol open, exact four-operation replay/lineage, installed-DIMM host gate, same-instance recovery, gerçek keyboard/gamepad ve r25 dört materyalli DIMM/slot/dual-latch projection'ı |
| Deterministic M.2 NVMe ve captive-screw retention | Tek canonical serialized M.2 2280 NVMe, atomik dört-container claim, immutable M-key/2280/captive-screw topology; 18° guided insertion, reversible seat/secure/unsecure/remove, exact replay, installed-storage host gate, same-instance recovery, gerçek keyboard/gamepad ve r26 SSD/slot projection'ı |
| Deterministic processor cooler ve four-point retention | Tek canonical serialized LGA1700 top-down air cooler, atomik beş-container claim, immutable slot/bracket/dört-point topology; iki keyed orientation, pre-applied TIM'in tek tüketimi, `1→3→2→4` retain/ters release, host gates, same-instance recovery, gerçek keyboard/gamepad ve r27 cold-plate/TIM/fin/fan projection'ı |
| Deterministic PCIe x16 ekran kartı ve rear-bracket retention | Canonical Northstar A60 ProductId'sini kullanan ayrı serialized assembly item, atomik altı-container claim, immutable PCIe x16 slot/latch/rear-bracket/fastener topology; keyed 0°/180° orientation, chassis+cooler clearance, reversible seat/retain/unretain/remove, installed-GPU host gate, same-instance recovery, gerçek keyboard/gamepad ve r28 dual-fan/PCB/contact/bracket projection'ı |
| Deterministic ATX PS/2 güç kaynağı ve four-screw retention | Tek canonical serialized PSU item, atomik yedi-container claim, immutable chassis-owned bay/rear-mount/four-fastener topology; iki keyed fan orientation, filtered-floor support, gerçek authored chassis clearance, reversible seat/retain/unretain/remove, alternate-order authority isolation, same-instance recovery, gerçek keyboard/gamepad ve r29 housing/fan-grille/AC/modular-panel/rear-plate projection'ı |
| Deterministic ATX24 split-PSU kablo routing | Tek canonical serialized power cable, typed PSU 18-pin + PSU 10-pin + motherboard 24-pin endpoints, üç ordered waypoint ve capacity-one CableRoute; atomik sekiz-container claim, `Loose ↔ Routed`, exact route/unroute replay, retained-PSU + secured-motherboard host gates, aynı fiziksel instance, gerçek keyboard/gamepad ve r30 connector/latch/authored-route projection'ı |
| Deterministic EPS12V/CPU güç kablosu routing | Tek canonical serialized EPS12V cable, iki typed/keyed 8-pin endpoint, üç ordered waypoint ve capacity-one `CpuPowerCableRoute`; atomik dokuz-container claim, retained PSU + secured motherboard + retained CPU lineage, ATX24 isolation, reversible same-instance route/recovery, gerçek keyboard/gamepad ve r31 connector/latch/braided-route projection'ı |
| Deterministic PCIe/GPU 8-pin 6+2 güç kablosu routing | Tek canonical serialized PCIe/GPU cable, iki typed/keyed endpoint, üç ordered waypoint ve capacity-one `GpuPowerCableRoute`; atomik on-container claim, retained PSU + secured motherboard + retained GPU lineage, ATX24/EPS12V isolation, reversible same-instance route/world-drop/recovery, gerçek keyboard/gamepad ve r32 6+2 connector/latch/braided-route projection'ı |
| Açıklanabilir tek-offer müşteri kararı | Tek yönlü `PSE.Retail → PSE.Actors`; owned current consultation + immutable visit/offer/accepted-price provenance, deterministic `Buy/Leave`, stable reason/failure code, exact replay ve bütün gameplay authority'lerinde no-mutation |
| Stale-safe müşteri Buy eylemi | Explicit Actors↔Retail kimlik bağı, current visit/offer yeniden doğrulaması, exact serialized action-owned reservation, `Browsing → NavigatingToCheckout`, idempotent replay ve stale no-mutation |
| Stale-safe müşteri Leave eylemi | Aynı kind-discriminated action ledger'ında current visit/offer revalidation, internal Actors prepared planı, `Browsing → Exiting`, stable `OfferDeclined`, Browse→Exit NavMesh ve bütün commerce authority'lerinde no-mutation |
| Oynanabilir garaj | `PSE.World`/`PSE.Presentation`, GarageGraybox, connected PlayerRig, görünür prototip eller, klavye/fare + gamepad hareket/kamera, sprint, pause ve rebind store |
| Fiziksel pickup/drop | Stable ürün kimliği, range+LOS hedefleme, tek slot, fizik snapshot/restore, dinamik prompt, güvenli drop ve recovery |
| Kontrollü küçük kutu placement | İşaretli stock surface, 0,25 m grid/90° yaw snap, tam destek/overlap doğrulaması, yeşil-kırmızı ghost + metin, stabil kinematic placement |
| Büyük kutu taşıma profili | Ayrı boyut/kimlik, iki-el pozu, 0,65× hareket, sprint kilidi, motion-safe bounded FOV, fail-closed drop ve recovery |
| Kontrollü küçük kutu rotation | `R / Right Shoulder` ile deterministik 90° adım, etkin binding/açı promptu, döndürülmüş footprint doğrulaması ve ghost/confirm poz eşitliği |
| Kontrollü küçük kutu istifleme | Stable küçük kutu desteği, merkez/90° snap, beş noktalı tam destek, overlap engeli, tek kat ilişkisi, dolu taban kilidi ve gerçek keyboard/gamepad akışı |
| Yüklü taşıma arabası | Tek `LargeBox` kapasitesi, hands→cart→hands stable ownership, dört noktalı destek + swept obstruction, 0,85× yüklü hız, sprint kilidi, dinamik prompt ve fail-closed recovery |
| Görsel yön sözleşmesi | Gerçek oran, PBR yüzey, zemine oturan ışık ve doğal ağırlık taşıyan okunaklı yarı gerçekçilik; ilk uygulama tek benchmark köşesiyle sınırlı |
| Garaj görsel benchmarkı | Bevel'lı tezgâh/raf, prosedürel PBR yüzeyler, görev ışığı, ACES/bloom/reflection probe; gameplay collider ve kimlik sözleşmeleri korunuyor |
| Son tamamlanmış USB milestone (Issue #62) | `2026-08-23_STAGE_B_DETERMINISTIC_SINGLE_EPS12V_CPU_POWER_CABLE_ROUTING`; source/docs `cff75f8`, USB metadata `2db7cf9`, iki tam 832/832 SHA-256 hash/boyut/yol readback, 826/826 exact Git source, 5/5 evidence, 15.757.786 payload baytı ve `afa89feb…6a73` manifest; bütün fark/AppleDouble sayaçları `0` |
| Issue #50 kapanış checkpoint'i | Feature `547cf971882239c912d8221f344706afc993a37b`, source/docs `aea6e2bd01642f4f72f1a9ee70f07e3dd0e5072b`, tree `84b14646fd549ce93e390bc33a626a8a7a6335fb`; [Repository Guard 31884807638](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/31884807638) başarılı; acceptance `18/18`, Issue kapalı ve Roadmap `Done` |
| Issue #51 kapanış checkpoint'i | Feature `846eb5d9912150a6ef3aae9a37678d71348f92a3`, source/docs `f9bc38d8861f575909e36a331ab1cc6476a237a5`, tree `cb087b2a36a5030485c5835ababfcb8f6555ac98`; [Repository Guard 31888842125](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/31888842125) başarılı; acceptance `16/16`, Issue kapalı ve Roadmap `Done` |
| Issue #52 kapanış checkpoint'i | Feature `92a0f7b814ad5e597d8d4ca033f2e533f618f719`, source/docs `d6cd203c5b9837c8eecc63ee3974dd2e76351bdc`, tree `6d73d5ac6d675733c939f181d087da3aef90f496`; [Repository Guard 31892875650](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/31892875650) başarılı; acceptance `17/17`, Issue kapalı/Roadmap `Done`; parent Epic #9 kapalı/Done |
| Issue #53 kapanış checkpoint'i | Feature `582a3cf3e81a2905e39148065bd5f6c7e35bbc06`, source/docs `8c6abe45d1f9b6c72def9b686b9c81bf3704d10d`, tree `387bcba701b8a959681e92bf29dc48a4d09f0ab7`; [Repository Guard 31905540378](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/31905540378) başarılı; acceptance `18/18`, Issue kapalı/Roadmap `Done`; birleşik USB milestone doğrulandı |
| Issue #54 kapanış checkpoint'i | Feature `b6812394f835d64d5bf8422d8e7996ec433cd0f1`, source/docs `7cec7cc4b6fd80997acd0dc2d6943ef08850f4ad`, tree `214381bd6c9d06a7ab2b2c5ea5e902437dca5914`; [Repository Guard 31909940414](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/31909940414) başarılı; acceptance `18/18`, Issue kapalı/Roadmap `Done`; birleşik USB milestone doğrulandı |
| Issue #55 kapanış checkpoint'i | Feature `99cadad414789d3f440e08cc6e42e727c2b7a2ad`, source/docs `d9d0722a1592a83b89938529f72b3170f17e94eb`, final metadata `07364b79ad111aa778493c8936a7709c84b48464`; [Repository Guard 31914774370](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/31914774370) ve [31914933915](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/31914933915) başarılı; acceptance `20/20`, Issue kapalı/Roadmap `Done`; birleşik USB milestone doğrulandı |
| Issue #56 kapanış checkpoint'i | Feature `7482fc9aabe6a3a27ba41730db12c60e18aac515`, source/docs `01c2b5a49f11b27b52af9e299d4d2e48cef3c962`, USB metadata `17af550856e8bca288ed5c17924bc82586c76c27`; [Repository Guard 31919985055](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/31919985055), [31920258176](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/31920258176) ve [31920923402](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/31920923402) başarılı; ayrı USB milestone 668/668 doğrulandı; acceptance `21/21`, Issue kapalı/Roadmap `Done` |
| Issue #57 kapanış checkpoint'i | Feature `4f14e7bcb946f2f8e713a70d16d0e8f04216dbe1`, source/docs `6e0627ec7a76a70abdba8bb507e6ef6979e34236`; [Repository Guard 31970813717](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/31970813717) başarılı; ayrı USB milestone 689/689 doğrulandı; acceptance `21/21`, Issue kapalı/Roadmap `Done` |
| Issue #58 kapanış checkpoint'i | Feature `e2f10a22c37101cb12c5d6530c8f104deb72e99d`, source/docs `2e848e3bdc5795a349e6c857973c7c88fef36cd7`, tree `55d5f0d733530a2e4c1400f4f83c29f37dcafff8`; [Guard 32591206866](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32591206866) ve [32591381804](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32591381804) başarılı; acceptance `19/19`, Issue/Roadmap `Done`; fiziksel USB ertelendi, 717/717 doğrulanmış yerel staging hazır |
| Issue #59 kapanış checkpoint'i | Feature `1b29ad29d6e4d8cc1ce09b0989a038a72297585c`, source/docs `a5bbca473e81455c44d2f95469c8faf2a11046ff`, tree `e7b3d5d4ad13bf08f822570966660ab6c48e6a55`; [feature Guard 32599710154](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32599710154) ve [source/docs Guard 32600012769](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32600012769) başarılı; acceptance `20/20`, Issue `CLOSED/COMPLETED`, Roadmap `Done`; fiziksel USB ertelendi ve Issue #59 için milestone/readback iddiası yok |
| Issue #60 kapanış checkpoint'i | Feature `f998d7d1c400c9328afa226f0727e6591c02d4e2`, authored-clearance fix `b6c3ff8e95a4da75161b51cdbcbab87cb529f076`, source/docs `4939a041635a8864f53f6613a9dc9b4e8972f235`; [Guard 32606958882](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32606958882), [32607437408](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32607437408) ve [32607886160](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/32607886160) başarılı; acceptance `20/20`, Issue `CLOSED/COMPLETED`, Roadmap `Done`; 775/775 local staging hazır, fiziksel USB readback iddiası yok |
| Issue #61 kapanış checkpoint'i | Feature `1fc29f13171925c2445eaa7334158e0f058e76a5`; source/docs `52795b66fee1eb933d0d9c4ff8cbd7eca512d718`; USB metadata `f9a5da8b23dedd3719c96d50846d4ba3143cc87f`; Guard `32613813494` + `32614187494` + `32632615041` başarılı; ayrı USB milestone 801/801 ve 796/796 doğrulandı; acceptance `20/20`, Issue `CLOSED/COMPLETED`, Roadmap `Done`; parent #10 açık/In Progress |
| Issue #62 kapanış checkpoint'i | Feature `15d83aeba0d71238a31bf7b7db5fab3dbd9b5951`, source/docs `cff75f8876f893888ca3a98fe5f149dab0f74a1b`, USB metadata `2db7cf984974fd561873d3c06c815b7f47f41d07`; Guard `32642211422` + `32642638437` + `32672086464` başarılı; yerel staging ve fiziksel USB üzerinde iki tam 832/832 readback, 826/826 exact Git source ve 5/5 evidence geçti; acceptance `21/21`, Issue `CLOSED/COMPLETED`, Roadmap `Done`; parent #10 açık/In Progress |
| Issue #63 teknik checkpoint'i | Feature `ea1e51f862d4094936c03bccf9fbfaee7bb7d12b`, explicit GPU-side 6+2 fix `d655f1a5aab0c882cf40702472ec1b8ad44747ad`, source/docs `d597941a20afd0491547513abbc68e0b9d890aab`; Guard `32676069923` + `32676154473` + `32677267023` + `32677495639` başarılı. Mac r32 ve clean/exact Windows x64 IL2CPP/Intel Iris Xe/Direct3D 11 exact r32 smoke geçti; fiziksel USB/final metadata bekliyor, Issue/Roadmap açık/In Progress |
| Issue #64 teknik checkpoint'i | Feature `c7d38845ffccb5ae6e5365e580c238d70f8dac95`, tree `615c9c4398f6a0be16c3a693dd812aa3f5541291`; accepted graphics-first request, immutable on-satırlı quote/BOM ve tek managed operation/revision altında atomik 10 exact-item reservation seti. Guard `32698054990`, draft PR #65; Mac+Windows full test/build/native r33 geçti. Fiziksel USB/final metadata bekliyor, Issue/Roadmap açık/In Progress |
| Issue #66 kapanış checkpoint'i | Core feature `f9545605baff423f05615e7326902e24dc82aeeb`, technical source `f8afd62326c74aff23fa10bb33ef79ecb9a656b6`, source/docs `4e1ef4322d9ef049e3aac915c611474f6bee92fd`, physical metadata `a80e325`; Guard `32721069982` + `32723213686` + `32724718603` + `32726202296`. Mac+Windows full test/build/native r34 ve yerel/fiziksel USB çift okuma `906/906`, `896/896`, `9/9`, `17.330.935` bayt, `1514481a…4121` manifest ile geçti; AppleDouble/incoming `0`, acceptance `18/18`, Issue `CLOSED/COMPLETED`, Roadmap `Done`, parent #10 açık/In Progress |
| Issue #71 kapanış checkpoint'i | Technical source `11683c8b567ad6edcd6777610875aeebd0e509ef`, tree `6890157f3f3625661314b34700259e0933ff2677`, Guard `32827174483`; canonical CPU gerçek pickup/carry/rotation/placement ile ayrı capacity-one BuildKit'e taşındı, work-ticket `1/10 → 2/10` ilerledi, reservation/allocation canlı ve Assembly/ProcessorSocket untouched kaldı. Mac r36 ve collision-free Windows `hardened-v2` r36 native kapıları geçti. Source/docs/provenance `7501fa7`, Guard `32833455406`; immutable local + fiziksel USB çift readback `942/927/14`, `19.139.923` bayt ve `f38ae282…3cb8ed` manifest ile geçti; acceptance `22/22`, Roadmap `Done`, PR #72 hazır |
| Issue #77 teknik checkpoint'i | Technical source `197233688c4fe587097dbfc1cbee843cfc78603e`, tree `58458f400a7efaa68e452a0e85e35d6d7eb5a3ab`; canonical processor cooler gerçek pickup/carry/keyed 90° preview/placement ile beşinci capacity-one BuildKit'e taşındı ve work-ticket `4/10 → 5/10` ilerledi. Mac r39 ve collision-free Windows `issue77-hardened-v2` native kapıları geçti; source/docs/Guard/final receipt/local+USB lifecycle henüz açık, Issue/Roadmap In Progress |
| Issue #79 kapanış checkpoint'i | Technical source `f40ef21058caf1a2aca3054218abfc1dd7305c01`, tree `c7500e7300f75f5d9b089bf23657750dccc5ffed`; canonical graphics card gerçek pickup/carry/keyed 180° preview/placement ile altıncı capacity-one BuildKit'e taşındı ve work-ticket `5/10 → 6/10` ilerledi. Mac r40 ve collision-free Windows `issue79-hardened-v3` native kapıları geçti. Source/docs `dd607d0af346bd1f0e28449f606761bc97e1495c`, Guard `32874685021`, local+fiziksel USB exact `990/975/14`, metadata `880523fcb71208796cce96564556a2170363c92a`, Guard `32876194890`; acceptance `24/24`, Issue `CLOSED`, Roadmap `Done` |
| Issue #81 fiziksel checkpoint'i | Technical source `f3d80629e09c05afde97fa778c4b220ca456c5f0`, tree `851954879c1ff1e2ef98bc9a7a8469750304d992`; canonical power supply gerçek pickup/carry/keyed 180° preview/placement ile yedinci capacity-one BuildKit'e taşındı ve work-ticket `6/10 → 7/10` ilerledi. Mac r41 ve collision-free Windows `issue81-hardened-v1` native kapıları geçti. Source/docs `dc118bf0d26a11f3937cb114ef12f85666facc48`, Guard `32896033674`, local+fiziksel USB exact `1002/987/14`, metadata `ff935452c68bc77e66eb0742e0c3e6c0eb2894c7`, Guard `32897672990`; exact-r41 insan oturumu ve idari kapanış sürüyor |
| Issue #83 teknik checkpoint'i | Technical source `a36d713120283bd106aeca76509756d6dbb1dd30`, tree `2619dd8e1db812c9e3249657a2031a6268492b5a`; canonical modular ATX24 split cable aynı Unity instance ve stable serialized identity ile gerçek pickup/carry/keyed 180° preview/placement üzerinden sekizinci capacity-one BuildKit'e taşındı ve work-ticket `7/10 → 8/10` ilerledi. Focused domain `39/39`, r42 scene `9/9`, BuildKit fixture `44/44`, full EditMode `701/701`, full PlayMode `110/110` geçti. Universal Mac ve detached-clean Windows `issue83-hardened-v1` x64 IL2CPP/only-D3D11 exact-head native kapıları başarılıdır. Source/docs/Guard, canonical `14/14`, immutable local/fiziksel USB, exact-r42 insan ve idari lifecycle kapıları sürüyor; strict acceptance `22/25` |
| Issue #85 teknik checkpoint'i | Technical source `b6a74e932f4744b17388df7c7eb4d88f26d195f4`, tree `bd763ea0c8c6d2f5d256e467c4fca8b762ca4d84`; canonical modular EPS12V 8-pin cable aynı Unity instance ve stable serialized identity ile gerçek pickup/carry/keyed 180° preview/placement üzerinden dokuzuncu capacity-one BuildKit'e taşındı ve work-ticket `8/10 → 9/10` ilerledi. Full EditMode `705/705`, full PlayMode `115/115` geçti. Universal Mac ve detached-clean Windows `issue85-hardened-v1` x64 IL2CPP/only-D3D11 exact-head native kapıları başarılıdır. Source/docs/Guard, final canonical `14/14`, immutable local/sağlıklı fiziksel USB, exact-r43 insan ve idari lifecycle kapıları sürüyor; strict acceptance `22/25` |
| Issue #87 teknik checkpoint'i | Technical source `25dc39ab02de93a416800acd17f53aacf83dca09`, tree `a736a764d0a52e950a4139002d6febc629df5987`; canonical modular PCIe/GPU 8-pin 6+2 cable aynı Unity instance ve stable serialized identity ile gerçek pickup/carry/keyed 180° preview/placement üzerinden onuncu capacity-one BuildKit'e taşındı ve work-ticket `9/10 → 10/10` ilerledi. Full EditMode `709/709`, full PlayMode `116/116`, technical Guard `32921526334` geçti. Universal Mac ve detached-clean Windows `issue87-hardened-v1` x64 IL2CPP/only-D3D11 exact-head native kapıları başarılıdır. Source/docs/Guard, final canonical `14/14`, immutable local/sağlıklı fiziksel USB, exact-r44 insan ve idari lifecycle kapıları sürüyor; strict acceptance `23/25` |
| Issue #89 teknik checkpoint'i | Technical source `2fdf371206bc58c32e1c20d471f4abe7c0bfba01`, tree `c5e6de5942993a98735984caca4a04fd396105f6`; canonical motherboard historical `10/10` BuildKit'ten same-instance/stable ItemId ile ActorHands ve existing chassis Assembly Workbench'e taşındı. Guided seat, secure→unsecure→detach→reseat, live reservation/allocation, immutable history, other-nine untouched, exact replay/recovery ve no-duplicate-loss korunur. Full EditMode `712/712`, full PlayMode `119/119`, technical Guard `32930403290` geçti. Universal Mac ve detached-clean Windows `issue89-hardened-v1` x64 IL2CPP/only-D3D11 exact-head native kapıları başarılıdır. Source/docs/Guard, final canonical `14/14`, immutable local/sağlıklı fiziksel USB, exact-r45 insan ve idari lifecycle kapıları sürüyor; strict acceptance `22/25` |
| Son test/build | Issue #89 EditMode `712/712`, gerçek Input System PlayMode `119/119`, failed/skipped/inconclusive `0`; Universal macOS build report `330104684` bayt ve Apple M1/Metal exact r45 smoke geçti. Detached-clean Windows `issue89-hardened-v1` x64 IL2CPP/only-D3D11 report `1340592635` bayt, expanded fatal-token `0`, Intel Iris Xe Direct3D 11.0 feature level 11.1 exact r45 smoke, exit `0`, graceful shutdown, task deletion ve player/Unity/task residue `0` verdi. Canonical teknik evidence `13/14`dür; final source receipt/source-docs Guard ve local+sağlıklı fiziksel USB readback henüz tamamlandı diye raporlanmaz |

Önceki zaman/olay Core commit'i `8af2ad3d05906839c4b607e4958650e723060465`, iş birliği/devir checkpoint'i `2ee421193833111f76c85dabb33910240c36db03` ve Issue #50–#62 kapanış checkpointleri tarihsel olarak korunur. Issue #63 ve #64 iki-platform teknik checkpointleri; Issue #66, #71 ve #79 tamamlanmış lifecycle checkpointleri; Issue #77, #81, #83, #85, #87 ve #89 açık lifecycle checkpointleri ilgili ADR-0041, ADR-0042, ADR-0043, ADR-0045, ADR-0048, ADR-0049, ADR-0050, ADR-0051, ADR-0052, ADR-0053 ve ADR-0054 ile tarihli Evidence belgelerinde kayıtlıdır. Fiziksel USB ve final metadata/Guard kapıları tamamlanmadan kalan açık Issue'lar kapalı sayılmaz.

## 16. Sıradaki uygulama sırası

1. Issue #89 exact dokuz dosyalık source/docs commit/push ve draft PR #90 üzerinden Repository Guard'ı geçir; final exact `14/14` canonical evidence/source receipt'i oluştur ve immutable local paketi doğrula. USB disk/volume identity ve sağlık kapısı temiz olmadan fiziksel USB'ye yazma.
2. Issue #89 exact-r45 gerçek insan pickup→seat→secure→unsecure→detach→reseat oturumunu `Docs/Quality/HUMAN-PLAY-ACCEPTANCE-GATE.md` matrisine göre keyboard/mouse ve gamepad ile ayrıca kaydet. Sağlıklı fiziksel USB geldiğinde collision-free incoming→tam readback→atomik final→ikinci readback zincirini uygula; ancak tüm `25/25` geçince Issue/Project/PR idari zincirini kapat. Önceki açık insan/lifecycle kayıtlarını Issue #89 kanıtıyla karıştırma.
3. BuildKit staging `10/10` ve motherboard Assembly handoff hazırdır. Sonraki bounded oyuncu-görünür paket CPU socket/retention installation olmalıdır; BuildKit receipt'lerini Assembly/route/electrical authority yerine kullanma. Ardından DIMM, M.2, cooler/TIM, GPU, PSU, cable routing, electrical readiness/power-on, POST/BIOS/OS/driver, benchmark/QA, paketleme/teslimat ve final settlement sırasını koru; graybox'ı final art veya Guardian'ı gameplay authority sayma.

Her adım ayrı issue, test, commit ve checkpoint olarak kapanır. Büyük asset, ücretli araç, Steam/Apple ödemesi veya gerçek Windows IL2CPP kurulumu ayrı maliyet/izin kapısıdır.

## 17. Açık büyük kararlar

- Nihai ticari oyun adı ve marka araştırması.
- Büyük binary asset öncesi Git LFS politikası.
- Steamworks onboarding ve mağaza sayfası zamanlaması.
- Online crash/telemetry sağlayıcısı kullanılıp kullanılmayacağı; gizlilik/opt-in sınırı.
- Windows 1.0 sonrası macOS bütçesi, imzalama ve Apple Developer planı.

## 18. Başlıca riskler

- Tek kişi için kapsamın sürdürülemez büyümesi.
- Ellerde/fizikte titreme ve hassas montajın yorucu olması.
- Müşteri/çalışan AI'nin performans ve edge-case yükü.
- Save migration ve stok/para invariant hataları.
- Gerçek Windows doğrulamasının geç kalması.
- Kurgusal ürün içeriğinin teknik doğruluk ve üretim yükü.
- Üçüncü taraf asset/lisans/provenans kaybı.
- Public paylaşımda marka, kişisel veri veya proprietary kaynak sızıntısı.

Riskler [`Docs/ProjectBible/06_PROJE_HAFIZASI.md`](Docs/ProjectBible/06_PROJE_HAFIZASI.md) içinde ID'lerle izlenir.

## 19. Repository gerçeği

Authoritative remote [`cixanla/PC-Shop-Empire-3D`](https://github.com/cixanla/PC-Shop-Empire-3D), 11 Aralık 2026 canlı kontrolünde `PUBLIC` görünür; özel sohbet/credential arşivi buraya yüklenmez. Kabul dalı `main`, güncel geliştirme dalı yukarıdaki checkpoint'te belirtilir. 26 Ağustos konsolidasyonuyla tek ana Codex görevi `Game` projesine bağlanmıştır; tek Unity/Git yazma kökü `/Users/cixanla/Developer/PCShopEmpire3D/Game`dir. Eski `PC Shop Empire Similator` proje yönlendirmesi güncel çalışma talimatı değildir. Kaynak türleri:

- **Canlı:** Unity kaynakları, root `PROJECT_BIBLE.md`, `Docs/`, `SourceAssets/`, `Tools/`.
- **Salt okunur geçmiş:** `LegacyReference/PC-Shop-Empire-1.1.6/Source/`; manifest değişmeden korunur.
- **Yeniden üretilebilir ve Git dışı:** `Library`, `Temp`, `Logs`, `UserSettings`, IDE dosyaları, build çıktıları.
- **Asla Git'e girmez:** token, credential, certificate/private key, kullanıcı telemetry ham verisi.

GitHub Issues iş birimi, [PC Shop Empire 3D — Development Roadmap](https://github.com/users/cixanla/projects/2) ise görünür durum panosudur. Tasarım gerçeği issue yorumlarında kaybolmaz; kalıcı karar root Bible, ilgili ayrıntılı belge veya ADR'ye işlenir. Eski public `cixanla/PC-Shop-Empire` repository'si yalnız legacy release/indirme geçmişidir ve bu migration sırasında değiştirilmemiştir.

## 20. Yeni geliştirici için 15 dakikalık devir

1. Bu belgeyi ve [`Docs/DEVELOPER-HANDOFF.md`](Docs/DEVELOPER-HANDOFF.md) dosyasını oku.
2. Private depoyu clone et; `main` üzerinde doğrudan deneme yapma.
3. Unity Hub ile tam `ProjectSettings/ProjectVersion.txt` sürümünü kur.
4. `./Tools/verify-repository.sh` çalıştır.
5. Güncel Issue #79 baseline'ı olan Edit Mode 690/690 ve Play Mode 100/100 testlerini doğrula.
6. GitHub Project'te atanmış issue'yu ve kabul ölçütünü oku.
7. Küçük branch aç; gameplay ile mimari migration'ı aynı PR'a yığma.
8. Test, `PROJECT_BIBLE`, ilgili ADR/provenans ve changelog kontrolünü tamamla.

Tam komutlar ve platform notları handoff belgesindedir.

## 21. Her değişiklikte zorunlu yaşayan kayıt

Her push/PR şu sorulara cevap vermelidir:

- Ne değişti ve neden?
- Hangi issue/karar ve kabul ölçütüne bağlı?
- Hangi sistem, ekonomi, AI, save, performans veya içerik yükünü etkiliyor?
- Hangi test/manuel doğrulama geçti?
- Yeni asset/paket/veri varsa kaynağı ve lisansı nedir?
- Şimdi tamamlanan nedir, sıradaki tek iş nedir?

Material değişiklikte güncellenecek yerler:

1. Bu dosyanın **güncel durum**, **tamamlananlar**, **sıradaki sıra** veya **risk** bölümü.
2. Ayrıntı için ilgili `Docs/ProjectBible` belgesi.
3. Kalıcı teknik karar için yeni/tarihsel ADR.
4. Kullanıcıya görünen/depo yapısını etkileyen değişiklik için `CHANGELOG.md`.
5. Asset/paket için `Docs/PROVENANCE.md`.

Pull request şablonu bu kontrolü zorunlu hatırlatır. Kapsam değişmediyse “Project Bible değişikliği gerekmiyor” gerekçesi açıkça yazılır.

## 22. Ayrıntılı belge haritası

| Belge | İçerik |
|---|---|
| [`00_OKU_BENI`](Docs/ProjectBible/00_OKU_BENI.md) | Ana dizin ve güncel sonuç |
| [`01_GAME_DESIGN_BIBLE`](Docs/ProjectBible/01_GAME_DESIGN_BIBLE.md) | Bütün oyun sistemleri ve deneyim |
| [`02_DONUSUM_MATRISI`](Docs/ProjectBible/02_MEVCUT_PROJE_VE_DONUSUM_MATRISI.md) | Legacy Dashboard ve korunacak/dönüşecek/çıkarılacaklar |
| [`03_RAKIP_ARASTIRMASI`](Docs/ProjectBible/03_RAKIP_ARASTIRMASI_VE_FARKLILASMA.md) | Rakip güçlü/zayıf yanları ve özgün fark |
| [`04_TEKNIK_MIMARI`](Docs/ProjectBible/04_TEKNIK_MIMARI_ARACLAR_VE_GUARDIAN.md) | Modüller, save, Guardian, araç/lisans |
| [`05_YOL_HARITASI`](Docs/ProjectBible/05_GELISTIRME_YOL_HARITASI.md) | Fazlar, bağımlılıklar, risk ve doğrulama |
| [`06_PROJE_HAFIZASI`](Docs/ProjectBible/06_PROJE_HAFIZASI.md) | Karar ID'leri, varsayımlar, riskler, açık kapılar |
| [`07_KAYNAKLAR`](Docs/ProjectBible/07_KAYNAKLAR.md) | Araştırma kaynak defteri |
| [`08_KURULUM_PLANI`](Docs/ProjectBible/08_CANONICAL_KAYNAK_VE_KURULUM_PLANI.md) | Canonical kaynak, araç sürümü ve geri alma |
| [`09_STAGE_A_RAPORU`](Docs/ProjectBible/09_STAGE_A_KURULUM_RAPORU.md) | Kurulum/build/test kanıtı |
| [`10_CHECKPOINT`](Docs/ProjectBible/10_DEVAM_CHECKPOINT.md) | Son sağlam devam noktası ve kullanım protokolü |
| [`11_BIRLESIK_CODEX_HAFIZASI`](Docs/ProjectBible/11_BIRLESIK_CODEX_PROJE_HAFIZASI.md) | Üç Codex görevinin ortak bağlamı, üretim geçmişi ve tek-kanal devam protokolü |
| [`CODEX_HISTORY`](Docs/CodexHistory/README.md) | Tam kullanıcı/Codex konuşmaları, dosya değişiklik envanteri ve Git dosya geçmişi |
| [`GITHUB_HANDOFF`](Docs/Evidence/GITHUB-HANDOFF-2026-08-11.md) | Private remote, Project, Codex, fresh clone ve USB devir özeti |

## 23. Telif ve özgünlük ilkesi

Rakip araştırması yalnız tasarım ilkesi ve oyuncu sorunlarını anlamak içindir. Başka oyunun kodu, adı, UI'ı, görseli, sesi, logosu, metni veya özgün içeriği kopyalanmaz. Ürün markaları kurgusaldır; gerçek teknik ilişkiler özgün veri modeliyle uygulanır. Her dış katkı/asset için lisans ve katkı hakkı yazılı kayda bağlanır.

Bu Bible, projenin yaşayan ana haritasıdır; kod gerçeğinin yerine geçmez ama kodun nedenini ve sonraki yönünü kaybetmemeyi sağlar.
