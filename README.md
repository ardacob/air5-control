# Air5 Control

**SOUNDPEATS Air5 Pro için Windows sistem tepsisi uygulaması.**

[English](README.en.md) · [v2.2.1 Windows paketini indir](https://github.com/ardacob/air5-control/releases/latest/download/Air5-Control-win-portable.zip) · [Sürüm geçmişi](docs/RELEASE-HISTORY.md) · [Sorun giderme](docs/TROUBLESHOOTING.md) · [Protokol](docs/PROTOCOL.md)

Kulaklıkların ve şarj kutusunun pilini görüntüle. ANC, Şeffaflık, Normal ve oyun modunu pencereden veya tepsiden değiştir. Uygulama EQ ayarlarına dokunmaz. Bu bağımsız projenin SOUNDPEATS ile bağlantısı yoktur.

![Air5 Control v2.2.1 koyu tema ve örnek pil değerleri](docs/images/main-window.png)

**v2.2.1** ile tepsi simgesinin üzerine geldiğinde pil değerlerinin yanında bekleyen sürümü de görürsün. [Ayarlar](docs/images/settings.png) ekranında **Bildir, ben kurayım** seçeneğiyle yeni sürüm uyarısı alabilirsin.

[Açık tema](docs/images/light.png) · [Düşük pil](docs/images/transparency.png) · [Bağlantı beklerken](docs/images/waiting.png) · [Tasarım](docs/DESIGN.md)

## İndir ve çalıştır

1. Eski sürüm açıksa tepsi menüsünden **Çıkış** yap. [Releases](https://github.com/ardacob/air5-control/releases/latest) bölümündeki taşınabilir ZIP paketini indir.
2. ZIP'i uygulamayı tutacağın kalıcı klasöre çıkart.
3. Kulaklığı Windows Bluetooth ayarlarında eşleştir.
4. **Air5-Control.exe** dosyasını çalıştır. Yönetici yetkisi gerekmez.

Uygulama doğrudan sistem tepsisinde açılır. Simge gizliyse saatin yanındaki gizli simgeler bölümüne bak. İndirme paketindeki EXE kod imzalı değildir.

**Demo** için aynı paketteki **Air5-Demo.exe** dosyasını aç. Örnek verilerle çalışır, Bluetooth bağlantısı kurmaz ve başlangıç ayarını değiştirmez. Ana uygulamada güneş veya ay düğmesiyle tema değiştirebilirsin. Seçimin bir sonraki açılış için saklanır.

## Ayarlar ve güncellemeler

v2.0.1 ve önceki sürümlerden geçiş için yukarıdaki adımları bir kez uygula. **Air5-Control.exe** adını koru ve yazma iznin olan bir klasör kullan.

Sağ üstteki dişliye veya tepside **Ayarlar ve sürüm notları** seçeneğine tıkla. Yüklü sürümün notları çevrimdışı da okunabilir.

| Tercih | Yeni sürüm çıktığında |
| --- | --- |
| **Bildir, ben kurayım** (varsayılan) | Windows bildirimi ve dişlide turuncu nokta görünür. Notları incele, istediğin zaman **Şimdi güncelle** düğmesine bas. |
| Otomatik kur | Uygulama arka plan denetiminde bulduğu paketi doğrular ve kendini yeniden başlatır. |
| Yalnızca elle denetle | Arka plan denetimi yapılmaz. |

- **Güncellemeleri denetle** yalnızca sürüm bilgisini ve notları getirir. [Yeni sürüm ekranı örneği](docs/images/update-available.png)
- Arka plan denetimleri açılıştan 20 saniye sonra ve altı saatte bir yapılır. Önceden otomatik denetimi kapatanlarda yalnızca elle denetim seçilir.
- Güncellenen dosya yalnızca ana EXE’dir. Tema, başlangıç tercihi ve günlükler korunur. Demo ve kaynak dosyaları için tam paketi indir.
- Yeni sürüm açılmazsa uygulama önceki EXE’yi geri yüklemeyi dener. [Doğrulama ve yayın süreci](docs/UPDATES.md)

## Özellikler

| Kontrol | Davranış |
| --- | --- |
| ANC / Şeffaflık / Normal | Mod değişikliğini cihazdan tekrar sorgulayarak doğrular |
| Oyun modu | Aç/kapat; geçerli durum yanıtı yoksa düğme etkinleşmez |
| Pil | Sol, sağ ve cihaz bildiriyorsa şarj kutusu |
| Sistem tepsisi | Modlar, oyun modu, pil, yenileme, yeniden bağlantı |
| Otomatik başlatma | Geçerli kullanıcı oturumuyla açılır; menüden kapatılabilir |
| Yeniden bağlantı | Önce Windows ses çıkışını bekler, sonra BLE kontrol kanalını açar |
| Tanılama | Yerel connection.log, air5.log ve update.log dosyaları |

Pil ve mod bilgileri yaklaşık 30 saniyede bir yenilenir. Kutu pili canlı, bağımsız bir kutu ölçümü değil; kulaklığın bildirdiği son değerdir. Bilgi alınamazsa yüzde yerine tire gösterilir.

## Kullanım

- Simgeye **çift tık**: ana pencere.
- Simgeye **sağ tık**: hızlı kontroller ve pil bilgileri.
- Penceredeki **X / küçült**: sistem tepsisine gizle.
- **Windows ile başlat**: otomatik başlatmayı aç/kapat.
- **Çıkış**: uygulamayı tamamen kapat.

İlk normal çalıştırmada otomatik başlatma varsayılan olarak etkinleşir; daha sonra kapatırsan tercihin korunur. EXE'yi taşırsan yeni konumdan bir kez çalıştır. Uygulamayı silmeden önce otomatik başlatmayı kapat.

## Önce ses, sonra kontrol

BLE kontrol bağlantısı, Windows ses bağlantısı ile aynı şey değildir. Erken BLE bağlantısı cihazdaki ses bağlantısının geri gelmesini etkileyebildiği için uygulama v1.6’dan beri şu sırayı izler.

1. Windows'un Air5 Pro ses çıkışını etkin göstermesini bekle.
2. Aynı çıkışın en az 8 saniye kararlı görünmesini bekle.
3. BLE kanalını aç ve pil/mod bilgilerini sorgula.
4. Ses çıkışı kaybolursa BLE kaynaklarını bırak; tekrar ses bağlantısını bekle.

Kontrol 3 saniyede bir yapılır; başarısız işlemlerden sonra en az 15 saniye beklenir. Elle **Bağlan** da ses beklemesini atlamaz. Uygulama Windows Bluetooth radyosunu, eşleştirmeyi veya varsayılan ses aygıtını değiştirmez.

## Uyumluluk ve sınırlar

- **Windows**, .NET Framework 4.8 ve Windows Bluetooth desteği gerekir.
- **SOUNDPEATS Air5 Pro** ile, cihaz adı SOUNDPEATS Air5 Pro olacak şekilde geliştirilmiştir.
- Air5, Air5 Lite, Air5 Pro+ ve diğer modeller destekleniyor kabul edilmez.
- İki aynı adlı kulaklık bulunursa bağlantı yapılmaz.
- EQ, adaptif EQ, ana kazanç veya firmware yazılmaz. Profil içeriği okunup yedeklenmez.
- Normal modda basın ANC'ye göre azalması kulaklığın dokunmatik kontrolünde de gözlenmiştir; uygulama bunu EQ ile telafi etmez.
- Oyun modu için belirli bir gecikme değeri vaat edilmez. Bu projede gecikme ölçümü yapılmadı.
- Etkin ses çıkışı görülmesi, varsayılan çıkışın seçildiğini veya gerçekten ses duyulduğunu tek başına kanıtlamaz.

## Kaynaktan derle

Ek NuGet bağımlılığı veya Visual Studio projesi yoktur. Windows PowerShell 5.1 kullan:

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Derle.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Test.ps1
~~~

Derleme .NET Framework CodeDOM, WPF/Windows Forms ve Windows WinMetadata referanslarını kullanır. Derleme kök klasörde Air5-Control.exe ve Air5-Demo.exe üretir. XAML, ürün görseli, simge ve manifest EXE içine gömülür.

## Doğrulama

**v2.0.1** için Air5 Pro üzerinde üç dinleme modu, oyun modunu açıp kapatma ve üç pil değeri doğrulandı. Kullanıcı sesin geldiğini doğruladı.

v1.6; Air5 Pro, firmware **S1_20250410_V2.2** ile kullanıcı tarafından doğrulandı: pil, ANC/şeffaflık/Normal, tepsi, kutuya koyup çıkarma sonrası otomatik ses ve kontrol bağlantısı, video sesi ve oyun modu.

Otomatik testler ses bekleme sırasını, kopma sonrası sıfırlamayı, paket sınırlarını, durum ayrıştırmayı ve tepsi davranışlarını kapsar. Donanım testi yerine geçmez. Ayrıntılar [mimari notlarında](docs/ARCHITECTURE.md).

## Gizlilik ve kaldırma

Sürüm denetimi ve indirme için GitHub’a HTTPS isteği yapılır. Telemetri, cihaz bilgisi veya günlük gönderilmez. Windows'un Bluetooth iletişimi kullanılır. Yerel loglar pil/mod durumlarını ve hata ayrıntılarını içerebilir; paylaşmadan önce incele.

Otomatik başlatma kayıtları yalnızca mevcut kullanıcıdadır:

- HKCU\Software\Microsoft\Windows\CurrentVersion\Run → Air5Control
- HKCU\Software\Air5Control → StartupEnabled, UpdatePolicy ve Theme

Otomatik başlatmayı menüden kapat, **Çıkış** yap ve uygulama klasörünü sil. Tercih kaydı küçük bir kullanıcı ayarı olarak kalabilir.

## Bütün sürümler

[Ayrıntılı sürüm geçmişi](docs/RELEASE-HISTORY.md), 1.0–2.2.1 arasındaki her sürümün içeriğini, neden değiştiğini ve test sonuçlarını açıklar. [Eski kaynaklar](history/README.md) tarihçe olarak korunur. Çalıştırılabilir indirme bağlantısı yalnızca son sürüme aittir.

## Katkı ve lisans

Hata bildirirken sürümü, Windows sürümünü, firmware'i, yeniden üretme adımlarını ve gerekirse kişisel bilgilerden arındırılmış log bölümünü ekle. APK, kişisel cihaz kimlikleri veya tam sistem dökümleri gönderme.

[Kodun MIT lisansı](LICENSE). [Ürün görselinin kaynağı](docs/DESIGN.md). Protokol gözlemleri [docs/PROTOCOL.md](docs/PROTOCOL.md) içinde açıklanmıştır. SOUNDPEATS ve ürün adları ilgili sahiplerine aittir.
