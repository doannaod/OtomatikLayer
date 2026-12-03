# Otomatik Layer — Inventor 2027 Eklentisi

> **English:** An add-in for Autodesk Inventor 2027. It puts the parts of a drawing on layers automatically, based on the assembly's BOM, and exports the drawing to DWG with those layers. The interface is available in English.
>
> **Download:** [OtomatikLayer.zip](https://github.com/doannaod/OtomatikLayer/releases/latest/download/OtomatikLayer.zip) — unzip it, close Inventor, and run `Kur.cmd`. To uninstall, run `Kaldir.cmd`.

Autodesk Inventor 2027 için bir eklenti. Çizimdeki parçaları montajın BOM listesine göre gruplar, her gruba bir layer atar ve çizimi bu layer'larla DWG olarak dışa aktarır.

- **Platform:** Inventor 2027, Windows x64, .NET 10
- **Dil:** Arayüz Türkçe ve English. Seçim, pencerenin sağ üstündeki dişli düğmesinden yapılır.

## Ne yapar

1. Açık çizimin montajından BOM satırlarını okur ve bir montaj ağacı olarak gösterir. Ağaçta parça numarası, küçük resim, adet ve açıklama sütunları vardır.
2. Seçilen parçalara veya parça ailelerine hedef layer atanır. Benzer adlı parçalar aile olarak birlikte atanabilir.
3. Layer listesi ve atama planı çizimin içinde saklanır. Pencere kapatılıp açıldığında plan geri gelir.
4. **Uygula** planı çizimdeki çizgilere yazar. Değişiklikler tek işlemde yapılır, hata olursa geri alınır.
5. **DWG Oluştur**, Inventor'un kendi DWG çeviricisiyle dosyayı üretir. Layer renkleri, kalınlıkları ve çizgi tipleri DWG'ye taşınır. AutoCAD'in kurulu olması gerekmez.

## Kurulum

1. Inventor'u kapatın. Inventor açıkken kurulum çalışmaz.
2. `Kur.cmd` dosyasını çalıştırın.
3. Inventor'u açın ve eklenti penceresini başlatın. Pencere başlığında sürüm numarası görünür.

- **Kaldırma:** `Kaldir.cmd`
- **Kurulum klasörü:** `%APPDATA%\Autodesk\Inventor 2027\Addins\OtomatikLayer`
- **Eski sürüm yedekleri:** `%LOCALAPPDATA%\OtomatikLayer\Yedekler`

Ayrıntılı kullanım için [KULLANIM.md](KULLANIM.md) dosyasına bakın.

## Klasör yapısı

| Yol | İçerik |
|---|---|
| `Eklenti/` | Derlenmiş eklenti (`OtomatikLayer.dll`) ve Inventor manifesti (`OtomatikLayer.addin`) |
| `Kaynak/` | C# kaynak kodu ve proje dosyası |
| `Kur.cmd`, `Kur.ps1` | Kurulum betiği |
| `Kaldir.cmd`, `Kaldir.ps1` | Kaldırma betiği |
| `KULLANIM.md` | Kullanım kılavuzu |
| `SURUM.txt` | Sürüm notları |
| `TEST_RAPORU.md` | Gerçek Inventor 2027 üzerindeki test sonuçları |
| `SHA256SUMS.txt` | Paket dosyalarının sağlama değerleri |

## Derleme

`Kaynak/OtomatikLayer.csproj` dosyasının derlenmesi için şunlar gerekir:
- .NET 10 SDK
- Inventor 2027'nin `Autodesk.Inventor.Interop.dll` ve `stdole.dll` dosyaları

Inventor varsayılan klasörde değilse yolu `InventorBin` özelliğiyle verin:

```
dotnet build Kaynak/OtomatikLayer.csproj -c Release -p:InventorBin="D:\Autodesk\Inventor 2027\Bin"
```

## Sürümler

Her sürüm bir git etiketiyle (`v1.0.0` … `v1.7.1`) işaretlidir.
- Etiketleri listelemek için: `git tag`
- Bir sürüme geçmek için: `git checkout v1.6.4`
- İki sürümü karşılaştırmak için: `git diff v1.6.4 v1.7.0`

| Sürüm | Öne çıkan değişiklik |
|---|---|
| 1.0.x | BOM'a göre layer atayan ilk sürüm |
| 1.1.0 | Yeni yerleşim, dil seçimi, küçük resimler, ilerleme ekranı |
| 1.2.0 | Çoklu seçim ve toplu atama |
| 1.3.0 | Ayrıntılı ilerleme ve kayıt |
| 1.4.0 | 256'lık gruplarla hızlı toplu atama |
| 1.5.x | BOM montaj ağacı, filtreler, çizim içinde kalıcı plan |
| 1.6.x | Çizime özel layer listesi, yeni DWG penceresi, Inventor çeviricisiyle DWG |
| 1.7.0 | Kararlılık: thumbnail, çok sayfalı çizim, hız ve DWG çizgi tipi düzeltmeleri |
| 1.7.1 | Liste boş kalmaz; thumbnail'ler DWG aktarımı ve tekrar açma sonrasında da görünür |

## Sorun giderme

- **Kayıtlar:** Eklentinin `Raporlar` klasörüne yazılır. Thumbnail hataları `Thumbnail_YYYYMMDD.txt` dosyasındadır.
- **Kurulum durursa:** Inventor standart klasörde (`C:\Program Files\Autodesk\Inventor 2027`) olmayabilir. Elle kurulum adımları KULLANIM.md içindedir.
- **Siyah ekran veya Windows'un kapanması:** Bir eklenti Windows'u kapatamaz. Bu genelde donanım veya sürücü kaynaklıdır. Olay Görüntüleyicisi'nde şu kayıtlara bakın: Kernel-Power 41, BugCheck 1001, WHEA, Display 4101. Ayrıca `C:\Windows\Minidump` klasörünü kontrol edin.

## Inventor 2027 API notları

Testlerde doğrulanan davranışlar:
- `DrawingCurve.Color` her zaman çizginin görünen rengini verir.
- `ColorSourceType == kLayerColorSource` ise renk elle değiştirilmemiştir.
- Aktif olmayan sayfalardaki görünüşler okunurken `E_FAIL` hatası alınabilir. Okumadan önce sayfa aktif edilmelidir.
- 260 karakterden uzun dosya yolları açılmaz.
- `IPictureDisp` nesnesi başka bir işleme (process) aktarılamaz.
