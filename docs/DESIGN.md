# Air5 Control 2.2.1 için tasarım şeması

![ANC ve oyun modu açıkken örnek görünüm](images/main-window.png)

Sağ üstteki güneş ve ay düğmesi temayı değiştirir. [Beyaz Air5 Pro](https://soundpeats.com/products/soundpeats-air5-pro?variant=47592782070010) katalog görseli ImageGen ile hafifçe stilize edildi. Arka planı şeffaf olan PNG her iki EXE içinde yer alır.

![Açık temada beyaz Air5 Pro](images/light.png)

## Yerleşim

Ana pencere 948 × 644, minimum 800 × 556 mantıksal piksel. İki sütun arasındaki boşluk 36 piksel. Bir mod değiştirmek veya pil görmek için sayfa geçişi gerekmiyor.

| Bölge | İçerik ve davranış |
| --- | --- |
| Üst şerit | Dalga simgesi ve uygulama adı solda. Sağda Bluetooth kontrolü ve Windows ses çıkışı ayrı metinlerle gösterilir. |
| Sol yüzey | Model adı ve stilize ürün görseli. Sol, sağ ve kutu pili tek sırada, her biri yüzde ve doluluk çubuğuyla gösterilir. |
| Sağ sütun | ANC, Şeffaflık ve Normal için tek seçim. Aktif satırda turuncu onay işareti bulunur. Koyu temada satırı bakır rengi bir çerçeve çevreler. |
| Oyun modu | Dinleme modundan bağımsız anahtar. Açık ve Kapalı metinleri durumu renk olmadan da belirtir. |
| Alt şerit | İşlem sonucu, Yenile ve bağlantı düğmesi. Yazılım sürümü ile son okuma zamanı hemen üstte. |

## Koyu tema

Zemin `#101113`, metin `#F6F6F7`, kart `#1B1C20`, seçili kart `#35241E`, vurgu `#FF7848`, düşük pil `#FF9872`.

## Açık tema ve ortak tipografi

| Öğe | Değer |
| --- | --- |
| Zemin ve cihaz yüzeyi | Kırık beyaz `#FAF9F6` ve taş rengi `#F0EEE8` |
| Seçili mod | Grafit `#222321` |
| Anahtar ve simge | Turuncu `#FF602B` |
| İkincil yazı | Gri `#666460` |
| Kontrol bağlı | Yeşil `#248454` |
| Pil %20 veya altında | Koyu turuncu `#B63912` |
| Segoe UI | Model 40, pil 25, başlık 24, mod 17, açıklama 13 piksel |
| Köşe yarıçapı | Ürün yüzeyi 26, düğmeler 16 piksel |

## Durum örnekleri

![Şeffaflık açık, düşük pil ve kutu verisi eksik](images/transparency.png)

Kutu verisi alınmadığında çizgi görünür. Gerçek sıfır değeri yüzdeyle yazılır. Oyun modu okunamazsa anahtar kilitlenir. Bağlantı koptuğunda önceki değerler ve seçimler temizlenir.

![En küçük pencerede bağlantı bekleniyor](images/waiting.png)

## Görsel referanslar

- [Pinterest · EarPods Controller](https://tr.pinterest.com/pin/734086808035716672/) kulaklıkların birlikte sunumu ve birleşik pil satırı için fikir verdi.
- [Pinterest · Earbuds Controller 4](https://tr.pinterest.com/pin/570901690277435136/) açık yüzeyde üç dinleme modunun bir arada sunumuna örnek oldu.
- [Pinterest · Lenyes Smart](https://tr.pinterest.com/pin/695172892528931366/) sol, sağ ve kutu pilinin aynı anda okunmasını örnekliyor.
- [SOUNDPEATS Air5 Pro](https://soundpeats.com/products/soundpeats-air5-pro) gövde ve metal yüzey için görsel referans oldu. Simgeler vektörel olarak çizildi.

## Ayarlar

![Koyu temada Ayarlar](images/settings.png)

![Yeni sürüm bildirimi örneği](images/update-available.png)

Dişli ve tepsi menüsü aynı ekranı açar. Ok düğmesi veya Esc ile kulaklık ekranına dönülür. Görseller örnek verilerle üretildi.
