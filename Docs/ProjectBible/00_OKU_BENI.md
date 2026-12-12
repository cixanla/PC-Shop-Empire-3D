# PC Shop Empire – 3D Dönüşüm Ana Dosyası

[12 Aralık 2026 tarihli geliştirme durumu ve kayıt sınırları](10_DEVAM_CHECKPOINT.md) · [Ana proje belgesi](../../PROJECT_BIBLE.md)

**Belge durumu:** Onaylı araştırma/tasarım paketi 0.1 + uygulanmış Stage A ve kapalı Stage B deterministic single-ATX24 cable-routing checkpoint'i 0.26<br>
**Tarih:** 23 Ağustos 2026
**Çalışma biçimi:** Yaşayan belgeler; karar değiştikçe sürüm notuyla güncellenecek.

## Sonuç

Yeni oyunu eski Electron projesini 3D'ye çevirmeye çalışarak değil, **başlangıç tabanı olarak Unity 6.3 LTS + URP + C# ile sıfırdan** kurmak doğru yoldur. 6.3 desteği Aralık 2027'de biteceği için uzun üretim içinde alpha öncesi kontrollü LTS yükseltme kapısı zorunludur. Eski oyun; tema, ilerleme omurgası, Dashboard bölümleri, veri anlamları ve tasarım niyetleri için bir şartname kaynağıdır. Mevcut JavaScript, HTML, CSS, arayüz, marka/model listesi ve görseller yeni oyuna doğrudan taşınmamalıdır.

Oyunun belirgin konumu:

> **Fiziksel teknoloji perakendesi + teknik PC ustalığı + uzun vadeli müşteri güveni.**

Bu, yalnızca kutu açıp raf dolduran başka bir mağaza simülatörü ya da yalnızca tezgâhta PC toplayan bir montaj oyunu olmayacak. Mağaza, atölye, servis, çalışanlar, tedarik, finans ve satış sonrası işlemler aynı stok ve işlem gerçeğini paylaşacak.

## Bu pakette ne var?

1. [Game Design Bible](01_GAME_DESIGN_BIBLE.md): oyun vizyonu, döngüler, bütün ana sistemler ve vertical slice kapsamı.
2. [Mevcut Proje Denetimi ve Dönüşüm Matrisi](02_MEVCUT_PROJE_VE_DONUSUM_MATRISI.md): eski oyunun dosya/mimari/Dashboard incelemesi ile korunacak, dönüştürülecek, yeniden tasarlanacak, eklenecek ve çıkarılacak alanlar.
3. [Rakip Araştırması ve Farklılaşma](03_RAKIP_ARASTIRMASI_VE_FARKLILASMA.md): PC Building Empire, PC Building Simulator serisi, doğrudan PC mağazası rakipleri ve başarılı mağaza/tycoon simülatörlerinden çıkarılan dersler.
4. [Teknik Mimari, Araçlar ve PSE Guardian](04_TEKNIK_MIMARI_ARACLAR_VE_GUARDIAN.md): motor, platform, modüler mimari, kayıt güvenliği, NPC yaklaşımı, araç/maliyet/lisans planı ve gömülü tanılama sistemi.
5. [Geliştirme Yol Haritası](05_GELISTIRME_YOL_HARITASI.md): aşamalar, bağımlılıklar, zorluklar, riskler ve kabul ölçütleri.
6. [Proje Hafızası](06_PROJE_HAFIZASI.md): onaylanmış kararlar, varsayımlar, açık büyük kararlar, kapsam dışı ve ertelenen konular.
7. [Kaynak Kayıt Defteri](07_KAYNAKLAR.md): yerel ve çevrimiçi araştırma kaynakları, güven düzeyleri ve tarih notları.
8. [Canonical Kaynak ve Kesin Kurulum Planı](08_CANONICAL_KAYNAK_VE_KURULUM_PLANI.md): USB hash manifesti, bilgisayar envanteri, kesin Unity/araç sürümleri, disk-maliyet etkisi, yedekleme ve geri alma planı ile tek kurulum onayı kapsamı.
9. [Stage A Teknik Kurulum Raporu](09_STAGE_A_KURULUM_RAPORU.md): gerçek kurulum sürümleri, proje/paket ayarları, 4/4 test, macOS ve Windows buildleri, USB snapshot doğrulaması ile UVCS bağlantı engelinin neden zinciri.
10. [Devam ve Kullanım Güvenliği Checkpoint'i](10_DEVAM_CHECKPOINT.md): son sağlam commit/snapshot, kullanım tasarrufu protokolü ve kesintisiz devam sırası.
11. [Birleşik Codex Proje Hafızası](11_BIRLESIK_CODEX_PROJE_HAFIZASI.md): üç proje görevinin ortak vizyonu, teknik geçmişi, kesin çalışma sınırı ve tek-kanal devam protokolü.

Tam kullanıcı/Codex konuşmaları, dosya değişiklik envanteri ve Git commit/dosya geçmişi [`Docs/CodexHistory`](../CodexHistory/README.md) altında merkezî ve kronolojik biçimde korunur.

Repository'yi ilk kez devralan kişi önce root [`PROJECT_BIBLE.md`](../../PROJECT_BIBLE.md), ardından [`Docs/DEVELOPER-HANDOFF.md`](../DEVELOPER-HANDOFF.md) ve [`Docs/REPOSITORY-GOVERNANCE.md`](../REPOSITORY-GOVERNANCE.md) belgelerini okumalıdır. Günlük yürütme private [`cixanla/PC-Shop-Empire-3D`](https://github.com/cixanla/PC-Shop-Empire-3D) Issues ve [Development Roadmap Project](https://github.com/users/cixanla/projects/2) üzerinden izlenir.

## MacBook ile Windows oyunu geliştirebilir miyiz?

**Evet.** Bu MacBook Air'in Apple M4 işlemcisi ve 32 GB belleği Unity'nin resmî editör gereksinimlerini karşılar; prototip ve günlük geliştirme için uygundur. Tam üretimde büyük import, bake ve build kapasitesi henüz ölçülmediği için milestone benchmark'larıyla doğrulanacaktır. Apple Silicon editörde CPU lightmapping desteklenmediğinden gerekiyorsa GPU lightmapper kullanılacak ve bake süresi/belleği ayrıca ölçülecektir. Cihaz fansız olduğundan uzun görevlerde ısıya bağlı hız düşmesi olabilir. Altına hava akışını engellemeyen bir stand veya soğutucu koymak yardımcı olabilir; yine de iş yükünü küçük ve ölçülebilir paketlere ayırmak daha önemlidir.

Mac'ten **Windows Build Support (Mono)** ile erken Windows x64 build'leri üretilebilir. Fakat final Windows IL2CPP derlemesi native Windows editörü/toolchain'i ister; DirectX, Steam, sürücüler, çözünürlükler ve performans da yalnız gerçek Windows x64 PC'de güvenilir biçimde doğrulanır. Apple Silicon üzerindeki Windows ARM sanal makinesi olsa olsa smoke testtir; bunun yerine geçmez. Windows PC bugün doğrulanmış mevcut kaynak değil, ilk oynanabilirden önce karşılanması gereken dış bağımlılıktır. Bu nedenle plan:

- MacBook: günlük ana geliştirme ve prototipleme.
- İlk oynanabilir çekirdek oluşunca: Mac'ten Mono build; ardından erişimi sağlanmış gerçek Windows x64 PC'de native editör/build ve test.
- Vertical slice, alpha ve release candidate: düzenli Windows regresyon/performance testleri.
- Windows sürümü bitmeden macOS yayın taahhüdü yok.
- Windows sürümü tamamlanıp bütçe uygun olduğunda macOS imzalama, notarization ve ayrı kalite turu.

Unity'nin sürüme özel notları: [Unity 6.3 sistem gereksinimleri](https://docs.unity3d.com/6000.3/Documentation/Manual/system-requirements.html), [Unity 6.3 IL2CPP](https://docs.unity3d.com/6000.3/Documentation/Manual/il2cpp-introduction.html).

## Şu anda ne yapıldı, ne yapılmadı?

Yapıldı:

- Eski proje, dosya izinleri değiştirilmeden salt-okunur yöntemle incelendi.
- Kullanılan teknoloji ve 14 Dashboard bölümü haritalandı.
- Mevcut veri, test, kayıt ve teknik borç alanları belirlendi.
- PC ve mağaza simülatörleri; resmî sayfalar, yama notları ve oyuncu geri bildirimleri üzerinden karşılaştırıldı.
- Gerçek mağaza/servis işleyişlerinden seri takibi, teslimat kabulü, garanti, iade ve veri silme ilkeleri araştırıldı.
- Temel oyun kararları yaşayan proje hafızasına işlendi.
- USB canonical kaynak ile yerel inceleme aynası 26/26 dosyada yol, boyut ve SHA-256 düzeyinde doğrulandı.
- Canonical legacy manifesti kurulum sonunda tekrar doğrulandı; 26/26 dosya hâlâ birebir eşleşiyor.
- Ücretsiz Stage A kapsamı kullanıcı onayıyla uygulandı: Unity Hub 3.20.1, Unity 6000.3.21f1 ARM64 ve Windows Build Support (Mono) kuruldu.
- Legacy'den ayrı, sıfırdan Unity 6.3 LTS URP projesi oluşturuldu; resmî paketler kilitlendi.
- Edit Mode testleri 4/4 geçti; macOS Universal ve Windows x64 Mono development buildleri başarıyla üretildi.
- macOS player headless smoke testinde motor açılıp temiz biçimde kapandı.
- Unity Cloud projesi ve ücretsiz/private UVCS repo oluşturuldu; ödeme yöntemi eklenmedi.
- UVCS credential exchange başarılı oldu; ilk check-in ise iki resmî istemci yolunda aynı uzak bağlantı reseti nedeniyle güvenli biçimde durduruldu ve yarım workspace oluşmadı.
- Yeni Unity kaynağı ve yaşayan belgeler için ayrı, hash doğrulamalı USB Stage A snapshot'ı hazırlandı.
- Apple Git ile yerel `main` geçmişi başlatıldı; doğrulanmış Stage A kaynak temeli `b7ac8c36d9fb7be1eacf08b8f2b273d9c2574166` commit'i ve `stage-a-baseline-2026-08-11` etiketiyle sabitlendi.
- Stage B'nin ilk bounded paketi tamamlandı: Unity bağımlılığı taşımayan `PSE.Core` assembly sınırı, test iskeleti ve mimari karar kaydı eklendi; Edit Mode toplamı 6/6 geçti ve paket `8ecb05df48257d22dc7f4549c8dbfe7b261772a9` commit'iyle kapatıldı.
- İkinci bounded paket tamamlandı: tür kapsamlı canonical `StableId<TScope>`, oyuncuya gösterilmeyen makine-okunur failure kodu ve güvenli `OperationResult` sözleşmeleri eklendi; toplam Edit Mode sonucu 24/24 geçti ve paket `4cd2d928dbfda1886632bacce4a141c2a43161df` commit'iyle kapatıldı.
- Üçüncü bounded paket tamamlandı: işletim sistemi/Unity saatini okumayan açık-adımlı `SimulationClock` ile sıralama, replay ve duplicate tespiti için immutable alan olayı zarfı eklendi; toplam Edit Mode sonucu 42/42 geçti ve paket `8af2ad3d05906839c4b607e4958650e723060465` commit'iyle kapatıldı.
- Dördüncü bounded paket tamamlandı: sürümlü PCG32 akışı, benzersiz 63-bit stream selector alanı, raw snapshot/restore, official golden vector ve bias'sız bounded integer eklendi; Edit Mode toplamı 62/62 geçti.
- Beşinci bounded paket tamamlandı: canonical root seed ile sürümlü SHA-256 framed domain/context stream derivation eklendi; çağrı sırası bağımsızlığı, save metadata doğrulaması ve reload-reroll engeliyle Edit Mode toplamı 85/85 geçti.
- Altıncı bounded paket tamamlandı: event correlation/direct-causation ve deterministik in-memory dispatcher; zarfın kendisinin ürettiği payload fingerprint, mutation karantinası, global FIFO, breadth-first nested enqueue, duplicate/conflict, bounded receipt/drain ve handler hata izolasyonuyla Edit Mode toplamı 105/105 geçti.
- Yedinci bounded paket tamamlandı: `PSE.World`/`PSE.Presentation`, yeni GarageGraybox, connected PlayerRig, klavye/fare + gamepad hareket/kamera, rebind temeli ve görünür prototip eller eklendi; Edit Mode 114/114, gerçek girişli Play Mode 2/2 geçti, Universal macOS build ve runtime-ready smoke doğrulandı.
- Sekizinci bounded paket tamamlandı: stable fiziksel ürün, 2 m range+LOS hedefleme, tek taşıma slotu, görünür el durumları, `E/A` pickup, `G/B` güvenli drop ve kayıp önleyici recovery eklendi; Edit Mode 120/120, gerçek girişli Play Mode 6/6 ve 1920×1080 Mac smoke geçti.
- Dokuzuncu bounded paket tamamlandı: küçük kutu için işaretli stock surface, 0,25 m grid/90° yaw snap, tam destek/overlap doğrulaması, yeşil-kırmızı ghost + metin ve stabil kinematic placement eklendi; Edit Mode 123/123, gerçek keyboard/mouse + gamepad Play Mode 8/8 ve Apple M4/Metal gerçek player smoke geçti.
- Onuncu bounded paket tamamlandı: ayrı büyük-kutu boyut/taşıma profili, turuncu bantlı görünür graybox, iki-el durumu, 0,65× hareket, sprint kilidi, motion-safe bounded FOV ve gerçek boyutlu fail-closed drop eklendi; Edit Mode 126/126, gerçek keyboard/gamepad Play Mode 10/10 ve Apple M4/Metal `large-carry=ok` player smoke geçti.
- On birinci bounded paket tamamlandı: küçük kutu placement moduna `R / Right Shoulder` ile deterministik 90° rotation, etkin binding/açı promptu, döndürülmüş footprint doğrulaması ve görünür yön işareti eklendi; Edit Mode 127/127, gerçek keyboard/gamepad Play Mode 10/10 ve Apple M4/Metal `rotation=ok` player smoke geçti.
- On ikinci bounded paket tamamlandı: tek garaj köşesine bevel'lı tezgâh/raf, prosedürel PBR yüzeyler, görev ışığı, ACES/bloom ve reflection probe eklendi; Edit Mode 128/128, Play Mode 10/10 ve gerçek player `lookdev=ok` geçti.
- On üçüncü bounded paket tamamlandı: stable küçük kutu üstüne merkez/90° snap, beş noktalı tam destek, overlap engeli, tek kat/tek üst ilişkisi ve dolu taban pickup kilidiyle kontrollü istifleme eklendi; Edit Mode 131/131, gerçek keyboard/mouse + gamepad Play Mode 12/12 ve gerçek player `stacking=ok` geçti.
- On dördüncü bounded paket tamamlandı: tek `LargeBox` kapasiteli stable platform arabasına hands→cart→hands transferi, dört noktalı destek/swept obstruction, yüklü/boş hız profili, sprint kilidi, dinamik prompt ve fail-closed recovery eklendi; Edit Mode 136/136, gerçek keyboard/mouse + gamepad Play Mode 14/14 ve gerçek player `transport-cart=ok`, `cart-flow=ok loaded=ok stable=ok` geçti.
- On beşinci bounded paket tamamlandı: Unity bağımsız `PSE.Catalog` + authoritative `PSE.Inventory`; ürün/instance/batch/container/transfer/reservation/quantity invariantları, deterministic sorgular ve failure no-mutation revision sözleşmesi eklendi; Edit Mode 161/161 ve regresyon Play Mode 14/14 geçti.
- On altıncı bounded paket tamamlandı: Unity bağımsız `PSE.Orders`, exact purchase-order manifesti ve bütün satırları tek Inventory revision'ında alan atomik receiving kapısı eklendi; kabul öncesi stok yaratmama ve iki-authority no-mutation sözleşmesiyle Edit Mode 184/184, Play Mode 14/14 geçti.
- On yedinci bounded paket tamamlandı: GarageGraybox'taki görünür teslimat, authoritative Receiving, ActorHands ve gerçek RAF A Shelf container'ı aynı serialized item üzerinde domain-first transfer/rollback/recovery ile bağlandı; Edit Mode 188/188, gerçek Input System Play Mode 17/17, Universal macOS build ve Apple M4/Metal `stock-flow=ok` smoke geçti.
- On sekizinci bounded paket tamamlandı: kapalı dış teslimat kolisi acceptance sonrası exact manifest/container doğrulamasıyla idempotent açılıyor, iç ürün ve dünyada kalan açık kabuk görünür oluyor; opening quantity/revision değiştirmiyor. Edit Mode 192/192, Play Mode 17/17, Universal macOS ve Apple M4/Metal `parcel-open=ok` geçti.
- On dokuzuncu bounded paket tamamlandı: Unity bağımsız `PSE.Retail` stable offer/product/shelf kimliği ve integer minor-unit fiyat authority'sini kurdu; RAF A etiketi gerçek keyboard/gamepad publish sonrası `FİYAT YOK` → `549,99 EUR` değişiyor. Publish Inventory/Orders state'ini değiştirmiyor. Edit Mode 207/207, Play Mode 17/17, Universal macOS ve Apple M4/Metal `shelf-offer=ok` geçti.
- Yirminci bounded paket tamamlandı: stable customer/basket/line ile exact shelf offer + serialized item + Inventory reservation bağlandı; duplicate müşteri talebi ve drift no-mutation, reserve/release idempotent ve ayrılmış ürün pickup'ı fail-closed. RAF A etiketi/panosu gerçek `G / Gamepad East` akışını gösteriyor. Edit Mode 220/220, Play Mode 17/17, Universal macOS ve Apple M4/Metal `basket-reservation=ok release=ok` geçti.
- Yirmi birinci bounded paket tamamlandı: bütün aktif basket satırlarını exact offer/item/reservation ile atomik doğrulayan stable checkout authority, integer minor-unit fiyat/currency/total snapshot'ını immutable donduruyor. Mouse Left/Gamepad RT checkout başlatıyor; sonradan raf fiyatı değişse de açık işlem `549,99 EUR` kalıyor ve aktif checkout release/pickup'ı kilitliyor. Edit Mode 233/233, Play Mode 17/17, Universal macOS ve Apple M4/Metal `checkout-snapshot=ok price-frozen=ok` geçti.
- Yirmi ikinci bounded paket tamamlandı: exact checkout reservation seti tam preflight sonrası tek Inventory revision'ında atomik tüketiliyor; Basket ve Checkout revision'ları birer kez ilerliyor, stable immutable completion sonucu korunuyor. İkinci Mouse Left/Gamepad RT ürünü raftan kaldırıyor; stok/sepet/reservation `0`, shelf/HUD `TAMAMLANDI` gösteriyor. Exact tekrar idempotent, conflict/time/drift failure no-mutation. Edit Mode 242/242, Play Mode 17/17, Universal macOS ve Apple M4/Metal `sale-completion=ok stock-consumed=ok completed-quantity=0` geçti.
- Yirmi üçüncü bounded paket tamamlandı: Unity bağımsız `PSE.Actors` stable müşteri/intent/visit, monotonik state ve bounded exact receipt ledger'ı taşıyor. Runtime NavMesh müşteriyi offer sonrası giriş→RAF A, reservation sonrası checkout ve fulfillment sonrası çıkış zincirinde gösteriyor; route state başına iki deneme, patience/exit timeout ve güvenli terminal fallback var. Edit Mode 255/255, Play Mode 18/18, Universal macOS ve Apple M4/Metal normal + leakdiag customer smoke geçti.
- Yirmi dördüncü bounded paket tamamlandı: pure tek-offer evaluator immutable visit/offer/accepted-price provenance ile açıklanabilir `Buy/Leave` üretir; karar okuması authority mutate etmez. Edit Mode 267/267, Play Mode 18/18 ve Mac `offer-decision=ok authority-isolated=ok` geçti.
- Yirmi beşinci bounded paket tamamlandı: explicit Actors↔Retail binding sonrası stale-safe current `Buy`, exact action-owned serialized reservation ve `Browsing → NavigatingToCheckout` üretir; stale bütün authority'lerde no-mutation kalır. Edit Mode 287/287, Play Mode 19/19 ve Mac `buy-action=ok stale-blocked=ok` geçti.
- Yirmi altıncı bounded paket tamamlandı: aynı kind-discriminated ledger'da stale-safe current `Leave`, internal Actors planıyla `Browsing → Exiting/OfferDeclined` üretir; stok/kasa değişmez ve Browse→Exit NavMesh çalışır. Edit Mode 298/298, Play Mode 22/22 ve Mac `leave-action=ok stale-leave-blocked=ok authority-isolated=ok` geçti.
- Yirmi yedinci bounded paket tamamlandı: authoritative acquisition-cost provenance, downstream `PSE.Economy`, exact-cash settlement receipt'i ve dengeli dört ledger postingi Inventory→Basket→Checkout fulfillment ile tek production sınırında bağlandı; müşteri yalnız matching payment receipt sonrası `Fulfilled` çıkar. Edit Mode 328/328, Play Mode 22/22 ve Mac `cash-payment=ok payment-receipt=ok economy-settlement=ok cash-ledger=ok ledger-balanced=ok` geçti.
- Yirmi sekizinci bounded paket tamamlandı: `Browsing` müşterisi için one-per-visit canonical consultation receipt, existing tek RAF A `Buy/Leave` recommendation önünde matching provenance gate, `2,75 m` range+LOS, gerçek `E / Gamepad South`, single-consumer input ve runtime clone ownership eklendi. Görüşme hidden Inventory aramaz ve yalnız consultation revisionını ilerletir. Edit Mode 347/347, Play Mode 23/23, Universal macOS 327.837.998 bayt ve iki 1280×720 r4 smoke `consultation=ok decision-gated=ok stale-consultation-blocked=ok authority-isolated=ok` ile geçti; source/docs `f9bc38d`, Guard `31888842125`, doğrulanmış USB ve acceptance `16/16` ile Issue #51 kapalı/Done'dır.
- Yirmi dokuzuncu bounded paket tamamlandı: stable `world.checkout-station.garage-001` fiziksel kasa, `2,75 m` range + `24°` focus + LOS/pause gate'i, RAF A checkout/ödeme bypass yasağı, exact matching `AwaitingCheckout` provenance ve gerçek `Mouse Left / Gamepad RT` release/repress ile immutable checkout → exact-cash settlement zinciri eklendi. Edit Mode 352/352, Play Mode 24/24, Universal macOS 327.864.494 bayt ve stock r4/customer r6-r8 smoke geçti; feature `92a0f7b`, source/docs `d6cd203`, Guard `31892875650`, doğrulanmış USB ve acceptance `17/17` ile Issue #52 ve parent Epic #9 kapalı/Done'dır.
- Otuzuncu bounded paket tamamlandı: Unity bağımsız `PSE.Assembly`, managed Workbench ve tek serialized `MicroAtx` anakart için stable al→guided hizala→`SeatedUnsecured` oturt→sök→recovery zinciri eklendi. Same-frame Primary+Drop tek-geçiş, dynamic keyboard/gamepad prompt, fail-closed seat geometrisi ve no-duplicate identity testlidir. Feature `582a3cf`; EditMode 394/394, PlayMode 26/26, Universal macOS 328.020.817 bayt ve Apple M4/Metal r22 smoke geçti; acceptance 18/18, Issue kapalı/Roadmap `Done`dur.
- Otuz birinci bounded paket tamamlandı: Assembly-owned stable captive fastener ile `SeatedUnsecured ↔ SeatedSecured`, immutable secure/unsecure receipt ve historical replay, Inventory-isolated revision, secured presentation+authority detach kilidi, NonAlloc range/focus/LOS/pause/obstruction solver ve gerçek keyboard/gamepad edge ownership'i eklendi. Görünür screw/screwdriver/status plate r23 sahnesindedir. Feature `b681239`, source/docs `7cec7cc`, EditMode 411/411, PlayMode 29/29, Universal macOS 328.057.977 bayt, Apple M4/Metal 1280×720 smoke ve Guard `31909940414` geçti; acceptance 18/18, Issue kapalı/Roadmap `Done`dur.
- Otuz ikinci bounded paket tamamlandı: tek canonical serialized CPU, capacity-1 managed socket, `EmptyOpen ↔ ProcessorSeatedOpen ↔ ProcessorRetained`, keyed orientation, secured/unsecured host gate'leri, four-operation delayed replay ve same-instance recovery eklendi. r24 sahnesi notched LGA-style CPU, matching socket key, aperture load plate ve lever taşır. Feature `99cadad`, source/docs `d9d0722`, EditMode 430/430, PlayMode 31/31, Universal macOS 328.144.884 bayt, Apple M4/Metal 1280×720 exact CPU smoke ve Guard `31914774370` geçti; acceptance 20/20, Issue kapalı/Roadmap `Done`dur. Issue #53–#55 birleşik USB milestone'u `07364b79` kaynağından 653/653 readback ve `0b5f3c61…aaba9e` manifestiyle doğrulandı.
- Otuz üçüncü bounded paket tamamlandı: tek canonical serialized DDR5 UDIMM, immutable A2/Channel A/Bank 2 topology, atomik managed triple claim, `EmptyOpen ↔ MemoryModuleSeatedOpen ↔ MemoryModuleRetained`, yalnız 0°↔180° keyed toggle, sol→sağ close/sağ→sol open dual-latch sırası, four-operation delayed replay ve same-instance recovery eklendi. r25 sahnesi dört materyalli DIMM package, matching notch, A2 rail ve iki ayrı latch taşır. Feature `7482fc9`, source/docs `01c2b5a`, USB metadata `17af550`, EditMode 461/461, PlayMode 33/33, Universal macOS 328.268.700 bayt, Apple M4/Metal exact DIMM smoke, üç başarılı Guard ve 668/668 doğrulanmış USB milestone ile kapandı; acceptance 21/21, Issue kapalı/Roadmap `Done`dur.
- Otuz dördüncü bounded paket tamamlandı: tek canonical serialized M.2 2280 NVMe, immutable M-key/2280/captive-screw topology, atomik dört-container claim, guided 18° insertion, exact replay ve same-instance recovery eklendi. Feature `4f14e7b`, source/docs `6e0627e`, EditMode 490/490, PlayMode 35/35, Universal macOS 328.362.356 bayt, exact r26 smoke, Guard `31970813717` ve doğrulanmış 689/689 USB milestone ile Issue #57 kapalı/Done'dur.
- Otuz beşinci bounded paket tamamlandı: tek canonical serialized LGA1700 top-down air cooler, single-use pre-applied TIM, immutable four-point topology, atomik beş-container claim, crossed retain/reverse release ve same-instance recovery eklendi. Feature `e2f10a2`, source/docs `2e848e3`, EditMode 521/521, PlayMode 38/38, Universal macOS 328.534.723 bayt, exact r27 smoke ve Guard `32591206866` + `32591381804` ile Issue #58 kapalı/Done'dur; 717/717 local USB staging korunur.
- Otuz altıncı bounded paket tamamlandı: canonical Northstar A60 ProductId'sini kullanan ayrı serialized assembly GPU, immutable PCIe x16 slot/latch/rear-bracket/fastener topology, atomik altı-container claim, chassis+cooler clearance ve same-instance recovery eklendi. Feature `1b29ad2`, source/docs `a5bbca4`, EditMode 548/548, PlayMode 43/43, Universal macOS 328.781.520 bayt, exact r28 smoke ve Guard `32599710154` + `32600012769` ile Issue #59 kapalı/Done'dur.
- Otuz yedinci bounded paket tamamlandı: tek canonical serialized ATX PS/2 PSU, immutable chassis-owned bay/rear-mount/four-fastener topology, atomik yedi-container claim, iki keyed fan orientation, gerçek authored chassis clearance, exact replay, alternate-order isolation ve same-instance recovery eklendi. Feature `f998d7d`, authored-clearance fix `b6c3ff8`, source/docs `4939a04`, EditMode 577/577, PlayMode 47/47, Universal macOS 328.937.592 bayt, exact r29 smoke ve Guard `32606958882` + `32607437408` + `32607886160` ile kapandı; acceptance 20/20, Issue `CLOSED/COMPLETED`, Roadmap `Done`dur. 775/775 local staging hazır, fiziksel USB readback iddiası yoktur.
- Otuz sekizinci bounded paket tamamlandı: tek canonical serialized ATX24 power cable, typed PSU 18-pin + PSU 10-pin + motherboard 24-pin endpoint'leri, üç stable ordered waypoint, atomik sekiz-container claim, `Loose ↔ Routed` exact replay ve same-instance recovery eklendi. Feature `1fc29f1`, source/docs `52795b6`, USB metadata `f9a5da8`, EditMode 589/589, PlayMode 49/49, Universal macOS 329.082.160 bayt, Apple M1/Metal exact r30 cable smoke, Guard `32613813494` + `32614187494` + `32632615041`, iki tam 801/801 USB readback ve acceptance 20/20 ile Issue #61 kapalı/Done'dur.
- Otuz dokuzuncu bounded paket tamamlandı: [Issue #62](https://github.com/cixanla/PC-Shop-Empire-3D/issues/62) tek canonical EPS12V/CPU 8-pin cable, iki typed/keyed endpoint, üç ordered waypoint, ayrı route identity/container/receipt/revision ve retained PSU + secured motherboard + retained CPU lineage'ında same-instance reversible routing ekledi. Feature `15d83ae`, source/docs `cff75f8`, USB metadata `2db7cf9`, EditMode 610/610, PlayMode 51/51, exact r31 smoke, Guard `32642211422` + `32642638437` + `32672086464` ve iki tam 832/832 fiziksel USB readback ile acceptance 21/21; Issue kapalı/Roadmap `Done`dur. Electrical power-on, completed benchmark ve genel Inventory refactoru kapsam dışıdır.
- Kullanıcının görsel kalite geri bildirimiyle okunaklı yarı gerçekçilik yönü kabul edildi: gerçek oran, PBR yüzey, zemine oturan ışık ve doğal ağırlık; hafif stilize okunabilirlik ve ölçülü performans bütçesi. Mevcut graybox final sanat değildir.
- Yeni oyun için private `cixanla/PC-Shop-Empire-3D` repository oluşturuldu; `main`, Stage A etiketi, Unity kaynakları, yaşayan belgeler, repo guard ve byte-exact legacy snapshot güvenli biçimde push edildi.
- 22 üst seviye epic oluşturuldu ve private `PC Shop Empire 3D — Development Roadmap` Project'ine bağlandı; Phase/Priority/Risk/Status alanları yürütme görünümü olarak tanımlandı.
- Yanlışlıkla oluşturulan ayrı Codex `Game` proje kaydı kullanıcı tarafından kaldırıldı; Unity kaynak klasörü, `.git` ve private GitHub remote'u değişmeden korundu. Çalışma mevcut ana `PC Shop Empire Similator` projesinde sürüyor.

Yapılmadı:

- Guardian runtime, final 3D sanat, tam mağaza ekonomisi veya ticari içerik üretimi başlatılmadı; yalnız bounded exact-cash satış ledger'ı ile saf domain sözleşmeleri ve çalışan graybox/prototip akışları kuruldu.
- Blender, Steamworks SDK, Xcode, ücretli araç veya üçüncü taraf oyun asset'i kurulmadı.
- Eski proje, kayıtlar ve USB'deki legacy klasörler değiştirilmedi; yalnız onaylı yeni `90_BACKUPS/PCShopEmpire3D` hedefi yazıldı.
- Ücretli araç veya lisans satın alınmadı.
- UVCS cloud'a ilk kaynak check-in'i tamamlanmadı; bağlantı uzak uç tarafından sıfırlandı.
- Git LFS henüz eklenmedi; büyük binary asset kabulünden önce kota, lisans ve collaborator etkisiyle ayrı kapıda seçilecek.
- Gerçek Windows x64 bilgisayarda runtime, DirectX/GPU, Steam veya IL2CPP testi henüz yapılmadı.
- macOS çıktısı imzalanmadı/notarize edilmedi ve yayın sürümü değildir.

## Kaynak güvenliği notu

USB 11 Ağustos 2026'da `/Volumes/cixanla` altında yeniden bağlandı. USB'deki kaynak ile önceki aktarımda oluşturulmuş **yazılabilir yerel inceleme kopyası üzerinde hiçbir değişiklik yapmadan, salt-okunur yöntemle** karşılaştırıldı. USB'deki canonical legacy kaynak:

`/Volumes/cixanla/CIXANLA/02_PC_SHOP_EMPIRE_MASAUSTU_1.1.6/KAYNAK_KODU`

Doğrulanmış birebir yerel aynası:

`/Users/cixanla/Documents/Codex/2026-08-02/new-chat/work/transfer_review/CIXANLA/02_PC_SHOP_EMPIRE_MASAUSTU_1.1.6/KAYNAK_KODU`

İki kaynakta da 26 dosya vardır ve 26/26 göreli yol, boyut ve SHA-256 karşılaştırması eşleşmiştir; yalnız okuma yapıldı. Mac için hazırlanmış sonraki çalışma kopyası canonical değildir: ana oyun mantığı eşleşir, ancak `THIRD_PARTY_NOTICES.txt`, `forge.config.js`, `package-lock.json`, `package.json` ve `styles.css` macOS paketleme, lisans envanteri ve font çalışmaları nedeniyle ayrışır. Önceki placeholder Git deposunda gerçek kaynak yoktur; yeni Unity kaynağı artık kendi ayrı yerel Git geçmişine sahiptir.

Legacy Electron güvenlik bulgularının kanıt sınırı da nettir: kaynak/config düzeyinde `contextIsolation: true`, `nodeIntegration: false`, `sandbox: true` ve dış pencere/navigasyon engeli doğrulanmıştır. CSP tamamen “self-only” değildir; `style-src` içinde `'unsafe-inline'`, `img-src` içinde `data:` izni vardır. ASAR bütünlüğü ve fuse sertleştirmesi `forge.config.js` içinde yapılandırılmıştır; paketlenmiş binary'nin etkin fuse durumu ayrıca doğrulanmadıkça runtime gerçeği olarak sunulmaz. Bunlar yeni Unity oyunu için doğrudan güvenlik garantisi değil, legacy referans bulgularıdır.

## En önemli kapsam kararı

Tam oyun büyük olacak; fakat üretime şu küçük ve kaliteli çekirdekle başlanacak:

- Tek garaj ve teslimat önü.
- Birinci şahıs hareket, görünür eller, taşıma ve yönlendirilmiş fizik.
- Sipariş, fiziksel teslimat, kutu açma, depolama, raf, fiyat ve kasa.
- Çoklu müşteri, gerçek sıra kapasitesi ve gelişmiş çok turlu ihtiyaç görüşmesi.
- Baştan sona tek özel PC işi: teklif, parça, fiziksel montaj, kurgusal OS, test, paketleme ve teslim.
- Bounded exact-cash satış ötesindeki tam ekonomi/Dashboard, kalıcı kayıt ve oyuncuya gösterilmeyen Guardian tanı olay zinciri.
- Küçük ama doğrulanmış ürün kataloğu.

Çalışanlar, şubeler, geniş servis, online satış, gelişmiş rekabet ve yüzlerce ürün vertical slice'a yığılmayacak. Önce zincir kusursuz çalışacak, sonra genişleyecek.

## Sonraki kapı

Stage A ve private GitHub güvenlik/devir temeli tamamlandı. Oynanabilir garaj; authoritative order-to-sale stok zinciri, deterministic customer visit, consultation-gated tek-offer `Buy/Leave`, fiziksel checkout station üzerinden exact-cash Economy settlement ve tek anakartın seating + captive-fastener + CPU socket + single-DIMM/dual-latch + M.2/captive-screw + air-cooler/four-point-retention + PCIe x16 GPU/slot-latch/rear-bracket + ATX PS/2 PSU/four-screw-retention + ATX24 split-PSU ve EPS12V/CPU power cable-routing akışlarını birlikte taşır. Issue #62 feature `15d83ae`, source/docs `cff75f8`, USB metadata `2db7cf9`, 610/610 Edit Mode, 51/51 Play Mode, 329.206.153 bayt Universal macOS build, Apple M1/Metal exact r31 smoke ve doğru fiziksel USB üzerinde iki tam 832/832 payload, 826/826 exact Git source, 5/5 evidence readback ile acceptance `21/21`; Guard `32672086464` sonrasında Issue kapalı/Roadmap `Done`dur. PCIe/SATA/fan/front-panel cabling, electrical power-on, tam benchmark, Inventory hardening, Save ve Guardian ayrı kalır.

Gameplay prototipine geçiş ayrı Stage B kapsamıdır. Bu geçiş; Blender, ücretli araç, Steam/Apple ödemesi, üçüncü taraf asset, gerçek Windows IL2CPP release build veya legacy kaynak değişikliği için otomatik yetki vermez.
