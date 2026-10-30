# Otomatik Layer 1.6.4 — Inventor 2027

## Güncelleme

1. Devam eden aktarım varsa bitmesini veya hata sonucunun gelmesini bekleyin.
2. Çiziminizi normal şekilde kaydedin ve Inventor'u kapatın.
3. ZIP'in tamamını çıkarın; Kur.cmd çalıştırın. Yönetici olarak açmak gerekmez.
4. Inventor 2027'de çizimi açın; Automatic Layer → Assign Layers veya Otomatik Layer → Layer Ata komutunu kullanın. Başlık v1.6.4 olmalıdır.

Yeni kullanıcıda varsayılan dil English'tir. Daha önce kaydedilmiş Türkçe/English tercihi korunur. Dişli düğmesinden değiştirilebilir.

## 1.6.4 düzeltmesi: AutoCAD programı gerekli değil

DWG oluşturma yalnız Inventor 2027'nin yerleşik DWG TranslatorAddIn.SaveCopyAs çağrısını kullanır. AutoCAD.Application oluşturma, AutoCAD kurulum/çalışma kontrolü, Blocks okuma, nesne ölçekleme, AutoCAD SaveAs veya ObjectDBX/RealDWG API üzerinden son işlem yapılmaz. Kullanıcının bilgisayarında AutoCAD yüklü olması gerekmez.

Önceki iki hatada (RPC_E_CALL_REJECTED ve Could not get dispatch ID for Blocks) hata veren AutoCAD otomasyon yolu tamamen kaldırılmıştır. İlk hatadan kalan Drawing.dwg dosyasının geçerli bir Inventor DWG çıktısı olduğu kontrol edildi; başarısız olan bölüm bundan sonraki otomasyondu.

Serbest ölçek alanı kaldırıldı. Çizimin DWG geometrisi Inventor'un normal çevirici ayarlarıyla dışa aktarılır; sonradan 0,001/1000 vb. katsayı uygulanmaz. Dosya sürümü seçimi devam eder: 2018 / 2013 / 2010 / 2007 / 2004. Seçim doğrudan Inventor dışa aktarma INI ayarına yazılır; başka programla dönüştürme yapılmaz.

## DWG oluşturma ve açma

AutoCAD'e Gönder, BOM okuma veya layer ataması yapılmadan da kullanılabilir. Tıklayınca Evet/Hayır sorar; varsayılan Hayır'dır. Bekleyen bir layer planı bu işlemde kendiliğinden çizime uygulanmaz. Yeni atamalarınızı göndermek istiyorsanız önce Uygula kullanın.

DWG penceresinde yalnız dosya/kayıt yeri ve DWG sürümü seçilir. Üç ayrı düğme vardır:

- **DWG Oluştur:** Inventor çeviricisiyle dosyayı oluşturur; pencere açık kalır.
- **Aç:** Başarılı oluşturmanın ardından etkinleşir. Dosyayı Windows'taki varsayılan DWG uygulamasına gönderir. Bu uygulama AutoCAD, Inventor, TrueView veya başka bir ilişkili görüntüleyici olabilir. Bir görüntüleyici ilişkilendirilmemişse dosyanın oluşturulduğu ve açmak için ilişkilendirme gerektiği bildirilir; dosya silinmez.
- **İptal:** Pencereyi kapatır; önceden oluşturulmuş dosyayı silmez.

Oluşturma sırasında AutoCAD açılmaz. Aç düğmesi isteğe bağlıdır ve dışa aktarmanın başarılı olması için bir görüntüleyici kurulu olması gerekmez. DWG sürümünü değiştirmek veya yolu düzenlemek önceki Aç sonucunu geçersiz kılar.

İnventor API çağrıları kendi özgün arayüz iş parçacığında yapılır. DWG penceresi ayrı bir STA arayüzünde açık kalır; uzun, eşzamanlı bir Inventor çeviri çağrısı sürerken penceredeki saat işlemeye devam eder. Bildirimler arayüzler arasında kuyrukla taşınır. İşlem sırasında alanlar ve Oluştur/Aç/İptal kilitlidir; çarpıdan kapatma engellenir.

Toplam çeviri yüzdesi Inventor tarafından verilmediğinden çeviri boyunca hareketli çubuk kullanılır. Üretilen dosyaları kontrol/kaydetme aşamasında gerçek dosya adedi gösterilir. Süre Stopwatch ile ölçülür; iş veya hata sonunda durur. Uydurma nesne sayısı veya yüzde gösterilmez.

Kaynak çizimin üzerine yazmak engellenir. Önce geçici DWG çıktıları alınır, dosya başlıklarındaki DWG sürümleri kontrol edilir, sonra hedef konuma kopyalanır. Birden fazla çıktı oluşursa adlara _01, _02 vb. eklenir; bu isimler varsa farklı hedef adı istenir. Birden çok dosya için bütün kontroller yayınlamadan önce yapılır; dosya sistemi yayınlama hatasında kısmen yazılmış çıktılar olabilir ve hata raporlanır. Kaynak IDW/DWG'nin geometrisi veya kaydı değiştirilmez.

## BOM ve layer atama

BOM Listesini Oku gerçek Model Data BOM ağacını açar. Sütunlar: seçim kutusu, Part Number, Thumbnail, BOM Structure, Unit QTY, QTY, Stock Number, Description, REV, Hedef Layer. Sayılar BOM birimleriyle gösterilir; uzunluk miktarları yerleşim sayısı gibi yorumlanmaz.

Parça veya montaj satırlarını seçin; Hedef Layer adını girip/seçip Layer'a Ekle kullanın. İsimden ölçü bilgileri çıkarılarak oluşan aynı aileye farklı montaj gruplarında da toplu hedef verilir. Bir bütün montajı atarsanız iç parçaları onun layer'ında kalır; dışarıdaki aynı aileye karışmaz. İç parçayı ayrıca atamak için üst montaj atamasını kaldırmak gerekir.

Otomatik Layer Atama öncesinde bütün kalacak ekipmanları işaretleyin. Kalan parçalar ailelerine göre gruplanır. Program satın alma durumundan veya şekilden makine tahmini yapmaz.

Uygula yalnız bekleyen atama/değişiklikte açılır. Sadece BOM okumak veya kutu seçmek atama başlatmaz. Başarıdan sonra aynı planı tekrar çalıştırmaz. Henüz uygulanmamış plan çizimde saklanır; yeniden açıldığında bekleyen durumuyla geri gelir. Aynı hedefi açıkça yeniden uygulamak için aileyi seçip tekrar Layer'a Ekle kullanılabilir. Bitir yalnız eklenti penceresini kapatır; çizimi kaydetmez.

Mevcut toplu çizgi atama motoru korunmuştur. Kaldırılan çizgi geri-okuma/son-kontrol turu eklenmez. Gerçek API hatalarında atama transaction'ı geri alınır.

## Çizime özel layer listesi, LAS ve LIN

Her çizim bağımsızdır. Elle eklenen veya LAS'tan alınan isimler/renk/kalınlık/çizgi tipleri o çizimin AttributeSets kaydında saklanır. Başka çizimde düzenleme veya sıfırlama ilk çizimi etkilemez. Yeni çizim boş başlar. Eski ortak Layers.json artık okunmaz/yazılmaz/silinmez; eski çizimin kendi kayıtlı atamaları korunur. Yalnız eski ortak listede bulunup çizime kaydedilmemiş isimler için LAS o çizime tekrar yüklenebilir.

Layer Özellikleri Windows hazır renk penceresini, mm kalınlığını ve 15 standart Inventor çizgi tipini içerir. LIN Seç, kullanıcının .LIN dosyasındaki ek tanımları getirir. LAS İçeri Al; ad, RGB/ACI rengi, kalınlık ve bulunabilen LIN tanımlarını alır. Baskı stili, yüzdelik yoğunluk, CTB/STB, görünürlük/dondurma/kilit alınmaz. Kaynak LAS'taki izolasyon durumu uygulanmaz.

Eksik çizgi tipi için Continuous kullanıldığı layer adıyla bildirilir. 0 ve Defpoints hedef olarak atlanır. Aynı isimde içeri alma için mevcutları koruma/güncelleme seçimi vardır. Verilen ACET-LAYISO.las dosyasında 108 kayıt bulunur: 106 layer alınabilir; KOR eksikliği raporlanır. LAS/LIN düğmelerinde 500 ms gecikmeli TR/EN açıklama vardır; parça satırı isim ToolTip'leri yoktur.

Layerları Sıfırla önce onay sorar; varsayılan Hayır'dır. Evet yalnız açık çizimin programdaki listesini, atama planını ve kutularını temizler. Diğer çizimlere veya kaynak LAS'a dokunmaz. Önceden gerçek çizgi nesnelerine uygulanmış layer'ları silmez/geri taşımaz. Kayıt hatasında mevcut liste bellekte de korunur. Seçilenleri Temizle yalnız kutuları boşaltır. Atamayı Kaldır yalnız seçilen aile/montaj kuralını kaldırır.

Çizimin planının diskte kalması için çizimi normal şekilde kaydedin. Eklenti otomatik Save yapmaz. LIN içerik önbelleği tanımları değiştirmeyen dosya kopyalarıdır; çizim başka bilgisayara taşınırsa ilgili LIN dosyası da gerekebilir.

## Okuma, kapsam ve görünüm

Başarılı manuel BOM okumadan sonra aynı pencerede düğme grileşir. Layer sıfırlama, pencereyi yeniden açma veya sayfa kapsamını değiştirme yeniden okuma hakkı verir. İlk denemeden sonraki okumalar Tamam/İptal uyarılıdır; İptal listeyi değiştirmez. Hatalı okumadan sonra yeniden deneme mümkündür.

Tüm Sayfalar bütün sayfa görünüşlerini, Aktif Sayfa yalnız okuma anındaki sayfanın görünüşlerini layer atamasına dahil eder. Kapsam değişince eski görünüş bağları bırakılır, plan korunur ve yeniden okunur. Bu alan atama kapsamıdır; DWG çeviricisi bütün çizimi kendi dışa aktarma seçenekleriyle işler.

Alt seviyeler daha belirgin girintilidir. Büyük önizleme kayıtlı thumbnail'i büyütür; model yeniden çizilmez. Arama/Hedef Layer hizaları ve eşit alt alanlar korunur. Pencere boyutu/yeri, büyütülmüş durumu ve sütun düzeni kullanıcıya ait WindowView.json içinde saklanır; ekran/DPI değişince görünür alana sığdırılır. Bu görünüm kaydı layer listelerinden ayrıdır.

## Kontrol durumu

Inventor 2027 API'sine karşı .NET 10 x64 derleme başarılıdır. Önceki 428 alan/manifest kontrolü ve 939 dahili arayüz/özellik kontrolü geçti. Gerçek ara DWG'nin geçerli native 2018 başlığı okundu. Sürüm seçiminin INI'ye yazılması, yanlış/bozuk başlık reddi, ölçek/AutoCAD kontrol kodunun kaldırılması ve tam modal dışa aktarma yolundaki thread/saat davranışı kontrol edildi.

Son kontrolde uzun çeviri çağrısı kontrollü bir karşılıkla temsil edildi; gerçek Inventor SaveCopyAs bu yeni sürümden henüz canlı çağrılmadı. İlgisiz uygulama/çizimlere işlem yapılmadı. Bu sürümde AutoCAD otomasyon çağrısı yoktur; çıktı oluşturmak için AutoCAD programına veya ObjectDBX'e ihtiyaç duyulmaz.
