# ADR-0080 — Özel PC taleplerini ve rezervasyonlu teklifleri yükleme

Bir oyuncu geri geldiğinde yazılı teklifteki bütçe, fiyat ve on seri numaralı parça korunmalıdır. Müşteri görüşmesini veya rezervasyonu yeniden oluşturmak aynı satış için ikinci bir işlem üretebilir.

Sürüm 1 teklif bölümü talepleri, görüşmenin kaynak ziyaretini, kimlik bağını, zamanları, fiyatları ve her kalemin satın alma maliyetini saklar. Yükleyici önce aynı ürün kataloğuyla geri yüklenmiş müşteri ve stok sistemlerini alır. Ziyaret, görüşme veya stok revizyonu farklıysa adayı reddeder. Tüketilmiş parçada geçmiş rezervasyon ve dondurulmuş maliyet kullanılır. Bir ürün örneği veya rezervasyon iki teklif satırına giremez.

Tezgâhta kayıtlı bir iş emri sahibi varsa yükleme bu tezgâhı yeniden bağlanmayı bekler durumda bırakır. Olağan iş emri açma girişi bu yeri devralamaz. İş emri ve montaj sistemlerinin kendi geçmişlerini yeniden bağlaması sonraki dilimdir.

[Issue #151](https://github.com/cixanla/PC-Shop-Empire-3D/issues/151).
