# Otomatik Layer 1.0.1 — Inventor 2027

**1.0.1 güncellemesi:** Canlı Uygula raporunda hatanın `Layer.AutomaticColor=False` satırında, çizgi atamaları başlamadan oluştuğu görüldü. Satır kaldırıldı; renk doğrudan Color özelliğine yazılır. Autodesk [AutomaticColor belgesi](https://help.autodesk.com/cloudhelp/2027/ENU/Inventor-API/files/Layer_AutomaticColor.htm), bu özelliğe yalnız True verilebildiğini ve Color atamasının otomatik olarak False yaptığını açıklar. Atama hatasından sonra pencere aynı layer planıyla yeniden açılır; ikinci bir hata raporu üretilmez. Güncellemek için Inventor kapalıyken bu paketin Kur.cmd dosyasını çalıştırın. Başlıkta v1.0.1 görünmelidir.

Amaç: IDW/DWG çizim görünüşlerindeki parça ailelerini Inventor'da layer'lara ayırmak; AutoCAD'e geçince tek tek kalem ayırma işini azaltmak.

Bu paket derlenmiş, kurulabilir bir Inventor Add-In içerir. iLogic komutu yapıştırılmaz. DLL .NET 10 / Windows x64 için Inventor 2027 API'sine karşı derlenmiştir. Kaynak kodu `Kaynak` klasöründedir; ilave yazılım veya SDK kurulumu kullanmak için gerekli değildir.

## Kurulum

1. Çiziminizi kaydedin ve **Inventor'u kapatın**.
2. ZIP indirdiyseniz tamamını bir klasöre çıkarın.
3. **Kur.cmd** dosyasına çift tıklayın. Yönetici olarak çalıştırmanız gerekmez.
4. “KURULUM TAMAMLANDI” yazısını gördükten sonra Inventor 2027'yi açın.
5. IDW/DWG teknik resminizi açın. Üstte **Otomatik Layer → Layer Ata** düğmesini kullanın.

Sekme görünmüyorsa **Tools → Add-Ins** bölümünde **Otomatik Layer** kaydını bulun. **Loaded / Load Automatically** seçeneklerini açın. Engellenmiş görünüyorsa bu eklentinin engelini kaldırın. Yeniden başlatın. Listede de yoksa aşağıdaki elle kurulumu kontrol edin. Autodesk'in yerel eklenti yükleme güvenliği nedeniyle ilk açılışta bu işlem gerekebilir.

Elle kurulum: **Eklenti** klasörünün içindeki dosyaları şu klasöre birlikte kopyalayın:

```text
%APPDATA%\Autodesk\Inventor 2027\Addins\OtomatikLayer\
```

Klasörde en az **OtomatikLayer.addin** ve **OtomatikLayer.dll** birlikte bulunmalıdır. ZIP'in veya Kaynak klasörünün içinde kalmaları yeterli değildir. Eklenti dosyasına çift tıklamak kurulum değildir.

Kaldırmak için Inventor kapalıyken **Kaldir.cmd** çalıştırılır. Bu, çizimleri veya tek kalem tercihlerini silmez.

## Kullanım

1. **Parçaları Tara**: Seçili sayfa kapsamındaki kaynak modeller okunur. Varsayılan kapsam **Tüm sayfalar**dır. Birden çok görünüşte aynı montaj varsa yerleşim sayısı görünüş sayısıyla çarpılmaz.
2. **Tek Kalem Montajlar**: Aynı çizimde ilk taramadan sonra bu pencere kendiliğinden açılır. Makine, pompa veya vana gibi bütün kalmasını istediğiniz montajları işaretleyip **Tamam** deyin. Bütün gruplar açılsın istiyorsanız işaretlemeden Tamam deyin. “Satın alınmış”, “Normal”, üretici veya ekipman türü aranmaz. Aynı ad ailesindeki diğer yerleşimler de işaretlenir. Borulama grupları gibi içine girilmesini istediğiniz montajları işaretlemeyin. Vazgeç derseniz program montaj sınırını tahmin etmez; atamaya geçmeden bu seçim tekrar açılır. Sonraki değişiklikler için üstteki **Tek Kalem Montajlar** düğmesi kullanılır.
3. Ana ekranda yalnız tek kalemler ve diğer grupların içinden toplanmış parça aileleri görünür. Aynı aile farklı borulama gruplarında olsa da çaplarından bağımsız tek satırda birleşir.
4. Bir aileyi seçin; hedef layer adını yazın veya açılır listeden bu oturumda oluşturduğunuz adı seçin. Renk ve çizgi tipini seçip **Layer'a Ekle** düğmesine basın. Örneğin flanş ve redüksiyona aynı **Fittings** adını verebilirsiniz.
5. İsterseniz **Otomatik Layer Ata** düğmesine basın. Taranan **bütün atanmamış ailelere**, ekrandaki arama/filtreyi dikkate almadan, **Layer1, Layer2…** verir. Elle verilmiş atamalar korunur. Tek kalem bir makinenin bütün alt parçaları onun tek layer'ına gider. Otomatik atama renk olarak siyah ve çizgi tipi olarak Continuous kullanır.
6. **Uygula** düğmesi planı çizime yazar. Atanmış segmentlerin layer adları geri okunarak doğrulanır. Başarısızlıkta işlem Inventor transaction'ı ile geri alınır. Başarı mesajından sonra çizimi siz kaydedersiniz.
7. Kullandığınız normal yöntemle AutoCAD DWG dışa aktarımını yapın. AutoCAD'de layer adlarını ve kalınlıklarını düzenleyin; isterseniz LAYTRANS eşleştirmenizi kullanın.

### Örnek sahiplik

```text
Grup A / Flanş DN100       → Fittings
Grup B / Flanş DN250       → Fittings
Makine (Tek Kalem seçili)  → Ekipman
  Makinenin iç flanşı      → Ekipman
  Makinenin diğer parçaları→ Ekipman
```

Makinenin iç flanşı genel flanş ailesine girmez. Genel flanş ataması makinenin içindeki atamayı bozmaz. İç içe işaretli montajlarda en üstteki tek kalem montaj geçerlidir.

## Ekran davranışları

- Başlangıçta layer adı veya otomatik atama yoktur. Çizimdeki mevcut layer'lar isim geçmişi olarak yüklenmez.
- Varsayılan **Atanmayanlar** listesinde atadığınız aile kaybolur. **Tümü** veya soldaki layer adından yeniden ulaşabilirsiniz. Aynı hedef layer'a verilenler birlikte sıralanır.
- **Sıfırla**, planı ve oluşturulan bütün isim geçmişini temizler. Gerçek çizimde daha önce uygulanmış layer'ları silmez; tek kalem tercihlerini korur.
- **Atamayı Kaldır** yalnız ilgili ailenin ekran planını kaldırır. Çizimdeki mevcut layer'ı değiştirmez.
- **Tek Kalem Montajlar → İşaretleri Temizle** ile makine sınırları ayrıca temizlenebilir. Sınır değişince artık listelenmeyen ailenin planı kaldırılır; dışarıda hâlâ var olan ailelerin ataması korunur.
- Tek kalem tercihleri aynı çizim için kullanıcı hesabına kaydedilir. Layer isimleri ve atama planı pencere kapanınca hatırlanmaz. Tercihler model dosyasının adını veya BOM yapısını değiştirmez.
- Aynı hedef layer'ı paylaşan ailelerin renk ve çizgi tipi ortaktır. Renk değişikliğini **Layer'a Ekle** ile kaydedin.
- **Ağaçta Bul**, ailenin ilk yerleşimine ait Inventor ağaç düğümünü görünür yapmayı dener; çizim geometrisini tarayarak vurgulama yapmaz. Bazı görünüşlerde düğüm bulunamazsa bu durum alt satırda bildirilir.
- **Parçaları Tara** tekrar çalıştırıldığında eski plan ve isimler temizlenir. Kapsam değiştirildiğinde yeniden tarama gerekir.
- Bu sürüm gerçek layer adlarına **TEST_ eklemez**.

## İsimler nasıl gruplanır?

Modelin **Part Number** alanı; boşsa dosya adı kullanılır. Bu, BOM'daki adlandırmayla uyumludur. ISO/DIN/ASME gibi standart kodları korunur; DN, PN, çap × kalınlık, uzunluk ve yerleşim tekrarları ayrıştırılır. Örneğin ISO 4200 76.1x2.9–150 ile ISO 4200 457x5–600 aynı aileye girer. Açıklama bilgisi aramada ve satır ipucunda gösterilir.

Anlamı olmayan tedarikçi kodlarından bir parçanın “vana” olduğu tahmin edilmez. Tamamen farklı adlandırılmış dosyaların aynı ürün olduğu garanti edilemez; farklı ailelere aynı layer adı verilerek birleştirilebilir. Sayısal model kodları sırf sayı oldukları için silinmez.

## Çizim ve DWG kapsamı

Kaynak IPT/IAM model görünüşlerinin çizgi segmentleri işlenir. Ölçüler, notlar, antet, taramalar ve elle çizilmiş eskizler aile sınıflandırmasına katılmaz. Model ve BOM değişmez. Çizim kaydedilmez; atama, renk ve çizgi tipi çizimi değiştirdiği için başarılı işlemden sonra sizin kaydetmeniz gerekir.

Atama sırasında seçili ailelerin önceki layer'ları zorlanarak değiştirilir. Çizgi renk/çizgi tipi/kalınlık geçersiz kılmaları temizlenerek layer özelliklerinin kullanılmasına geçilir. Başka ailelerin çizgileri değiştirilmez. Var olan aynı isimli layer kullanılır ve seçilen renk/çizgi tipi ona da uygulanır; dolayısıyla o layer'daki diğer nesneler de bu layer özelliklerinden etkilenir.

Eklenti DWG çeviricisinin ayarlarını değiştirmez. Özel dışa aktarma eşleştirmeniz farklı Inventor layer'larını aynı DWG layer'ına topluyorsa bu eşleştirmeyi kaldırın. AutoCAD'de nesne özellikleri layer kalınlığını bastırıyorsa kendi çalışma düzeninizde ByLayer ayarını kontrol edin. Bu paketin canlı Inventor yüklemesi ve AutoCAD DWG sonucu henüz bu oturumda doğrulanmadı; bu gerçek kullanım kontrolü kurulumdan sonra yapılacaktır.

IPN kaynakları desteklenmez. Eksik model bağlantısında işlem sessizce atlanmaz; tarama durur ve neden gösterilir. Aynı kaynak dosyanın farklı model durumları tek kapsamda birlikteyse yanlış eşleştirmeyi önlemek için ayrı çizimde işlenmesi istenir. Bastırılmış ve sanal bileşenler tarama notlarında bildirilir.

## Raporlar ve tercihler

```text
%LOCALAPPDATA%\OtomatikLayer\Raporlar\
%LOCALAPPDATA%\OtomatikLayer\MontajTercihleri\
```

Başarı raporunda her aile, yerleşim, görünüş, layer ve doğrulanan çizgi sayısı bulunur. Kaynak dosyaları ağdaysa raporda bu yollar da yer alır; raporlar yalnız bilgisayarınızda tutulur. İnternet bağlantısı veya hesap girişi yoktur.

## Teknik kaynaklar

Eklenti manifesti, kullanıcı kurulum konumu ve ribbon bağlantısı Autodesk'in [Creating an Add-In](https://help.autodesk.com/cloudhelp/2026/ENU/Inventor-API/files/CreatingAnAddIn_Overview.htm) belgesine göre hazırlanmıştır. Çizim ataması [DrawingCurveSegment.Layer](https://help.autodesk.com/cloudhelp/2024/ENU/Inventor-API/files/DrawingCurveSegment_Layer.htm) ve [DrawingView.DrawingCurves](https://help.autodesk.com/cloudhelp/2023/ENU/Inventor-API/files/DrawingView_DrawingCurves.htm) API'lerini kullanır.
