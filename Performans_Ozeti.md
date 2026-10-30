# 1.5.0 notu

BOM ana ekranı yenilendi; 1.4.0 toplu çizim atama metodu aynen korundu. 1.5.0 gerçek Inventor hızı henüz ölçülmedi. Aşağıdaki değerler eski 1.3.0 çalışmasına aittir; yeni sürümün süresi değildir.

# 1.3.0 gerçek çalışma raporu ve 1.4.0 değişikliği

Kaynak: Layer_20261022_175222_721.txt ve Progress_20261022_173402_550_a7a34d83.txt.
Çalışma başarılı tamamlandı: 426 parça/ekipman yerleşimi; 522 alt parça/görünüş işi; 35.402 çizgi; çizgisi olmayan 19 alt parça.

| 1.3.0 aşaması | İlerleme zaman damgalarından süre |
|---|---:|
| Çizgileri alma | 3,81 sn |
| Layer atama aşaması | 771,09 sn ≈ 12 dk 51 sn |
| Son kontrol | 247,51 sn ≈ 4 dk 8 sn |
| Transaction kapatma | 77,53 sn ≈ 1 dk 18 sn |
| Diğer hazırlık aşamaları | 0,18 sn |
| Toplam | 1100,11 sn ≈ 18 dk 20 sn |

Bu değerler aşama süreleridir; atama aşamasının içinde geçersiz kılmaları temizleme, çizgi enumerasyonu, yazma, anlık geri okumalar, arayüz ve kayıt maliyetleri birlikte bulunur. Hangi tek API çağrısının ne kadar sürdüğünü bu eski kayıt ayırmaz. RAM tükenmesine dair ölçüm değildir.

Gerçek çizgi dağılımı: FITTINGS 24.965; EKIPMAN 9.990; BORU 447.

1.4.0, bu dağılım aynı kalırsa layer yazmalarını 98 + 40 + 2 = **140 toplu Sheet.ChangeLayer çağrısı** olarak planlar. Bu sayı bütün API çağrıları değildir: koleksiyona her segment ayrıca eklenir, görünüşler okunur ve çizgi özellikleri temizlenir. Bu nedenle çağrı sayısındaki azalma aynı oranda süre kazancı anlamına gelmez.

Çizgi layer'larını geri okuyan atama içi kontrol ve ayrı son kontrol turu kaldırıldı. Bütün segmentlerin son kontrol için tutulduğu liste de kaldırıldı. API hatasında transaction geri alınır; sessiz yanlış atamayı ayrıca saptayan bir kontrol turu yoktur.

1.4.0 gerçek Inventor oturumunda henüz süre ölçümünden geçmedi. Derleme, gruplama/tek kalem sahipliği, toplu kuyrukların hedef/sınır/kalan grup davranışı ve Bitir düğmesi dahili kontrolleri yapıldı. Başarı/performans sonucu uydurulmadı.
