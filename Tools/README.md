# Tools

Bu UVCS kontrollü klasör proje dışı, tekrar üretilebilir yardımcı araçların kaynakları içindir. Üçüncü taraf binary veya gizli anahtar burada tutulmaz.

## Taşınabilir oyun mantığı testleri

Python 3 ve .NET 10 SDK bulunan Mac/Linux/Windows veya bulut işçisinde:

```bash
python3 Tools/run-portable-domain-tests.py
```

Araç Unity checkout'u dışında benzersiz sonuç dizini oluşturur; on bir `noEngineReferences` assembly'yi asmdef referans sınırlarını koruyarak derler. `portable-domain-tests.json` içindeki 39 test/destek dosyası en az 544 test üretmelidir; sıfır/eksik/atlanan/başarısız test veya koşu sırasında kaynak değişikliği başarı sayılmaz. TRX ve kaynak SHA makbuzu sonuç dizininde bulunur. Test kümesine ekleme/çıkarma açık manifest değişikliğidir; Unity bağımlılığı eklenen bir fixture sessizce atlanmaz.

Beş dakikalık süre sınırında yalnız kendi başlattığı süreç ağacını kapatır; derleyici sunucuları devre dışıdır. `--output` ile yeni ve checkout dışındaki bir dizin belirtilebilir. Unity Editor, PlayMode, native grafik veya Windows ürün kabulü yerine geçmez. Ayrıntı: [bulutta devam sözleşmesi](../Docs/CLOUD-CONTINUITY.md).

## Mac uygulamasında garaj satışı ve yeniden açılış

Bu isteğe bağlı kontrol, Mac üzerinde oyunu ön planda açar ve pencereye gerçek işletim sistemi girişleri gönderir. İnsan oynanışı kabulü ayrıca yapılır. macOS, Swift derleyicisi, Python 3 ve Pillow gerekir. Ekran kaydı ve erişilebilirlik izinlerinin kullanılabildiği, 2× Retina ölçeğinde 1280 × 720 oyun penceresiyle çalışır. Test sürerken klavye ve fareyi başka bir uygulamaya yönlendirmeyin. Odak kaybı veya farklı pencere ölçeği denemeyi keser.

```bash
python3 Tools/check-garage-sale-macos.py
```

Varsayılan uygulama `../Builds/Local/macOS/PC Shop Empire 3D.app`. Paket kontrolü için `--app "/tam/yol/PC Shop Empire 3D.app"` kullanılabilir. Yalnız geçici kayıt desteğini içeren yerel Mono geliştirme sürümleri hedeflenir. Her deneme boş ve benzersiz bir test yuvasında başlar. Uygulama normal girişle açılır. Oyun içi otomatik satış veya konum atlama komutu kullanılmaz.

Araç ilk oynanış karesini bekler. W ve fareyi birlikte kullanarak mal kabule yürür, koliyi alıp açar, ürünü rafa koyar, fiyat yayınlar, müşteriyle konuşur ve kasada ödeme alır. Esc ve F5'ten sonra kayıt başlığı, dosya özeti ve on iki bölüm kontrol edilir. Araç yalnız kendi açtığı uygulamayı kapatır. Aynı kayıt yeni süreçte okunur. Başarı için yüklenmiş garaj durumu ve aynı dosya özeti gerekir.

Çıktılar `../TestResults/garage-window-*` altındaki yeni bir dizine gider. Kaydedilen PNG dosyaları yalnız oyun penceresini içerir. İşlem bilgileri, iki açılışın günlükleri ve başarıda `result.json` aynı dizinde bulunur. Bu rota gecikmeye ve fare hassasiyetine duyarlıdır. Başarısızlıkta son ekranı ve günlükleri inceleyin. Otomatik girişin hedefi kaçırması tek başına oyun hatası kanıtı sağlamaz.

`--workbench` seçeneği, aynı satışı üçüncü bir uygulama işleminde açar. Oyuncu kutuların etrafından tezgâha yürür. Araç pencere görüntüsünden anakartı ve yuvayı bulur. Kartı takar, vidayı sıkar, sökmeyi dener, vidayı gevşetir ve kartı söker. Bu sırada kayıt alınmaz. İlk satış dosyasının özeti son işlemden sonra da aynı kalmalıdır.

`python3 Tools/check-garage-sale-macos.py --resume-mount` ilk satışı yapar ve aynı tezgâh rotasını iki ek açılışla sınar. Üçüncü açılışta gevşek, dördüncüde sıkılı anakartı Esc ve F5 ile kaydeder. Beşinci açılışta E ile sökme engelini, sol tıkla gevşetmeyi ve aynı kartı ele almayı denetler. Dosya sırası, montaj geçmişi başlığı, önceki dosyanın SHA-256 değeri, açılış durumu ve eylem metinleri denetlenir. Beş işlem de test için ayrılmış tek bir geçici yuvayı kullanır. Bu rota otomatik Mac giriş kanıtıdır.

`python3 Tools/check-garage-sale-macos.py --resume-processor` aynı akışı yedi uygulama açılışına genişletir. Sıkılı kartı sökmeden işlemciyi oturtur. Açık mandalla kaydedip yeniden açar. Kolu kapatır ve tekrar kaydeder. Son açılışta kilitli işlemciyi doğrudan alamadığını, mandalı açınca aynı parçayı alabildiğini ve yüklemenin kaydı değiştirmediğini sınar. Beş dosya özetini, anakart ve soket revizyonlarını, stok revizyonunu ve ortak geçmiş başlığını karşılaştırır.

`python3 Tools/check-garage-sale-macos.py --resume-memory` işlemciyi kilitli bırakır ve A2 yuvasına RAM takar. İki mandal açıkken ve kapalıyken ayrı kayıt alır. Dokuzuncu açılışta kilitliyken sökmeyi dener, mandalları açar ve RAM’i alır. Yedi kaydın özetlerini, bir önceki dosyayı, üç montaj durumunun revizyonunu ve ortak geçmiş v3 başlığını karşılaştırır.

Bu ek deneme 1280 × 720 Türkçe arayüz ve varsayılan fare hassasiyeti için ayarlandı. Eylem yazılarının genişliğini ve aynı işlemde tekrarlanan yazıların görünen piksellerini karşılaştırır. Eşikte 178 ile 179 arasında yuvarlanan en fazla iki piksel kabul edilir. Üç veya dört piksel için hepsinin yatayda bitişik olması, iki karede de aynı dolu harf çizgisine dayanması ve karşı tarafın eşik altında kalması gerekir. Araç, E tuşundan önce işlemci veya RAM isteminin genişliğini kontrol eder. İşlemci yerine RAM görünürse bir kez yönünü düzeltir ve tekrar sınar. Tam harf piksellerinin kaybı ve metin genişliği ayrıca sınanır. Yazı tipi, arayüz ölçeği, çeviri veya malzeme değişikliklerinde görüntüleri inceleyip ölçüleri yeniden doğrulayın. Ekran denetimi oyun içindeki seri kimliği ve stok kontrollerini tamamlar.

`python3 Tools/make-garage-guide.py <sonuç-dizini>` başarılı bir `--workbench` veya `--resume-mount` koşusundan yedi adımlık çevrimdışı `Garaj-Rehberi.html` dosyasını oluşturur. `--resume-processor` sonucu ile iki işlemci görüntüsü eklenir ve rehber dokuz adıma çıkar. `--resume-memory` sonucu RAM’in hizalamasını ve iki mandalın kapanmasını gösteren iki adım daha ekler. Araç, PNG dosyalarını yalnız kendi sonuç kaydındaki SHA-256 değerleriyle eşleştikten sonra sayfaya gömer. Mevcut bir rehberin üzerine yazmaz. Başlıktaki kısa kimlik, denemede kullanılan sunum derlemesinin özetidir.

## Checkpoint package verification

`verify-checkpoint-package.sh`, yerel staging, USB `.incoming-*` ve atomik olarak adlandırılmış final milestone ağacını değiştirmeden denetler. Manifest, exact Git blob/path/size eşliği, dışarıdaki canonical evidence dizini, forbidden/cache/credential yolları, secret imzaları ve AppleDouble sidecar kapıları birlikte geçmeden başarı üretmez. Final ad üzerinde çalıştırıldığında aynı parent altındaki kalan `.incoming-*`, `._.incoming-*` ve exact final `._<package-name>` sidecar sayılarını sıfır zorlar; ilgisiz eski milestone sidecar'larına dokunmaz. Incoming ad üzerindeki ilk readback bu final-only residue kapısını bilinçli olarak atlar.

```bash
./Tools/verify-checkpoint-package.sh \
  /absolute/path/to/Game \
  /absolute/path/to/checkpoint-package \
  /absolute/path/to/canonical-evidence \
  issue66
```

Issue #68'in procedure-bound on dört dosyalı sözleşmesi için mode açıkça verilmelidir:

```bash
./Tools/verify-checkpoint-package.sh \
  /absolute/path/to/Game \
  /absolute/path/to/checkpoint-package \
  /absolute/path/to/canonical-evidence \
  issue68
```

Issue #71'in fiziksel CPU BuildKit kapanışı da aynı procedure-bound on dört dosyalı native kanıt sözleşmesini ayrı mode ile kilitler:

```bash
./Tools/verify-checkpoint-package.sh \
  /absolute/path/to/Game \
  /absolute/path/to/checkpoint-package \
  /absolute/path/to/canonical-evidence \
  issue71
```

Issue #73'ün fiziksel DDR5 DIMM BuildKit kapanışı aynı kanıt setini ayrı teknik commit/tree, test sayıları, hardened politika ve exact r37 memory-module markerıyla kilitler:

```bash
./Tools/verify-checkpoint-package.sh \
  /absolute/path/to/Game \
  /absolute/path/to/checkpoint-package \
  /absolute/path/to/canonical-evidence \
  issue73
```

Issue #75'in fiziksel M.2 NVMe Storage BuildKit kapanışı aynı kanıt setini ayrı teknik commit/tree, test sayıları, hardened politika ve exact r38 storage markerıyla kilitler:

```bash
./Tools/verify-checkpoint-package.sh \
  /absolute/path/to/Game \
  /absolute/path/to/checkpoint-package \
  /absolute/path/to/canonical-evidence \
  issue75
```

Issue #77'nin fiziksel Processor Cooler BuildKit kapanışı aynı kanıt setini ayrı teknik commit/tree, test sayıları, hardened politika ve exact r39 processor-cooler markerıyla kilitler:

```bash
./Tools/verify-checkpoint-package.sh \
  /absolute/path/to/Game \
  /absolute/path/to/checkpoint-package \
  /absolute/path/to/canonical-evidence \
  issue77
```

Issue #79'un fiziksel Graphics Card BuildKit kapanışı da exact teknik commit/tree, `690/690` + `100/100`, `issue79-hardened-v3`, r40 readiness, exact GPU markerı, üç procedure ve Windows task/residue sözleşmesini kilitler:

```bash
./Tools/verify-checkpoint-package.sh \
  /absolute/path/to/Game \
  /absolute/path/to/checkpoint-package \
  /absolute/path/to/canonical-evidence \
  issue79
```

Issue #81'in fiziksel Power Supply BuildKit kapanışı exact teknik commit/tree, `697/697` + `105/105`, `issue81-hardened-v1`, r41 readiness, gerçek post-prerequisite karakter/mouse rotası, exact PSU markerı, üç procedure ve Windows task/residue sözleşmesini kilitler:

```bash
./Tools/verify-checkpoint-package.sh \
  /absolute/path/to/Game \
  /absolute/path/to/checkpoint-package \
  /absolute/path/to/canonical-evidence \
  issue81
```

Issue #83'ün fiziksel ATX24 power-cable BuildKit kapanışı exact teknik commit/tree, `701/701` + `110/110`, `issue83-hardened-v1`, r42 readiness, exact `ModularAtx24SplitPsuToMotherboard` markerı, açık `prerequisite-positioning=teleport-assisted` sınırı, üç procedure ve Windows task/residue sözleşmesini kilitler:

```bash
./Tools/verify-checkpoint-package.sh \
  /absolute/path/to/Game \
  /absolute/path/to/checkpoint-package \
  /absolute/path/to/canonical-evidence \
  issue83
```

Issue #85'in fiziksel EPS12V CPU power-cable BuildKit kapanışı exact teknik commit/tree, `705/705` + `115/115`, `issue85-hardened-v1`, `eps12v-power-cable-build-kit=ready` taşıyan r43 readiness, exact `ModularEps12v8PinPsuToMotherboard` markerı, açık `prerequisite-positioning=teleport-assisted` sınırı, üç procedure ve Windows task/residue sözleşmesini kilitler:

```bash
./Tools/verify-checkpoint-package.sh \
  /absolute/path/to/Game \
  /absolute/path/to/checkpoint-package \
  /absolute/path/to/canonical-evidence \
  issue85
```

Issue #87'nin fiziksel PCIe/GPU 8-pin 6+2 power-cable BuildKit kapanışı exact teknik commit/tree, `709/709` + `116/116`, `issue87-hardened-v1`, `pcie-gpu-power-cable-build-kit=ready` taşıyan r44 readiness, exact `ModularPcie8PinPsuToGraphicsCard` markerı, açık `prerequisite-positioning=teleport-assisted` sınırı, üç procedure ve Windows task/residue sözleşmesini kilitler:

```bash
./Tools/verify-checkpoint-package.sh \
  /absolute/path/to/Game \
  /absolute/path/to/checkpoint-package \
  /absolute/path/to/canonical-evidence \
  issue87
```

Issue #89'un canonical motherboard BuildKit→chassis Assembly kapanışı exact teknik commit/tree, `712/712` + `119/119`, `issue89-hardened-v1`, `motherboard-assembly-handoff=ready` taşıyan r45 readiness, exact pickup→guided-seat→secure→unsecure→detach→reseat markerı, üç procedure ve Windows task/residue sözleşmesini kilitler:

```bash
./Tools/verify-checkpoint-package.sh \
  /absolute/path/to/Game \
  /absolute/path/to/checkpoint-package \
  /absolute/path/to/canonical-evidence \
  issue89
```

Issue #91'in canonical processor BuildKit→Assembly ProcessorSocket/retention kapanışı exact teknik commit/tree, `715/715` + `122/122`, `issue91-hardened-v2`, `processor-assembly-handoff=ready` taşıyan r46 readiness, exact pickup→seat→retain→open→detach→reseat markerı, üç procedure ve Windows task/residue sözleşmesini kilitler:

```bash
./Tools/verify-checkpoint-package.sh \
  /absolute/path/to/Game \
  /absolute/path/to/checkpoint-package \
  /absolute/path/to/canonical-evidence \
  issue91
```

Issue #93'ün canonical DDR5 BuildKit→Assembly A2/dual-latch kapanışı exact teknik commit/tree, `718/718` + `125/125`, `issue93-hardened-v1`, `memory-module-assembly-handoff=ready` taşıyan r47 readiness, exact pickup→notch-aligned-seat→dual-latch-close→open→detach→reseat markerı, üç procedure ve Windows task/residue sözleşmesini kilitler:

```bash
./Tools/verify-checkpoint-package.sh \
  /absolute/path/to/Game \
  /absolute/path/to/checkpoint-package \
  /absolute/path/to/canonical-evidence \
  issue93
```

Issue #95'in canonical M.2 BuildKit→Assembly primary-slot/captive-screw kapanışı exact teknik commit `42c1ae4dff2421b38879c0bfc82b4bf52522be1e` / tree `16304340da0ae7e42d8e7dd1ea6aef66ffe27efc`, `722/722` + `130/130`, pause/focus resume-neutral karşıt-control regresyonu, `issue95-hardened-v1`, `storage-assembly-handoff=ready` taşıyan r48 readiness, exact pickup→18° guided-seat→captive-screw-tighten→blocked-remove→loosen→detach→reseat markerı, üç procedure ve Windows task/residue sözleşmesini kilitler. İki resume-neutral düzeltmesi ADR-0057 ve tarihli kanıt belgesinin ilk source/docs commitinden sonra geldiği için bu iki yol Issue #95 technical→source/docs allowlist'inde exact `M` statüsündedir; diğer desteklenen issue sözleşmeleri mevcut exact `A` statülerini korur. Source receipt ayrıca paketlenen source/docs commit/tree ve başarılı source/docs Guard sonucuyla birebir bağlı olmak zorundadır:

```bash
./Tools/verify-checkpoint-package.sh \
  /absolute/path/to/Game \
  /absolute/path/to/checkpoint-package \
  /absolute/path/to/canonical-evidence \
  issue95
```

Issue #97'nin canonical Processor Cooler BuildKit→Assembly four-point-retention kapanışı exact teknik commit `b45806f5a584d219de74be33ed97a580af59fd68` / tree `6f62c8653ad2c8505e2927ecc80ac6987399e232`, `726/726` + `133/133`, `issue97-hardened-v1`, `processor-cooler-assembly-handoff=ready` taşıyan r49 readiness, exact pickup→180° guided-seat→single-use TIM→`1-3-2-4` retain→`4-2-3-1` unretain→detach→consumed-TIM reseat rejection markerı, üç procedure ve Windows task/residue sözleşmesini kilitler:

```bash
./Tools/verify-checkpoint-package.sh \
  /absolute/path/to/Game \
  /absolute/path/to/checkpoint-package \
  /absolute/path/to/canonical-evidence \
  issue97
```

Issue #99'un canonical Graphics Card BuildKit→Assembly PCIe x16 latch/rear-bracket kapanışı exact teknik commit `d5532bb921b94715dbb1ed2006092a9542b139a4` / tree `6f00d7fb23a305e1e9eb4241dd3cba57a5e076dd`, `733/733` + `137/137`, `issue99-hardened-v1`, `graphics-card-assembly-handoff=ready` taşıyan r50 readiness, exact pickup→guided-preview→invalid-orientation-block→seat→slot-latch/rear-bracket-retain→blocked-remove→unretain→detach→reseat markerı, independent Issue #63 PCIe-power-cable untouched sözleşmesi, üç procedure ve Windows task/residue kapılarını kilitler:

```bash
./Tools/verify-checkpoint-package.sh \
  /absolute/path/to/Game \
  /absolute/path/to/checkpoint-package \
  /absolute/path/to/canonical-evidence \
  issue99
```

Opsiyonel dördüncü argüman verilmezse araç generic `canonical` moda düşer ve yalnız canonical evidence dizininin boş olmayan exact dosya setini zorlar. Issue'ya özel dosya adlarını ve sayısını kilitlemek için mode atlanmamalıdır. `issue66` modu dokuz canonical kanıt adını ve exact `9/9` sayısını; `issue68`, `issue71`, `issue73`, `issue75`, `issue77`, `issue79`, `issue81`, `issue83`, `issue85`, `issue87`, `issue89`, `issue91`, `issue93`, `issue95`, `issue97` ve `issue99` modları `binary-manifest.json`, `build-il2cpp-d3d11.log`, `build-procedure.ps1`, `editmode.xml`, `launch-procedure.ps1`, `macos-build.log`, `macos-runtime.log`, `playmode.xml`, `procedure-manifest.json`, `runtime-d3d11.log`, `runtime-procedure.ps1`, `runtime-summary.json`, `source-receipt.json` ve `task-receipt.json` adlarını ve exact `14/14` sayısını sabit sözleşme olarak doğrular. `issue71`, `issue73`, `issue75`, `issue77`, `issue79`, `issue81`, `issue83`, `issue85`, `issue87`, `issue89`, `issue91`, `issue93`, `issue95`, `issue97` ve `issue99` ayrıca receipt JSON semantiğini, kendi exact technical commit/tree bağını, packaged source/docs commit'inin technical commit soyundan gelmesini, diğer 13 promoted artifact'ın byte/SHA readback'ini, üç procedure manifestini, issue-specific hardened build politikasını, expanded Burst/native-link fatal-token sayısı `0`, exact CPU, DDR5 memory-module, M.2 NVMe storage, processor-cooler, graphics-card, power-supply, ATX24, EPS12V, PCIe/GPU power-cable, motherboard, processor, DDR5 A2, M.2 primary-slot, processor-cooler four-point veya graphics-card PCIe x16 retention Assembly handoff runtime marker sayısı `1`, task cleanup ve residue `0` alanlarını fail-closed zorlar. Issue #89, #91, #93, #95, #97 ve #99 ayrıca `assembly-handoff-flow=failed` markerını kesin forbidden sayar. Technical→source/docs farkı normal modlarda exact dokuz dosyalı closure allowlist'idir; yalnız Issue #83 genişletilmiş ana hedef mimarisi ve yol haritası belgeleri nedeniyle exact on bir dosyalı allowlist kullanır. Araç, paket içindeki `SOURCE_COMMIT.txt` dosyasının yalnız tam `Source/docs commit:` ve `Source/docs tree:` satırlarından oluşmasını zorunlu kılar. Paket oluşturmaz, dosya temizlemez ve Git/USB/GitHub durumunu değiştirmez.
