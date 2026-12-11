# Yarım montaj kaydını yükleme

Teknik kaynak `a9d5c1d5d0476779d3e961c18e4641bc9eb5b12f`. Oyun kodu `064a783` ile geldi. Sonraki commit, kayıttan dönen boş kitin taşıma yetkisi için bir regresyon testi ve bekleyen Mac kaynaklarının bulutta sınanmasını ekledi.

| Kontrol | Sonuç |
| --- | --- |
| Unity hedefli EditMode | 17/17 geçti |
| Unity tam EditMode | 979/979 geçti |
| Unity tam PlayMode | 198/198 benzersiz test, eksik veya atlanan test yok |
| Mac uygulaması | arm64 ve x86_64 derlemesi, imza doğrulaması ve teslim/tahsilat senaryosu geçti |
| Mac, Linux ve Windows taşınabilir paket | Her platformda 559/559 geçti |
| Taşınabilir kaynak eşliği | Her iki uzak işçide 192/192 dosya özeti Mac ile aynı |
| Unity girdileri | Kayıtlı 1.177 dosyanın hiçbirinin özeti tam EditMode sırasında değişmedi |

Yerel ProBuilder ayarı doğrulamada mevcuttu. Git commit’ine eklenmedi. [Üç platformun kaynak sürümü](https://github.com/cixanla/PC-Shop-Empire-3D/commit/a9d5c1d5d0476779d3e961c18e4641bc9eb5b12f). [Windows ve Linux koşusu](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48863599251).

Gerçek dosya testleri tahsilat öncesi ve sonrası seri parça geçmişiyle, aynı tezgâhta açılan yeni siparişle çalıştı. İlk denemede yeni parçalar teslim alma alanındaydı. Test kurulumu bunları oyun içindeki taşıma işlemiyle garaj zeminine aldı. Başka bir denemede boş kit için zemin tanımı eksikti. Düzeltilen senaryoda kayıt anından sonra kazanılmış bir taşıma yetkisiyle yükleme reddedildi. Ardından aynı adayda kayıtlı yuvayla yükleme başarılı oldu. İlk hatalı koşular ve düzeltme sonrası sonuçlar ayrı saklandı.

Kesinti tatbikatında yayımlanmamış testin ilk hali sunucuda da aynı sebeple başarısız oldu. Düzeltilmiş iki dosyayı sunucu içerik özetleriyle doğrulayıp 559 testi geçirdi. Mac, sonuç paketini indirip özetini denetledi. [Başarılı kesinti tatbikatı](https://github.com/cixanla/PC-Shop-Empire-3D-Backup/actions/runs/48863133292).

Ham kanıt `/Users/cixanla/Developer/PCShopEmpire3D/TestResults/issue155-restore-SejiGZ5A` altında. Oyuncu menüsünden tüm oturumun yüklenmesi, insan oynanışı, fiziksel Windows/Intel GPU ve USB kontrolleri açık.


Mac oyuncusunda otomatik senaryo bir kez tam tutarı tahsil etti, on seri parçayı stoktan düşürdü ve aynı ödemenin tekrarını ek tahsilat oluşturmadan tamamladı. 308 uygulama dosyasının özetleri alındı. Bu koşudaki giriş otomatikti. Gerçek dosyadan kit yükleme ayrı EditMode senaryosuyla doğrulandı. [Sonraki anakart kayıt işi](https://github.com/cixanla/PC-Shop-Empire-3D/issues/157).
