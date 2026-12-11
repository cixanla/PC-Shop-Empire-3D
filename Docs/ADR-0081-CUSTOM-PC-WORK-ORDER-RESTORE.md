# ADR-0081 — İş fişini doğru tezgâha geri yükleme

Müşteri, özel PC siparişi için zaten ayrılmış parçalara ve kabul ettiği teklife bağlıdır. Oyuncu kaydı açtığında tezgâhtaki fiş aynı siparişi göstermelidir. Eski, ödenmiş bir fiş açılırsa stok ikinci kez düşmemelidir.

Orders v1 bölümü her tezgâhın fişlerini stok tahsisi sırasıyla saklar. Her fişte sipariş, işlem, talep, teklif, müşteri bağı, stok talebi, zaman ve on parçanın seri kimliği ile maliyet ve satış fiyatı bulunur. Yükleyici bu değerleri aynı kayıt dosyasından okunmuş müşteri, teklif ve stok nesneleriyle karşılaştırır.

Tezgâhların tümü önce ayrı nesnelerde kurulur. Son fiş, bölüm sonu ve tezgâh kümesi doğrulanınca teklif sistemine birlikte bağlanırlar. İkinci fişi bozuk bir dosyanın ardından sağlam dosya aynı nesnelerle yeniden yüklenebilir. Parçayı ele alma veya stok tüketimi, fişin önceden yayımlandığını kanıtlar. Bu hareketler varsa ilgili fiş zorunludur. Stok ayrıldıktan hemen sonra oyun kapanmışsa henüz oluşmamış fiş, doğru işlem tekrar edildiğinde mevcut tahsisten oluşturulur.

[Issue #153](https://github.com/cixanla/PC-Shop-Empire-3D/issues/153) ve [teklif kaydının sözleşmesi](ADR-0080-CUSTOM-PC-QUOTE-SNAPSHOT.md).

## Doğrulama

Teknik kaynak `e8a497dce1100fd7e551f96b7c693902558f4e0d`. Mac’te 10 hedefli test, 972 EditMode testi ve 198 ayrı PlayMode testi geçti. Beş PlayMode grubunun toplamında atlama, eksik vaka veya tekrar bulunmadı. İzlenen 1.170 Unity proje dosyasının 1.169’u teknik commit ile bayt bayt eşleşti. Mac’teki mevcut ProBuilder kullanıcı ayarı korundu. Koşulardan önce ve sonra kaynaklar aynıydı. Yerel dosya senaryosu ziyaret, stok, teklif ve iş fişi bölümlerini tek dosyaya yazar. Ödeme öncesinde ve sonrasında eski fiş erişilebilir kalır. İki tezgâh, bozuk ikinci fiş, eksik geçmiş, yarım tahsis ve aynı işin tekrar açılması ayrıca sınandı.

Mac, Linux ve Windows üzerinde taşınabilir testlerin 553’ü geçti. İki uzak işçinin TRX dosyası indirildi. Her işçide 190 kaynak özeti Mac kopyasıyla eşleşti. [CI koşusu](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48853919129).

Universal Mac uygulaması imza denetimini geçti. İlk arka plan çalıştırmasında pencere odağı yoktu, motor durakladı ve PCIe parçasına etkileşim başarısız oldu. Aynı uygulama macOS üzerinden ön planda açılınca 72 saniyede müşteri teslimi ve tahsilat tamamlandı. Log bir kez `cash=exact stock-consumed=10 assembly=terminal replay-payment=ok invariants=ok` yazdı. 308 uygulama dosyasının özetleri alındı. Bu senaryo otomatik oynatıldı.

Oyuncu menüsünden yarım montajı sürdürmek için eldeki, kitteki ve montaja teslim edilmiş parçaların da aynı fişe yeniden bağlanması gerekiyor. Fiziksel Windows testi, insan oynanışı ve USB kontrolü açık.
