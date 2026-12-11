# Sürümlü snapshot ve atomik dosya deposu — 11 Aralık 2026

Issue #145 / draft PR #146; teknik kaynak `72ba9cf11a5adc9ef2663045ce554973c76081b9`, branch `codex/issue145-save-snapshot-store`, parent `8453e1e3646c405901301ca12cf7d179450f038f` / PR #144.

## Uygulanan davranış

`PSE.Save` Core'a bağlı, Unity-bağımsız bounded binary envelope ve yerel dosya deposudur. Sürümlü schema/section, exact build/catalog fingerprint, slot/snapshot GUID, int64 sıra ve bütün header/payload checksum'ı korunur. Yeni snapshot temp dosyasına yazılır, flush/close ve exact readback geçer; ilk yazma non-overwrite move, sonraki yazma önceki sağlam dosyayı koruyan atomik replace kullanır. Slot lease ve exact revision/hash token'ı eski/çakışan yazıcıyı reddeder.

Okuma yalnız eksik/bozuk active için önceki doğrulanmış dosyayı recovery makbuzuyla döndürür; hiçbir dosyayı yükseltmez. Unknown/future schema, içerik/section/slot uyumsuzluğu veya erişim hatasında sessiz rollback/overwrite yoktur. Yayınlama sonrası belirsizlik `Unknown` sonucudur, başarılı yayınlama sonrası cleanup hatası kayıt kaybı gibi gösterilmez. [Ayrıntılı sözleşme](../ADR-0077-VERSIONED-SNAPSHOT-ATOMIC-STORE.md).

## Koşular ve inceleme

Ham sonuç: `/Users/cixanla/Developer/PCShopEmpire3D/TestResults/issue145-save-vo6ihi4f`.

- İlk portable **503/503**; ilk Unity hedefli **47/47**, exit 0; ilk tam EditMode **909/909**, failed/skipped/inconclusive 0, exit 0, XML 144.0064195 saniye, süreç 153.800802375 saniye.
- Salt-okunur yardımcı incelemesi P2 buldu: dosya uzunluğunun iki ayrı gözleminden allocation yapılması, dış büyümede sınırı aşabilirdi. Uzunluk bir kez alınır; deterministic growing-stream ve short-read regresyonları eklendi. Başka somut P0/P1/P2 raporlanmadı.
- Düzeltme sonrası hedefli Unity **49/49**, failed/skipped/inconclusive 0, exit 0; 13.309098291 saniye süreç. Canonical 269 baytlık fixture bağımsız Python hesaplamasıyla `d0337c66d65061b89bba527b6d837b880f3686b61df36d0601be21c110291e8a` hash'ini verir; 9007199254740993 sıra değeri korunur.
- Yeni metadata dosyalarında whitespace guard düzeltmesi için ara `accepted-edit` koşusu **28.932538167 saniyede kontrollü SIGTERM / exit -15** ile durduruldu. Başarı sayılmaz, log ve gerekçe saklandı. Güncel kaynak `final-edit` ayrı taze çıktı kullanır.
- Son teknik source `final-edit`: **911/911**, failed/skipped/inconclusive **0**, exit **0**, XML **226.4794065 saniye**, süreç **236.760224167 saniye**. Öncekinden uzun sürdüğü için native process sample alındı; örnekleme kapanış/Burst unload aşamasını yakaladı. Koşu kendi sınırı içinde tamamlandı. Bu örnek tüm süre farkının kök nedenini kanıtlamaz.
- [Portable Domain Tests 48833096351](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48833096351): Linux ve Windows ayrı ayrı **505/505**, fail/skip **0**. İki makbuz da exact teknik source `72ba9cf...`, temiz checkout ve **179/179 SHA-256** eşliği verdi. [Repository Guard 48833096344](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48833096344) geçti.
- Son yerel envanter **1147/1147**; değişme/eklenme/silinme **0**. Bitmiş koşuların iki sahipsiz compiler süreci exact kimlik/komut kontrolüyle kapatıldı; aktif Unity/player bırakılmadı.

## Mühürlü kanıt

Ham dizin **44/44** dosya, **5005907 bayt**, SHA-256 readback mismatch **0**. `MANIFEST.sha256`: `994d591c3d459a7334ef4740c6e3562694d5b123ff9b5e7084733e5596125815`. `READBACK.json` source commit ve manifest hash'ini taşır. İlk koşular, kontrollü durdurma ve bağımsız inceleme kaydı korunmuştur; yeni belge/CI çıktıları mühürlü dizini değiştiremez.

## Kaynak ve sınırlar

Git teknik source karşılaştırmasında **1143** dosya byte eşleşti; tek sürümlü disk farkı korunmuş kullanıcı ProBuilder ayarıdır (`20e33f89c50cf395e10b9ec90ba16b027561a87de80917ae86baaa92fcea001b`). Oyuncu `ProjectSettings.asset` hash'i `b1b99a75273d4a1c7737da9cb5ab4fa8e0fc5a414b367c3506078584aeca0244` değişmedi. Üç `.DS_Store` sürümlenmez.

Bu dilim **oyun oturumu restore'u değildir**. Payload içi domain semantiği, canlı/terminal owner graph, katalog fingerprint üretimi, snapshot journal/migration, save UI ve Steam Cloud ayrı yapılacaktır. Hash/caller contract kontrolü tam gameplay invariant kontrolü gibi sunulmaz. Uyumsuz/bozuk kayıt aktif oyunu değiştiremez; bu katmanın aktif oturuma erişimi yoktur.

Yeni modülün gameplay consumer'ı ve sahne/input değişikliği yoktur. Önceki 198/198 PlayMode ve native tahsilat kabulü **9fa263a** source'una aittir; yeni save dosya akışının oyuncu testi sayılmaz. Fiziksel Windows Unity/IL2CPP, güç kesintisinde directory durability, insan kabulü ve USB bağlantısı açık sınırlar olarak kalır. Linux/Windows .NET testleri yerel Mac kapalıyken sunucuda çalışabilir; özerk bulut kodlama devri kurulmuş değildir.
