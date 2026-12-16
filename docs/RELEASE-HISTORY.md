# Ayrıntılı sürüm geçmişi

Bu sayfada 1.0’dan 2.2.1’e kadar her sürümün içeriği, değişiklik gerekçeleri ve cihaz testleri yer alır.

**Çalıştırılabilir indirme yalnızca [son sürüm](https://github.com/ardacob/air5-control/releases/latest) içindir.** Eski kaynaklar history/ altında okunabilir. Güncel sürümün kaynakları src/ altındadır.

## 1.0 — İlk Windows uygulaması

[Kaynak](../history/v1.0)

- Koyu temalı taşınabilir WPF uygulaması.
- Windows WinRT üzerinden kısa BLE paketleriyle cihaz bağlantısı.
- ANC, şeffaflık ve Normal düğmeleri.
- Mod değişikliğini GET ile tekrar doğrulama.
- Sol/sağ ve cihaz sunarsa kutu pili; firmware gösterimi.
- Yaklaşık 30 saniyelik pil/mod yenileme, elle yenileme ve bağlantı.
- Paket izin listesi; EQ, kazanç ve reset komutlarının engellenmesi.
- Kaynak, CodeDOM derleme betiği ve gömülü test/önizleme.

Kullanıcı pil ve ANC işlevlerini doğruladı. Normal'e geçince bas azalması bildirdi. O aşamada bunun adaptif EQ'nun bozulması mı yoksa modlar arası ses farkı mı olduğu ayrılmamıştı.

## 1.1 — Normal mod için geçici önlem

[Kaynak](../history/v1.1)

- Normal düğmesi kaldırıldı.
- Mod 00, yalnızca arayüzde değil paket oluşturma ve gönderim doğrulamasında da engellendi.
- ANC, şeffaflık, pil ve firmware korundu.
- Normal durumunu okumak mümkün kaldı; uygulama bu moda geçiremiyordu.
- Kaynak testleri Normal paketinin reddini denetledi.

Bu sürüm kalıcı bir ses çözümü değildi. Kullanıcı Normal'i korumak istedi. Sonraki karşılaştırmada aynı bas azalması kulaklığın dokunmatik kontrolünde de duyuldu; adaptif EQ'nun silindiği kanıtlanmadı.

## 1.2 — Normal geri geldi

[Kaynak](../history/v1.2)

- Üç mod yeniden kullanılabilir oldu.
- Her mod için gönderilen tam paket ve okunan yanıt test edildi.
- Geçersiz mod, EQ ve reset paketlerinin reddi korundu.
- EQ ile bas telafisi eklenmedi.
- Güncel kullanım notlarıyla son paket hazırlandı.

Kullanıcı uygulamanın güzel çalıştığını bildirdi. Bu sürümde tepsi veya Windows başlangıç entegrasyonu yoktu.

## 1.3 — Sistem tepsisi

[Kaynak](../history/v1.3)

- Windows Forms NotifyIcon ve tepsi menüsü.
- Tepsiden ANC/şeffaflık/Normal, pil, yenileme ve yeniden bağlantı.
- Pil yüzdelerini simge ipucunda gösterme.
- X ve küçült ile gizleme; çift tıkla geri açma.
- Çıkış ile tam kapanma ve kaynak temizliği.
- Gizliyken pil yenilemesine devam etme.
- Bağlantısız/işlemde menü öğelerinin devre dışı bırakılması.
- Tepsi ve pencere yaşam döngüsü otomatik testi.

Kullanıcı tepsi davranışını olumlu doğruladı.

## 1.4 — Windows ile otomatik başlatma

[Kaynak](../history/v1.4)

- Kullanıcı bazlı Windows Run kaydı.
- İlk normal çalıştırmada varsayılan açık başlangıç tercihi.
- Menüden tercihi kapatma ve sonraki açılışlarda koruma.
- EXE taşınırsa açık başlangıç kaydını güncelleme.
- Otomatik/elle başlatmada doğrudan tepsiye yerleşme.
- --show ile pencereyle açılma.
- Gizli başlatmadan pencereye geri dönüş düzeltmesi.
- Testlerde başlangıç kaydına dokunmama.

Kulaklık başlangıçta kapalıysa daha sonra otomatik yeniden bağlanma henüz tamamlanmamıştı.

## 1.5 — Otomatik BLE yeniden bağlantısı

[Kaynak](../history/v1.5)

- Kulaklık kapalıyken uygulamanın açık kalması.
- Bluetooth bağlantı durumu değişimini izleme.
- Üç saniyelik denetim, başarısız işlem sonrası on beş saniyelik yeniden deneme beklemesi.
- Aynı anda yalnızca tek işlem; kopunca eski pil değerlerini temizleme.
- Tekrarlayan aynı hata için log çoğalmasını azaltma.
- Simüle kopma, tekrar deneme ve eşzamanlılık testleri.

**Bilinen eksik:** kontrol bağlantısı, Windows ses çıkışının hazır olmasını beklemiyordu. Sonraki kullanıcı testinde BLE verileri geri gelirken ses çıkışı gelmeyebildi. Güncel sürüm yerine kullanılmamalıdır.

## 1.5.1 — Bağlantı tanılaması

[Kaynak](../history/v1.5.1)

- START, CONNECT_ATTEMPT, CONNECTED, DISCONNECTED, ERROR, NO_RESPONSE ve EXIT olaylarını connection.log'a kaydetme.
- Geçerli sorgu yanıtından sonra kontrol bağlantısını başarılı sayma.
- Pil ve dinleme durumunu başarı kaydına ekleme.
- 256 KiB üzerinde tek önceki log yedeği.
- Test olaylarını gerçek bağlantı logundan ayırma.

Loglar kontrol kanalının otomatik geri geldiğini gösterdi. Ancak kullanıcı Windows ses çıkışında kulaklığı göremediğini, uygulama kapalıyken aynı kutuya koy/çıkar testinin sesle bağlandığını bildirdi. Bu karşılaştırma sonraki bağlantı sırası düzeltmesini belirledi.

CONNECTED kaydı bu sürümde de sesin duyulduğunu kanıtlamaz; yalnızca BLE kontrol kanalıdır.

## 1.6 — Önce ses, ardından BLE; oyun modu

[1.6 kaynakları](../history/v1.6)

- Windows MMDevice ile Air5 Pro'nun etkin render endpoint'ini salt okunur sorgulama.
- Aynı endpoint en az sekiz saniye kararlı görünmeden BLE açmama.
- Ses çıkışı kaybolunca kontrol kanalını bırakma.
- Kopmada kararlılık ve yeniden deneme beklemesini sıfırlama.
- Elle Bağlan seçeneğinde de aynı ses kapısı.
- Ses çıkışı ile kontrol bağlantısını ayrı gösterme.
- Pencere ve tepsiye oyun modu ekleme: GET 030E, SET 030F 00/01.
- Oyun durumu bilinmiyorsa düğmeyi kapatma; SET sonrası GET ile doğrulama.
- AUDIO_READY, WAIT_AUDIO, GAME_STATE ve GAME_SET tanılama olayları.
- Mevcut pil, üç mod, tepsi, otomatik başlatma ve yerel log işlevlerini koruma.
- EQ/kazanç/firmware komutları eklememe.

**Kullanıcı doğrulaması, 17 Ekim 2026:** Air5 Pro S1_20250410_V2.2 üzerinde kutuya koy/çıkar sonrası ses çıkışı ve BLE bağlantısı geri geldi; video sesi duyuldu; oyun modu açma/kapatma çalıştı. Loglar önce sesin hazır olmasını, yaklaşık dokuz saniye sonra kontrol denemesini ve dört oyun SET/GET eşleşmesini gösterdi.

Bu, tek cihaz/firmware üzerinde doğrulamadır. Varsayılan ses seçimi, duyulan ses ve gerçek gecikme ayrı konulardır; uygulama ses akışı veya gecikme ölçmez.

## 2.0 — Yeni arayüz ve çevrimdışı demo

[Kaynak](../history/v2.0) · [Tasarım ve örnek ekranlar](DESIGN.md)

- İki sütunlu ana pencere, solda ürün ve üç pil göstergesini, sağda dinleme modlarını ve oyun anahtarını bir araya getirdi.
- Güneş ve ay düğmesiyle açık ve koyu tema arasında geçiş eklendi. Ana uygulama seçimi kullanıcı hesabında saklar.
- Beyaz Air5 Pro görseli uygulamaya gömüldü. Pil %20 veya altına indiğinde renk değişir. Veri yoksa çizgi gösterilir.
- **Air5-Demo.exe** ile Bluetooth kullanmadan modlar, bağlantı kesintisi ve düşük pil örneği denenebilir.
- v1.6'nın ses çıkışını bekleyen bağlantı sırası ve EQ sınırları korundu.

**Cihaz denemesi.** Bazı mod geçişlerinde ilk sorgu eski değeri döndürdü. Yenile düğmesine basıldığında hedef mod göründü. Bu önizleme ayrı bir Windows paketi olarak yayımlanmadı.

## 2.0.1 — Gecikmeli mod yanıtlarının doğrulanması

[2.0.1 kaynakları](../history/v2.0.1) · [Protokol](PROTOCOL.md) · [Kullanım](KULLANIM.txt)

Dinleme modu veya oyun modu bir kez yazılır. Uygulama ilk okumada eski bir değer alırsa yalnızca durum sorgusunu tekrarlar. En fazla dört doğrulama turu yapılır. Her turdan önce sırasıyla 450, 650, 900 ve 1400 ms beklenir. İstenen değer döndüğünde işlem hemen biter. Geçersiz veya eksik yanıtta başarı gösterilmez.

- Menü ve pencere son okunan durumu gösterir. Mod ve oyun okumaları yerel tanılama günlüğüne yazılır.
- Otomatik testler anında eşleşme, gecikmeli eşleşme, sürekli eski değer ve yanıt yokluğu durumlarını kapsar.
- **16 Aralık 2026 cihaz testi.** SOUNDPEATS Air5 Pro, `S1_20250410_V2.2` üzerinde Windows ses çıkışı ve kontrol bağlantısı kuruldu. Sol, sağ ve kutu pili okundu. ANC ikinci, Şeffaflık ve Normal üçüncü okumada doğrulandı. Oyun modunu kapatma ve açma ilk okumada doğrulandı. Kullanıcı sesin geldiğini doğruladı.
- Bu sonuçlar tek cihaz ve firmware için geçerlidir. Kutuya koyup çıkarma testi v1.6 bölümünde belgelenmiştir. Oyun modu gecikmesi ölçülmedi.

## 2.1.0 — GitHub üzerinden otomatik güncelleme

[2.1.0 kaynakları](../history/v2.1.0) · [Güncelleyici ve imzalama](UPDATES.md)

- Başlangıçtan 20 saniye sonra ve altı saatte bir kararlı sürüm denetimi. Tepsi menüsünde açma, kapatma ve elle denetleme seçenekleri.
- SHA-256, RSA-3072 imzası ve EXE sürümü doğrulandıktan sonra aynı klasörde kurulum. Ana pencerenin veya tepsinin durumu korunur.
- Yeni uygulama hazır sinyalini vermezse önceki dosyaya dönme. Demo çevrimdışı kalır. Ses bağlantısı sırası, oyun modu ve EQ sınırları korundu.
- Ayrı test klasörlerinde başarılı kurulum, açılış hatasında geri dönüş ve değiştirilmiş paket reddi doğrulandı. Tepsi testleri ve canlı GitHub sorgusu geçti.

## 2.1.1 — Güncelleme durumunu izleme

[2.1.1 kaynakları](../history/v2.1.1) · [Güncelleyici ve imzalama](UPDATES.md)

- Sürüm güncelse tepsi menüsünde son başarılı denetimin saati görünür.
- Güncelleme günlüğü otomatik ve elle başlatılan denetimleri ayırır.
- Pencere, tepsi ve bağlantı günlüğündeki sürüm numarası çalışan EXE’den okunur. Tepsi testi sürümü ve saat gösterimini de denetler.
- v2.1.0 bu sürümü otomatik kurabilir. Önceki sürümlerde bir kez elle kurulum gerekir.

## 2.2.0 — Ayarlar, bildirimler ve elle kurulum

[2.2.0 kaynakları](../history/v2.2.0) · [Güncelleme tercihleri](UPDATES.md)

- Yüklü sürümün notları çevrimdışı okunabilir. Yeni sürümün notları denetim sırasında GitHub’dan alınır.
- Varsayılan seçenek yeni sürümü bildirir. **Şimdi güncelle** seçilene kadar kurulum paketi indirilmez.
- Otomatik kurulum ve yalnızca elle denetleme de seçilebilir. Önceki sürümdeki kapalı tercih korunur.
- Dişli simgesinde turuncu nokta, tepsi menüsünde kurulum seçeneği ve Windows bildirimi bulunur.

## 2.2.1 — Tepside bekleyen sürüm bilgisi

[Güncel kaynak](../src) · [Güncelleme tercihleri](UPDATES.md)

- Tepsi simgesinin üzerine geldiğinde bekleyen sürüm numarası ve pil değerleri birlikte görünür.
- Ayarlar ekranında yalnızca elle denetim seçiliyken bildirimlerin kapalı olduğu belirtilir.
- Bildirim isteği başarısız olursa sonraki arka plan denetiminde yeniden denenir. Günlük, Windows’a iletilen isteği ayrı kaydeder.
- **Bildir, ben kurayım** seçeneğinde paket yalnızca **Şimdi güncelle** ile indirilir.

## İndirme politikası

- Windows paketi yalnızca [güncel sürümde](https://github.com/ardacob/air5-control/releases/latest) sunulur.
- Eski EXE, ZIP veya eski sürümlere indirme bağlantıları eklenmez.
- Eski sürümlerin kaynakları ve açıklamaları yalnızca tarihçe olarak korunur.
- Ara BLE/GAIA/EQ araştırma araçları, APK ve kişisel tanılama logları dağıtıma dahil değildir.
