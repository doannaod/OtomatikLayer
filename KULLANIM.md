# Otomatik Layer 1.7.1 Kullanım Kılavuzu

## Kurulum

1. Çiziminizi kaydedin ve Inventor'u kapatın.
2. ZIP dosyasını bir klasöre çıkarın.
3. `Kur.cmd` dosyasını çalıştırın. Yönetici yetkisi gerekmez.
4. Inventor'u açın, bir IDW veya DWG çizimi açın.
5. **Otomatik Layer** sekmesinden **Layer Ata** düğmesine basın.

Düğme görünmezse: Tools > Add-Ins > Otomatik Layer. "Loaded" ve "Load Automatically" açık olmalı.

Dil, pencerenin sağ üstündeki dişli düğmesinden Türkçe veya English seçilir.

## Layer atama

1. **BOM Listesini Oku** ile montajın parça listesini açın.
2. Parçaları seçin, **Hedef Layer** adını yazın veya seçin, **Layer'a Ekle** deyin.
3. Benzer isimli parçalar (sadece ölçüsü farklı olanlar) birlikte atanır.
4. Bir montajın tamamını atarsanız içindeki bütün parçalar o layer'a gider.
5. **Uygula** ile atamalar çizime yazılır.
6. Çizimi normal şekilde kaydedin. Eklenti kendisi kaydetmez.

Atama planı çizimin içinde saklanır. Pencereyi kapatıp açtığınızda plan geri gelir.

**Otomatik Layer Atama:** Ayrı layer'da kalmasını istediğiniz ekipmanları işaretleyin. Kalan parçalar benzerliklerine göre gruplanır.

**Tüm Sayfalar / Aktif Sayfa:** Atamanın hangi sayfalara yapılacağını seçer.

## Layer listesi

- Her çizimin layer listesi ayrıdır. Bir çizimde yaptığınız değişiklik diğerlerini etkilemez.
- **Layer Özellikleri:** renk, kalınlık (mm) ve çizgi tipi.
- **LAS İçeri Al:** AutoCAD layer durumu dosyasından layer'ları alır.
- **LIN Seç:** ek çizgi tiplerini bir .LIN dosyasından alır.
- **Layerları Sıfırla:** sadece açık çizimin listesini ve planını temizler. Çizime önceden uygulanmış layer'lar yerinde kalır.

## DWG oluşturma

1. **AutoCAD'e Gönder** düğmesine basın.
2. Kayıt yerini ve DWG sürümünü seçin.
3. **DWG Oluştur** deyin. AutoCAD açılmaz, gerekmez.
4. İsterseniz **Aç** ile dosyayı açın.

Henüz uygulanmamış atamalar DWG'ye gitmez. Önce **Uygula** deyin.

Çeviri sırasında pencere birkaç saniye "yanıt vermiyor" görünebilir. Bekleyin, işlem kendiliğinden biter.

## Bilinen sınırlar

- Dosya yolu 260 karakterden uzun olmamalı (Inventor sınırı).
- Daha önce işlenmiş büyük çizimlerde Uygula biraz daha uzun sürebilir.

## Sorun olursa

- Kayıtlar: `%LOCALAPPDATA%\OtomatikLayer\Raporlar`
- Eski sürüm yedekleri: `%LOCALAPPDATA%\OtomatikLayer\Yedekler`
- Kurulum klasörü: `%APPDATA%\Autodesk\Inventor 2027\Addins\OtomatikLayer`
