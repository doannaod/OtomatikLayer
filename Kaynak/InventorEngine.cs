using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using System.Diagnostics;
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
  public BomCatalog Bom;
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
  public string Report="",ProgressReport="";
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
    if(descriptor==null){result.Notes.Add(I18n.S("Model kaynağı olmayan görünüş atlandı: ","View without a model source was skipped: ")+sheet.Name+" / "+view.Name);continue;}
    if(descriptor.ReferenceMissing||descriptor.ReferenceDisabled||descriptor.ReferenceSuppressed)
     throw new InvalidOperationException(I18n.S("Kaynak model okunamıyor: ","Cannot read source model: ")+sheet.Name+" / "+view.Name+I18n.S(". Eksik veya bastırılmış bağlantıyı düzeltip tekrar tarayın.",". Fix the missing or suppressed reference and scan again."));
    Inv.Document model=(Inv.Document)descriptor.ReferencedDocument;
    if(model==null)throw new InvalidOperationException(I18n.S("Kaynak model yüklenemedi: ","Could not load source model: ")+view.Name);
    string state=view.ActiveModelState??"";
    string file=model.FullFileName;
    // A shared COM document may expose only one active state. Refuse ambiguous scans.
    if(fileStates.TryGetValue(file,out string previous)&&!string.Equals(previous,state,StringComparison.OrdinalIgnoreCase))
     throw new InvalidOperationException(I18n.S("Aynı dosyanın farklı model durumları birlikte bulundu: ","Different model states of the same file were found together: ")+model.DisplayName+I18n.S(". Her model durumunu ayrı çizimde işleyin; yanlış yerleşim saymamak için tarama durduruldu.",". Process each model state in a separate drawing. Scanning stopped to prevent incorrect occurrence counts."));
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
    } else throw new InvalidOperationException(I18n.S("Bu görünüşün kaynağı IPT/IAM değil: ","The source of this view is not IPT/IAM: ")+model.DisplayName+I18n.S(". IPN ve diğer kaynaklar bu sürümde desteklenmiyor.",". IPN and other sources are not supported in this version."));
   }
   if(result.Model.Roots.Count==0)throw new InvalidOperationException(I18n.S("Seçilen sayfalarda okunabilir IPT veya IAM yerleşimi bulunamadı.","No readable IPT or IAM occurrences were found on the selected sheets."));
   result.BoundariesReviewed=true;
   result.Bom=BomReader.Read(result);
   result.Model.Rebuild();
   if(!result.Model.AllNodes().Any(n=>n.IsAssembly))result.BoundariesReviewed=true;
   if(result.Suppressed>0)result.Notes.Add(result.Suppressed+I18n.S(" bastırılmış yerleşim atlandı."," suppressed occurrences were skipped."));
   if(result.Virtual>0)result.Notes.Add(result.Virtual+I18n.S(" sanal bileşenin çizim geometrisi yok; atlandı."," virtual components have no drawing geometry and were skipped."));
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
    try {var p=model.PropertySets["{32853F0F-3444-11D1-9E93-0060B03C1CA6}"];name=Convert.ToString(p.ItemByPropId[(int)Inv.PropertiesForDesignTrackingPropertiesEnum.kPartNumberDesignTrackingProperties].Value);description=Convert.ToString(p.ItemByPropId[(int)Inv.PropertiesForDesignTrackingPropertiesEnum.kDescriptionDesignTrackingProperties].Value);}catch{}
    if(string.IsNullOrWhiteSpace(name))name=Path.GetFileNameWithoutExtension(model.FullFileName);
    if(string.IsNullOrWhiteSpace(name))name=occurrence?.Name??model.DisplayName;
    label=Tuple.Create(name,description);labels[key]=label;
   }
   bool assembly=model is Inv.AssemblyDocument;
   string family=Names.Family(label.Item1);
   if(string.IsNullOrWhiteSpace(family))family=Names.Family(Path.GetFileNameWithoutExtension(model.FullFileName));
   if(string.IsNullOrWhiteSpace(family))family="ADSIZ "+model.InternalName;
   return new PartNode{Id=id,SourceId=source,Name=label.Item1,Description=label.Item2,File=model.FullFileName,Parent=parent,Occurrence=occurrence,OccurrenceName=occurrence?.Name??"",ModelDocument=model,ModelKey=key,IsAssembly=assembly,FamilyName=family,FamilyKey=(assembly?"A|":"P|")+family};
  }
  public ApplyResult Apply(ScanData data,LayerPlan plan,Action<ApplyProgress> progress=null) {
   if(plan.Assignments.Count==0)throw new InvalidOperationException(I18n.S("Henüz layer ataması yapılmadı.","No layers have been assigned yet."));
   if(app.ActiveDocument==null||app.ActiveDocument.InternalName!=data.InternalName||drawing.FullFileName!=data.DrawingName)
    throw new InvalidOperationException(I18n.S("Aktif çizim değişmiş. Yeniden tarayın.","The active drawing has changed. Scan again."));
   if(!drawing.IsModifiable)throw new InvalidOperationException(I18n.S("Çizim şu anda değiştirilemiyor. Salt okunur durumunu veya açık düzenleme işlemini kontrol edin.","The drawing cannot be modified at present. Check its read-only status or active editing operation."));
   using var monitor=new ApplyProgressTracker(progress);
   var result=new ApplyResult{ProgressReport=monitor.Path};var log=new StringBuilder();var metrics=new ApplyMetrics();long operationStart=Stopwatch.GetTimestamp();
   log.AppendLine(I18n.S("Otomatik Layer ","Automatic Layer ")+typeof(InventorEngine).Assembly.GetName().Version.ToString(3)+" · "+DateTime.Now.ToString("O"));log.AppendLine(drawing.FullFileName);
   foreach(string note in data.Notes)log.AppendLine(I18n.S("NOT: ","NOTE: ")+note);
   var selected=new Dictionary<string,Tuple<PartNode,string>>(StringComparer.OrdinalIgnoreCase);
   foreach(var p in plan.Assignments) {
    if(!data.Model.Groups.TryGetValue(p.Key,out var group))throw new InvalidOperationException(I18n.S("Aile listesi değişmiş. Yeniden tarayın.","The family list has changed. Scan again."));
    if(!plan.Styles.ContainsKey(p.Value))throw new InvalidOperationException(I18n.S("Layer özellikleri eksik: ","Missing layer properties: ")+p.Value);
    foreach(var member in group.Members)foreach(var leaf in member.Leaves()) {
     if(selected.TryGetValue(leaf.Id,out var existing)&&!existing.Item2.Equals(p.Value,StringComparison.OrdinalIgnoreCase))
      throw new InvalidOperationException(I18n.S("Bir parça iki farklı layer'a planlanmış. İşlem durduruldu.","A part was planned for two different layers. The operation was stopped."));
     selected[leaf.Id]=Tuple.Create(leaf,p.Value);
    }
    result.Members+=group.Count;
    log.AppendLine(I18n.S("AİLE: ","FAMILY: ")+group.Name+I18n.S(" | adet="," | quantity=")+group.Count+" | layer="+p.Value+I18n.S(" | bütün montaj="," | whole assembly=")+group.WholeAssembly);
   }
   var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   monitor.SetTotal(data.Views.Sum(v=>(long)selected.Values.Count(x=>string.Equals(x.Item1.SourceId,v.SourceId,StringComparison.OrdinalIgnoreCase))),data.Views.Count);
   Inv.Transaction transaction=null;
   bool screen=app.ScreenUpdating,committed=false;
   try {
    transaction=app.TransactionManager.StartTransaction((Inv._Document)drawing,I18n.S("Otomatik Layer","Automatic Layer"));
    app.ScreenUpdating=false;
    var layers=new Dictionary<string,Inv.Layer>(StringComparer.OrdinalIgnoreCase);
    foreach(string name in selected.Values.Select(x=>x.Item2).Distinct(StringComparer.OrdinalIgnoreCase)){monitor.BeginLayer(name);layers[name]=GetLayer(plan.Styles[name]);}
    // Assign each leaf once per view; atomic parents never overlap the global part families.
    int viewIndex=0;
    foreach(var binding in data.Views) {
     string sheetName=binding.Sheet.Name,viewName=binding.View.Name;
     monitor.BeginView(++viewIndex,sheetName,viewName);
     var desc=binding.View.ReferencedDocumentDescriptor;
     if(desc==null||desc.ReferenceMissing||!string.Equals(((Inv.Document)desc.ReferencedDocument).FullFileName+"\u001f"+(binding.View.ActiveModelState??""),binding.SourceId,StringComparison.OrdinalIgnoreCase))
      throw new InvalidOperationException(I18n.S("Görünüş kaynağı değişmiş: ","The view source has changed: ")+binding.View.Name+I18n.S(". Yeniden tarayın.",". Scan again."));
     var batches=new LayerBatchQueue<Inv.DrawingCurveSegment>(256,(name,segments)=>{
      long started=Stopwatch.GetTimestamp();var objects=app.TransientObjects.CreateObjectCollection();foreach(var segment in segments)objects.Add(segment);metrics.CollectionTicks+=Stopwatch.GetTimestamp()-started;
      monitor.BeginBatch(name,segments.Count);started=Stopwatch.GetTimestamp();binding.Sheet.ChangeLayer(objects,layers[name]);metrics.WriteTicks+=Stopwatch.GetTimestamp()-started;metrics.BatchCalls++;monitor.Assigned(segments.Count);
     });
     foreach(var item in selected.Values) {
      var leaf=item.Item1;if(!string.Equals(leaf.SourceId,binding.SourceId,StringComparison.OrdinalIgnoreCase))continue;
      monitor.BeginPart(leaf.Name,item.Item2);
      long readStart=Stopwatch.GetTimestamp();
      var curves=leaf.Occurrence==null?binding.View.DrawingCurves[Type.Missing]:binding.View.DrawingCurves[leaf.Occurrence];
      metrics.ReadTicks+=Stopwatch.GetTimestamp()-readStart;
      monitor.BeginAssigning();
      int count=0;
      if(curves!=null)foreach(Inv.DrawingCurve curve in curves) {
       // Let layer settings control export color/line type/weight; clear per-curve overrides.
       long overrideStart=Stopwatch.GetTimestamp();curve.Color=null;curve.LineType=Inv.LineTypeEnum.kDefaultLineType;curve.LineWeight=0;metrics.OverrideTicks+=Stopwatch.GetTimestamp()-overrideStart;
       foreach(Inv.DrawingCurveSegment segment in curve.Segments) {
        batches.Add(item.Item2,segment);
        count++;
       }
      }
      if(count>0)seen.Add(leaf.Id);
      result.Segments+=count;
      monitor.CompletePart();
      log.AppendLine(sheetName+" / "+viewName+" | "+leaf.Id.Replace('\u001e','/')+" | "+item.Item2+I18n.S(" | çizgi="," | segments=")+count);
     }
     batches.FlushAll();
    }
    if(result.Segments==0)throw new InvalidOperationException(I18n.S("Seçilen ailelere ait görünür çizgi bulunamadı. Hiçbir atama uygulanmadı.","No drawing curves were found for the selected families. No assignment was applied."));
    result.Unseen=selected.Count-seen.Count;
    log.AppendLine(I18n.S("SONUÇ: BAŞARILI; yerleşim=","RESULT: SUCCESS; occurrences=")+result.Members+I18n.S("; çizgi=","; segments=")+result.Segments+I18n.S("; görünüşte çizgisi bulunmayan alt parça=","; child parts without drawing curves=")+result.Unseen);
    monitor.SetStage(ApplyStage.Committing);long commitStart=Stopwatch.GetTimestamp();transaction.End();metrics.CommitTicks+=Stopwatch.GetTimestamp()-commitStart;transaction=null;committed=true;
   } catch(Exception ex) {
    if(transaction!=null) {try {monitor.SetStage(ApplyStage.RollingBack);transaction.Abort();}catch(Exception abort){monitor.SetStage(ApplyStage.Failed);log.AppendLine(I18n.S("GERİ ALMA HATASI: ","ROLLBACK ERROR: ")+abort);throw new InvalidOperationException(I18n.S("Atama başarısız; otomatik geri alma da hata verdi. Çizimi kaydetmeden önce Geri Al ile kontrol edin.","The assignment failed and automatic rollback also failed. Check Undo before saving the drawing."),ex);}}
    monitor.SetStage(ApplyStage.RolledBack);
    log.AppendLine(I18n.S("SONUÇ: GERİ ALINDI\n","RESULT: ROLLED BACK\n")+ex);
    try{result.Report=LocalStore.Log(log.ToString());}catch{}
    throw new InvalidOperationException(ex.Message+(result.Report==""?"":I18n.S("\nRapor: ","\nReport: ")+result.Report),ex);
   } finally {if(committed)monitor.SetStage(ApplyStage.Redrawing);long screenStart=Stopwatch.GetTimestamp();app.ScreenUpdating=screen;metrics.ScreenTicks+=Stopwatch.GetTimestamp()-screenStart;}
   if(committed){metrics.TotalTicks=Stopwatch.GetTimestamp()-operationStart;log.AppendLine(metrics.Describe());try{result.Report=LocalStore.Log(log.ToString());}catch(Exception ex){result.Report=I18n.S("Rapor kaydedilemedi: ","Could not save report: ")+ex.Message;}monitor.SetStage(ApplyStage.Completed);}
   return result;
  }
  Inv.Layer GetLayer(LayerSpec spec) {
   spec.Validate();Inv.Layer layer=null;
   foreach(Inv.Layer existing in drawing.StylesManager.Layers)if(existing.Name.Equals(spec.Name,StringComparison.OrdinalIgnoreCase)){layer=existing;break;}
   if(layer==null)layer=(Inv.Layer)drawing.StylesManager.Layers[1].Copy(spec.Name);
   if(layer.StyleLocation==Inv.StyleLocationEnum.kLibraryStyleLocation)layer=(Inv.Layer)layer.ConvertToLocal();
   // AutomaticColor accepts only True. Setting Color selects explicit color itself.
   layer.Visible=true;layer.Plot=true;
   var c=spec.EffectiveColor;layer.Color=app.TransientObjects.CreateColor(c.R,c.G,c.B);
   var line=Inv.LineTypeEnum.kContinuousLineType;
   switch(spec.Line){case "Dashed":line=Inv.LineTypeEnum.kDashedLineType;break;case "Hidden":line=Inv.LineTypeEnum.kDashedHiddenLineType;break;case "Chain":line=Inv.LineTypeEnum.kChainLineType;break;case "Dotted":line=Inv.LineTypeEnum.kDottedLineType;break;}
   if(!string.IsNullOrEmpty(spec.LinFile)){if(!File.Exists(spec.LinFile))throw new FileNotFoundException(I18n.S("LIN dosyası bulunamadı.","LIN file not found."),spec.LinFile);layer.SetCustomLineType(spec.LinFile,spec.Line,true);}else layer.LineType=line;
   if(spec.WeightMm.HasValue)layer.LineWeight=spec.WeightMm.Value/10.0;
   return layer;
  }
 }
}
