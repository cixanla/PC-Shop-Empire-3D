# Müşteri ve görüşme kaydının yüklenmesi

11 Aralık 2026. Teknik sürüm `bc4f06bf1ca5af2c06a6495d7ffd983f4a62beeb`, tree `4de9ab8f8cd74a6f77fc7ebc71fee42987be1482`. [Issue #149](https://github.com/cixanla/PC-Shop-Empire-3D/issues/149), [PR #150](https://github.com/cixanla/PC-Shop-Empire-3D/pull/150) ve [kayıt sözleşmesi](../ADR-0079-CUSTOMER-VISIT-SNAPSHOT.md).

| Denetim | Doğrulanan sonuç |
| --- | --- |
| Müşteri kaydına özgü Unity testleri | 19/19 |
| Tam Unity EditMode | 950/950 |
| Tam Unity PlayMode | 198/198 farklı senaryo. Beş grupta 32, 43, 40, 42 ve 41 test. Eksik, tekrar, hata ve atlama sıfır |
| Linux ve Windows üzerindeki taşınabilir testler | İki işçide ayrı ayrı 544/544. Her birinin 185 kaynak özeti teknik commit ile eşleşti |
| Mac oyunu | arm64 ve x86_64 içeren derleme, imza doğrulaması ve bağımsız uygulama içinde müşteri teslimi ve ödeme geçti |
| Çalışma ağacı | Testten önce ve sonra 1.159 Unity dosyasının adı ve SHA-256 değeri eşleşti. Önceden var olan ProBuilder ayarı korundu |

Beş gerçek kayıt dosyası senaryosu rafta bekleyen, talebi karşılanan, vazgeçen, süresi dolan ve geçiş yolu kapanan müşteriyi kapsıyor. Yüklenen görüşmeye önceki oturumdan nesne verildiğinde perakende sistemi talebi reddetti. Aynı müşterinin kapanmış ziyaretindeki danışmanlık geçmişi korundu.

Mac uygulamasında destekli ön hazırlığın ardından paketleme, taşıma, teslim ve nakit tahsilat çalıştı. Ödeme teklif tutarına eşlendi, on bileşen stoktan düştü, montaj kapandı ve işlem tekrarı ikinci tahsilat üretmedi. Derleme ve player çıkış kodları sıfır. Player 77,62 saniyede tamamlandı. İnsan oynanışı, fiziksel Windows IL2CPP/D3D11 ve USB doğrulaması açık. Teklif ve iş emri dahil bütün garaj oturumunu yükleme ayrı çalışma gerektiriyor.

Yerel kanıt dizini `../TestResults/issue149-actors-ksm2ue3t`. 54 dosya ve 7.616.127 bayt geri okundu. Manifest SHA-256 `e059589cd23e551613256009d7879690912504787257c29afca1d61c392ad2dc`. [Linux ve Windows CI](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48841374963) ve [depo denetimi](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48841375132).
