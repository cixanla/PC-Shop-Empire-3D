# ADR-0087 — Garajda oyuncu yönlendirmesi

12 Aralık 2026. [İlk satıştan devam](ADR-0086-GARAGE-FIRST-SALE-CONTINUE.md) ve [oyuncu kabulü](https://github.com/cixanla/PC-Shop-Empire-3D/issues/162).

## İlk açılış

Oyuncunun önünde bir parça kutusu var. Gelen ürün farklı bir kolide, başlangıç noktasının sağ arkasında. Üst soldaki ok, yer düzlemindeki hedefin kameraya göre açısını gösterir. Metre değeri kuş uçuşu yatay uzaklıktır. Engel çevresinde yol hesaplamaz. Alttaki eylem yalnız oyuncunun o anda baktığı nesneye aittir.

1. WASD ve fare ile mal kabul alanına git. Northstar A60 kolisine bak. E ile teslim al, E ile aç, E ile ekran kartını al.
2. A rafındaki mavi tablaya yaklaş ve yüzünü rafa dön. Sol tıkla önizlemeyi aç. R ile kutuyu 90° döndürebilirsin. “Yer hazır” yazısını gördüğünde G ile onayla. Engellenirse rafın önüne geçip boş bir bölüme dön. Sol tıkla önizlemeyi iptal edebilirsin. Raftaki karta bakıp E ile fiyatı yayınla.
3. Müşteri rafa gelince E ile ihtiyacını sor. İlk raf satışı için tekrar karta bak ve G ile satın almayı onayla. Müşteriyle görüşmeye devam etmek özel PC talebine götürebilir.
4. Müşteri kasaya geldiğinde sol tık ile satışı başlat. Kasaya bakarken tekrar sol tıkla ödemeyi al.
5. Müşteri çıktıktan sonra Esc ile duraklat. Ellerin boşken **Garajı kaydet** veya F5 ile kaydet. Anakart, işlemci, RAM, M.2 SSD ve soğutucu takılı olabilir. Diğer beş parçayı ilk konumlarında bırak. Tekrar açılışta yükleme otomatik.

## Mal kabul ve raf

- Mal kabul panosunda A60 kolisinin durumu yazar. Ayrıntılı kasa ve stok bilgileri kayıt ve satış ekranlarında kalır.
- Ürün eldeyken kamera tutamağını izler. Ürünü bıraktığında önceki fizik ayarları geri gelir. Rafta sabit duran ürün için rafın fizik kuralları geçerlidir.
- A rafı tek kutu derinliğinde. Önizleme tablaya denk gelirse kutu derinlikte ortalanır, raf boyunca en yakın uygun ızgara noktasına hizalanır. Dolu alanlar ve yetersiz destek yerleştirmeyi engeller. Satılacak kart için zemine veya başka bir kutuya yeşil onay verilmez.
- Raf panosu tezgâhın arkasındadır. Müşteri ürünü seçtiğinde raftaki sepet durumu değişir. Kasa işlemini bitirene kadar aynı ürünü tekrar alamazsın.

## Eller ve ödeme

- Eldivenlerin kumaş, kauçuk ve şerit bölümleri aynı elin üç yüzey grubudur. Eldivenlerde fiziksel çarpışma yoktur. Elde tutulan nesnenin kimliği ve konumu taşıma sistemine aittir.
- Kasa panosu ödeme alındıktan sonra tamamlanan satışı gösterir. Önceki rezervasyon yazısı ekranda kalmaz. Garajdaki ışık parlamasının üst sınırı 4’tür.
- [Paketlenmiş uygulama ve giriş kanıtı](Evidence/GARAGE-PLAYER-GUIDE-2026-12-12.md).

## Satış kaydından sonra montajı deneme

Oyunu yeniden açtığında montaj masasına ulaşmak için kutuların sağından dolaş. Açık bilgisayar kasasının solundaki anakarta bakıp E ile al. Kartı eldivenlerin arasında görmelisin. Kasaya bakıp sol tıkla hizala, yeşil önizlemeyi görünce G ile oturt. Gevşek vidayı sol tıkla sık. Vidayı gevşetmeden kartı sökemezsin. Gevşetmek için tekrar sol tıkla ve kartı almak için E kullan.

Anakartı oturttuktan sonra Esc ve F5 ile yeniden kaydet. Onayda vidanın gevşek veya sıkılı olduğu yazar. Oyunu açtığında aynı kart kasada durur. Sıkılıysa vidayı sol tıkla gevşet, ardından E ile kartı al. Kartı sökmeden önce varsa soğutucuyu, ardından işlemciyi, RAM’i ve M.2 SSD’yi çıkar.

## İşlemci ve mandal

Anakartın vidasını sık. Tezgâhın ön kenarındaki küçük Northstar C-01 işlemciyi bul. RAM’in solunda “İşlemci al” yazısı göründüğünde E kullan. Kartın ortasındaki sokete dön ve sol tıkla hizala. Yön uyarısı varsa R ile çevir. G ile işlemciyi oturt. Sol tıkla mandalı kapat.

İşlemci soketteyken mandal açık ya da kapalı olabilir. Esc ve F5 ile kaydet. Tekrar açtığında aynı işlemci sokette kalır. Kapalı mandalı sol tıkla açmadan E ile işlemciyi alamazsın.

## DDR5 bellek ve çift mandal

İşlemciyi takmadan önce de RAM’i takabilirsin. Anakartın vidası sıkılıyken tezgâhın önündeki Northstar D5 belleği E ile al. İşlemci soketinin solundaki uzun A2 yuvasına bakıp sol tıkla hizala. Çentik tersse R ile döndür. G ile oturt. Sol tıkla iki mandalı sırayla kapat. Mandallar durduktan sonra Esc ve F5 ile kaydet.

Yeniden açtığında mandallar kaydettiğin gibi açık veya kapalı kalır. Kilitliyken E ile belleği sökemezsin. Önce sol tıkla iki mandalı aç. İkisi de durduğunda E ile belleği al.

Anakartın taşıma pozu yalnız bu parçaya özeldir. Ortak taşıma noktası, kasa yuvası ve çarpışma geometrisi aynı kalır. İki el, soketi açıkta bırakacak biçimde kartın kenarlarına yaklaşır. Vida ve montaj panoları tezgâhın önünden okunur. Aydınlık vida plakasında koyu, önizlemede açık yazı kullanılır.

## M.2 SSD ve tutucu vida

Anakartın vidasını sık. Tezgâhtaki Northstar N4 1 TB NVMe SSD’ye bakıp E ile al. M.2 yuvasına bakıp sol tıkla diski 18° açıyla hizala. Anahtar tersse R ile döndür. G ile oturt, sonra sol tıkla tutucu vidayı sık.

Vida gevşek veya sıkılıyken Esc ve F5 ile kaydedebilirsin. Kayıt onayında M.2 vidasının durumunu kontrol et. Yeniden açtığında disk aynı yuvada durur. Diski çıkarmak için önce sol tıkla vidayı gevşet ve E ile diski al. Vida anakartta kalır.

## İşlemci soğutucusu

İşlemci mandalını kapat. Tezgâhın ön kenarında, göbeğinde turuncu halka olan Northstar T-90 fanını E ile al. Ekranın altında **MACUN HAZIR** yazısını kontrol et. İşlemciye bakarken sol tıkla hizala. R ile 0° ve 180° arasında seçim yap. Dört nokta hizalandığında G ile oturt. Sol tıkla dört vidayı çapraz sık. Gevşek veya sabit hâlde Esc ve F5 ile kaydedebilirsin.

Sabit soğutucuyu çıkarmak için önce sol tıkla gevşetip E ile al. **Termal macun tek kullanımlık.** İlk kez oturttuğunda tüketilir. Soğutucuyu söksen de yeniden yükleme macunu yenilemez. **YENİ MACUN GEREKLİ** uyarısı çıktığında önizleme kırmızı kalır ve G ile tekrar takamazsın. Sol tıkla hizalamadan çık, ardından G ile parçayı bırak. Bu prototipte yeni macun süremiyorsun. Denemeden önce soğutucu takılıyken kaydet.

Ekran kartı ve sonraki montaj adımları, özel sipariş ve serbest bırakılan parçaların konumları henüz kaydedilmez. Önceki sürümden bir kaydı açtığında yeni biçime geçiş için açıkça kaydetmen gerekir. Oyun önceki dosyayı yedek olarak saklar.

## Görünürlük ve kayıt

- Akışın durumu mevcut sipariş, müşteri, sepet ve makbuzdan okunur. Durum metni, kamera yönü veya hedef konumu işlem başlatmaz. Montaj sırasında mevcut özel komutlar önceliklidir.
- Satılan ekran kartının rafta bulunmaması tüm garajın boş olduğu anlamına gelmez. Satış sonunda fişteki tutar ve kalan seri parça sayısı gösterilir. Maliyet ile brüt kâr veya zarar aynı fişten gelir.
- İstasyonlarda mesafe, kadraj ve fiziksel engel kontrol edilir. Yan yana kitlerde merkeze yakın tek ilerleme etiketi gösterilir. Nesne, etkileşim alanı ve metin verisi etkin kalır. Görsel inceleme için arayüz kapandığında diğer sistemlerin kapattığı çiziciler geri açılmaz.
- Önceki sağlam dosyadan kurtarma durumunda kayıt ve yeni garaj kapalıdır. Yeni garaj onayında kaydetme devre dışı kalır. Vazgeçme, kaydetme ve iki adımda yeni garaj açma ayrı işlemlerdir.
- Otomatik klavye, fare ve oyun kumandası denemeleri insan oynanışı kabulü sağlamaz. Masaüstü işletim sisteminin pencereye giriş göndermesi de bu sınıra dahildir.
