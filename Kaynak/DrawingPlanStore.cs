using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Inv=Inventor;

namespace OtomatikLayer {
 public sealed class DrawingPlanSnapshot {
  public int Version {get;set;}=1;
  public string AppliedPlanSignature {get;set;}
  public int? BomReadCount {get;set;}
  public bool ExplicitApplyRequest {get;set;}
  public Dictionary<string,string> Assignments {get;set;}=new Dictionary<string,string>();
  public List<SavedLayer> Styles {get;set;}=new List<SavedLayer>();
  public List<SavedLayer> Library {get;set;}
  public List<string> Checked {get;set;}=new List<string>();
  public List<string> Expanded {get;set;}=new List<string>();
  public bool HasTree {get;set;}
  public int Scope {get;set;}
  public string Draft {get;set;}="";
  public int Color {get;set;}
  public string Line {get;set;}="Continuous";
 }
 public sealed class SavedLayer {
  public int? Rgb {get;set;}
  public int? Aci {get;set;}
  public double? WeightMm {get;set;}
  public string LinFile {get;set;}="";
  public string Name {get;set;}="";
  public int Color {get;set;}
  public string Line {get;set;}="Continuous";
 }
 public static class DrawingPlanStore {
  const string SetName="OtomatikLayerPlanV1",ValueName="PlanJson";
  public static DrawingPlanSnapshot Decode(string json) {
   var value=JsonSerializer.Deserialize<DrawingPlanSnapshot>(json)??throw new InvalidOperationException("Empty layer plan.");
   if(value.Version!=1)throw new InvalidOperationException(I18n.S("Layer planı sürümü desteklenmiyor.","Unsupported layer plan version."));
   // Validate into a temporary plan before touching the live UI.
   var plan=new LayerPlan();
   foreach(var style in value.Styles){var spec=new LayerSpec{Name=style.Name,ColorIndex=style.Color,Line=style.Line,LinFile=style.LinFile,Rgb=style.Rgb,Aci=style.Aci,WeightMm=style.WeightMm};spec.Validate();plan.Assign("check",style.Name,style.Color,style.Line);}
   if(value.Library!=null){var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(var item in value.Library){var spec=LayerLibrary.Unpack(item);spec.Validate();if(!names.Add(spec.Name))throw new InvalidOperationException("Duplicate drawing layer library item.");}}
   foreach(var pair in value.Assignments)if(string.IsNullOrEmpty(pair.Key)||!plan.Styles.ContainsKey(pair.Value))throw new InvalidOperationException(I18n.S("Kayıtlı layer planı eksik veya bozuk.","The saved layer plan is incomplete or corrupt."));
   if(value.Scope<0||value.Scope>1||value.Color<0||value.Color>=Palette.Colors.Length||!Palette.Lines.Contains(value.Line))throw new InvalidOperationException("Invalid layer plan settings.");
   return value;
  }
  public static string Encode(DrawingPlanSnapshot value)=>JsonSerializer.Serialize(value);
  public static DrawingPlanSnapshot Load(Inv.DrawingDocument doc) {
   if(doc==null||!doc.AttributeSets.NameIsUsed[SetName])return null;
   return Decode((string)doc.AttributeSets[SetName][ValueName].Value);
  }
  public static void Save(Inv.Application app,Inv.DrawingDocument doc,DrawingPlanSnapshot value) {
   if(doc==null)return;
   string json=Encode(value);
   var sets=doc.AttributeSets;
   if(sets.NameIsUsed[SetName]&&(string)sets[SetName][ValueName].Value==json)return;
   Inv.Transaction tx=null;
   try {
    tx=app.TransactionManager.StartTransaction((Inv._Document)doc,I18n.S("Layer Planını Sakla","Store Layer Plan"));
    var set=sets.NameIsUsed[SetName]?sets[SetName]:sets.Add(SetName);
    if(set.NameIsUsed[ValueName])set[ValueName].Value=json;else set.Add(ValueName,Inv.ValueTypeEnum.kStringType,json);
    tx.End();tx=null;
   } catch {if(tx!=null)tx.Abort();throw;}
  }
 }
}
