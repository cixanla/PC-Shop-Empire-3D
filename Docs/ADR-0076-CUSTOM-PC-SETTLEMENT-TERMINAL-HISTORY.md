# ADR-0076 — Özel PC tahsilatı ve tarihçeyi koruyan stok kapanışı

Tarih: 11 Aralık 2026<br>
Durum: Inventory terminal tüketim temeli uygulandı; üst katman kapanışı ve tahsilat entegrasyonu sürüyor. Ödeme veya kayıt/yükleme tamamlandı kanıtı değildir.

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
