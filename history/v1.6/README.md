# Air5 Control 1.6

Bu klasör v1.6 etiketindeki kaynakları ve derleme betiğini korur.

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
