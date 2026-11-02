# Otomatik Layer 1.7.1 — Inventor 2027

## Kurulum ve güncelleme

1. Devam eden bir layer ataması veya DWG aktarımı varsa bitmesini bekleyin.
2. Çiziminizi kaydedin ve Inventor'u kapatın.
3. ZIP'in tamamını bir klasöre çıkarın ve Kur.cmd dosyasını çalıştırın. Yönetici yetkisi gerekmez.
4. Inventor 2027'yi açın, bir IDW/DWG çizimi açın ve Otomatik Layer → Layer Ata komutunu kullanın. Pencere başlığında v1.7.1 yazmalıdır.

Kur.cmd, eklentinin başka eklenti klasörlerinde kalmış eski kopyalarını bulur ve yedek klasörüne taşır (%LOCALAPPDATA%\OtomatikLayer\Yedekler). Aynı eklentinin iki kopyası Inventor açılışında çakışmaya yol açabilir.

Yeni kullanıcıda varsayılan dil English'tir; daha önce seçilmiş Türkçe/English tercihi korunur. Dişli düğmesinden değiştirilebilir.

## 1.7.1'de düzeltilenler

- **Boş liste:** Bütün parçalar atandığında liste "Atanmayanlar" filtresinde kalıyor ve tamamen boş görünüyordu. Bu durum hem atama bittiğinde hem de kaydedilip kapatılan çizim tekrar açıldığında oluşuyordu. Artık atanmamış parça kalmadığında liste kendiliğinden **Tümü** filtresine geçer. Bütün satırlar, thumbnail'ler ve layer'lar görünür ve düzenlenebilir kalır.
- **Thumbnail'lerin kaybolması:** Bir thumbnail bir kez okunamazsa (Inventor meşgulken, ağ sürücüsü yavaşken veya dosya kilitliyken) pencere kapanana kadar bir daha denenmiyordu. Artık okunamayan resimler kısa bir süre sonra tekrar okunur. Pencere tekrar öne geldiğinde (örneğin AutoCAD'den dönünce) ve Uygula ile DWG aktarımından sonra liste ve önizleme yenilenir.
- **DWG penceresi açıkken:** Ana pencere artık meşgul (bekleme imleci, gri düğmeler) durumuna geçmez. Thumbnail okuması yalnızca DWG dosyası üretilirken kısa süre durur.

## 1.7.0'da düzeltilenler (özet)

- **Inventor'un donması / kararsızlık:** Inventor'un ana iş parçacığında çalışan `Application.DoEvents` döngüleri ve DWG aktarımındaki ek iş parçacıkları kaldırıldı. Uzun işlemler sırasında Inventor'a başka komut girmesi (yeniden giriş) artık mümkün değil.
- **Thumbnail'ler:** Resim artık önce doğrudan parça/montaj dosyasının içinden okunur (Inventor 2027 resmi dosyada PNG olarak saklar). Inventor'un kendi resim yolları yedek olarak denenir. Okunamayan resimler %LOCALAPPDATA%\OtomatikLayer\Raporlar\Thumbnail_*.txt dosyasına nedeniyle yazılır.
- **Grafik kaynağı (GDI) sızıntısı:** Eski sürüm her resim okumasında bir Windows grafik nesnesi bırakıyordu. Büyük listelerde Inventor'un sınırına (10.000) yaklaşıp ekranın kararmasına/çökmeye yol açabilirdi. Artık sızıntı yok.
- **Çok sayfalı çizimlerde çökme:** Inventor, aktif olmayan sayfaların görünüşlerini geç hesaplar; eski sürüm bu görünüşleri okurken "Unspecified error" ile tüm işlemi geri alıyordu. Artık her sayfa okunmadan önce etkinleştirilir; yine okunamayan görünüş/parça atlanır ve sonuç penceresinde bildirilir.
- **Hız:** Gereksiz çizgi ayarı yazımı kaldırıldı. Aynı çizime ikinci kez Uygula çok hızlandı: 4.221 çizgide 280 sn yerine 10 sn, 47.699 çizgide 68 sn. İlerleme günlüğü her parçada değil saniyede en fazla bir kez diske yazılır.
- **Inventor açılışı:** Eklentinin açılış kodu tamamen korumalıdır; bir adım başarısız olsa bile Inventor açılışı etkilenmez, hata Raporlar klasörüne yazılır.
- **DWG çizgi tipleri:** DWG ayarları artık Inventor'un kendi DWG aktarma yapılandırmasından başlar; yalnız sürüm, tüm sayfalar, model alanı ve geometri ölçeği zorlanır. Böylece layer çizgi tipleri (kesikli, eksen vb.) DWG'ye taşınır; 1.6.4'te hepsi düz (Continuous) çıkıyordu. Şirketinize özel DWG aktarma ayarları da korunur.
- **DWG ara dosyaları:** Başarılı aktarımdan sonra geçici klasör silinir.
- **Unit QTY:** "Each" (Adet) birimli satırlarda boş kalan Unit QTY sütunu doldurulur.

Ayrıntılı ölçümler TEST_RAPORU.md dosyasındadır.

## DWG oluşturma ve açma

AutoCAD'e Gönder, BOM okuma veya layer ataması yapılmadan da kullanılabilir. Tıklayınca Evet/Hayır sorar; varsayılan Hayır'dır. Bekleyen bir layer planı bu işlemde kendiliğinden çizime uygulanmaz. Yeni atamalarınızı göndermek istiyorsanız önce Uygula kullanın.

DWG penceresinde yalnız dosya/kayıt yeri ve DWG sürümü seçilir. Üç ayrı düğme vardır:

- **DWG Oluştur:** Inventor çeviricisiyle dosyayı oluşturur; pencere açık kalır.
- **Aç:** Başarılı oluşturmanın ardından etkinleşir. Dosyayı Windows'taki varsayılan DWG uygulamasına gönderir. Bu uygulama AutoCAD, Inventor, TrueView veya başka bir ilişkili görüntüleyici olabilir. Bir görüntüleyici ilişkilendirilmemişse dosyanın oluşturulduğu ve açmak için ilişkilendirme gerektiği bildirilir; dosya silinmez.
- **İptal:** Pencereyi kapatır; önceden oluşturulmuş dosyayı silmez.

Oluşturma sırasında AutoCAD açılmaz. Aç düğmesi isteğe bağlıdır ve dışa aktarmanın başarılı olması için bir görüntüleyici kurulu olması gerekmez. DWG sürümünü değiştirmek veya yolu düzenlemek önceki Aç sonucunu geçersiz kılar.

Inventor API çağrıları yalnız Inventor'un kendi arayüz iş parçacığında yapılır. DWG penceresi de aynı iş parçacığında, normal bir pencere olarak açılır; ek iş parçacığı veya iç içe mesaj döngüsü yoktur. Inventor çeviri yaparken (tek ve uzun bir çağrı) pencere birkaç saniye yanıt vermiyor görünebilir; bu normaldir, işlem bitince süre ve sonuç gösterilir. İşlem sırasında alanlar ve Oluştur/Aç/İptal kilitlidir; çarpıdan kapatma engellenir.

Toplam çeviri yüzdesi Inventor tarafından verilmediğinden çeviri boyunca hareketli çubuk kullanılır. Üretilen dosyaları kontrol/kaydetme aşamasında gerçek dosya adedi gösterilir. Süre iş veya hata sonunda gösterilir. Uydurma nesne sayısı veya yüzde gösterilmez.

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

## Bilinen sınırlar

- Inventor dosya yolları 260 karakteri aşmamalıdır (Inventor'un kendi sınırı).
- Daha önce layer'ı değiştirilmiş çizgilerde Inventor çizgi özelliklerini çok yavaş verir. Bu durumda program, çizgi bazında renk/çizgi tipi ayarı kontrolünü 3 saniyelik bir süreyle sınırlar ve sonuç penceresinde not düşer; layer ataması her durumda tamamlanır.
- Uzun bir layer ataması veya DWG çevirisi sırasında Inventor penceresi "yanıt vermiyor" görünebilir. Bekleyin; işlem kendi kendine biter.
