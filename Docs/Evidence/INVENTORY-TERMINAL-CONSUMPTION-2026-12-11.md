# Issue #143 — Inventory terminal tüketim temeli

Tarih: 11 Aralık 2026<br>
Durum: Inventory dilimi uygulandı; ürün tahsilatı henüz bağlı değil.

## Kaynak ve sınır

- Ana dal: `codex/issue143-custom-pc-settlement`; taban `cf09d12600f3e373b7209d33667708c48d208112`.
- Tek yazma/entegrasyon hattı Mac `Game`. Yardımcı denetim salt okunur çalıştı ve tamamlandıktan sonra kapatıldı.
- Bu dilim `InventoryAuthority.WorkOrderConsumption.cs`, mevcut Inventory canlı/tarihsel doğrulama ayrımı ve bağımsız Inventory testleriyle sınırlıdır. Yeni API henüz Orders, Assembly, Quality, Fulfillment, Economy veya oyuncu etkileşiminden çağrılmaz.
- Ledger tahsilatı, teklif/işemri/Assembly terminal tarihçe entegrasyonu, ödeme özeti ve oyun save/load tamamlanmış değildir. Issue #143 açık ve `In Progress` kalır. Yeni API'yi yalnız Inventory kapanışıyla oyuncu yoluna bağlamak doğru değildir: mevcut üst katmanlar hâlâ canlı stok bekler.

## Davranış

`PrepareWorkOrderConsumption` tam, sahipliği doğrulanmış managed allocation ve her satırın AssemblyWorkbench custody zincirinden yan etkisiz plan üretir. `CommitPreparedWorkOrderConsumption`, planın revision'ını ve bütün satır bağlarını ilk mutation'dan önce yeniden doğrular. Başarı tam seti bir revision ile tüketir; aynı operation/allocation için yeniden prepare edilen exact replay aynı makbuzu döndürür. Eski non-replay planı stale olarak reddedilir.

Makbuz, item maliyeti/condition/state, reservation alanları, allocation kimliği/revision'ı, pickup/placement/handoff ve transfer listesi üyeliğini/değerlerini dondurur. Tarihçe güncel boş stok sorgusundan türetilmez. Tüketilen item/reservation kimlikleri ayrı indekslerde kalır ve yeniden intake/reservation ile yaratılamaz. Genel managed-claim tüketim engeli korunur.

Tarihsel allocation/kit indeksleri korunurken aktif tezgâh ve kit bağlantıları bırakılır. Sonraki iş aynı kapları kullanabilir. Kapanmış kayıt canlı pickup/transfer yetkisi vermez. Eski kaynak/eller kabının sonradan yönetilen kap olması, dondurulmuş custody geçmişini geçersiz yapmaz.

## Doğrulama

- Portable son kabul koşusu: **456/456 passed, failed/skipped 0**, on ayrı domain assembly, 34 açıkça listelenmiş test dosyası. `InventoryWorkOrderConsumptionTests` içinde **20** yeni senaryo keşfedildi.
- Unity tam EditMode: **842/842 passed, failed/skipped/inconclusive 0**; yeni 20 senaryo ayrı sayıldı. XML duration `172.9212965` saniye, process elapsed `199.06` saniye, exit `0`.
- Son portable kaynak makbuzu **167/167**, Unity öncesi kaynak manifesti **1111/1111** SHA-256 geri okumada eşleşti; ProBuilder kullanıcı ayarı kaynak manifestinden bilinçli dışlandı ve ayrıca hash ile korundu. Repository Guard ve `git diff --check` geçti.
- Bu dilim için PlayMode, yeni native build/smoke veya fiziksel Windows testi iddia edilmez. Önceki `526a722...` native kabulü kendi kaynak sürümüne aittir. Yeni kod henüz gameplay caller içermediğinden bu dilimin kapısı domain testleri ve tam EditMode'dur; ödeme entegrasyonunda PlayMode/native kapıları tekrar gerekir.

20 senaryo: 1/10 satırlı tam kapanış; eksik custody/genel tüketim reddi; stale/foreign/null/overflow; kimliklerin tekil ve toplu intake/reservation ile yeniden kullanımı; sonraki işin aynı tezgâh/kit kullanımı; item/reservation/pickup/handoff/transfer/list append/null transfer/null registration/allocation revision/allocation workbench bozulması; revision değişmeden hazırlanmış planın değiştirilmesi; çapraz satır ile sahte plan; kaynak veya eller kabının sonradan yetkilendirilmesi.

On satırlı bağımsız Inventory fixture'ı genel tam-set davranışını sınar; yedi component + üç typed cable ürün BOM kabulünün yerini almaz. Gerçek sipariş/kalite/teslim zincirindeki on satır ve bütün upstream invariant'lar tahsilat entegrasyonunda ayrıca doğrulanacaktır.

## Tanı sırasında görülen ve kapatılan sorunlar

İlk portable deneme test kodunun private `PrepareReservationConsumption` metodunu çağırması nedeniyle derlenmedi. Test, gerçek public `ConsumeReservations` reddini sınayacak şekilde düzeltildi. Sonraki ilk koşu 449/449 geçti.

Salt-okunur yardımcı denetimin üç bulgusu kod ve regresyon testleriyle kapatıldı:

1. Aynı allocation içindeki başka satırın custody kaydıyla hazırlanmış sahte tüketim satırı preflight'ta reddedilir; hiçbir item/rezervasyon silinmez.
2. Transfer listesine null/ek kayıt veya null registration bozulması exception yerine history/invariant/replay reddi üretir.
3. Kaynak/eller kabının sonradan alınan yetkisi geçmiş işlemin canlılık şartı olarak kullanılmaz; terminal proof tam dondurulmuş evidence ile doğrulanır.

## Kalıcı ham kanıt

`/Users/cixanla/Developer/PCShopEmpire3D/TestResults/issue143-inventory-x92tcfpb`

Klasör source manifesti, portable kaynak makbuzları/TRX, Unity komutu/log/XML/process sonucu ve son Git/source readback kaydını içerir. İlk derlenmeyen koşunun TRX çıktısı yoktur; test başarısı sayılmaz. Git'teki bu belge ham arşivin veya bulut artifact'lerinin kendisi değildir.

ProBuilder kullanıcı ayarı SHA-256 `20e33f89c50cf395e10b9ec90ba16b027561a87de80917ae86baaa92fcea001b`; `ProjectSettings/ProjectSettings.asset` SHA-256 `b1b99a75273d4a1c7737da9cb5ab4fa8e0fc5a414b367c3506078584aeca0244` korunacak kontrollerdir. USB'ye yazılmadı. Fiziksel Windows erişimi varsayılmadı; GitHub Windows işçisi Unity/Windows donanım kabulü değildir.
