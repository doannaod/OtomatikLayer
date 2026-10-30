using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace OtomatikLayer {
 public static class I18n {
  public static string Language {get;private set;}="tr";
  public static bool English=>Language=="en";
  public static event Action LanguageChanged;
  public static string S(string tr,string en)=>English?en:tr;
  static readonly Dictionary<string,string[]> Words=new Dictionary<string,string[]> {
   {"library",new[]{"Layer Kütüphanesi","Layer Library"}},
   {"styleEdit",new[]{"Layer Özellikleri…","Layer Properties…"}},
   {"export",new[]{"AutoCAD'e Gönder","Send To AutoCAD"}},
   {"brand",new[]{"Otomatik Layer","Automatic Layer"}},
   {"scan",new[]{"BOM Listesini Oku","Read BOM"}},
   {"assemblies",new[]{"Tek Kalem Montajlar","Keep Assemblies Together"}},
   {"auto",new[]{"Otomatik Layer Atama","Assign Layers Automatically"}},
   {"reset",new[]{"Layerları Sıfırla","Reset Layers"}},
   {"groupTitle",new[]{"Layer Grupları","Layer Groups"}},
   {"unassigned",new[]{"Atanmayanlar","Unassigned"}},
   {"all",new[]{"Tümü","All"}},
   {"assigned",new[]{"Atananlar","Assigned"}},
   {"mixed",new[]{"Karma","Mixed"}},
   {"expandAll",new[]{"Tümünü Aç","Expand All"}},
   {"collapseAll",new[]{"Tümünü Daralt","Collapse All"}},
   {"noBom",new[]{"Model Data BOM görünümü okunamadı: {0}","The Model Data BOM view could not be read: {0}"}},
   {"bomStateMismatch",new[]{"BOM ve çizimin model durumları farklı: {0}. BOM: {1}, çizim: {2}. Model durumlarını eşitleyip yeniden okuyun.","BOM and drawing model states differ for {0}. BOM: {1}, drawing: {2}. Match the model states and read again."}},
   {"unmappedBom",new[]{"{0} BOM satırının aktif çizim kaynağında yerleşim karşılığı bulunamadı. Bu satırlar Tümü görünümünde salt okunur gösterilir.","{0} BOM rows have no matching occurrence in the active drawing source. These rows are read-only in the All view."}},
   {"ambiguousBom",new[]{"Bir yerleşim birden fazla BOM satırına eşleşiyor: {0}. Yanlış atama yapmamak için okuma durduruldu.","An occurrence maps to more than one BOM row: {0}. Reading stopped to prevent an ambiguous assignment."}},
   {"parentOwns",new[]{"{0}, üst montajın {1} layer'ına dahildir. Ayrı atamak için önce üst montajın atamasını kaldırın.","{0} belongs to its parent assembly's {1} layer. Remove the parent assignment before assigning this item separately."}},
   {"bomReady",new[]{"BOM satırlarını seçip Layer'a Ekle deyin. Otomatik atamada bütün kalacak montajları önce kutularından işaretleyin.","Select BOM rows and use Add To Layer. Before automatic assignment, check assemblies that must stay together."}},
   {"bomSummary",new[]{"{0} BOM Satırı · {1} Parça Yerleşimi · {2} Planlandı","{0} BOM Rows · {1} Part Occurrences · {2} Planned"}},
   {"bomAssembly",new[]{"Montaj","Assembly"}},
   {"bomChecked",new[]{"Seçilen: {0} BOM satırı{1}","Selected: {0} BOM rows{1}"}},
   {"bomHidden",new[]{" · {0} satır filtre veya kapalı montaj içinde"," · {0} rows outside the filter or in collapsed assemblies"}},
   {"bomNoGeometry",new[]{"Bu BOM satırında işlenebilir çizim yerleşimi yok.","This BOM row has no assignable drawing occurrence."}},
   {"search",new[]{"BOM İçinde Ara","Search BOM"}},
   {"family",new[]{"Parça / Ekipman Ailesi","Component / Equipment Family"}},
   {"scope",new[]{"Kapsam","Scope"}},
   {"count",new[]{"Adet","Quantity"}},
   {"target",new[]{"Hedef Layer","Target Layer"}},
   {"select",new[]{"Listeden Seçim Yapın","Select An Item From The List"}},
   {"add",new[]{"Layer'a Ekle","Add To Layer"}},
   {"remove",new[]{"Atamayı Kaldır","Remove Assignment"}},
   {"reveal",new[]{"Ağaçta Bul","Find In Browser"}},
   {"properties",new[]{"Özellikler","Properties"}},
   {"shared",new[]{"Aynı layer için renk ve çizgi tipi ortaktır.","Color and line type are shared by the same layer."}},
   {"preview",new[]{"Parça Önizlemesi","Component Preview"}},
   {"checkedSummary",new[]{"Seçilen: {0} aile · {1} yerleşim","Selected: {0} families · {1} occurrences"}},
   {"hiddenChecks",new[]{" · {0} aile filtre dışında"," · {0} families outside the filter"}},
   {"batchPlanned",new[]{"{0} aile seçilen layer'a eklendi.","{0} families added to the selected layer."}},
   {"batchRemoved",new[]{"{0} ailenin ataması kaldırıldı.","Assignments removed for {0} families."}},
   {"checksCleared",new[]{"Seçimler temizlendi. Layer atamaları korunuyor.","Selections cleared. Layer assignments are kept."}},
   {"checkHint",new[]{"Kutuları işaretleyip ortak Hedef Layer seçin. Son tıklanan öğe önizlenir.","Check boxes and choose a shared Target Layer. The last clicked item is previewed."}},
   {"noPreview",new[]{"Önizleme Bulunamadı","Preview Not Available"}},
   {"allSheets",new[]{"Tüm Sayfalar","All Sheets"}},
   {"activeSheet",new[]{"Aktif Sayfa","Active Sheet"}},
   {"apply",new[]{"Uygula","Apply"}},
   {"finish",new[]{"Bitir","Finish"}},
   {"cancel",new[]{"İptal","Cancel"}},
   {"ok",new[]{"Tamam","OK"}},
   {"elapsed",new[]{"Süre : {0:00} : {1:00}","Elapsed : {0:00} : {1:00}"}},
   {"phasePreparing",new[]{"Atama planı hazırlanıyor…","Preparing the assignment plan…"}},
   {"phaseLayers",new[]{"Layer özellikleri hazırlanıyor…","Preparing layer properties…"}},
   {"phaseView",new[]{"Görünüş kontrol ediliyor…","Checking the drawing view…"}},
   {"phaseReading",new[]{"Parçanın çizgileri Inventor'dan alınıyor…","Reading the component curves from Inventor…"}},
   {"phaseAssigning",new[]{"Çizgilere layer atanıyor…","Assigning layers to drawing segments…"}},
   {"batchPart",new[]{"Toplu atama ({0} çizgi)","Batch assignment ({0} segments)"}},
   {"phaseCommitting",new[]{"Inventor işlemi tamamlanıyor…","Committing the Inventor transaction…"}},
   {"phaseRedrawing",new[]{"Çizim ekranı yenileniyor…","Refreshing the drawing display…"}},
   {"phaseRollingBack",new[]{"Hata nedeniyle atamalar geri alınıyor…","Rolling back assignments after an error…"}},
   {"phaseCompleted",new[]{"Layer ataması tamamlandı.","Layer assignment completed."}},
   {"phaseRolledBack",new[]{"İşlem başarısız. Atamalar geri alındı.","Operation failed. Assignments were rolled back."}},
   {"phaseFailed",new[]{"İşlem tamamlanamadı. Hata bildirimini kontrol edin.","Operation could not complete. Check the error notice."}},
   {"progressView",new[]{"Görünüş {0}/{1} · {2} / {3}","View {0}/{1} · {2} / {3}"}},
   {"progressPart",new[]{"Parça: {0} · Layer: {1}","Component: {0} · Layer: {1}"}},
   {"progressCounts",new[]{"İşlenen parça/görünüş: {0}/{1} · Atanan çizgi: {2}","Processed component/view: {0}/{1} · Assigned segments: {2}"}},
   {"progressAge",new[]{"Son ilerleme bildirimi: {0} sn önce.","Last progress update: {0} seconds ago."}},
   {"progressWaiting",new[]{"Inventor işlemi bekleniyor; hata olduğu doğrulanmadı.","Waiting for Inventor; a failure has not been confirmed."}},
   {"progressLog",new[]{"İlerleme kaydı: {0}","Progress log: {0}"}},
   {"progressLogError",new[]{"İlerleme kaydı yazılamadı: {0}","Could not write the progress log: {0}"}},
   {"firstScan",new[]{"Önce BOM Listesini Oku Düğmesine Basın","Click Read BOM First"}},
   {"summary",new[]{"{0} Aile · {1} Yerleşim · {2} Aile Planlandı","{0} Families · {1} Occurrences · {2} Families Planned"}},
   {"whole",new[]{"Tek Kalem","Whole Assembly"}},
   {"part",new[]{"Parça","Part"}},
   {"notAssigned",new[]{"Atanmadı","Not Assigned"}},
   {"selection",new[]{"{0} · {1} Yerleşim","{0} · {1} Occurrences"}},
   {"includesChildren",new[]{"Bütün Alt Parçaları Dahildir.","Includes All Child Parts."}},
   {"ready",new[]{"Önce BOM Listesini Oku düğmesine basın. Başlangıçta layer atanmaz.","Click Read BOM first. No layers are assigned on startup."}},
   {"scanning",new[]{"BOM ve çizim yerleşimleri okunuyor…","Reading BOM and drawing occurrences…"}},
   {"scanned",new[]{"Tarama Tamamlandı. Ailelere Layer Verin veya Otomatik Layer Atama Düğmesini Kullanın.","Scan Complete. Assign Families To Layers Or Use Assign Layers Automatically."}},
   {"scanNotes",new[]{"Tarama Notları","Scan Notes"}},
   {"report",new[]{"Rapor","Report"}},
   {"scopeChanged",new[]{"Sayfa Kapsamı Değişti. Yeniden Tarayın.","Sheet Scope Changed. Scan Again."}},
   {"boundariesUpdated",new[]{"Tek Kalem Sınırları Güncellendi. Makinenin İç Parçaları Genel Aile Listesine Girmez.","Assembly Boundaries Updated. Internal Machine Parts Are Excluded From General Families."}},
   {"savePreferencesFailed",new[]{"Tercihler Bu Oturumda Kullanılacak; Kaydedilemedi: {0}","Preferences Will Be Used In This Session; Could Not Save Them: {0}"}},
   {"reviewFirst",new[]{"Atamadan Önce Tek Kalem Montajlar Seçimini Tamam İle Onaylayın.","Confirm Keep Assemblies Together Before Assigning Layers."}},
   {"reselect",new[]{"Montaj Sınırları Güncellendi. Listeden Yeniden Seçim Yapın.","Assembly Boundaries Updated. Select An Item From The List Again."}},
   {"chooseFirst",new[]{"Önce listeden seçim yapın veya kutuları işaretleyin.","Select a list item or check the boxes first."}},
   {"planned",new[]{"{0} Ailesi Plana Eklendi. Çizime Yazmak İçin Uygula.","{0} Was Added To The Plan. Click Apply To Update The Drawing."}},
   {"removed",new[]{"Ailenin Planı Kaldırıldı. Çizimde Daha Önce Uygulanmış Layer Değiştirilmedi.","Assignment Removed From The Plan. Previously Applied Drawing Layers Were Kept."}},
   {"autoDone",new[]{"{0} otomatik layer ataması planlandı. Seçili montajlar bütün tutuldu.","{0} automatic layer assignments planned. Checked assemblies were kept whole."}},
   {"resetDone",new[]{"Bu çizimin layer listesi ve atama planı temizlendi. Diğer çizimler değiştirilmedi.","This drawing's layer list and assignment plan were cleared. Other drawings were not changed."}},
   {"noBrowserNode",new[]{"Bu Kalemin Alt Montaj Düğümü Yok.","This Item Has No Subassembly Browser Node."}},
   {"browserFound",new[]{"Ailenin İlk Yerleşimi Inventor Ağacında Görünür Hâle Getirildi.","The First Family Occurrence Was Made Visible In The Inventor Browser."}},
   {"browserMissing",new[]{"Inventor Ağaç Düğümü Bulunamadı. Kaynak: {0}","Inventor Browser Node Not Found. Source: {0}"}},
   {"noAssignments",new[]{"Önce Elle Atayın veya Otomatik Layer Atama Düğmesini Kullanın.","Assign Layers Manually Or Use Assign Layers Automatically First."}},
   {"working",new[]{"Layer Ataması Yapılıyor. Lütfen Bekleyin…","Assigning Layers. Please Wait…"}},
   {"done",new[]{"Atama Tamamlandı.","Assignment Complete."}},
   {"failed",new[]{"Atama Tamamlanamadı. Layer Planınız Korundu.","Assignment Failed. Your Layer Plan Was Kept."}},
   {"result",new[]{"ATAMA TAMAMLANDI\n{0} Parça / Ekipman Yerleşimi\n{1} Çizgi Segmentine Layer Atandı.","ASSIGNMENT COMPLETE\n{0} Component / Equipment Occurrences\n{1} Drawing Segments Assigned To Layers."}},
   {"unseen",new[]{"{0} Alt Parçanın Görünüşlerde Çizgisi Yok.","{0} Child Parts Have No Drawing Curves In The Selected Views."}},
   {"saveDrawing",new[]{"Çizimi Kaydedip Normal DWG Dışa Aktarma İşleminizle Devam Edebilirsiniz.","Save The Drawing And Continue With Your Normal DWG Export Workflow."}},
   {"planKept",new[]{"Layer Planınız Korundu.","Your Layer Plan Was Kept."}},
   {"settings",new[]{"Ayarlar","Settings"}},
   {"language",new[]{"Uygulama Dili","Application Language"}},
   {"languageNote",new[]{"Dil Bu Pencereye Hemen Uygulanır. Inventor Sekmesi Pencereyi Kapattığınızda Yenilenir.","The Window Language Changes Immediately. The Inventor Ribbon Updates When You Close This Window."}},
   {"settingsSaveFailed",new[]{"Dil Tercihi Kaydedilemedi: {0}","Could Not Save Language Preference: {0}"}},
   {"assemblyHelp",new[]{"Makine veya Vana Gibi Bütün Kalacak Montajları İşaretleyin.\nİçindeki Bütün Parçalar Onun Layer'ına Gider. Aynı Ailedeki Montajlar Birlikte İşaretlenir.\nBorulama Gibi Açılacak Grupları İşaretlemeyin; İçindeki Aileler Birlikte Listelenir.","Check Assemblies That Must Stay Together, Such As Machines Or Valves.\nAll Their Child Parts Use The Same Layer. Assemblies In The Same Family Are Checked Together.\nLeave Routing Groups Unchecked To List Their Component Families Together."}},
   {"clearChecks",new[]{"Seçilenleri Temizle","Clear Selections"}},
   {"assemblyTooltip",new[]{"Aile: {0}\nAlt IPT: {1}\n{2}","Family: {0}\nChild IPT Files: {1}\n{2}"}},
   {"autoTip",new[]{"Seçili montajları bütün tutar; kalan atanmamış parça ailelerine Layer1, Layer2… verir.","Keeps checked assemblies whole, then assigns Layer1, Layer2… to remaining unassigned part families."}},
   {"assemblyTip",new[]{"Makine ve Vanaları Bir Kere İşaretleyin. İçindeki Bütün Parçalar Tek Layer'a Gider.","Mark Machines And Valves Once. All Their Child Parts Use One Layer."}},
   {"scopeTip",new[]{"Kapsam Değişikliği Tarama ve Planı Temizler; Çizimdeki Layer'ları Silmez.","Changing Scope Clears The Scan And Plan; Existing Drawing Layers Are Kept."}},
   {"selectDrawing",new[]{"Bir IDW veya DWG Teknik Resmi Açın.","Open An IDW Or DWG Drawing."}},
   {"ribbonButton",new[]{"Layer Ata","Assign Layers"}},
   {"ribbonPanel",new[]{"Layer İşlemleri","Layer Tools"}},
   {"ribbonTip",new[]{"Aileleri Tarar; Parçaları ve Tek Kalem Montajları Layer'lara Atar.","Scans Families And Assigns Parts And Whole Assemblies To Layers."}},
   {"color0",new[]{"Siyah","Black"}}, {"color1",new[]{"Beyaz","White"}},
   {"color2",new[]{"Kırmızı","Red"}}, {"color3",new[]{"Sarı","Yellow"}},
   {"color4",new[]{"Yeşil","Green"}}, {"color5",new[]{"Camgöbeği","Cyan"}},
   {"color6",new[]{"Mavi","Blue"}}, {"color7",new[]{"Magenta","Magenta"}},
   {"color8",new[]{"Turuncu","Orange"}}, {"color9",new[]{"Gri","Gray"}}
  };
  public static IEnumerable<string> Keys=>Words.Keys;
  public static string T(string key,params object[] args) {
   if(!Words.TryGetValue(key,out var pair))throw new ArgumentException("Unknown UI resource: "+key);
   string text=pair[English?1:0];
   return args.Length==0?text:string.Format(English?CultureInfo.GetCultureInfo("en-US"):CultureInfo.GetCultureInfo("tr-TR"),text,args);
  }
  static string SettingsPath=>Path.Combine(LocalStore.Folder,"Ayarlar.json");
  public static void Load(){Language="tr";try{if(File.Exists(SettingsPath)){var setting=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(SettingsPath));if(setting!=null&&setting.TryGetValue("language",out var lang)&&lang=="en")Language="en";}}catch{Language="tr";}}
  public static void SetLanguage(string language,bool persist=true) {
   if(language!="tr"&&language!="en")throw new ArgumentException("Invalid language.");
   if(persist){Directory.CreateDirectory(LocalStore.Folder);string temp=SettingsPath+".tmp";File.WriteAllText(temp,JsonSerializer.Serialize(new Dictionary<string,string>{{"language",language}}));File.Move(temp,SettingsPath,true);}
   if(Language==language)return;Language=language;LanguageChanged?.Invoke();
  }
 }
}
