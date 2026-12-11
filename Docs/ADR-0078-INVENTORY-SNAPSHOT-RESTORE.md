# ADR-0078 — Stok ve terminal geçmişin kayıt/yüklemesi

Tarih: 11 Aralık 2026<br>
Durum: Issue #147; Inventory bölümü uygulandı, tam oturum entegrasyonu henüz yoktur.

## Sınır ve biçim

`InventoryAuthority.CaptureSnapshot` ve `RestoreSnapshot`, aynı domain assembly içinde açık v1 binary kayıt kullanır. `InventorySnapshot` byte dizisinin kopyasını sahiplenir; dışarıya da kopya verir. Reflection, Unity nesnesi, statik owner registry veya oyun komutlarını yeniden oynatma yoktur. `PSE.Save` Core bağımlılığıyla kalır; Inventory, dosya deposuna bağımlı olmaz. İki katmanın birleşmesi entegrasyon testinde gerçek dosya üzerinden doğrulanır.

Little-endian şema int32, revision int64, muhasebe owner gereksinimi int32 (yalnız 0/1); ardından container, canlı item, batch, batch position, reservation, managed transfer container, managed reservation set, allocation, kit ve consumption koleksiyonları gelir. Kimlikler int32 uzunluklu ASCII, en fazla 128 karakterdir. Bölüm en fazla 4 MiB; koleksiyon en fazla 50.000 kayıt taşır. İç sayılar kalan byte ve üst sınırla denetlenir. Tamamlanmamış/trailing veri, bilinmeyen sürüm ve normalleştirilmesi gereken kayıt kabul edilmez.

Dış koleksiyonlar ordinal stable-ID sırasındadır. Allocation request, custody transfer ve consumed-line sıraları korunur. Para, para birimiyle birlikte int64 minor units olarak kaydedilir. Restore sonrası yeniden capture aynı byte dizisini üretmelidir; canonical olmayan sıralama veya kayıplı normalization sessizce düzeltilmez.

## Canlı ve tarihsel grafik

Canlı stok, konum, miktar, condition, frozen cost, state flag ve reservation release policy korunur. Tüketilmiş item/reservation kayıtları canlı stoka eklenmez; terminal makbuzdaki frozen satırlarda ve yeniden kimlik kullanımını engelleyen tarihçe indekslerinde kalır.

Restore ayrı bir Inventory candidate oluşturur. Her managed container için tek yeni transfer capability, her claim için tek managed reservation access, her order için tek allocation üretilir. Pickup ile placement aynı işlem kimliğini taşıyan **ayrı** makbuz nesneleridir. Handoff aynı placement ve yeni canonical assembly access'e; consumption aynı allocation ve kit kaydına bağlanır. Tarihsel indeksler korunur; yalnız tüketilmemiş kayıtlar aktif tezgâh ve kit indekslerine girer. Böylece eski kapalı iş ile yeni canlı iş aynı tezgâhı kullanabilir.

Kaynak Inventory ve onun capability/makbuz nesneleri candidate'a taşınmaz. Eski oturum yetkisi yeni oturumda reddedilir. Restore yalnız exact parse, katalog/alan kontrolü, bütün Inventory invariant'ları ve canonical recapture eşliği sonrasında başarılıdır. Hata, yaşayan oturuma hiçbir değişiklik uygulamaz. Candidate oluşturma, aktif oyun oturumunu değiştirme yetkisi vermez.

## İncelemede kapatılan açıklar

Frozen tüketilmiş item'lar canlı item sözlüğünde bulunmadığı için katalog tracking policy, condition ve state flag ayrıca doğrulanır. Frozen reservation'ın enum değeri kadar allocation request sözleşmesi de kontrol edilir: managed serialized reservation burada `Releasable` olmalıdır. Enum açısından geçerli `ConsumeOnly`, geçmişte üretilemeyecek bir managed kayıt olarak reddedilir.

Inventory başına muhasebe owner bağı artık `IInventorySettlementOwner` ile hedef Inventory referansını da doğrular. Kaynak oturumun gerçek `CheckoutSettlementAuthority` nesnesi restore edilmiş Inventory'ye bağlanamaz. Yeni owner'ın checkout Inventory'si candidate'ın kendisi olmalıdır. Snapshot yalnız owner gereksinimi flag'ini taşır; ledger işlemlerini taşımaz. `RequiresSettlementOwnerRebind` bayrağının kapanması **ledger geçmişinin yüklendiği** anlamına gelmez; tam session restore tüm Economy geçmişini ve çapraz domain bağlarını ayrıca doğrulamalıdır.

## Sonraki entegrasyon ve kabul sınırı

Orders/BuildKit/Assembly ve üst katmanlar, restore-only internal resolver'lardan candidate'ın canonical allocation/access/pickup/placement/handoff nesnelerini almalıdır; normal intake, claim veya payment komutlarıyla yeniden oluşturamazlar. Whole-session katmanı Inventory, Orders, Retail, Assembly, Quality, Fulfillment, Economy, Actors, zaman/RNG ve dünya durumunu tek candidate içinde doğruladıktan sonra aktif session'ı değiştirecektir.

Bu bölüm yalnız kullanılan product kimliği/tracking policy'yi doğrular. Tam catalog/build içerik fingerprint üretimi, domain migration/journal, recovery UI, Steam Cloud ve oyuncuya açık save/load sonraki katmanlardır. Kullanıcıya “oyun kaydedildi/yüklendi” sonucu henüz verilmez. Fiziksel Windows Unity/IL2CPP, insan oynanışı ve USB kapıları açıktır; portable Windows testi bunların yerine geçmez.
