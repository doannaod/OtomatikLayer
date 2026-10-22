# Otomatik Layer 1.3.0 — Inventor 2027

Amaç: IDW/DWG çizim görünüşlerindeki parça ailelerini Inventor'da layer'lara ayırmak; AutoCAD'e geçince tek tek kalem ayırma işini azaltmak.

Bu paket derlenmiş, kurulabilir bir Inventor Add-In içerir. iLogic komutu yapıştırılmaz. DLL .NET 10 / Windows x64 için Inventor 2027 API'sine karşı derlenmiştir. Kaynak kodu `Kaynak` klasöründedir; ilave yazılım veya SDK kurulumu kullanmak için gerekli değildir.

## Kurulum

1. Çiziminizi kaydedin ve **Inventor'u kapatın**.
2. ZIP indirdiyseniz tamamını bir klasöre çıkarın.
3. **Kur.cmd** dosyasına çift tıklayın. Yönetici olarak çalıştırmanız gerekmez.
4. “KURULUM TAMAMLANDI” yazısını gördükten sonra Inventor 2027'yi açın.
5. IDW/DWG teknik resminizi açın. Üstte **Otomatik Layer → Layer Ata** düğmesini kullanın.

Pencere başlığında **v1.3.0** görmelisiniz. Kurulum mevcut eklentiyi günceller; eski eklenti klasörü yerel yedeklere taşınır. Çizim dosyalarına ve tek kalem tercihlerine dokunulmaz.

Sekme görünmüyorsa **Tools → Add-Ins** bölümünde **Otomatik Layer** kaydını bulun. **Loaded / Load Automatically** seçeneklerini açın. Engellenmiş görünüyorsa bu eklentinin engelini kaldırın. Yeniden başlatın. Listede de yoksa aşağıdaki elle kurulumu kontrol edin. Autodesk'in yerel eklenti yükleme güvenliği nedeniyle ilk açılışta bu işlem gerekebilir.

Elle kurulum: **Eklenti** klasörünün içindeki dosyaları şu klasöre birlikte kopyalayın:

```text
%APPDATA%\Autodesk\Inventor 2027\Addins\OtomatikLayer\
```

Klasörde en az **OtomatikLayer.addin** ve **OtomatikLayer.dll** birlikte bulunmalıdır. ZIP'in veya Kaynak klasörünün içinde kalmaları yeterli değildir. Eklenti dosyasına çift tıklamak kurulum değildir.

Kaldırmak için Inventor kapalıyken **Kaldir.cmd** çalıştırılır. Bu, çizimleri veya tek kalem tercihlerini silmez.

## Kullanım

1. **Parçaları Tara**: Seçili sayfa kapsamındaki kaynak modeller okunur. Varsayılan kapsam **Tüm Sayfalar**dır. Birden çok görünüşte aynı montaj varsa yerleşim sayısı görünüş sayısıyla çarpılmaz.
2. **Tek Kalem Montajlar**: Aynı çizimde ilk taramadan sonra bu pencere kendiliğinden açılır. Makine, pompa veya vana gibi bütün kalmasını istediğiniz montajları işaretleyip **Tamam** deyin. Bütün gruplar açılsın istiyorsanız işaretlemeden Tamam deyin. “Satın alınmış”, “Normal”, üretici veya ekipman türü aranmaz. Aynı ad ailesindeki diğer yerleşimler de işaretlenir. Borulama grupları gibi içine girilmesini istediğiniz montajları işaretlemeyin. İptal derseniz program montaj sınırını tahmin etmez; atamaya geçmeden bu seçim tekrar açılır. Sonraki değişiklikler için üstteki **Tek Kalem Montajlar** düğmesi kullanılır.
3. Ana ekranda yalnız tek kalemler ve diğer grupların içinden toplanmış parça aileleri görünür. Aynı aile farklı borulama gruplarında olsa da çaplarından bağımsız tek satırda birleşir.
4. Birden çok aile için soldaki kutuları işaretleyin; hedef layer adını yazın veya açılır listeden seçin. Renk ve çizgi tipini seçip **Layer'a Ekle** düğmesine basın. Seçilen aileler birlikte aynı layer planına alınır. Örneğin flanş ve redüksiyonu birlikte **Fittings** yapabilirsiniz. Hiçbir kutu işaretli değilse tek seçili satır ile önceki kullanım devam eder.
5. İsterseniz **Otomatik Layer Atama** düğmesine basın. Taranan **bütün atanmamış ailelere**, ekrandaki arama/filtreyi dikkate almadan, **Layer1, Layer2…** verir. Elle verilmiş atamalar korunur. Tek kalem bir makinenin bütün alt parçaları onun tek layer'ına gider. Otomatik atama renk olarak siyah ve çizgi tipi olarak Continuous kullanır.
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

## 1.3.0 — İşlem ilerlemesi

**Uygula** sırasında alt bölümde aşağıdakiler gösterilir:

- Aşama: layer hazırlama, görünüş kontrolü, çizgileri alma, atama, son doğrulama, Inventor işlemini tamamlama veya hata sonrası geri alma.
- İşlenen sayfa/görünüş, kaynak parça adı ve hedef layer.
- Tamamlanan **parça/görünüş** sayısı ve toplamı. Bir alt IPT birden fazla görünüşte işlenirse her görünüş ayrı iş sayılır. Çizgisi olmayan ama kontrol edilen parça da bu sayaca dahildir. Tek kalem ekipmanın içindeki alt parçalar işlenirken sayaçta ayrı görünür; ekipmanın layer sahipliği değişmez.
- Atanıp ilk kontrolden geçen çizgi segmenti sayısı ve son doğrulamanın tamamlanan/toplam sayısı.
- Son ilerleme bildiriminin kaç saniye önce geldiği ve ilerleme dosyasının yolu.

Çubuk **mevcut aşamanın** ilerlemesini gösterir; bütün işin tahmini süresi veya genel yüzdesi değildir. Atama sırasında toplam parça/görünüş sayısı, son doğrulamada toplam segment sayısı kullanılır. Çizgi toplamını bulmak için ayrıca pahalı bir ön tarama yapılmaz. Hazırlık, işlemi tamamlama ve geri alma sırasında hareketli bekleme çubuğu gösterilir. Tamamlanma yalnız Inventor transaction End çağrısı döndükten sonra bildirilir.

Son bildirim 20 saniyeden eskiyse **Inventor işlemi bekleniyor; hata olduğu doğrulanmadı.** açıklaması gösterilir. Inventor'un tek bir uzun ve bloklayan API çağrısında Windows Forms zamanlayıcısı da çalışamayabilir; böyle bir çağrının içinde canlı çizgi sayısı veya kesin kilitlenme teşhisi verilemez. Çağrı öncesindeki parça/aşama diske kaydedildiğinden son ulaşılan adım kayıtta bulunur. Çağrı döndüğünde ekran ve gerçek geçen süre güncellenir. Arka planda Inventor COM nesnesi kullanılmaz.

İlerleme dosyaları:

```text
%LOCALAPPDATA%\OtomatikLayer\Raporlar\Progress_*.txt
```

Her işlem ayrı bir dosya oluşturur. Uzun sürebilecek çizgi okuma, layer hazırlama, commit ve geri alma çağrılarından önce kayıt diske aktarılır; segment döngülerinde yazma sıklığı sınırlandırılır. Dosya Not Defteri veya paylaşımlı okuma yapan bir görüntüleyiciyle işlem sürerken okunabilir. Dosyanın en son satırındaki zaman, aşama ve parça kontrol edilir. İlerleme kaydı çizim yedeği veya kaldığı yerden devam etme dosyası değildir. Bir geri alma gerçekleşirse daha önce gösterilen segment sayıları kalıcı atama anlamına gelmez; sonuç aşaması esas alınır.

Kayıt yazılamazsa açıklaması ekranda gösterilir; bu tanılama sorunu tek başına çizim atamasını durdurmaz. Sonuç bildirimi ve başarı/hata raporu önceki gibi korunur. Pencere açık ve düğmeler kilitli kalır.

Bu sürüm yavaşlığı giderdiğini iddia etmez; hangi adımda beklediğini görünür yapar. Derleme ve dahili kontroller yapıldı; 1.3.0 canlı Inventor oturumunda henüz çalıştırılmadı. Hâlen çalışan bir Inventor işlemi güncelleme için kesilmemelidir. İşlem sonuçlandıktan ve çizim güvenle kaydedildikten sonra Inventor kapatılarak Kur.cmd çalıştırılır.

## 1.2.0 ile değişenler

- Ana listede her ailenin soluna çoklu seçim kutusu eklendi. Kutuları işaretlemek çizimi değiştirmez. **Layer'a Ekle** ve **Atamayı Kaldır**, kutular işaretliyse bu ailelerin tamamına uygulanır; yalnız önizlenen işaretsiz satır toplu işleme dahil edilmez.
- Son tıklanan satırın resmi gösterilir. Çoklu seçimde ilk seçilenin resmi takılı kalmaz. Ana listedeki satır bir aileyi temsil eder; resim bu ailenin ilk kaynak modelinden alınır, bütün ölçülerin birleşik resmi değildir.
- Arama ve filtre değişince işaretler korunur. Filtre dışında kalan seçili aile sayısı alt seçim açıklamasında açıkça yazılır. Toplu atama veya kaldırma tamamlanınca kutular temizlenir. Otomatik atama önceki gibi bütün atanmamış aileleri işler; kutularla sınırlandırılmaz.
- Ana listede **Seçilenleri Temizle** yalnız kutuları boşaltır; layer planını silmez. Tek Kalem Montajlar penceresindeki aynı adlı düğme ise bütün montaj seçimlerini kaldırır; **Tamam** ile onaylanır.
- Tek Kalem Montajlar penceresinin sağ üstüne küçük resim kutusu eklendi. İsme veya kutusuna tıklanan montajın kendi resmi gösterilir. Aynı ailedeki diğer montajların eşzamanlı işaretlenmesi, önizlemeyi başka satıra taşımaz.
- Parça ve montaj adlarında fareyle üzerine gelince çıkan tekrar isim kutuları kaldırıldı. **Aileden Bir Örnek** yazısı kaldırıldı. Ortak özellikler cümlesi **Aynı layer için renk ve çizgi tipi ortaktır.** olarak düzeltildi.
- İsimleri yalnız sayı veya ürün kodu olan modellerin anlamı tahmin edilmez. Gruplama kuralları korunur; önizleme kaynak modelin kayıtlı küçük resmidir. Modelde küçük resim yoksa **Önizleme Bulunamadı** gösterilir. Model açılmaz ve yeniden resim üretilmez.
- Atama motoru, model taraması ve aile kuralları 1.1.0 ile aynı dosyalardır; dosya özetleri karşılaştırıldı. Arayüz ve toplu seçim davranışı dahili kontrollerden geçti. 1.2.0 canlı Inventor oturumunda henüz doğrulanmadı.

## 1.1.0 ile değişenler

- Yazılar, renk adları ve düğmeler ölçülerek yerleştirilir. Pencere sistemin ileti kutusu yazı tipini kullanır. Türkçe ve İngilizce ile büyük yazı boyutunda yerleşim kontrol edilmiştir.
- Sağ üstteki dişli düğmesinden **Türkçe / English** seçilir. Tercih bu kullanıcı için hatırlanır. Ana pencerenin dili hemen, Inventor sekmesinin dili ana pencere kapanınca değişir. Dosya, model ve kullanıcı layer adları çevrilmez. Inventor'un kendi menüleri ve işletim sistemi/API kaynaklı hata metinleri eklentinin dil ayarından bağımsızdır.
- Seçilen ailenin bir temsilcisine ait kayıtlı küçük resim sağ altta gösterilir. Tek kalem montajda montajın kendi küçük resmi kullanılır. Model açılmaz ve yeniden görüntü üretilmez. Kaynakta küçük resim yoksa **Önizleme Bulunamadı** gösterilir; işlem engellenmez. Resimler yalnız açık pencerenin belleğinde sınırlı olarak tutulur.
- **Uygula** sırasında pencere açık kalır. Altta **Süre : 00 : 00** gerçek geçen dakika ve saniyeyi gösterir; bitince durur. Inventor'un tek bir uzun API işlemi sırasında ekran yenilemesi gecikebilir; işlem aralarında sayaç güncel süreyi gösterir.
- İşlem sırasında bütün düğmeler, seçimler ve **İptal** kilitlenir. Pencere kapatılamaz. Sonuç bildirimi onaylandıktan sonra kontroller yeniden açılır. Başarılı işlemde de hata durumunda da layer planı ekranda kalır.
- **İptal**, başlamamış pencereyi kapatır. Uygulanmış çizim değişikliklerini geri alma veya çalışan atamayı yarıda kesme komutu değildir.
- İlk açılışta otomatik layer adı/atama oluşmaz. Otomatik ve elle atama ile makinenin iç parçalarını tek layer'da tutan kurallar korunmuştur.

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

Eklenti DWG çeviricisinin ayarlarını değiştirmez. Özel dışa aktarma eşleştirmeniz farklı Inventor layer'larını aynı DWG layer'ına topluyorsa bu eşleştirmeyi kaldırın. AutoCAD'de nesne özellikleri layer kalınlığını bastırıyorsa kendi çalışma düzeninizde ByLayer ayarını kontrol edin. 1.0.1 sürümünün atama işlemi Inventor içinde çalıştırıldı ve çalıştığı doğrulandı. 1.1.0 arayüzü Inventor içinde açıldı ve tarandı. 1.2.0 arayüzü gerçek Inventor oturumunda açıldı; uzun süren atama bildirildi. 1.3.0 ilerleme takibi derlendi ve dahili kontrolleri geçti; bu sürüm canlı Inventor oturumunda henüz doğrulanmadı.

IPN kaynakları desteklenmez. Eksik model bağlantısında işlem sessizce atlanmaz; tarama durur ve neden gösterilir. Aynı kaynak dosyanın farklı model durumları tek kapsamda birlikteyse yanlış eşleştirmeyi önlemek için ayrı çizimde işlenmesi istenir. Bastırılmış ve sanal bileşenler tarama notlarında bildirilir.

## Raporlar ve tercihler

```text
%LOCALAPPDATA%\OtomatikLayer\Raporlar\
%LOCALAPPDATA%\OtomatikLayer\MontajTercihleri\
%LOCALAPPDATA%\OtomatikLayer\Ayarlar.json
```

Başarı raporunda her aile, yerleşim, görünüş, layer ve doğrulanan çizgi sayısı bulunur. Kaynak dosyaları ağdaysa raporda bu yollar da yer alır; raporlar yalnız bilgisayarınızda tutulur. İnternet bağlantısı veya hesap girişi yoktur.

## Teknik kaynaklar

Eklenti manifesti, kullanıcı kurulum konumu ve ribbon bağlantısı Autodesk'in [Creating an Add-In](https://help.autodesk.com/cloudhelp/2026/ENU/Inventor-API/files/CreatingAnAddIn_Overview.htm) belgesine göre hazırlanmıştır. Çizim ataması [DrawingCurveSegment.Layer](https://help.autodesk.com/cloudhelp/2024/ENU/Inventor-API/files/DrawingCurveSegment_Layer.htm) ve [DrawingView.DrawingCurves](https://help.autodesk.com/cloudhelp/2023/ENU/Inventor-API/files/DrawingView_DrawingCurves.htm) API'lerini kullanır.
