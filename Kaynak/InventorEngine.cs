using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using Inv=Inventor;

namespace OtomatikLayer {
 public sealed class ViewBinding {
  public Inv.Sheet Sheet;
  public Inv.DrawingView View;
  public string SourceId="", State="";
 }
 public sealed class ScanData {
  public ProjectModel Model=new ProjectModel();
  public readonly List<ViewBinding> Views=new List<ViewBinding>();
  public readonly List<string> Notes=new List<string>();
  public string DrawingName="", InternalName="";
  public bool BoundariesReviewed;
  public int Suppressed, Virtual;
 }
 public static class LocalStore {
  public static string Folder {get {return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OtomatikLayer");}}
  static string Key(Inv.DrawingDocument drawing) {
   string identity=drawing.InternalName+"|"+drawing.FullFileName;
   return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
  }
  public static bool HasAtomic(Inv.DrawingDocument drawing){return File.Exists(Path.Combine(Folder,"MontajTercihleri",Key(drawing)+".json"));}
  public static string[] ReadAtomic(Inv.DrawingDocument drawing) {
   string f=Path.Combine(Folder,"MontajTercihleri",Key(drawing)+".json");
   if(!File.Exists(f))return Array.Empty<string>();
   return JsonSerializer.Deserialize<string[]>(File.ReadAllText(f))??Array.Empty<string>();
  }
  public static void SaveAtomic(Inv.DrawingDocument drawing,IEnumerable<string> keys) {
   string dir=Path.Combine(Folder,"MontajTercihleri");Directory.CreateDirectory(dir);
   string target=Path.Combine(dir,Key(drawing)+".json"),temp=target+".tmp";
   File.WriteAllText(temp,JsonSerializer.Serialize(keys.OrderBy(x=>x).ToArray()),new UTF8Encoding(false));File.Move(temp,target,true);
  }
  public static string Log(string text) {
   string dir=Path.Combine(Folder,"Raporlar");Directory.CreateDirectory(dir);
   string path=Path.Combine(dir,"Layer_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".txt");
   File.WriteAllText(path,text,new UTF8Encoding(true));return path;
  }
 }
 public sealed class ApplyResult {
  public int Segments,Members,Unseen;
  public string Report="";
 }
 public sealed class InventorEngine {
  readonly Inv.Application app;
  readonly Inv.DrawingDocument drawing;
  public InventorEngine(Inv.Application application,Inv.DrawingDocument document){app=application;drawing=document;}
  public ScanData Scan(bool allSheets) {
   var result=new ScanData{DrawingName=drawing.FullFileName,InternalName=drawing.InternalName};
   var sources=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   var fileStates=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
   var labels=new Dictionary<string,Tuple<string,string>>(StringComparer.OrdinalIgnoreCase);
   var sheets=new List<Inv.Sheet>();
   if(allSheets){foreach(Inv.Sheet s in drawing.Sheets)sheets.Add(s);}else sheets.Add(drawing.ActiveSheet);
   foreach(var sheet in sheets) foreach(Inv.DrawingView view in sheet.DrawingViews) {
    var descriptor=view.ReferencedDocumentDescriptor;
    if(descriptor==null){result.Notes.Add("Model kaynağı olmayan görünüş atlandı: "+sheet.Name+" / "+view.Name);continue;}
    if(descriptor.ReferenceMissing||descriptor.ReferenceDisabled||descriptor.ReferenceSuppressed)
     throw new InvalidOperationException("Kaynak model okunamıyor: "+sheet.Name+" / "+view.Name+". Eksik veya bastırılmış bağlantıyı düzeltip tekrar tarayın.");
    Inv.Document model=(Inv.Document)descriptor.ReferencedDocument;
    if(model==null)throw new InvalidOperationException("Kaynak model yüklenemedi: "+view.Name);
    string state=view.ActiveModelState??"";
    string file=model.FullFileName;
    // A shared COM document may expose only one active state. Refuse ambiguous scans.
    if(fileStates.TryGetValue(file,out string previous)&&!string.Equals(previous,state,StringComparison.OrdinalIgnoreCase))
     throw new InvalidOperationException("Aynı dosyanın farklı model durumları birlikte bulundu: "+model.DisplayName+". Her model durumunu ayrı çizimde işleyin; yanlış yerleşim saymamak için tarama durduruldu.");
    fileStates[file]=state;
    string id=file+"\u001f"+state;
    result.Views.Add(new ViewBinding{View=view,Sheet=sheet,SourceId=id,State=state});
    if(!sources.Add(id))continue;
    if(model is Inv.AssemblyDocument assembly) {
     var root=Describe(model,null,id,id+"\u001eROOT",null,labels);
     result.Model.Roots.Add(root);
     foreach(Inv.ComponentOccurrence occurrence in assembly.ComponentDefinition.Occurrences) {
      var n=ReadNode(occurrence,id,root.Id,root,result,labels);
      if(n!=null)root.Children.Add(n);
     }
    } else if(model is Inv.PartDocument) {
     var n=Describe(model,null,id,id+"\u001ePART",null,labels);
     result.Model.Roots.Add(n);
    } else throw new InvalidOperationException("Bu görünüşün kaynağı IPT/IAM değil: "+model.DisplayName+". IPN ve diğer kaynaklar bu sürümde desteklenmiyor.");
   }
   if(result.Model.Roots.Count==0)throw new InvalidOperationException("Seçilen sayfalarda okunabilir IPT veya IAM yerleşimi bulunamadı.");
   try {result.Model.Atomic.UnionWith(LocalStore.ReadAtomic(drawing));result.BoundariesReviewed=LocalStore.HasAtomic(drawing);}
   catch(Exception ex){result.Notes.Add("Önceki tek kalem tercihleri okunamadı: "+ex.Message);}
   result.Model.Rebuild();
   if(!result.Model.AllNodes().Any(n=>n.IsAssembly))result.BoundariesReviewed=true;
   if(result.Suppressed>0)result.Notes.Add(result.Suppressed+" bastırılmış yerleşim atlandı.");
   if(result.Virtual>0)result.Notes.Add(result.Virtual+" sanal bileşenin çizim geometrisi yok; atlandı.");
   return result;
  }
  PartNode ReadNode(Inv.ComponentOccurrence occurrence,string source,string parentId,PartNode parent,ScanData result,Dictionary<string,Tuple<string,string>> labels) {
   if(occurrence.Suppressed){result.Suppressed++;return null;}
   if(occurrence.Definition is Inv.VirtualComponentDefinition){result.Virtual++;return null;}
   var definition=(Inv.ComponentDefinition)occurrence.Definition;
   Inv.Document model=(Inv.Document)definition.Document;
   var n=Describe(model,occurrence,source,parentId+"\u001e"+occurrence.Name,parent,labels);
   if(n.IsAssembly)foreach(Inv.ComponentOccurrence child in occurrence.SubOccurrences) {
    var c=ReadNode(child,source,n.Id,n,result,labels);if(c!=null)n.Children.Add(c);
   }
   return n;
  }
  PartNode Describe(Inv.Document model,Inv.ComponentOccurrence occurrence,string source,string id,PartNode parent,Dictionary<string,Tuple<string,string>> labels) {
   string key=model.FullDocumentName;
   if(!labels.TryGetValue(key,out var label)) {
    string name="",description="";
    try {var p=model.PropertySets["{32853F0F-3444-11D1-9E93-0060B03C1CA6}"];name=Convert.ToString(p["Part Number"].Value);description=Convert.ToString(p["Description"].Value);}catch{}
    if(string.IsNullOrWhiteSpace(name))name=Path.GetFileNameWithoutExtension(model.FullFileName);
    if(string.IsNullOrWhiteSpace(name))name=occurrence?.Name??model.DisplayName;
    label=Tuple.Create(name,description);labels[key]=label;
   }
   bool assembly=model is Inv.AssemblyDocument;
   string family=Names.Family(label.Item1);
   if(string.IsNullOrWhiteSpace(family))family=Names.Family(Path.GetFileNameWithoutExtension(model.FullFileName));
   if(string.IsNullOrWhiteSpace(family))family="ADSIZ "+model.InternalName;
   return new PartNode{Id=id,SourceId=source,Name=label.Item1,Description=label.Item2,File=model.FullFileName,Parent=parent,Occurrence=occurrence,IsAssembly=assembly,FamilyName=family,FamilyKey=(assembly?"A|":"P|")+family};
  }
  public ApplyResult Apply(ScanData data,LayerPlan plan) {
   if(plan.Assignments.Count==0)throw new InvalidOperationException("Henüz layer ataması yapılmadı.");
   if(app.ActiveDocument==null||app.ActiveDocument.InternalName!=data.InternalName||drawing.FullFileName!=data.DrawingName)
    throw new InvalidOperationException("Aktif çizim değişmiş. Yeniden tarayın.");
   if(!drawing.IsModifiable)throw new InvalidOperationException("Çizim şu anda değiştirilemiyor. Salt okunur durumunu veya açık düzenleme işlemini kontrol edin.");
   var result=new ApplyResult();var log=new StringBuilder();
   log.AppendLine("Otomatik Layer "+typeof(InventorEngine).Assembly.GetName().Version.ToString(3)+" · "+DateTime.Now.ToString("O"));log.AppendLine(drawing.FullFileName);
   foreach(string note in data.Notes)log.AppendLine("NOT: "+note);
   var selected=new Dictionary<string,Tuple<PartNode,string>>(StringComparer.OrdinalIgnoreCase);
   foreach(var p in plan.Assignments) {
    if(!data.Model.Groups.TryGetValue(p.Key,out var group))throw new InvalidOperationException("Aile listesi değişmiş. Yeniden tarayın.");
    if(!plan.Styles.ContainsKey(p.Value))throw new InvalidOperationException("Layer özellikleri eksik: "+p.Value);
    foreach(var member in group.Members)foreach(var leaf in member.Leaves()) {
     if(selected.TryGetValue(leaf.Id,out var existing)&&!existing.Item2.Equals(p.Value,StringComparison.OrdinalIgnoreCase))
      throw new InvalidOperationException("Bir parça iki farklı layer'a planlanmış. İşlem durduruldu.");
     selected[leaf.Id]=Tuple.Create(leaf,p.Value);
    }
    result.Members+=group.Count;
    log.AppendLine("AİLE: "+group.Name+" | adet="+group.Count+" | layer="+p.Value+" | bütün montaj="+group.WholeAssembly);
   }
   var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   var verification=new List<Tuple<Inv.DrawingCurveSegment,string>>();
   Inv.Transaction transaction=null;
   bool screen=app.ScreenUpdating,committed=false;
   try {
    transaction=app.TransactionManager.StartTransaction((Inv._Document)drawing,"Otomatik Layer");
    app.ScreenUpdating=false;
    var layers=new Dictionary<string,Inv.Layer>(StringComparer.OrdinalIgnoreCase);
    foreach(string name in selected.Values.Select(x=>x.Item2).Distinct(StringComparer.OrdinalIgnoreCase))layers[name]=GetLayer(plan.Styles[name]);
    // Assign each leaf once per view; atomic parents never overlap the global part families.
    foreach(var binding in data.Views) {
     var desc=binding.View.ReferencedDocumentDescriptor;
     if(desc==null||desc.ReferenceMissing||!string.Equals(((Inv.Document)desc.ReferencedDocument).FullFileName+"\u001f"+(binding.View.ActiveModelState??""),binding.SourceId,StringComparison.OrdinalIgnoreCase))
      throw new InvalidOperationException("Görünüş kaynağı değişmiş: "+binding.View.Name+". Yeniden tarayın.");
     foreach(var item in selected.Values) {
      var leaf=item.Item1;if(!string.Equals(leaf.SourceId,binding.SourceId,StringComparison.OrdinalIgnoreCase))continue;
      var curves=leaf.Occurrence==null?binding.View.DrawingCurves[Type.Missing]:binding.View.DrawingCurves[leaf.Occurrence];
      int count=0;
      if(curves!=null)foreach(Inv.DrawingCurve curve in curves) {
       // Let layer settings control export color/line type/weight; clear per-curve overrides.
       curve.Color=null;curve.LineType=Inv.LineTypeEnum.kDefaultLineType;curve.LineWeight=0;
       foreach(Inv.DrawingCurveSegment segment in curve.Segments) {
        segment.Layer=layers[item.Item2];
        if(segment.Layer==null||!segment.Layer.Name.Equals(item.Item2,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Layer ataması doğrulanamadı: "+leaf.Name);
        verification.Add(Tuple.Create(segment,item.Item2));
        count++;
       }
      }
      if(count>0)seen.Add(leaf.Id);
      result.Segments+=count;
      log.AppendLine(binding.Sheet.Name+" / "+binding.View.Name+" | "+leaf.Id.Replace('\u001e','/')+" | "+item.Item2+" | çizgi="+count);
     }
    }
    if(result.Segments==0)throw new InvalidOperationException("Seçilen ailelere ait görünür çizgi bulunamadı. Hiçbir atama uygulanmadı.");
    foreach(var check in verification)if(check.Item1.Layer==null||!check.Item1.Layer.Name.Equals(check.Item2,StringComparison.OrdinalIgnoreCase))
     throw new InvalidOperationException("Son kontrolde bir çizginin layer'ı uyuşmadı. Atamalar geri alınacak; rapordaki görünüşü kontrol edin.");
    result.Unseen=selected.Count-seen.Count;
    log.AppendLine("SONUÇ: BAŞARILI; yerleşim="+result.Members+"; çizgi="+result.Segments+"; görünüşte çizgisi bulunmayan alt parça="+result.Unseen);
    transaction.End();transaction=null;committed=true;
   } catch(Exception ex) {
    if(transaction!=null) {try {transaction.Abort();}catch(Exception abort){log.AppendLine("GERİ ALMA HATASI: "+abort);throw new InvalidOperationException("Atama başarısız; otomatik geri alma da hata verdi. Çizimi kaydetmeden önce Geri Al ile kontrol edin.",ex);}}
    log.AppendLine("SONUÇ: GERİ ALINDI\n"+ex);
    try{result.Report=LocalStore.Log(log.ToString());}catch{}
    throw new InvalidOperationException(ex.Message+(result.Report==""?"":"\nRapor: "+result.Report),ex);
   } finally {app.ScreenUpdating=screen;}
   if(committed){try{result.Report=LocalStore.Log(log.ToString());}catch(Exception ex){result.Report="Rapor kaydedilemedi: "+ex.Message;}}
   return result;
  }
  Inv.Layer GetLayer(LayerSpec spec) {
   Names.CheckLayer(spec.Name);Inv.Layer layer=null;
   foreach(Inv.Layer existing in drawing.StylesManager.Layers)if(existing.Name.Equals(spec.Name,StringComparison.OrdinalIgnoreCase)){layer=existing;break;}
   if(layer==null)layer=(Inv.Layer)drawing.StylesManager.Layers[1].Copy(spec.Name);
   // AutomaticColor accepts only True. Setting Color selects explicit color itself.
   layer.Visible=true;layer.Plot=true;
   var c=Palette.Colors[spec.ColorIndex];layer.Color=app.TransientObjects.CreateColor(c.R,c.G,c.B);
   var line=Inv.LineTypeEnum.kContinuousLineType;
   switch(spec.Line){case "Dashed":line=Inv.LineTypeEnum.kDashedLineType;break;case "Hidden":line=Inv.LineTypeEnum.kDashedHiddenLineType;break;case "Chain":line=Inv.LineTypeEnum.kChainLineType;break;case "Dotted":line=Inv.LineTypeEnum.kDottedLineType;break;}
   layer.LineType=line;
   if(layer.LineType!=line||layer.Color.Red!=c.R||layer.Color.Green!=c.G||layer.Color.Blue!=c.B)throw new InvalidOperationException("Layer özellikleri doğrulanamadı: "+spec.Name);
   return layer;
  }
 }
}
