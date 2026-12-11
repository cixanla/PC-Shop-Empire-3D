# Bilgisayardan bağımsız devam

## Hedef ve tek kaynak

[Tam Steam 1.0 hedefi](GOAL-OBJECTIVE.md), kullanıcının 11 Aralık 2026'da güncellediği Goal dosyasının tam kopyasıdır. Bu kopya bulut ortamında yerel attachment yoluna erişim gerektirmeden okunabilir. Yeni kullanıcı kararı veya Goal değişirse ana görev bu kopyayı da günceller. Eski Issue numarası veya kısa checkpoint, ürün hedefinin yerine geçmez.

Kanonik çalışma hattı `Game` projesindeki ana görevdir. GitHub deposu `cixanla/PC-Shop-Empire-3D`; mevcut geliştirme dalı `codex/issue149-customer-visit-snapshot` (parent draft PR #148). `main`, mevcut geliştirme dalının tamamını içermez. Bulut görevi işe başlarken uzak dalın SHA'sını doğrulamalı; yalnız varsayılan dalı indirip güncel oyun sanmamalıdır.

## Şu anda kurulmuş olan

- Kaynak, asset, sahne, paket kilidi, proje ayarları ve sürümlenmiş tasarım/kanıt belgeleri Git'te bulunur. Gönderilmiş commit'ler bilgisayardan bağımsız erişilebilir. Commit edilmemiş dosyalar, dışarıdaki build/kanıt arşivleri ve ham sohbet geçmişi bunun kapsamına kendiliğinden girmez.
- `Portable Domain Tests` iş akışı, pull request değişiminde ve `main` push'unda GitHub'ın Ubuntu ve Windows işçilerinde çalışır. On bir Unity-bağımsız assembly gerçek kaynaklarıyla ayrı ayrı derlenir; mevcut 39 test/destek dosyasındaki en az 544 testin tamamı geçmelidir. Unity yerine sahte sınıflar oluşturulmaz. Her işçi PR'ın exact head commit'ini kullanır. Issue #147 teknik source `2239b73` iki platformda 525/525 ve 182/182 kaynak SHA eşliğiyle doğrulandı. [Tam kanıt](Evidence/INVENTORY-SNAPSHOT-2026-12-11.md).
- Koşu beş dakikayla; CI işi sekiz dakikayla sınırlıdır. Yeni koşu eski aynı-dal CI işini iptal eder. Kaynak SHA dökümü ve TRX çıktısı 30 gün CI artifact olarak saklanır. Kalıcı kabul kanıtı ayrıca sürümlenmiş belge ve yerel arşivde tutulmalıdır.
- `Repository Guard` kaynak/legacy bütünlüğünü ayrıca denetler. Her iki kontrol de Mac kapandıktan sonra sunucuda tamamlanabilir.

Bu kontroller otomatik kod yazan bir ajan değildir. Unity PlayMode, sahne, fizik, gerçek grafik, Windows IL2CPP/D3D11 ve insan girdisi kapılarının yerine geçmez.

## Bulut ajanı sınırı ve devam sözleşmesi

11 Aralık incelemesinde hesapta çalıştırılabilir `Default environment` görüldü; bağlı repo listesi boştu. Bu yerel oturumun erişilebilir görev oluşturma aracı yalnız yerel proje/worktree hedefi sundu; CLI'da `cloud` alt komutu yoktu. Bu nedenle aktif bir bulut kodlama görevi, otomatik bağlantı-kopma devri veya kesintisiz 24/7 çalışma kurulmuş gibi raporlanmaz.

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
