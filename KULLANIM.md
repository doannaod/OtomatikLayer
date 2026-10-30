# Otomatik Layer 1.5.2 — Inventor 2027

## Bu sürüm

Ana ekran, kaynak montajın gerçek **Model Data BOM** satırlarını okuyan açılır bir tabloya dönüştürüldü. Ayrı **Tek Kalem Montajlar** seçme adımı yoktur. Montajı veya parçayı aynı tabloda seçersiniz.

Sütunlar: **☐, Part Number, Thumbnail, BOM Structure, Unit QTY, QTY, Stock Number, Description, REV, Hedef Layer**.

Tablo verileri Inventor BOMRows/ChildRows ve ilgili model özelliklerinden okunur. Küçük resimler BOMRow.Thumbnail üzerinden, bulunamazsa modelin kayıtlı Thumbnail değerinden alınır. Parça adları tabloya normalleştirilmeden yazılır. Satırları gruplarken kullanılan ad ailesi kuralı arka planda korunur.

Bu, Inventor'un BOM penceresine düğme ekleyen veya onu doğrudan gömen bir eklenti değildir. Gerçek BOM verilerini kullanan kendi tablomuzdur. BOM hücreleri salt okunurdur; modelin Part Number, miktar, Stock Number, açıklama ve revizyon değerleri bu programdan değiştirilmez. Kaynak BOM'un Structured/Parts Only seçenekleri veya aktif model durumu değiştirilmez.

## Güncelleme

1. Çiziminizi kaydedip Inventor'u kapatın. Çalışan atama işlemini kurulum için kesmeyin.
2. ZIP'in tamamını klasöre çıkarın ve **Kur.cmd** çalıştırın. Yönetici olarak açmanız gerekmez.
3. Inventor 2027'de IDW/DWG teknik resmi açın.
4. **Otomatik Layer → Layer Ata** düğmesini kullanın. Pencere başlığında **v1.5.2** görünmelidir.

İngilizce seçiliyse sekme Automatic Layer, komut Assign Layers olarak görünür. Sekme yoksa Tools → Add-Ins altında Otomatik Layer için Loaded ve Load Automatically durumunu kontrol edin.

Kurulum mevcut eklentiyi `%APPDATA%\Autodesk\Inventor 2027\Addins\OtomatikLayer` altında günceller. Önceki kurulum `%LOCALAPPDATA%\OtomatikLayer\Yedekler` altına taşınır; çizim dosyalarına dokunulmaz. Kaldırmak için Inventor kapalıyken Kaldir.cmd kullanılır.

## Kullanım

1. **BOM Listesini Oku** deyin. IDW/DWG görünüşlerinin kaynak modelleri ve Model Data BOM satırları okunur. Aynı kaynak montajın birden fazla görünüşü varsa BOM listesi görünüş sayısıyla çoğaltılmaz.
2. Montajın yanındaki **+/−** kutusuyla içini açıp kapatın. Tümünü Aç ve Tümünü Daralt düğmeleri de vardır. Üste ana montajı bütün olarak seçebilmeniz için bir kaynak montaj satırı eklenir; bu satırın QTY değeri bir kaynak montajı temsil eder.
3. Soldaki kutularla istediğiniz montajları veya parçaları işaretleyin. Son tıklanan öğenin resmi sağ altta da gösterilir.
4. Alttaki **Hedef Layer** alanına isim yazın veya bu oturumda oluşturduğunuz isimlerden seçin. Renk ve çizgi tipini seçip **Layer'a Ekle** deyin. Bu işlem henüz çizime yazmaz; planı hazırlar. Hiç kutu işaretli değilse yalnız seçili satıra uygulanır.
5. **Uygula**, planı çizime yazar. Toplu atama motoru 1.4.0'daki gibi aynı görünüş ve layer için en fazla 256 segmentlik gruplar kullanır. Kaldırılan çizgi geri okuma ve son doğrulama turu yeniden eklenmedi.
6. Sonuç bildirimini Tamam ile kapatın. Başarılı işlemde **Bitir** aktif olur; yalnız eklenti penceresini kapatır. Çizimi kaydetmez ve teknik resmi kapatmaz. Çizimi siz kaydedip normal DWG dışa aktarma yönteminizle devam edin.

Hedef Layer sütunu mevcut planı gösterir; yeni isim yazma ve çoklu atama alttaki Hedef Layer alanı ve Layer'a Ekle ile yapılır. Sütunlar elle genişletilebilir ve yeniden sıralanabilir. Dar pencerede bütün sütunlara yatay kaydırmayla ulaşılır.

## Montaj ve aile sahipliği

- Ana montaja layer verirseniz bütün alt yerleşimleri o layer'a gider.
- Bir makine, pompa veya vana montajına layer verirseniz aynı ailedeki montajlar bütün tutulur; iç parçaları ayrı aile atamalarına karışmaz.
- Bir flanşa layer vermek, farklı borulama gruplarındaki aynı ad ailesinden flanşları çap farklarından bağımsız birlikte atar. Tablo satırları ölçülerine göre ayrı görünmeye devam eder; hedefleri ortak olur.
- Bir makinenin içindeki flanş, dışarıdaki flanş ailesinin layer'ından etkilenmez; atanmış üst montajın layer'ı önceliklidir.
- Atanmış bir üst montajın içindeki parçayı ayrı atamak istiyorsanız önce üst montajın atamasını kaldırın. Program çakışmayı sessizce yok saymaz; hangi üst layer'ın geçerli olduğunu bildirir.
- Aynı işlemde bir montajı ve altındaki parçaları işaretlerseniz montaj bütün olarak ele alınır; alt parçalar iki defa yazılmaz.
- BOM Structure yalnız gösterilir. Purchased/Normal gibi yapı değerlerinden ekipman türü veya bütün tutulacak montaj tahmin edilmez.

## Otomatik atama

**Bütün kalmasını istediğiniz montajları önce kutularından işaretleyin**, sonra Otomatik Layer Atama deyin. İşaretli montajlara bütün olarak birer otomatik layer verilir. Kalan atanmamış parça aileleri Layer1, Layer2… ile tamamlanır. Arama ve filtre, otomatik atamanın kapsamını daraltmaz. İşaretli montajların dışında önceden atanmış aileler korunur.

Bir üst montajı yeni atamak, onun altındaki önceki aile kurallarından önceliklidir. Alt kurallar bellekte tutulur; üst atama kaldırılırsa yeniden geçerli olur. Montaj işaretlemeden otomatik atama yaparsanız montaj içleri de parça aileleri olarak ele alınır; program hangi montajın makine olduğunu isim veya satın alma durumundan tahmin etmez.

## Filtreler ve sıfırlama

- **Atanmayanlar:** henüz hedefi olmayan satırları gösterir. Atadığınız parçalar ve aynı ailedeki diğer satırlar buradan çıkar.
- **Atananlar:** en az bir atanmış alt yerleşimi bulunan satırları gösterir.
- **Tümü:** bütün BOM satırlarını, salt okunur sanal veya eşleşmeyen satırlar dahil gösterir.
- Soldaki layer adları o layer'a ait satırları gösterir.
- Hiyerarşiyi kaybetmemek için eşleşen satırların üst montajları bağlam olarak gösterilebilir. Bir montajın alt parçaları farklı layer'lardaysa veya kısmen atanmışsa Hedef Layer **Karma** görünür. Bu, tek bir montaj layer'ı atandığı anlamına gelmez.
- Arama Part Number, Stock Number, Description ve REV alanlarında çalışır; sonuç yolu açılır.
- Çoklu seçim kutuları filtre ve daraltma değişince korunur. Gizlenen seçili satır sayısı altta belirtilir. Toplu işlemden sonra kutular temizlenir.
- **Seçilenleri Temizle** kutuları boşaltır; layer planını kaldırmaz.
- **Atamayı Kaldır** seçili satırların aile/montaj kurallarını plandan kaldırır. Daha önce çizime yazılmış layer'ları geri taşımaz.
- **Sıfırla**, layer planını, isim geçmişini ve seçim kutularını temizler; Atanmayanlar görünümüne döner. Çizimdeki layer'ları değiştirmez.
- Yeniden BOM okuma veya sayfa kapsamı değişikliği planı temizlemez. Plan yalnız Sıfırla ile tümüyle temizlenir; Atamayı Kaldır yalnız seçilen aileyi kaldırır. Yeni bir çizimde plan boş başlar; bu eklentiyle saklanmış plan varsa yeniden yüklenir.

## Miktarlar ve resimler

Unit QTY ve QTY değerleri BOM API'sinin verdiği metinlerdir. Borunun toplam uzunluğu adet gibi yorumlanmaz; örneğin 7000 mm bir miktar/uzunluktur. Bir BOM satırının temsil ettiği gerçek yerleşimler ayrıca çizim bağlantısı için tutulur. Üst montajın altında görünen miktarlar elle üst montaj adediyle çarpılmaz.

Thumbnail sütunundaki resimler yalnız görünür satırlarda okunur ve sınırlı bellekte tutulur; bütün modeller birden açılmaz veya yeniden görüntülenmez. Kaynakta resim yoksa boş küçük resim ve sağ altta Önizleme Bulunamadı gösterilir. Modelde bulunmayan revizyon/açıklama gibi alanlar uydurulmaz.

Sanal veya aktif çizim kaynağında karşılığı bulunmayan BOM satırları Tümü görünümünde salt okunur kalır. Eşleşmeyen gerçek satır sayısı tarama notunda belirtilir. Bir yerleşim birden fazla BOM satırına belirsiz biçimde eşleşirse okuma durur. İlgili model durumları uyuşmuyorsa değiştirilmeden hata açıklanır.

## Korunan işlevler ve sınırlar

Türkçe/English seçimi dişli düğmesindedir. Dosya ve BOM verileri çevrilmez; uygulama yazıları çevrilir. Dil tercihi saklanır. Layer atama planı ve isim geçmişi açık çizimin kendi AttributeSets kaydında saklanır ve pencere yeniden açıldığında yüklenir.

Renkler, çizgi tipi, ortak layer özellikleri, Ağaçta Bul, ilerleme dosyası, süre, hata halinde transaction geri alma ve Bitir davranışı korunmuştur. İşlem sırasında bütün düğmeler kilitlenir. Tek bir uzun Inventor API çağrısında pencere yenilemesi gecikebilir; son ulaşılan aşama ilerleme kaydında bulunur.

Ölçüler, notlar, antet, taramalar ve elle çizilmiş eskizler parça ailelerine dahil edilmez. IPT/IAM kaynakları desteklenir; IPN desteklenmez. Birden çok farklı model durumu aynı kaynak için birlikte işlenmez. Çizim otomatik kaydedilmez. DWG çeviricisinin veya AutoCAD'in layer/plot ayarları değiştirilmez.

**LAS kütüphane içe aktarma bu sürüme eklenmedi; örnek LAS dosyası henüz sağlanmadı.** Layer isimleri mevcut alt açılır listede oluşturulup yeniden seçilir. Inventor'un bütün BOM düzenleme komutları veya özel sütun ayarları klonlanmadı; onaylanan sekiz BOM alanı kullanılır.

## Raporlar ve durum

```text
%LOCALAPPDATA%\OtomatikLayer\Raporlar\
%LOCALAPPDATA%\OtomatikLayer\Ayarlar.json
```

Bu paket Inventor 2027 API'sine karşı derlendi. BOM satırı/yerleşim eşleştirmesi, aile/üst montaj önceliği, filtreler, miktar metinleri, büyük liste, çoklu seçim, dil ve işlem durumları dahili kontrollerden geçti. Kontrollü 5.094 satırlık veri kullanıldı; bu gerçek Inventor performans ölçümü değildir. **1.5.2'ın gerçek modelde BOM okuma ve atama işlemi henüz canlı doğrulanmadı.** Paket ekranları Örnek Veriler olarak işaretlenmiş kontrollü arayüz görüntüleridir.

Kaynak kodu Kaynak klasöründedir. Inventor'un kendi BOM penceresine gömme veya model özelliklerini düzenleme yapılmamıştır.

## 1.5.2 — Çizime bağlı kalıcı plan

Layer atamaları, renk/çizgi tipi ayarları, layer isim listesi, seçim kutuları, açılmış montaj dalları, son hedef kutusu ve sayfa kapsamı çizimin içinde tutulur. Pencere kapanırken son durum yazılır; atama, kaldırma, otomatik atama ve Sıfırla sonrasında da kayıt güncellenir. Çizime atamayı uygulamamış olsanız bile hazırladığınız plan korunur. Pencere tekrar açıldığında kayıtlı plan ve BOM otomatik yüklenir.

**Çizim dosyasını normal şekilde kaydedin.** Bu kayıt çizimi değiştirilmiş duruma getirir; eklenti dosyayı kendiliğinden diske kaydetmez. Çizimi kaydetmeden kapatıp değişiklikleri atarsanız plan da diske kaydedilmez. Başka çizimlere bu çizimin planı taşınmaz; Farklı Kaydet ile oluşturulan kopya kayıtlı planı da içerir.

Sıfırla kayıtlı planı ve isim geçmişini de boşaltır. Seçilenleri Temizle yalnız kutucukları temizler; layer atamalarını silmez. Eski 1.5.1 pencerelerinde kaybolmuş bellekteki planlar bu güncellemeyle geriye dönük kurtarılamaz.

Hedef Layer giriş kutusu kompakt genişliktedir; açılır liste oku girişin hemen yanındadır.

Dahili arayüz testinde kapat/aç, otomatik BOM yükleme, renk/çizgi tipi, isim geçmişi, taslak metin, kutucuklar, tekrar tarama, kapsam değişimi ve Sıfırla sonrası yeniden açma kontrol edildi. Bu kontrollerde çizim AttributeSets çağrıları kontrollü saklama ile temsil edilmiştir. Yerel Inventor API imzalarına karşı derlenmiştir; gerçek çizimi kaydedip yeniden açmada henüz canlı doğrulanmadı.
