# Garajda anakartın ve soketin görünürlüğü

12 Aralık 2026 · [Issue #162](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162) · [Taslak PR #163](https://github.com/cixanla/PC-Shop-Empire-3D/pull/163)

## Oyuncunun gördüğü fark

[Önceki uygulamada](GARAGE-MOUNT-RESUME-2026-12-12.md) satış kaydından dönen oyuncu için kasa içi karanlıktı. Mevcut tezgâh lambasının ışık kaynağı kartın bileşen yüzünün arkasında kalıyordu. [2064159](https://github.com/cixanla/PC-Shop-Empire-3D/commit/2064159541466f16e00e8a28053853292108b981) armatürün kolunu panodan kasa açıklığının önüne uzatır. Işık ve difüzör aynı noktaya bakar. Oturma konumu, parça etkileşimi, kayıt biçimi ve satış akışı korunur.

İlk sahne sınaması eski düzende yön çarpımını −0,059 buldu. Pozitif 0,8 sınırını geçemedi. Yalnız armatürü taşımak, kartı okumaya yetmedi. İkinci denemede ışığın dış açısını 62°’den 32°’ye indirip gücünü 0,4’ten 6’ya çıkardık. Menzil 2,8 m, gölge yumuşak. Armatür ve pano teması, ışığın difüzörün önünde kalması, altı montaj işaretinin iç ışık konisinde bulunması ve kasa üst çerçevesinin ışığı kesmemesi EditMode’da sınandı.

| Sıkılı kart yeniden açılınca | Kart | Bağlantı bölgesi | Sol çerçeve |
| --- | ---: | ---: | ---: |
| 34d6802 | 5 | 25 | 9 |
| Yalnız konum değiştiğinde | 9 | 31 | 9 |
| 2064159 | 50 | 85 | 47 |

Her satırda aynı klavye ve fare rotasıyla alınan `tight-return.png` kullanıldı. Ölçüm, 1280 × 776 Mac penceresinde sol üst köşeden itibaren sırasıyla [617,674) × [394,457), [667,682) × [394,419) ve [596,612) × [360,475) bölgelerindeki yuvarlanmış 0,2126 R + 0,7152 G + 0,0722 B değerlerinin ortancasıdır. Değerler 0–255 aralığındadır. Yürüyüşe bağlı birkaç piksellik kadraj farkı olabilir. Beyaz nişangâh iki görüntüde de kart ölçümüne dahildir. Ölçüm ekran parlaklığını karşılaştırır, fiziksel aydınlık ölçümü yapmaz.

## Doğrulama

Unity 6000.3.21f1 ve Metal kullanıldı. Mac kaynak kontrolünde Assets, Packages ve ProjectSettings dosyaları her Unity çağrısının öncesinde ve sonrasında karşılaştırıldı. Git ile tek ayar farkı önceden var olan ProBuilder `lightmapping.autoUnwrapLightmapUV` değeridir. Bu fark ve yerel TestResults ayrı tutuldu.

Hedefli EditMode filtresi `GarageSceneContainsAssemblyWorkbenchHeroReadabilityContract`. Hedefli PlayMode grubu tezgâh, satış, yeniden açılış, vidalama ve giriş denetimlerini içerir. Tam EditMode filtresiz çalışır. Beş PlayMode grubu tam test adıyla ayrılır. Sayılar aynı testleri iki kez saymamak için ayrı gösterilir.

| Koşu | Geçen | XML SHA-256 |
| --- | ---: | --- |
| bench | 1 | `a0d8f4304ed1b0479aab6d6837f2278980fe7af005b03dfdc6871cb964d06335` |
| hud-play | 23 | `7a466a5fd60aa675e205cb778804fbf0c3c655cbfbbd6c6c8b96a0dbdf3cf5a9` |
| full-edit | 1051 | `bcd0b23e1a12f6021a3906651145938cf0ea9eab37edcc0367a776141182eff0` |
| play-group-1 | 34 | `e0d743cb74fe9e71e0d6d11557e299eec561305555fccf4bb91fa8ab74578046` |
| play-group-2 | 43 | `c882510af91ec9e3e1fa296e324736d7d6d3f057272bcb4e18ea1b1760cdebc4` |
| play-group-3 | 40 | `0a1a1e3e88dc33bcc8ac06c5ac9350b6cf70e1466f377861f7138a60f963a914` |
| play-group-4 | 42 | `09d6c96c12a8f5f87dfe587260e336e0c6b15b967b06c90f95a5f136a2e68dc9` |
| play-group-5 | 41 | `79030fd08c0befd5a2bba103343f38f128d946848a430a34647c0d28c59e52bc` |

Tam koşuda 1.051 EditMode ve 200 PlayMode testi geçti. 200 farklı PlayMode test adı kaynakla eşleşti. Her grubun çıkış kodu 0, başarısız, atlanan ve kararsız test sayıları 0 olarak raporlandı.

Mac geliştirme uygulamasında destekli satış ve iki ayrı yeniden açılışta tek tahsilat, 549,99 € kasa, on seri parça, tamamlanan ziyaret ve tekrar alınabilir anakart doğrulandı. Ayrı olarak `python3 Tools/check-garage-sale-macos.py --resume-mount` menüden kaydetme ve uygulamayı kapatıp açma dahil beş uygulama işlemi, üç farklı kayıt özeti ve 61 doğrulanmış pencere görüntüsü üretti. Sıkılı kart E ile çıkmadı. Gevşetilince kart ele alındı. Bu deneme insan oynanışı sayılmaz.

İlk odaklı ışık denemesinde otomasyon `Vida gevşemedi` diyerek durdu. Ekrandaki metin doğruydu. 1.805 metin pikseline karşı 1.806 piksel vardı. Yalnız (586,721) noktasının kırmızı kanalı 178’den 179’a geçmişti. Araç artık metnin en çok iki kenar pikselinde yalnız 178 ve 179 arasında bir basamaklık geçişe izin veriyor. Aynı görüntülerle tekrar denendi. Yanlış sıkılı durum, silinmiş tek dolu piksel, iki tonluk fark ve üç kenar değişikliği reddedildi. Yeni oyuncu rotası baştan sona tekrarlandı ve geçti.

### Uygulama ve görsel denetimler

- `Garage-2064159/PC-Shop-Empire-3D-macOS-2064159.zip` 116.717.776 bayt. SHA-256 `9fc0dcd1a00989c01358c332a505f10d5917c189ea4f3bf84ab2327c24caf647`. ZIP açıldı, özgün uygulamayla karşılaştırıldı ve imzası denetlendi. Uygulama arm64 ve x86_64 içerir. Çalıştırma Apple Silicon üzerindeydi.
- `PSE.Presentation.dll` SHA-256 `fb33df3ec84fe2f5236c58ba07bef3477565c9dac289c755ada8663f7aa2e34b`. Paket oyuncu kayıtlarını içermez. Çevrimdışı yedi adımlı rehber ve paket yanındaki `Tezgah-Isigi.html` karşılaştırması WebKit’te 390 ve 1390 piksel genişliklerinde doğrulandı.
- `-pse-assembly-workbench-hero-readability-smoke` üç 1280 × 720 görüntüde en fazla 0 merkez parlama pikseli verdi. Sınır 64. Montaj sayımı 499 nesne, 485 etkin, 4 ışık ve bir kamera.
- `-pse-retail-checkout-hero-readability-smoke` müşteri yaklaşımı, sepet ve tahsilat için üç 1280 × 720 görüntü verdi. En fazla 0 parlama pikseli ve en düşük kontrast 1,338. Sınırlar 256 ve 1,25. Satış sayımı 508 nesne, 479 etkin, 5 ışık ve bir kamera.
- [Repository Guard](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48946963024) ve [taşınabilir testler](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48946962927) geçti. Mac ile GitHub Windows ve Ubuntu işçilerinin 202 kaynak özeti aynıydı. Üçü de 616/616 geçti.

ZIP içinden çıkarılan uygulamada önceki v1 satış kaydının kopyası değişmeden açıldı. F5 ile v2 dosyasına geçildi ve eski kopya korundu. Önceki sürümün sıkılı kart kaydı sağlam yedek olarak kullanıldığında bozuk ana dosya ve sağlam yedek üzerine yazma engellendi. Denemeler ayrı geçici kayıt dizinlerinde yapıldı.

### Yedek ve sınırlar

Önceki [db340b9 yedeği](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162#issuecomment-7647049894) doğru USB'de yeni bir dizinde hazırlandı. Kaynak Git paketinden geri yüklendi ve 53 referansla 315 commit denetlendi. İlk okuma ve dosya sistemi denetimi sonrası ikinci okumada 1.512 yol, 162.610.176 bayt, 1.484 Git dosyası ve 27 kanıt doğrulandı. Manifest SHA-256 `d5020dc415ba24e372f8ea5c2fc32771139c41879b30761d523e3591699bd359`. Bu sürümün ışık değişikliği ayrı bir yedek gerektirir.

İnsan oynanışı, fiziksel kumanda, temiz ThinkPad üzerinde Windows IL2CPP/D3D11 ve Intel Iris Xe performansı ile Steam kabulü açıktır. Tezgâh dışındaki garaj görselleri hâlâ prototip düzeyindedir. [Devam kaydı](../ProjectBible/10_DEVAM_CHECKPOINT.md).
