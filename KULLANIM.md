# Otomatik Layer 1.6.3 — Inventor 2027

## Kurulum

1. Çiziminizi normal şekilde kaydedip Inventor'u kapatın.
2. ZIP dosyasının tamamını bir klasöre çıkarın; Kur.cmd çalıştırın. Yönetici olarak açmanız gerekmez.
3. Inventor 2027'de teknik resminizi açıp Otomatik Layer → Layer Ata komutunu kullanın. Başlık v1.6.3 olmalıdır.
4. Sekme görünmüyorsa Tools → Add-Ins altında Otomatik Layer'ın Loaded ve Load Automatically durumunu kontrol edin.

Kurulum eski eklenti dosyalarını yedekler. Çiziminizin kayıtlı layer planını ve çizime ait layer listesini silmez. Kaldırma için Inventor kapalıyken Kaldir.cmd kullanılır.

## BOM ve atamalar

BOM Listesini Oku ile Model Data BOM ağacı okunur. Sütunlar: seçim, Part Number, Thumbnail, BOM Structure, Unit QTY, QTY, Stock Number, Description, REV, Hedef Layer. Montajları +/− ile açıp kapatabilirsiniz.

Kutularla bir veya birden fazla satırı seçin. Hedef Layer adını yazın veya listeden seçin; Layer'a Ekle deyin. Bir aileye verilen hedef, farklı gruplardaki aynı aileye de uygulanır. Bir montajı bütün olarak atarsanız alt parçaları o montajın layer'ında kalır; dışarıdaki aynı isimli parça ailesine karışmaz. Üst montaj atamasını kaldırmadan iç parçalara ayrı atama yapılamaz.

Otomatik atama kullanacaksanız bütün kalacak makineleri/montajları önce işaretleyin. Otomatik Layer Atama bunları bütün tutar; kalan parçaları ailelerine göre ayrı hedeflere alır. Satın alma durumu veya parça şekline göre makine tahmini yapılmaz.

Atanmayanlar / Atananlar / Tümü ve layer filtreleri vardır. Arama; Part Number, Stock Number, Description ve REV alanlarına bakar. Bir üst montaj kısmen atanmışsa Karma görünür. Üst satırlar filtrede bağlamı korumak için gösterilebilir. Miktarlar yerleşim sayısıyla karıştırılmaz; BOM'un birimli QTY/Unit QTY değerleri olduğu gibi gösterilir.

Uygula yalnız çizime yazılmayı bekleyen bir atama veya değişiklik varsa açılır. BOM okumak ya da yalnız bir satırı/kutuyu seçmek düğmeyi açmaz. Layer'a Ekle ile hazırlanan atama, seçim kutuları temizlense de uygulanabilir. Başarılı işlemden sonra düğme kapanır; aynı planı kendiliğinden tekrar çalıştırmaz. Henüz uygulanmamış plan kapatılıp açıldığında bekleyen durumunu korur. İstenirse bir aileyi seçip aynı hedefle tekrar Layer'a Ekle diyerek açıkça yeniden uygulama istenebilir. Uygula gerçek çizgi atamasını yapar. İşlemde kontroller kilitlenir; süre ve ilerleme görünür. Toplu atama motoru korunur; kaldırılmış olan çizgi geri-okuma/son-kontrol turu eklenmez. Gerçek API hatalarında transaction geri alınır. Başarıdan sonra Bitir yalnız eklenti penceresini kapatır. Çizimi kaydetmez.

## Renk ve layer özellikleri

Hızlı renk listesindeki Özel Renk seçeneği Windows'un hazır renk penceresini açar. Layer Özellikleri düğmesinde de renk kutusuna basarak özel RGB renk seçebilirsiniz.

Layer Özellikleri; ad, renk, çizgi tipi ve kalınlık (mm) alanlarını açar. LIN Seç düğmesi bir .LIN dosyasındaki çizgi tipi tanımlarını listeye getirir. Seçilen dosya içerik adresli Lin önbelleğine kopyalanır. Kaynak dosyanın daha sonra silinmesi mevcut yerel kopyayı bozmaz. Liste, Inventor 2027 API'sindeki 15 kullanılabilir standart çizgi tipinin tamamını içerir. Default ve Custom yer tutucuları normal seçenek gibi sunulmaz; özel tip LIN ile seçilir. LAS İçeri Al ve LIN Seç üzerinde fare 500 ms bekleyince seçili dilde kısa açıklama gösterilir. Parça satırlarında isim ToolTip'i açılmaz. Metin/şekil içeren karmaşık LIN tanımlarının tüm uyarlamaları bu sürümde canlı doğrulanmadı; Inventor API bir tanımı kabul etmezse işlem hata verir ve geri alınır.

Aynı hedef layer'ın özellikleri o layer'ı paylaşan bütün aileler için ortaktır. Bir atama veya özellik değişikliği Uygula için bekleyen değişiklik oluşturur. AutoCAD'e Gönder bundan bağımsızdır; henüz uygulanmamış planı kendiliğinden çizime yazmaz.

## Çizime ait layer listesi ve LAS

Layer Kütüphanesi düğmesindeki liste yalnız açık çizime aittir. Yeni Layer, Düzenle ve LAS İçeri Al işlemleri sadece bu çizimin listesine yazılır. Yeni bir çizim hazır layer listesi olmadan başlar; LAS yükleyebilir veya elle layer oluşturabilirsiniz. Aynı LAS farklı çizimlere ayrı ayrı yüklenebilir.

Elle oluşturulan layer'lar, LAS'tan alınan layer'lar, renkler, kalınlıklar ve çizgi tipleri çizimin kendi AttributeSets kaydındaki Library alanında saklanır. Pencere kapatılıp açıldığında bu çizimin listesi geri gelir. Başka çizimde aynı isimli layer'ın rengini değiştirmek veya listeyi sıfırlamak bu çizimi değiştirmez.

1.6.0'daki ortak Layers.json dosyası artık okunmaz veya yazılmaz. Eski dosya silinmez. Önceki sürümlerde çizimin içine kaydedilmiş atamalar ve özellikler korunur; eski çizim kaydında ayrı Library alanı yoksa sadece o çizimin kayıtlı Styles listesi yerel listeye aktarılır. Sadece eski ortak listede bulunan ve çizime kaydedilmemiş layer'lar için LAS'ı bu çizimde bir kez daha içeri alın. Diğer çizimler otomatik doldurulmaz.

LIN dosyalarının içerik adresli kopyaları bilgisayarda önbellekte tutulabilir; bu dosyalar değiştirilmez ve paylaşılan bir layer tanımı listesi oluşturmaz. Layerları Sıfırla, başka çizimlerin ihtiyaç duyduğu LIN önbellek dosyalarını silmez.

LAS İçeri Al şu alanları kullanır:

- Layer adı
- ACI veya RGB renk
- Açıkça tanımlı çizgi kalınlığı; LAS'taki default değeri Varsayılan olarak kalır
- Aynı klasörde veya kurulu AutoCAD 2027 standart LIN dosyalarında bulunan çizgi tipi

Yüzdelik, plot style, görünürlük/dondurma/kilit ve CTB/STB ayarları alınmaz. ACET-LAYISO dosyası bir izolasyon durumu taşısa bile bu durum çiziminize uygulanmaz. Layer'lar normal görünür/çizdirilebilir hedefler olarak oluşturulur.

Bulunamayan çizgi tipinde Continuous kullanıldığı, layer adıyla birlikte bildirilir ve rapora yazılır. Sonradan Layer Özellikleri → LIN Seç ile doğru tanımı ekleyebilirsiniz. 0 ve Defpoints hedef olarak alınmaz. Aynı isim varsa Güncelle / Mevcutları Koru / İptal seçenekleri sunulur.

Gönderilen ACET-LAYISO.las üzerinde 108 kayıt okundu: 106 layer alınabiliyor. 0 ve Defpoints atlanıyor. V-KORKULUK satırındaki KOR çizgi tanımı verilen dosyada yok; Continuous karşılığı bildirilir. Standart CENTER, HIDDEN, PHANTOM ve ACAD_ISO07W100 tanımları kurulu acadiso.lin dosyasından bulunuyor.

## Çizimin planının saklanması

Çizime ait layer listesi, layer eşleştirmeleri, renk/kalınlık/çizgi tipi, kutular, açık dallar ve hedef metni çizimin AttributeSets kaydında tutulur. Pencere kapanırken ve plan işlemlerinden sonra güncellenir. Pencere yeniden açılınca BOM ve plan geri gelir. Yeniden BOM okuma veya sayfa kapsamı değişikliği eşleştirmeleri silmez.

Çizimi dosya olarak normal şekilde kaydetmelisiniz. Eklenti kendiliğinden Save yapmaz; değişiklikleri kaydetmeden çizimi kapatıp atarsanız plan da diske yazılmaz. LIN dosyaları çizime gömülmez; çizim başka bilgisayara taşınırsa ilgili LIN dosyalarının da bulunması gerekir. Eksik dosyada sessiz bir çizgi tipi değişikliği yapılmaz; hata bildirilir.

**Layerları Sıfırla** önce onay sorar. Varsayılan seçim Hayır'dır. Evet derseniz yalnız açık çizimin layer listesi, atama kuralları, özellikleri, hedef isimleri ve kutuları temizlenir. Diğer açık/kapalı çizimlere, LAS kaynak dosyasına veya eski ortak liste dosyasına dokunulmaz. Kayıt başarısız olursa mevcut liste ve plan bellekte de silinmez. Sıfırlanan çizim yeniden açıldığında eski listesi geri gelmez; değişikliği dosyada korumak için çizimi normal şekilde kaydedin.

Bu işlem programın kayıtlı listesini ve planını temizler. Daha önce Uygula ile çizgi nesnelerine verilmiş gerçek layer'ları silmez veya nesneleri başka layer'a geri taşımaz. Onay mesajı bunu da açıklar.

Seçilenleri Temizle yalnız seçim kutularını boşaltır. Atamayı Kaldır yalnız seçilen aile/montaj kuralını plandan kaldırır; geçmişte çizime yazılmış nesneleri eski layer'ına taşımaz.

## AutoCAD'e Gönder

AutoCAD'e Gönder ilk açılıştan itibaren kullanılabilir; BOM veya layer ataması zorunlu değildir. Bir işlem sürerken tekrar giriş engellenir. Tıklanınca önce Evet/Hayır sorulur; varsayılan Hayır'dır. Hayır hiçbir dışa aktarma işlemi başlatmaz. Evet, dosya/sürüm/ölçek penceresini açar. Henüz uygulanmamış layer planı otomatik uygulanmaz; çizimin mevcut hali dışa verilir.

DWG Oluştur, Aç ve İptal ayrı ve eşit genişlikte düğmelerdir. DWG Oluştur dosyayı hazırlar ve pencereyi açık tutar. Aç başlangıçta kapalıdır; başarılı oluşturmadan sonra yalnız oluşturulan dosyaları AutoCAD'de açar. Ayarlar değişince önceki Aç durumu geçersizleşir. İptal pencereyi kapatır, önceden oluşturulmuş dosyayı silmez. İşlem sırasında düğmeler ve çarpıdan kapatma engellenir.

Gönder penceresinde çıktı dosyası, DWG biçimi (2018/2013/2010/2007/2004) ve serbest ölçek katsayısı seçilir. Birim, CTB/STB dosyası veya siyah-beyaz dönüşümü yoktur. Alt açıklama yalnız şu iki satırdır:

*0,001 tüm çizimi 1000 kat küçültür.
*Çizgi kalınlıkları etkilenmez.

Ölçek 1, Inventor'un normal DWG çevirici çıktısını değiştirmez. 0,001 çıktı geometrisini 1000 kat küçültür; 1000 ise 1000 kat büyütür. Antet dahil layout geometrisi ve blok yerleşimleri sıfır noktası çevresinde ölçeklenir. Blok tanımları ayrıca ölçeklenmez; çift ölçekleme yapılmaz. Paper-space viewport nesneleri ölçekleme dışında tutulur. Layer çizgi kalınlıkları ölçek katsayısıyla çarpılmaz. Birim dönüştürme yapılmaz; yalnız geometrik katsayı uygulanır. Ölçülendirmeler native AutoCAD ScaleEntity davranışıyla taşınır.

Inventor DWG çeviricisinden alınan dosya ayrı bir AutoCAD oturumunda açılır. ACI renk numaraları ve seçili RGB/kalınlıklar bu çıktıda korunacak şekilde yazılır. Mevcut AutoCAD oturumunuzdaki kullanıcı çizimlerine işlem yapılmaz. Sonuç seçilen DWG biçiminde kaydedilir. DWG Oluştur sırasında son işlem bağımsız bir STA iş parçacığındaki AutoCAD otomasyonuyla arka planda yapılır; kullanıcıya ait oturum kullanılmaz. Inventor API çağrıları Inventor arayüz iş parçacığında tutulur. Görüntülemek için ayrı Aç düğmesine basılır. Kurulu, lisansı kullanılabilir ve COM kaydı çalışan AutoCAD gerekir.

Birden fazla sayfa nedeniyle birden fazla DWG oluşursa hepsi işlenir; hedef adının yanına _01, _02 vb. eklenir. Bu isimler zaten varsa başka bir çıktı adı seçmeniz istenir. Bir sayfa işlemi hata verirse kalan sayfalar başarılı gibi gösterilmez. Ara dosyaların yeri hata raporunda bulunur. Kaynak çizimin üzerine yazılması engellenir.

## Kontrol durumu

Inventor 2027 API'sine karşı .NET 10 x64 derleme başarılı. 428 mevcut alan/manifest kontrolü ve 941 dahili arayüz/özellik kontrolü geçti. Gerçek LAS dosyası üzerinde okuma ve LIN eşleştirmesi yapıldı. TR/EN, büyük yazı, minimum pencere, kayıt geri yükleme, çizime ait layer listesi, iki çizimin bağımsızlığı, onaylı sıfırlama, kayıt hatasında koruma, eski çizim planıyla uyumluluk, export düğmesi kilidi ve ölçekleme mantığı kontrol edildi.

Native Inventor atama, yeni lineweight/custom LIN yazımı ve Inventor → AutoCAD DWG son işlemi bu sürümde gerçek çizim üzerinde henüz canlı doğrulanmadı. Ölçekleme testleri AutoCAD benzeri kontrollü nesnelerle yapıldı; gerçek DWG sonucu veya native performans ölçümü değildir. Paket ekranlarının ana BOM verileri örnektir; layer kütüphanesi ekranı verilen LAS'tan okunan isimleri içerir.


1.6.1 kontrolünde aynı LAS iki bağımsız çizim kaydına yüklendi. B'nin rengi değiştirilip B sıfırlandı; A'nın kayıt metni değişmedi. A tekrar açıldığında listesi ve atamaları korundu; B tekrar açıldığında boş kaldı. Hayır yanıtı, kayıt hatası, eski ortak dosyanın yeni çizime sızmaması ve eski çizime ait kayıtların yerel geçişi de kontrol edildi. Bu kontrollerde native AttributeSets çağrıları ayrı kontrollü depolarla temsil edildi; gerçek Inventor dosyası üzerinde canlı doğrulama iddiası değildir.


## 1.6.2 — Okuma, kapsam ve pencere düzeni

BOM Listesini Oku aynı pencerede başarılı manuel okumadan sonra grileşir. Layerları Sıfırla tekrar okuma hakkı verir. Pencereyi yeniden açmak da manuel yeniden okumayı mümkün kılar; önceki kayıt otomatik geri yüklense bile düğme kullanılabilir. İlk denemeden sonraki yeniden okumalarda Tamam/İptal sorulur. İptal eski BOM ve planı değiştirmez. Okuma hata verirse düğme tekrar denemeye açık kalır. Okuma geçmişi çizime özeldir ve onaylı layer sıfırlamasında geçmiş sayaç silinmez.

Tüm Sayfalar seçimi çizimdeki bütün sayfaların görünüşlerini; Aktif Sayfa yalnız okuma anındaki aktif sayfayı layer atamasına dahil eder. Engine, her görünüşün kendi Sheet.ChangeLayer çağrısını kullanır. Kapsam değişikliği eski görünüş listesini geçersiz kılar ve uyarılı yeniden okumayı açar; layer planını silmez. Bu seçim layer atama kapsamıdır; DWG çeviricisinin ayrı dışa aktarma sayfa seçimi değildir. Kapsam alanı, Uygula, Bitir ve İptal eşit genişliktedir ve ortalanır.

Alt montaj ve parçalar her seviyede en az 32 piksel, yazı boyutuna göre artan girintiyle gösterilir. Kardeş montajlar kendi hizasında kalır; tıklama alanı ve artı/eksi simgesi aynı girintiyi kullanır.

BOM arama ve Hedef Layer kutularının sol kenarları ile genişlikleri eşittir. Önizleme alanı 300×225 tasarım pikseline büyütülmüştür; başlık küçük çerçevede, sol hizalıdır. Kaynak kayıtlı thumbnail kullanılır; model yeniden render edilmez. Kaynak küçük resim düşük çözünürlüklüyse büyütmek yeni ayrıntı oluşturmaz. Görseller görünür satırlarda yüklenip sınırlı önbellekte tutulur.

Pencere boyutu, yeri, büyütülmüş/normal durumu ve BOM sütun genişlik/sırası kullanıcıya ait WindowView.json dosyasına kaydedilir. Kapatma veya Bitir sonrasında aynı düzen geri yüklenir. Ekran/DPI değişirse görünür çalışma alanına sığdırılır. Bu görünüm ayarı layer listesinden ayrıdır; başka çizimin layer'larını değiştirmez. Çizim planı ve okuma geçmişi ise her çizimin kendi içindedir.

İlk kullanım dili English'tir. Dil tercihi yoksa veya ayar bozuksa English açılır. Kullanıcı Türkçe seçtiyse kayıtlı tercih korunur.

Önceki sürümler uygulanmış/uygulanmamış bilgisini kaydetmiyordu. Eski kayıtta bu bilgi yoksa mevcut plan otomatik yeniden çalıştırılmaz. Henüz uygulanmamış eski bir planı yazdırmak için aileyi seçip hedef layer ile tekrar Layer'a Ekle kullanın; Uygula açılır.

Bu sürümdeki ek kontroller; yeniden uygulama engeli, bekleyen planın geri gelmesi, bağımsız Oluştur/Aç/İptal, iptal/kayıt/oluşturma hataları, dil varsayılanı, pencere ve sütun düzeni, monitör/DPI uyarlaması, okuma kilidi/uyarısı/kapsamı, girinti, geniş önizleme, eşit alanlar, 15 API çizgi tipi ve 500 ms açıklamaları kapsar. Native Inventor/AutoCAD işlemlerinin canlı sonucu bu oturumda doğrulanmadı.


## 1.6.3 — DWG penceresi ve ilerleme

DWG penceresi baştan düzenlendi. Alanlar üstte kaydırılabilir bir bölümde, ilerleme ve süre ayrı bir bölümde, üç eşit düğme ise altta kendilerine ayrılmış satırdadır. Yazı/DPI büyüdüğünde veya ekran daraldığında alanların kayması düğmeleri pencere dışına itmez. Pencere yeniden boyutlandırılabilir; ilk açılışta ekranın çalışma alanına sığdırılır. İki açıklama satırı korunur.

DWG Oluştur başlatılınca işlem aşaması, ilerleme çubuğu ve Süre / Elapsed görünür. Zaman gerçek Stopwatch süresidir; dakika:saniye, bir saati aşınca saat:dakika:saniye gösterilir. Başarı/hata sonunda saat durur. Aç işlemi de kendi süresini sayar. Hata mesajını okumak için beklenen süre işlem süresine eklenmez.

Inventor çevirisi, AutoCAD başlatma, çizim açma, Regen/SaveAs ve kapanış gibi toplamı ölçülemeyen aşamalarda hareketli çubuk kullanılır. Ölçekleme sırasında layout nesne sayısı, layer yazımında işlenen layer sayısı ve çıktı dosyası aşamasında dosya sayısı bilindiği için o aşamanın tamamlanan/toplam değeri gösterilir. Bu çubuk tüm işin tahmini yüzdesi değildir; yanındaki aşama ve sayaç geçerli iş bölümünü belirtir. Başarılı oluşturma sonunda çubuk tamamlanır ve Aç etkinleşir. Hata durumunda başarılmış gibi yüzde 100 gösterilmez.

AutoCAD nesneleri yalnız onları oluşturan ayrı STA iş parçacığında kullanılır. İş parçacığı bildirimleri kuyruğa alınarak arayüz iş parçacığında gösterilir. AutoCAD'in uzun açma/ölçekleme/kaydetme çağrıları sürerken arayüz mesajları işlenir; pencere ve saat çalışmaya devam eder. Inventor çeviricisi ayrı iş parçacığına taşınmadı: tek bir uzun Inventor SaveCopyAs çağrısında mesaj akışı Inventor'un kendi davranışına bağlıdır; dönüşte gösterilen süre yine gerçek toplam süredir. Bu aşamada uydurma yüzde gösterilmez.

İşlem sırasında giriş alanları ve Oluştur/Aç/İptal kilitlenir; ilerleme alanı okunabilir kalır. Çarpıdan kapatma da işlem bitene kadar engellenir. Aynı belgeyi tekrar başlatma veya devam eden COM çağrısını güvenli olmayan bir noktada kesme yapılmaz.

TR/EN ve 0,8 / 1 / 1,25 / 1,5 / 2 yazı büyüklüğü senaryolarında alt düğmelerin tam sınırları, eşitlikleri, üst kaydırma alanı ve minimum pencere düzeni kontrol edildi. Gerçek bekleyen STA iş parçacığıyla arayüz zamanlayıcısının çalışması, bildirimin arayüz iş parçacığına dönmesi, kayıtlı sayım ve hata aktarımı kontrol edildi. Yerel Inventor/AutoCAD çağrılarının bu sürümde gerçek dosya sonucu henüz canlı doğrulanmadı. Görsellerdeki işlem çıktısı kontrollü test verisidir.
