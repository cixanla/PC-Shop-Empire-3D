# ADR-0076 — Özel PC tahsilatı ve tarihçeyi koruyan stok kapanışı

Tarih: 11 Aralık 2026<br>
Durum: Inventory/Assembly terminal kapanışı, üst katman geçmişi, ortak ledger ve oyuncu tahsilatı uygulandı; Mac EditMode 862/862, beş grupta PlayMode 198/198, universal build/native ve Linux/Windows portable 456/456 geçti. Save/load ve fiziksel Windows/insan/USB kabulü açık.

## Sorun

Müşteri teslim kaydı artık aynı mühürlü paketin dispatch üzerinden teslim edildiğini kanıtlıyor. Fakat on parça hâlâ özel PC claim'inin canlı stok/rezervasyon setindedir. Yalnız kasaya para eklemek, müşteriye teslim edilen ürünün hâlâ işletme stoğu olarak görünmesine yol açar. Parçaları mevcut generic tüketim yoluyla silmek de teklif, işemri, kit ve montaj geçmişinin canlı kayıt şartlarını bozar.

## Karar

Tahsilat, mevcut `CheckoutSettlementAuthority` üzerinden yürütülecek. Ayrı kasa bakiyesi veya ikinci ledger oluşturulmayacak. Tutar kabul edilmiş immutable tekliften, maliyet aynı teklifin dondurulmuş satırlarından alınacak. Güncel katalog fiyatına dönülmeyecek. İlk dilim mevcut exact-cash sözleşmesini kullanacak; para üstü/kart/borç kapsamı ayrıca modellenmeden desteklenmiş sayılmayacak.

Inventory, yalnız ilgili authority'lerin ulaşabildiği capability ile terminal tüketim planı ve makbuzu üretecek. Generic managed-claim tüketim engeli korunacak. Makbuz exact allocation'a, on benzersiz item/rezervasyon satırına, dondurulmuş item/reservation değerlerine, placement/handoff/transfer geçmişine ve uygulanmış revision'a bağlanacak. Mutable kit registration referansı tek başına yeterli olmayacak. Üç kablonun kimliği yalnız ortak `PowerCable` türüne indirgenmeyecek.

Tüketim sonrası item ve rezervasyon kimlikleri tombstone indekslerinde bu tek makbuza bağlı kalacak. Aynı kimliklerin intake/re-reservation ile yeniden yaratılması reddedilecek. Genel canlı item sorgusu tüketilmiş parçayı döndürmeyecek. Tarihçe çözümlemesi yalnız sahipliği ve bütünlüğü doğrulanmış terminal makbuz üzerinden yapılacak.

Canlı işlem yetkisi ile tarihsel sahiplik ayrılacak. Yeni pickup/placement/assembly/power/package komutları canlılık şartını koruyacak; invariant ve exact-replay doğrulaması gerektiğinde tam terminal kanıtı değerlendirecek. “Terminal ise geçerli” veya “item yoksa tüketilmiş” kısayolu olmayacak. Tezgâh ve kit konteyneri aktif kullanım indeksleri tarihsel indekslerden ayrılacak; eski iş kaydı korunurken yeni işin tezgâhı kullanabilmesi mümkün olacak.

Assembly için ayrı terminal kapanış kanıtı gereklidir. Mevcut montaj makbuzu revision'ları, power/quality/package kaynak bağları yeniden numaralanmayacak. Kapanış ayrı bir yaşam döngüsü kaydı olacak; teslim öncesi montaj ve kalite kanıtı terminal makbuzla birlikte doğrulanabilecek.

## İşlem bütünlüğü

Koordinatör exact teslim/teklif/müşteri kimliği, bütün authority sahiplikleri, tender/currency, zaman, overflow ve operation-id tekrarlarını ilk değişiklikten önce doğrulayacak. Inventory, Assembly ve ledger planlarının revision'ları ilk mutation'dan hemen önce yeniden kontrol edilecek. Commit aralığında callback, event handler, await veya dış servis olmayacak. Beklenen bir ret para/stock/history üzerinde kısmi değişiklik bırakamayacak.

Ledger aynı dört hesabı kullanacak: Cash, SalesRevenue, CostOfGoodsSold ve InventoryAsset. Perakende ve özel PC settlement'ları transaction kimliği uzayını paylaşacak; bir transaction tam olarak bir settlement'a ait olacak. Revision/count invariant'ları iki türün toplamına göre güncellenecek.

Aynı operation ve değişmemiş payload özgün makbuzu döndürecek. Aynı teslimi farklı operation ile ikinci kez tahsil etme reddedilecek. Replay, bozulmuş geçmişi başarıya çevirmeyecek.

## Önce yazılacak davranış testleri

- Başarılı tek tahsilat: teklif tutarı ve maliyet snapshot'ı, on item/rezervasyon tüketimi, dört dengeli ledger satırı ve bütün upstream invariant'lar birlikte doğru kalır.
- Kabul sonrası katalog değişse de tahsilat değişmez. Teklif, işemri ve ödeme exact replay'i stok/parayı yeniden üretmez.
- Yanlış/foreign müşteri, eksik teslim, farklı operation payload'ı, stale revision, eksik/fazla/tekrarlı BOM veya overflow hiçbir authority'yi kısmen değiştirmez.
- Perakende/özel-PC transaction kimlikleri çakışamaz. Generic managed consumption kapalı kalır; tüketilmiş kimlik tekrar intake edilemez.
- Terminal geçmişte bir satır/reference/custody/revision değiştirilirse invariant ve replay reddedilir. Yeni montaj/güç/paketleme işlemleri kapalı iş üzerinde ilerlemez.
- Eski işin tarihçesi korunurken aynı tezgâhta sonraki iş başlatılabilir; kapasite/claim sahipliği birbirine karışmaz.

## Kayıt/yükleme bağımlılığı

Mevcut input-binding preference kaydı oyun kaydı değildir. Oyun için sürümlü snapshot, atomic file store ve doğrulanmış restore akışı ayrıca uygulanacak. Canlı ve terminal kayıtlar, ledger, simülasyon zamanı/RNG, operation dedup ve dünyadaki projection/pose durumları kapsama alınacak.

`ReferenceEquals` sahipliğinin kullanıldığı graph iki geçişte yeniden kurulacak: önce canonical kimlik/nesneler, sonra aralarındaki bağlar. Restore geçici bir oturumda bütün invariant'ları geçmeden aktif oyunun yerini almayacak. Eski kaydı güncel fiyatlardan veya tüketilmiş stok üzerinde normal komutları yeniden oynatarak yeniden oluşturma kullanılmayacak.

Ödeme öncesi/sonrası round-trip; çift ödeme/çift stok oluşmaması; eksik referans, bozuk schema ve yarım dosya yazımında aktif oturumun korunması zorunlu kabul senaryolarıdır. Bu ADR, uygulanmamış save/load için başarı iddiası taşımaz.

## İncelenen kaynaklar

- `InventoryAuthority.WorkOrderAllocation.cs`: allocation sahipliği ve aktif tezgâh indeksi.
- `InventoryAuthority.WorkOrderBuildKit.cs`: canlı item/reservation şartı, placement/handoff/transfer zinciri.
- `InventoryAuthority.cs`: managed reservation erişimi, generic consumption engeli, intake ve invariant'lar.
- `CustomPcQuoteAuthority`, `CustomPcWorkOrderAuthority`, `CustomPcBuildKitAuthority`: canlılık/tarihsel replay ayrımı.
- `AssemblyBuildAuthority`: kurulu parçaların canlı Inventory bağımlılığı.
- `CheckoutSettlementAuthority`: mevcut tek ledger koordinatörü ve dört hesaplı ödeme modeli.

İki sınırlı salt-okunur yardımcı denetimin bulguları ana görevde değerlendirildi. Yardımcılar dosya değiştirmedi ve tamamlandıktan sonra kapatıldı.

## Uygulama ayrıntısı — 11 Aralık 2026

Inventory, yaşam süresi boyunca tek Economy owner bağlar; aynı checkout ile tekrar Create aynı authority'yi döndürür, başka checkout ile aynı stock aggregate üzerinde ikinci ledger reddedilir. Her iki satış türü tek transaction kimliği ve posting sırası kullanır. Transaction applied revision sıra konumuyla, custom-PC expected revision da aynı transaction ile eşleşir. Perakende ve özel PC replay/write yollarının ikisi de ortak geçmişi önceden doğrular.

Assembly mekanik snapshot'ının 56 ve elektrik snapshot'ının 26 alanı kapanış kanıtıyla karşılaştırılır. Invariant item çözümlemesi yalnız exact terminal consumption receipt kullanır; canlı sorgular kapalı kalır. Teklif maliyeti frozen Inventory satırıyla karşılaştırılır; BuildKit pickup exact replay'i tarihsel yetkiyle, yeni pickup canlı yetkiyle kontrol edilir.

Oyuncu teslim noktasında ödeme tutarını inceleyip yeni bir input edge ile onaylar. Review, teslim referansını, Inventory/Economy revision'larını ve ödeme zamanını dondurur. Ödeme zamanı simülasyon/iş-emri zamanlarının monoton alt sınırını kullanır; teslim makbuzunda henüz ayrı teslim timestamp'ı yoktur, dolayısıyla deliveredAt sonrası zaman kanıtı iddia edilmez. [Taze kanıt](Evidence/CUSTOM-PC-CASH-SETTLEMENT-2026-12-11.md).

Quality, her satırda bütün owner/quote/allocation zincirini tekrar çözmek yerine tam kanonik seti bir kez doğrular; sonra on satırı validation electrical/budget lineage'ıyla eşler. Canlı teklif satırları tam-set ownership ön kontrolünden sonra doğrudan live item/reservation sorgularını kullanır. Terminal satırların frozen receipt doğrulaması korunur; kalıcı/şüpheli cache veya “eksikse tüketilmiştir” varsayımı yoktur.

Economy artık doğrudan Core/Inventory/Retail yanında Orders/Assembly/Quality/Fulfillment sözleşmelerini tüketir; commit koordinatörü için bu aşağı-yönlü bağlar asmdef'te açıktır. Bu modüller Economy'ye geri bağlanmaz; Unity/Presentation bağımlılığı yoktur. Eski Economy→Orders yasağını içeren sınır testi yeni DAG sözleşmesine güncellendi; engine ve presentation yasağı korunur.
