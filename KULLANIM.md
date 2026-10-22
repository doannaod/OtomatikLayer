# Otomatik Layer 1.4.0 — Inventor 2027

## Kurulum ve güncelleme

1. Mevcut atama işleminiz tamamlandıysa sonucu kaydedin; çalışan işlemi güncelleme için kesmeyin.
2. Inventor'u kapatın.
3. ZIP'in tamamını klasöre çıkarıp **Kur.cmd** çalıştırın. Yönetici yetkisi gerekmez.
4. Inventor 2027'de IDW/DWG çiziminizi açın. **Otomatik Layer → Layer Ata** düğmesini kullanın. İngilizce seçiliyse **Automatic Layer → Assign Layers** görünür.
5. Pencere başlığında **v1.4.0** bulunmalıdır. Kurulum önceki eklentiyi yerel yedeklere taşır; çizimlerinize ve tek kalem montaj tercihlerinize dokunmaz.

Sekme görünmüyorsa Tools → Add-Ins altında Otomatik Layer için Loaded ve Load Automatically durumunu kontrol edin. Kullanıcı kurulumu `%APPDATA%\Autodesk\Inventor 2027\Addins\OtomatikLayer` klasöründedir. DLL ve .addin birlikte bulunmalıdır. Kaldırmak için Inventor kapalıyken Kaldir.cmd kullanılır.

## 1.4.0 değişiklikleri

- Çizgi başına ayrı Layer setter yerine aynı görünüşte, aynı hedef layer'a gidecek çizgiler **en fazla 256'lık gruplarla** Sheet.ChangeLayer üzerinden atanır. Farklı sayfaların nesneleri karıştırılmaz.
- Çizgi layer'larının atama sırasında tekrar okunması ve sondaki ayrı doğrulama turu kaldırıldı. Başarı mesajı **layer atandı** der; **doğrulandı** demez. Son kontrol aşaması ve sayacı yoktur.
- Bir API atama çağrısı hata verirse mevcut transaction geri alınır. Hata sessizce geçilmez ve başarılı sayılmaz. Ayrı doğrulama turu olmadığı için bir API çağrısının hata vermeden yanlış sonuç üretmesi ayrıca aranmaz.
- Sonda tutulan bütün segment referanslarının listesi kaldırıldı. Yalnız henüz yazılmamış, layer başına en fazla 256 segment tamponda tutulur.
- **Bitir** düğmesi eklendi. Başlangıçta ve işlem sırasında gri kalır. Başarı mesajına Tamam dedikten sonra aktif olur; yalnız eklenti penceresini kapatır. Çizimi kaydetmez ve teknik resmi kapatmaz. Başarısız işlemden sonra aktif olmaz.
- Inventor işlemini kapatma ve ekranı yenileme aşamaları uzun API çağrılarından önce ekrana yansıtılır. Atama sayısı doldu diye işlem bitmiş sayılmaz.
- Rapora çizgileri alma, geçersiz kılmaları temizleme, nesne koleksiyonu hazırlama, toplu yazma, transaction kapatma ve ekran yenileme süreleri eklendi. Diğer süre; enumerasyon, arayüz, günlük ve kalan yönetim işlerini içerir.

Gerçek 1.3.0 çalışmasının süreleri Performans_Ozeti.md dosyasındadır. 1.4.0 derlenmiş ve dahili kontrollerden geçmiştir; **yeni sürümün gerçek Inventor süresi henüz ölçülmedi**. Çağrı sayısındaki değişiklik, aynı oranda süre kazancı garantisi değildir.

## Kullanım

1. **Parçaları Tara** ile seçili sayfa kapsamını tarayın. İlk açılışta layer adı veya atama yüklenmez. Varsayılan kapsam Tüm Sayfalar'dır.
2. **Tek Kalem Montajlar** ekranında bütün kalması gereken makine, pompa ve vana montajlarını bir kere işaretleyip Tamam deyin. Borulama gruplarını işaretlemeyin. Ana projenin tamamını seçerseniz her şey tek kalem olur. Aynı ailedeki montajlar birlikte işaretlenir. Seçilen öğenin kayıtlı küçük resmi sağ üstte gösterilir.
3. Ana liste, diğer gruplardaki aynı ad ailesine ait parçaları birleştirir. Makine içindeki flanş makinenin layer'ına gider; dışarıdaki flanş ailesine karışmaz.
4. Birden çok ailenin kutusunu işaretleyin. Hedef Layer adını yazın veya bu oturumda oluşturulmuş adı seçin. Renk ve çizgi tipini seçip **Layer'a Ekle** deyin. İşaretli aileler birlikte aynı layer planına alınır. Hiç kutu işaretli değilse yalnız seçili satıra uygulanır.
5. **Otomatik Layer Atama**, arama ve kutu seçimlerini dikkate almadan taranan bütün atanmamış ailelere Layer1, Layer2… verir. Elle verilen atamalar korunur. Varsayılan renk siyah, çizgi tipi Continuous'tur.
6. **Uygula**, planı çizime yazar. Bütün düğmeler kilitlenir ve pencere açık kalır. Sonuç bildirimi kapanınca kontroller açılır. Başarılı işlemde Bitir ile yalnız pencereyi kapatabilirsiniz.
7. Çizimi siz kaydedin ve normal DWG dışa aktarma yönteminizle devam edin. Eklenti DWG çeviricisinin layer eşleştirme ayarlarını değiştirmez. AutoCAD'deki layer kalınlıkları ve ByLayer davranışı kendi aktarım/çizim ayarlarınıza bağlıdır.

## Seçimler, sıfırlama ve görünüm

- Son tıklanan aile önizlenir. Ana listede resim ailenin ilk kaynak modelinin kayıtlı küçük resmidir; ölçülerin birleşik görüntüsü değildir. Montaj penceresinde tıklanan montajın kendisi gösterilir. Modelde kayıtlı resim yoksa Önizleme Bulunamadı yazılır. Model açılmaz ve yeniden resim üretilmez.
- Seçilenleri Temizle ana ekranda yalnız çoklu seçim kutularını boşaltır; atamaları silmez. Montaj penceresinde montaj işaretlerini temizler; Tamam ile onaylanır.
- Kutular arama/filtre değişince korunur. Filtre dışında kalan seçili aile sayısı açıkça belirtilir. Toplu atama/kaldırma veya otomatik atama bitince kutular temizlenir.
- Atanmayanlar filtresinde atanmış aileler listeden çıkar. Tümü veya layer adı üzerinden yeniden ulaşılır.
- Atamayı Kaldır, seçili ailelerin ekran planını kaldırır; çizime daha önce yazılmış layer'ları geri taşımaz.
- Sıfırla, planı, isim geçmişini ve kutuları boşaltır. Çizimdeki layer'ları silmez; tek kalem montaj tercihlerini korur. Yeniden tarama planı temizler. Kapsam değişirse yeniden tarama gerekir.
- Aynı hedef layer'ı paylaşan ailelerin renk ve çizgi tipi ortaktır. Var olan layer seçilirse onun özellikleri de seçtiğiniz değerlere ayarlanır. Çizgilerin renk/çizgi tipi/kalınlık geçersiz kılmaları temizlenir.
- Ağaçta Bul, ailenin ilk yerleşimine ait Inventor ağaç düğümünü görünür yapmayı dener. Geometriyi vurgulamaz. Parça adlarında fareyle üzerine gelince tekrar isim kutusu çıkmaz.
- Dişli düğmesinden Türkçe/English seçilir. Pencere dili hemen, Inventor sekmesinin dili ana pencere kapanınca yenilenir. Model/dosya/layer adları çevrilmez. Dil tercihi hatırlanır; layer isimleri ve atama planı pencere kapanınca hatırlanmaz.
- İptal işlem başlamadan pencereyi kapatır. İşlem sırasında iptal veya kapatma yapılamaz. Bitir de işlem sürerken kullanılamaz.

## İsimler ve kapsam

Gruplama önce modelin Part Number alanını, boşsa dosya adını kullanır. Standart kodlarını koruyarak DN/PN ve ölçü tekrarlarını ayıran mevcut kurallar değişmedi. Ürün kodlarının anlamı tahmin edilmez. Farklı isimli ailelere aynı layer verilerek birlikte kullanılabilir.

Kaynak IPT/IAM model görünüşlerinin çizgi segmentleri işlenir. Ölçüler, notlar, antet, taramalar ve elle çizilmiş eskizler aile sınıflandırmasına katılmaz. Model ve BOM değiştirilmez. IPN desteklenmez. Eksik model bağlantısında veya çakışan model durumlarında işlem sessizce devam etmez.

## İlerleme ve raporlar

İşlenen parça/görünüş sayısı, çizgisi alınan kaynak yerleşimleri sayar. Aynı alt IPT farklı görünüşlerde tekrar sayılır; çizgisi olmayan yerleşimler de dahildir. Atanan çizgi sayısı yalnız başarılı toplu API çağrılarından sonra artar. Taranmış parça sayısı dolduğunda kalan küçük gruplar henüz yazılıyor olabilir. Sonra transaction kapatılır ve ekran yenilenir; başarı ancak bunların sonunda bildirilir.

Tek bir bloklayan Inventor API çağrısı içinde pencere yenilenemeyebilir. Öncesindeki parça/aşama ilerleme dosyasına yazılır. Son bildirimin gecikmesi tek başına kilitlenme veya hata kanıtı değildir. Çizgi toplamını bulmak için ayrıca bir ön tarama yapılmaz.

```text
%LOCALAPPDATA%\OtomatikLayer\Raporlar\Layer_*.txt
%LOCALAPPDATA%\OtomatikLayer\Raporlar\Progress_*.txt
%LOCALAPPDATA%\OtomatikLayer\MontajTercihleri\
%LOCALAPPDATA%\OtomatikLayer\Ayarlar.json
```

İlerleme dosyası işlem sırasında paylaşımlı okumaya açıktır. Bu dosya çizim yedeği veya kaldığı yerden devam etme dosyası değildir. Raporlar yereldir; internet bağlantısı ve hesap girişi yoktur. Başarı raporu atanan aileleri, segment sayılarını ve süre ölçümlerini içerir.

## Teknik kaynak

Toplu atama Autodesk'in [Sheet.ChangeLayer](https://help.autodesk.com/cloudhelp/2027/ENU/Inventor-API/files/Sheet_ChangeLayer.htm) API'sini kullanır; bir koleksiyondaki nesnelerin aynı sayfaya ait olması gerekir. Kaynak kodu Kaynak klasöründedir. Kullanmak için .NET SDK kurulumu gerekmez.
