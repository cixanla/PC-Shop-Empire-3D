---
name: pcshop-validation
description: PC Shop Empire 3D içinde Unity testleri, native smoke veya yardımcı ajan denetimleri yürütülürken kaynak sürümünü, gerçek kanıtı ve tek yazma hattını korur. Genel oyun tasarımı ya da başka projeler için kullanılmaz.
---

# PC Shop doğrulaması

## Hedef ve kaynak

Yeni üretim diliminin başında güncel Goal'u oku. Objective bir dosyaya işaret ediyorsa o dosyanın tamamını oku; eski özeti güncel talimat yerine kullanma. Kullanıcının en yeni mesajları ve onayları önceliklidir. Root `PROJECT_BIBLE.md`, güncel `Docs/DEVELOPER-HANDOFF.md` ve ilgili Issue/ADR ile devam noktasını doğrula. Tarihçe gerektiğinde `Docs/CodexHistory/README.md` indeksini kullan.

Yerel Goal attachment'ına erişilemeyen bulut görevinde `Docs/GOAL-OBJECTIVE.md` ve `Docs/CLOUD-CONTINUITY.md` kullan; hedefin son uzak sürümünü doğrula. GitHub CI ile özerk bulut ajanını birbirine karıştırma. Taşınabilir test sonucu Unity/Windows kapılarının yerine geçmez. Bağlantı dönüşünde yerel kirli ağacın üzerine otomatik yazma.

Kanonik Unity/Git yazma hattı `/Users/cixanla/Developer/PCShopEmpire3D/Game` içindeki ana görevdir. Windows ayrı temiz sürüm doğrulamasıdır; USB kimliği doğrulanmış checkpoint hedefidir. Cihazın erişilebilirliğini varsayma. Kullanıcı/editor değişikliklerini ayrı tut; ProjectSettings farkını kanıtsız silme veya stage etme.

## Yardımcı ajan görevi

Yalnız mevcut kullanıcı yetkisi kapsamında, yerel kritik işi bekletmeden paralel ilerleyebilen sınırlı bir inceleme ver. Görev girdisinde şunları belirt:

- Repo ve kaynak commit; incelenecek dosya/metot veya davranış.
- Tek somut çıktı, süre/kapsam sınırı ve çakışmayan alan.
- Salt okunur çalışma; Unity/build/Git/USB yazımı ve ana görevi yönlendiren mesaj gönderimi yok.
- Bulgu için dosya/satır, gözlenen koşul, yeniden üretim ve önerilen dar düzeltme. Varsayım ile kanıt ayrı.

Devam eden ajanı aynı işle tekrar başlatma. Yararlı sonucu ana görevde kod ve testle değerlendir; biten ajanı kapat. Araç varsa görev durumunu iş sınırlarında kontrol et; fiilen kurulmamış arka plan izleme veya zamanlama sözü verme.

## Unity ve native kanıt

Aynı checkout üzerinde tek Unity süreci kullan. Önce aktif süreç ve logu kontrol et; yeni çalıştırmada benzersiz sonuç yolu seç. XML'in varlığı yeterli değildir: source, keşfedilen test sayısı, çalıştırılan testler, failure/skip/inconclusive ve süreç çıkışını birlikte kontrol et. Lisans/derleme engeliyle başlamayan koşuyu test başarısı sayma.

Native smoke için kendi başlattığın süreci, log ilerlemesini ve son markerı izle. Bitişte ilgili player/compiler kalıntısını doğrula. Tek başarısız koşuyu tekrarın başarısıyla gizleme; her iki kaydı sakla. `Tools/verify-repository.sh`, `git diff --check`, commit/push ve CI sonucunu ayır. Tam testlerin hangi commit'e ait olduğunu yaz; daha sonraki değişiklik yalnız log metniyse bunu ve dar tekrar doğrulamasını açıkça belirt.

Native input hatasında önce `Application.isFocused`, motor pause, sanal cihaz `enabled`, gerçek action edge/tüketim ve interaction gate'i ayır. `Application.runInBackground` tek başına klavyeyi etkin tutmaz. Normal oyuncu odak korumasını kaldırarak smoke'u geçirme. Background capability yalnız smoke'un sahip olduğu sentetik cihazlarda kullanılmalıdır. Kamera açısı değişmesi ile kaybolan input'u nedensellik kanıtı olmadan aynı hata sayma.

Keyboard/gamepad injection, teleport ve önceden hazırlanmış domain state otomatik kanıttır; insan oynanışı veya bütün garaj döngüsünün oyuncu kabulü değildir.

## Sonuç kaydı

Başarılı ve tanı amaçlı başarısız çıktıları ayrı tut. Kalıcı kanıtta exact source, komut/filtre, XML sayıları, build/native sonucu, SHA-256 readback ve açık sınırlamaları kaydet. Yaşayan Bible/handoff ve ilgili ADR/CHANGELOG'u güncelle. Rutin teknik kararlarda mevcut yetkiyle ilerle; skill yeni harici işlem veya yetki üretmez.
