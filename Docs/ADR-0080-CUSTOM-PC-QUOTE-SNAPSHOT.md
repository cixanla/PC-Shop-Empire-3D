# ADR-0080 — Özel PC taleplerini ve rezervasyonlu teklifleri yükleme

Bir oyuncu geri geldiğinde yazılı teklifteki bütçe, fiyat ve on seri numaralı parça korunmalıdır. Müşteri görüşmesini veya rezervasyonu yeniden oluşturmak aynı satış için ikinci bir işlem üretebilir.

Sürüm 1 teklif bölümü talepleri, görüşmenin kaynak ziyaretini, kimlik bağını, zamanları, fiyatları ve her kalemin satın alma maliyetini saklar. Yükleyici önce aynı ürün kataloğuyla geri yüklenmiş müşteri ve stok sistemlerini alır. Ziyaret, görüşme veya stok revizyonu farklıysa adayı reddeder. Tüketilmiş parçada geçmiş rezervasyon ve dondurulmuş maliyet kullanılır. Bir ürün örneği veya rezervasyon iki teklif satırına giremez.

Tezgâhta kayıtlı bir iş emri sahibi varsa yükleme bu tezgâhı yeniden bağlanmayı bekler durumda bırakır. Olağan iş emri açma girişi bu yeri devralamaz. İş emri ve montaj sistemlerinin kendi geçmişlerini yeniden bağlaması sonraki dilimdir.

[Issue #151](https://github.com/cixanla/PC-Shop-Empire-3D/issues/151).

## Doğrulama

Teknik sürüm `089e0a65a44fb80e1768b6a66de884e2e16211c9`. 12/12 hedefli Unity yükleme testi ve 962/962 tam EditMode testi geçti. Kabul edilmiş talep, klavye/fare ile iş emri ve müşteriye teslim akışları için 5/5 PlayMode testi geçti. İki bulut işçisinde ayrı ayrı 549/549 test ve 187/187 kaynak SHA eşliği doğrulandı. [CI kanıtı](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48847129597). [İş emri yükleme devamı](https://github.com/cixanla/PC-Shop-Empire-3D/issues/153).
