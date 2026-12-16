# Güncelleme ve sürüm yayımlama

## Kullanıcı için

v2.2.0 ile **Bildir, ben kurayım** varsayılan tercihtir. Önceki sürümde otomatik denetim kapalıysa **Yalnızca elle denetle** seçilir. **Otomatik kur** seçeneğiyle arka planda kurulum açılabilir. Kullanıcı tercihi HKCU\\Software\\Air5Control altındaki UpdatePolicy değerinde saklanır.

Açılıştan 20 saniye sonra ve her altı saatte bir denetim yapılır. Windows bildirimi oturumda aynı sürüm için bir kez istenir. Windows bildirimleri sessize alınmışsa dişli üzerindeki nokta ve tepsi menüsündeki sürüm görünür kalır. **Güncellemeleri denetle** yalnızca sürüm bilgisini ve notları alır. **Şimdi güncelle** GitHub’ı yeniden denetler. Sürüm değişmişse yeni notları gösterir ve yeniden onay bekler. Yüklü sürümün özeti EXE içinden, yeni sürümün notları GitHub’dan düz metin olarak gösterilir.

Demo ve önizleme ağ isteği yapmaz. Bu özellik yalnızca Air5 Control’ü günceller. Kulaklık firmware’ine veya EQ ayarlarına yazmaz.

Kurulum aynı dizindeki Air5-Control.exe dosyasını değiştirir. Pencere açıksa yeni uygulama görünür açılır. Tepsideyse gizli başlar. Ayarlar kullanıcı hesabında tutulur. Bu işlem demo, belgeler veya kaynakları güncellemez.

**Kurtarma.** Yeni süreç 30 saniye içinde hazır sinyali vermezse veya başlangıçta kapanırsa yardımcı süreç Air5-Control.exe.previous dosyasını geri yüklemeyi dener. Geri yükleme sonrası ilk otomatik kontrol altı saat ertelenir. Uygulama açılmazsa update.log dosyasını incele. Uygulama ve yardımcı süreç kapalıyken bozuk EXE’yi ayrı bir yere taşı ve sağlam yedeğin adını Air5-Control.exe yap. Yedek yoksa [son paketi](https://github.com/ardacob/air5-control/releases/latest) temiz bir klasöre çıkar.

v2.2.1 ile tepsi simgesinin üzerine geldiğinde pil değerlerinin yanında bekleyen sürüm görünür. `NOTIFICATION_REQUESTED` kaydı Windows’a yapılan bildirim çağrısının hatasız döndüğünü belirtir. Windows bildirimi sessize alabilir. Çağrı başarısız olursa uygulama bir sonraki arka plan denetiminde tekrar dener.

## Doğrulama

- Sabit adres `https://api.github.com/repos/ardacob/air5-control/releases/latest` üzerinden HTTPS kullanılır. Taslaklar, ön sürümler ve mevcut sürümden daha eski veya eşit etiketler kurulmaz.
- Etiket `vX.Y.Z` biçimindedir. ZIP ve ayrı imza için depo, URL, boyut ve GitHub SHA-256 değerleri denetlenir. ZIP en fazla 32 MiB olabilir. RSA-3072 PKCS#1 v1.5 ve SHA-256 doğrulaması uygulamaya gömülü açık anahtarla yapılır. EXE’lerde Authenticode imzası yoktur.
- Yalnızca `Air5-Control/Air5-Control.exe` okunur. Derleme adı ve sürüm etiketi eşleşmelidir. Yardımcı süreç ana işlem kapandıktan sonra imzayı yeniden denetler, dosyayı atomik olarak değiştirir ve yeni uygulamanın hazır sinyalini bekler.
- v2.1.1 ile update.log içinde CHECK_AUTO otomatik, CHECK_MANUAL elle başlatılan denetimi belirtir. Günlükte CURRENT güncel sürümü, INSTALLED başarılı kurulumu, ROLLBACK geri yüklemeyi belirtir. Ağ hatası uygulamayı kapatmaz. Denetim GitHub’a sürüm bilgisini içeren bir User-Agent gönderir. Kimlik doğrulaması gerekmez.

## Yayıncı için

1. Air5.cs içindeki AssemblyVersion değerini X.Y.Z.0 olarak ayarla. Sürüm numarası bu değerden okunur. InstalledNotes metnini yeni sürüme göre düzenle. Belgeler, sürüm geçmişi ve ekran görüntülerini güncelle.
2. Windows PowerShell 5.1 ile temiz bir çalışma kopyasında aşağıdaki komutları çalıştır. Test-Update.ps1 geçici anahtar ve ayrı test uygulamalarıyla başarılı kurulum, başlatma hatası ve dosya değişikliği senaryolarını dener.
3. Package.ps1 mevcut Windows kullanıcısının CNG deposundaki Air5Control-Release-Signing-v1 anahtarını kullanır. Özel anahtar depoda veya ZIP’te bulunmaz. İmzalamadan önce derlemeyi ve kaynakları gözden geçir. Anahtar değişiminde önce eski anahtarla imzalanmış bir geçiş sürümü gerekir. Anahtar kaybedilirse kullanıcılar yeni güven anahtarını içeren sürüme elle geçmelidir.

~~~powershell
.\Derle.ps1
.\scripts\Test.ps1 -IncludeTray
.\scripts\Test-Update.ps1
.\scripts\Package.ps1 -Destination "$PWD\artifacts\release"
~~~

4. İlgili commit için GitHub Releases’ta vX.Y.Z etiketiyle kararlı bir sürüm oluştur. Air5-Control-win-portable.zip, Air5-Control-win-portable.zip.sig ve SHA256SUMS.txt dosyalarını birlikte yükle ve sürümü Latest olarak yayımla. GitHub Actions derleme çıktısı dağıtım paketi olarak kullanılmaz.
5. Yayımlanan sürümün ana EXE’siyle `Air5-Control.exe --check-update` çalıştır. Bu denetim aynı sürümün paketini de doğrular ve kurulum yapmaz. update.log içinde beklenen VERIFIED satırını gör. Önceki sürümlerin etiketleri, notları ve kaynakları korunur. Yalnızca güncel Windows paketinin indirmesi sunulur.
