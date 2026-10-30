# Otomatik Layer 1.6.1 — Inventor 2027

## Kurulum

1. Çiziminizi normal şekilde kaydedip Inventor'u kapatın.
2. ZIP dosyasının tamamını bir klasöre çıkarın; Kur.cmd çalıştırın. Yönetici olarak açmanız gerekmez.
3. Inventor 2027'de teknik resminizi açıp Otomatik Layer → Layer Ata komutunu kullanın. Başlık v1.6.1 olmalıdır.
4. Sekme görünmüyorsa Tools → Add-Ins altında Otomatik Layer'ın Loaded ve Load Automatically durumunu kontrol edin.

Kurulum eski eklenti dosyalarını yedekler. Çiziminizin kayıtlı layer planını ve çizime ait layer listesini silmez. Kaldırma için Inventor kapalıyken Kaldir.cmd kullanılır.

## BOM ve atamalar

BOM Listesini Oku ile Model Data BOM ağacı okunur. Sütunlar: seçim, Part Number, Thumbnail, BOM Structure, Unit QTY, QTY, Stock Number, Description, REV, Hedef Layer. Montajları +/− ile açıp kapatabilirsiniz.

Kutularla bir veya birden fazla satırı seçin. Hedef Layer adını yazın veya listeden seçin; Layer'a Ekle deyin. Bir aileye verilen hedef, farklı gruplardaki aynı aileye de uygulanır. Bir montajı bütün olarak atarsanız alt parçaları o montajın layer'ında kalır; dışarıdaki aynı isimli parça ailesine karışmaz. Üst montaj atamasını kaldırmadan iç parçalara ayrı atama yapılamaz.

Otomatik atama kullanacaksanız bütün kalacak makineleri/montajları önce işaretleyin. Otomatik Layer Atama bunları bütün tutar; kalan parçaları ailelerine göre ayrı hedeflere alır. Satın alma durumu veya parça şekline göre makine tahmini yapılmaz.

Atanmayanlar / Atananlar / Tümü ve layer filtreleri vardır. Arama; Part Number, Stock Number, Description ve REV alanlarına bakar. Bir üst montaj kısmen atanmışsa Karma görünür. Üst satırlar filtrede bağlamı korumak için gösterilebilir. Miktarlar yerleşim sayısıyla karıştırılmaz; BOM'un birimli QTY/Unit QTY değerleri olduğu gibi gösterilir.

Uygula gerçek çizgi atamasını yapar. İşlemde kontroller kilitlenir; süre ve ilerleme görünür. Toplu atama motoru korunur; kaldırılmış olan çizgi geri-okuma/son-kontrol turu eklenmez. Gerçek API hatalarında transaction geri alınır. Başarıdan sonra Bitir yalnız eklenti penceresini kapatır. Çizimi kaydetmez.

## Renk ve layer özellikleri

Hızlı renk listesindeki Özel Renk seçeneği Windows'un hazır renk penceresini açar. Layer Özellikleri düğmesinde de renk kutusuna basarak özel RGB renk seçebilirsiniz.

Layer Özellikleri; ad, renk, çizgi tipi ve kalınlık (mm) alanlarını açar. LIN Seç düğmesi bir .LIN dosyasındaki çizgi tipi tanımlarını listeye getirir. Seçilen dosya içerik adresli Lin önbelleğine kopyalanır. Kaynak dosyanın daha sonra silinmesi mevcut yerel kopyayı bozmaz. Metin/şekil içeren karmaşık LIN tanımlarının tüm uyarlamaları bu sürümde canlı doğrulanmadı; Inventor API bir tanımı kabul etmezse işlem hata verir ve geri alınır.

Aynı hedef layer'ın özellikleri o layer'ı paylaşan bütün aileler için ortaktır. Bir atama veya özellik değişikliği, önceki başarılı atama durumunu geçersiz kılar: AutoCAD'e Gönder açılmadan önce yeniden Uygula gerekir.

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

Bu düğme yalnız başarılı Uygula işleminden sonra açılır. Gönder penceresinde çıktı dosyası, DWG biçimi (2018/2013/2010/2007/2004) ve serbest ölçek katsayısı seçilir. Birim seçimi, CTB/STB dosyası ve siyah-beyaz dönüşümü yoktur.

Ölçek 1, Inventor'un normal DWG çevirici çıktısını değiştirmez. 0,001 çıktı geometrisini 1000 kat küçültür; 1000 ise 1000 kat büyütür. Antet dahil layout geometrisi ve blok yerleşimleri sıfır noktası çevresinde ölçeklenir. Blok tanımları ayrıca ölçeklenmez; çift ölçekleme yapılmaz. Paper-space viewport nesneleri ölçekleme dışında tutulur. Layer çizgi kalınlıkları ölçek katsayısıyla çarpılmaz. Birim dönüştürme yapılmaz; yalnız geometrik katsayı uygulanır. Ölçülendirmeler native AutoCAD ScaleEntity davranışıyla taşınır.

Inventor DWG çeviricisinden alınan dosya ayrı bir AutoCAD oturumunda açılır. ACI renk numaraları ve seçili RGB/kalınlıklar bu çıktıda korunacak şekilde yazılır. Mevcut AutoCAD oturumunuzdaki kullanıcı çizimlerine işlem yapılmaz. Sonuç seçilen DWG biçiminde kaydedilir ve AutoCAD'de açık bırakılır. Kurulu, lisansı kullanılabilir ve COM kaydı çalışan AutoCAD gerekir.

Birden fazla sayfa nedeniyle birden fazla DWG oluşursa hepsi işlenir; hedef adının yanına _01, _02 vb. eklenir. Bu isimler zaten varsa başka bir çıktı adı seçmeniz istenir. Bir sayfa işlemi hata verirse kalan sayfalar başarılı gibi gösterilmez. Ara dosyaların yeri hata raporunda bulunur. Kaynak çizimin üzerine yazılması engellenir.

## Kontrol durumu

Inventor 2027 API'sine karşı .NET 10 x64 derleme başarılı. 428 mevcut alan/manifest kontrolü ve 691 dahili arayüz/özellik kontrolü geçti. Gerçek LAS dosyası üzerinde okuma ve LIN eşleştirmesi yapıldı. TR/EN, büyük yazı, minimum pencere, kayıt geri yükleme, çizime ait layer listesi, iki çizimin bağımsızlığı, onaylı sıfırlama, kayıt hatasında koruma, eski çizim planıyla uyumluluk, export düğmesi kilidi ve ölçekleme mantığı kontrol edildi.

Native Inventor atama, yeni lineweight/custom LIN yazımı ve Inventor → AutoCAD DWG son işlemi bu sürümde gerçek çizim üzerinde henüz canlı doğrulanmadı. Ölçekleme testleri AutoCAD benzeri kontrollü nesnelerle yapıldı; gerçek DWG sonucu veya native performans ölçümü değildir. Paket ekranlarının ana BOM verileri örnektir; layer kütüphanesi ekranı verilen LAS'tan okunan isimleri içerir.


1.6.1 kontrolünde aynı LAS iki bağımsız çizim kaydına yüklendi. B'nin rengi değiştirilip B sıfırlandı; A'nın kayıt metni değişmedi. A tekrar açıldığında listesi ve atamaları korundu; B tekrar açıldığında boş kaldı. Hayır yanıtı, kayıt hatası, eski ortak dosyanın yeni çizime sızmaması ve eski çizime ait kayıtların yerel geçişi de kontrol edildi. Bu kontrollerde native AttributeSets çağrıları ayrı kontrollü depolarla temsil edildi; gerçek Inventor dosyası üzerinde canlı doğrulama iddiası değildir.
