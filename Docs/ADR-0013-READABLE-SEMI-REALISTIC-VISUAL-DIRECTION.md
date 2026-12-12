# ADR-0013 — Okunaklı Yarı Gerçekçi Görsel Yön

**Durum:** Kabul edildi; bounded r55 Workbench ve r56 Retail/Checkout production proof'ları geçti, kademeli üretim sürüyor<br>
**Tarih:** 13 Ağustos 2026<br>
**İlgili işler:** GitHub #18, #111, #114, #115 ve gelecekteki bounded look-development alt işleri

## Bağlam

GarageGraybox mekanik doğrulama için bilinçli olarak basit primitive geometri ve düz renkler kullanır. Bu görünüm nihai kalite hedefi değildir ve kullanıcı tarafından fazla sentetik/yapay bulunmuştur. Projenin tek geliştirici, performans, lisans ve kapsam sınırları içinde daha inandırıcı bir dünya kurması; fakat pahalı fotogerçekçilik yarışına veya hazır-asset kolajı görünümüne girmemesi gerekir.

## Karar

Görsel hedef **okunaklı yarı gerçekçilik**tir:

- Mimari, mobilya, kutu, PC parçası, el ve etkileşim nesneleri gerçek dünyaya yakın oran ve kalınlık kullanır.
- URP Lit/PBR malzemelerinde fiziksel olarak inandırıcı albedo, metallic ve roughness ilişkisi korunur. Saf plastik renk blokları yerine yüzey türü, kenar kırılması, normal detayı ve kontrollü mikro kusur okunur.
- Sert 90° model kenarları gerektiğinde küçük bevel/normal desteği alır. Nesneler temas gölgesi, yumuşak yönlü ışık ve ölçülü sıcak-soğuk ayrımıyla zemine oturur.
- Kurgusal etiket, koli bandı, baskı, aşınma ve kullanım izi dünyayı yaşanmış gösterir; gerçek marka veya lisansı belirsiz asset kullanılmaz.
- Siluet, önemli etkileşim alanı ve durum geri bildirimi hafif stilizasyonla okunabilir kalır. Renk tek bilgi kanalı olmaz; ghost, metin, ikon/şekil ve kontrast birlikte kullanılır.
- Hareket ve etkileşimlerde doğal ağırlık, gecikme ve takip hissi hedeflenir; kontrolü bozan kamera sallantısı, serbest rigidbody titremesi veya yapay abartı kullanılmaz.
- Nihai kalite tek adımda uygulanmaz: önce bir referans garaj köşesi, ardından onaylı modüler kit ve hero asset'ler, sonra sahne geneli üretim yapılır.
- Windows x64 + Steam performansı ana kapıdır. Malzeme/ışık kalitesi LOD, instancing, texture bütçesi, ışık/bake stratejisi ve ölçülmüş frame-time ile sınırlandırılır.

## Kalite çubuğu

İlk görsel benchmark aynı karede en az beton/duvar, metal raf, ahşap/lamine tezgâh, karton kutu ve bir teknoloji nesnesi göstermelidir. Her yüzey yalnız renginden değil ışık tepkisi, roughness ve detay ölçeğinden ayırt edilebilmelidir. Ekran görüntüsü graybox'tan belirgin biçimde daha inandırıcı olmalı; gameplay hedefleri ve promptlar hâlâ ilk bakışta seçilmelidir.

## Sonuçlar

- Mevcut GarageGraybox ve prototip eller/kutular final grafik veya animasyon vaadi değildir; işlev ve regresyon kanıtıdır.
- Fotogerçekçilik, tam mağaza sanat dönüşümü, ücretli asset paketi, büyük texture indirmesi ve bütün sahneyi tek seferde yenileme bu kararla onaylanmış sayılmaz.
- İlk uygulama, mevcut Unity/URP araçlarıyla küçük ve geri alınabilir bir look-development benchmark paketi olmalıdır. Kalite ve performans kanıtlanmadan kapsam sahne geneline büyütülmez.
- Provenansı doğrulanmış özgün/modüler içerik, hazır asset miktarından daha önemlidir; R-008, R-017 ve R-020 riskleri bu kalite kapısında ölçülür.

## 27 Ağustos 2026 uygulama addendum'u — Issue #111

Issue #111, bu kararın ilk bounded production proof'udur. Assembly Workbench r55; açık chassis, motherboard, GPU, PSU ve üç cable-route durumunu existing authored material ailesi, iki dar shared matte material ve yeniden odaklanan existing task light ile okunur bir hero composition'a taşır. Technical source `1e2106a822b36f888cb9ad53ee22054ae991cda2`, tree `540992d186ff6e670569ee3cee51807798ffa427`dir.

Base→r55 authored MeshRenderer etkisi `+4`, light/camera etkisi `0/0`dır. Dört yeni renderer yalnız Ignore Raycast presentation geometry'sidir; collider, light, shadow, motion-vector veya gameplay authority taşımaz. Runtime exact budget `493` total renderer, `484` nested-smoke active renderer, `4` light ve `1` camera'dır. Mac ve Windows loose/preview/routed karelerinin kritik merkezinde doygun-beyaz glare `0/64`; clean Windows Intel Iris Xe/D3D11 runtime ve final residue kapıları geçmiştir.

Bu kabul yalnız Assembly Workbench benchmark'ını production baseline yapar. Tam mağaza, açık dünya, karakter, animasyon, VFX, bütün asset ailesi veya final Steam grafik kalitesinin tamamlandığı anlamına gelmez. Sonraki görsel dilimler aynı source provenance, render budget, native Mac/Windows ve görünür screenshot kapılarıyla ayrı ayrı büyütülür. Exact kanıt [Assembly Workbench Hero Readability checkpoint](Evidence/ASSEMBLY-WORKBENCH-HERO-READABILITY-CHECKPOINT-2026-08-27.md) dosyasındadır.

## 27 Ağustos 2026 uygulama addendum'u — Issue #114

Issue #114, okunaklı yarı gerçekçilik kararını customer-facing retail floor ve checkout'a taşır. GarageGraybox r56; customer approach, gerçek authoritative shelf offer/reserved-basket ve gerçek checkout/payment/receipt durumlarını üç karşılaştırılabilir 1280x720 native composition'da görünür kılar. `RetailCheckoutHeroProjection` existing authority state'ini yalnız presentation geometry'ye yansıtır; ikinci retail item, placement, reservation, payment veya receipt authority yaratmaz.

Issue #111 baseline→r56 authored MeshRenderer etkisi `+9`, light/camera etkisi `+1/0`dır. Dokuz renderer Ignore Raycast/no-collider/no-shadow/no-motion-vector'dır; tek fill spot light `0.42 / 4.4 / 110°` ve shadow `off`tur. Runtime exact budget `502` total renderer, `478` smoke-active renderer, `5` light ve `1` camera'dır. Mac/Windows üç-state glare `0`, minimum contrast `1.348`; clean Windows Intel Iris Xe/D3D11 runtime, normal exit ve final residue kapıları geçmiştir.

Bu kabul look-development sunumunu onaylar; NavMesh, collider ve shelf authority borcunu gizlemez. Pre-existing `StarterShelf` ile `AuthoritativeRetailShelfA` fizik hacmi Issue #115'in ayrı architecture/scene kabul kapsamıdır. Tam mağaza, açık dünya, karakter, animasyon, VFX veya final Steam grafik kalitesi tamamlanmış sayılmaz. Exact kanıt [Retail Checkout Hero Readability checkpoint](Evidence/RETAIL-CHECKOUT-HERO-READABILITY-CHECKPOINT-2026-08-27.md) dosyasındadır.

## 31 Ağustos 2026 uygulama addendum'u — Issue #115

Issue #115, r56 sunum proof'unun açık bıraktığı scene-authority borcunu bounded biçimde kapatır. Legacy `StarterShelf` hierarchy kaldırılır; `AuthoritativeRetailShelfA` exact tek physical retail placement/inventory authority olarak `5` child collider, tek `PlacementSurface` ve tek shelf `InventoryPlacementZone` taşır. Presentation projection ikinci authority üretmez; customer approach/browse/checkout/fulfilled-exit, reservation/payment/receipt, stable identity ve input owner değişmez.

r56→r57 authored MeshRenderer etkisi `-16`, light/camera etkisi `0/0`dır. Retail runtime `486/462`, Assembly regression runtime `477/468`; accepted r56/r55 material/light/composition dili korunur. Apple M1/Metal üç retail capture glare `0` ve minimum contrast `1.348` verir; native marker `shelf-authority=single legacy-starter-shelf=absent` ile scene contract'ı bağlar.

Bu addendum Mac teknik kanıtını kaydeder; fiziksel Windows x64 IL2CPP/D3D11 Intel Iris Xe, USB checkpoint/readback ve physical-human HID/endurance kapıları henüz geçilmiş sayılmaz. UTM release donanımının yerine geçmez. Draft PR #118 ve Issue #115 bu yüzden açık/In Progress kalır. Exact kanıt [Retail Shelf Authority Consolidation checkpoint](Evidence/RETAIL-SHELF-AUTHORITY-CONSOLIDATION-CHECKPOINT-2026-08-31.md) dosyasındadır.

## 12 Aralık 2026 · Kasanın içini aydınlatma

Önceki tezgâh düzeni parlamayı sınırlıyor, ancak kartın ön yüzünü gölgede bırakıyordu. Mevcut spotu panoya bağlı bir kolla kasa önüne taşıdık. Oturma konumu ışık hedefi olarak da kullanılır. Dış açı 32°, iç açı 19,84°, menzil 2,8 m ve güç 6. Bu karar önceki 0,4 güç ve 62° dış açı değerlerini yalnız bu armatürde değiştirir. Malzemeler, sahne geneli pozlama ve ışık sayısı korunur. Difüzör yönü ve fiziksel konumu, gerçek montaj işaretlerinin konide olması ve çerçeve engeli otomatik denetlenir. Görüntüdeki fark ve kabul sınırları [Mac ölçümlerinde](Evidence/GARAGE-BENCH-LIGHT-2026-12-12.md) kayıtlıdır.
