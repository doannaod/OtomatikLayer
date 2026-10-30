using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Drawing;

namespace OtomatikLayer {
 public static class Names {
  public static string Family(string name) {
   string s=Regex.Replace(name??"", @":\d+$", "");
   s=Regex.Replace(s,@"\.(ipt|iam)$","",RegexOptions.IgnoreCase);
   s=s.Replace('ı','i').Replace('İ','I').ToUpperInvariant().Replace('Ş','S').Replace('Ğ','G').Replace('Ü','U').Replace('Ö','O').Replace('Ç','C').Replace('_',' ').Replace('×','X');
   var keep=new Dictionary<string,string>();
   s=Regex.Replace(s,@"\b(?:ISO|DIN|EN|ANSI|ASME|ASTM|BS|JIS|TS|GOST)\s*[A-Z]*\d+(?:[.\-/]\d+)*",m=>{string k="ZZSTANDARD"+new string('Z',keep.Count+1)+"TOKEN";keep.Add(k,m.Value);return k;});
   string n=@"\d+(?:[.,]\d+)?";
   s=Regex.Replace(s,@"\bIPART\s*[- ]?\d+\b","IPART");
   string p=@"\b(?:DN|NPS|OD|ID|DIA|DIAMETER|CAP|PN)\s*";
   s=Regex.Replace(s,p+n+@"(?:\s*X\s*(?:DN\s*)?"+n+@")+(?:\s+\d+(?:[.,]\d+)?(?=\s*$))?|"+p+n," ");
   s=Regex.Replace(s,@"\b"+n+@"(?:\s*X\s*"+n+@")+(?:\s*-\s*"+n+@")?"," ");
   s=Regex.Replace(s,@"\b"+n+@"\s*(?:MM|CM|INCH)\b"," ");
   s=Regex.Replace(s,@"[^A-Z0-9]+"," ").Trim();
   foreach(var pair in keep) s=s.Replace(pair.Key,pair.Value);
   return Regex.Replace(s,@"\s+"," ").Trim();
  }
  public static void CheckLayer(string name) {
   if(string.IsNullOrWhiteSpace(name)||name.Length>230||Regex.IsMatch(name,@"[\x00-\x1f<>/\\"":;?*|=]"))
    throw new InvalidOperationException(I18n.S("Geçerli bir layer adı girin. <>/\\\":;?*|= karakterleri kullanılamaz.","Enter a valid layer name. The characters <>/\\\":;?*|= are not allowed."));
   if(name.Equals("Defpoints",StringComparison.OrdinalIgnoreCase)||name=="0")
    throw new InvalidOperationException(I18n.S("AutoCAD için 0 ve Defpoints yerine başka bir layer adı seçin.","Choose a layer name other than 0 or Defpoints for AutoCAD."));
  }
 }
 public sealed class PartNode {
  public string Id="", SourceId="", Name="", Description="", File="", FamilyKey="", FamilyName="";
  public bool IsAssembly;
  public Inventor.ComponentOccurrence Occurrence;
  public Inventor.Document ModelDocument;
  public string ModelKey="",OccurrenceName="";
  public PartNode Parent;
  public readonly List<PartNode> Children=new List<PartNode>();
  public IEnumerable<PartNode> Leaves() {
   if(!IsAssembly) {yield return this;yield break;}
   foreach(var child in Children) foreach(var leaf in child.Leaves()) yield return leaf;
  }
 }
 public sealed class FamilyGroup {
  public string Key="", Name="";
  public bool WholeAssembly;
  public readonly List<PartNode> Members=new List<PartNode>();
  public int Count { get {return Members.Count;} }
 }
 public sealed class LayerSpec {
  public string Name="";
  public int ColorIndex;
  public string Line="Continuous",LinFile="";
  public int? Rgb,Aci;
  public double? WeightMm;
  public Color EffectiveColor=>Rgb.HasValue?Color.FromArgb(unchecked((int)0xff000000)|Rgb.Value):Palette.Colors[ColorIndex];
  public LayerSpec Clone()=>new LayerSpec{Name=Name,ColorIndex=ColorIndex,Line=Line,LinFile=LinFile,Rgb=Rgb,Aci=Aci,WeightMm=WeightMm};
  public void Validate(){Names.CheckLayer(Name);if(ColorIndex<0||ColorIndex>=Palette.Colors.Length||Rgb<0||Rgb>0xffffff||Aci<1||Aci>255||WeightMm<0||WeightMm>2.11||WeightMm.HasValue&&!double.IsFinite(WeightMm.Value))throw new InvalidOperationException(I18n.S("Geçersiz layer özelliği.","Invalid layer property."));if(string.IsNullOrWhiteSpace(Line)||!Palette.Lines.Contains(Line)&&string.IsNullOrWhiteSpace(LinFile))throw new InvalidOperationException(I18n.S("Özel çizgi tipi için LIN dosyası seçin.","Select a LIN file for this custom linetype."));}

 }
 public sealed class LayerPlan {
  public readonly Dictionary<string,string> Assignments=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  public readonly Dictionary<string,LayerSpec> Styles=new Dictionary<string,LayerSpec>(StringComparer.OrdinalIgnoreCase);
  public void Assign(string family, string name,int color,string line) {
   name=(name??"").Trim(); Names.CheckLayer(name);
   if(color<0||color>=Palette.Colors.Length)throw new InvalidOperationException(I18n.S("Geçersiz renk seçimi.","Invalid color selection."));
   if(string.IsNullOrWhiteSpace(line))throw new InvalidOperationException(I18n.S("Geçersiz çizgi tipi.","Invalid line type."));
   if(Styles.TryGetValue(name,out var old)) name=old.Name;
   Styles[name]=new LayerSpec{Name=name,ColorIndex=color,Line=line};
   Assignments[family]=name;
  }
  public string Target(string key){return Assignments.TryGetValue(key,out var n)?n:"";}
  public int AutoAssign(IEnumerable<FamilyGroup> groups) {
   int next=1,count=0;
   foreach(var group in groups.OrderBy(x=>x.Key,StringComparer.OrdinalIgnoreCase)) {
    if(Assignments.ContainsKey(group.Key))continue;
    string name; do {name="Layer"+next++;}while(Styles.ContainsKey(name));
    Assign(group.Key,name,0,"Continuous");count++;
   }
   return count;
  }
  public void Prune(IEnumerable<FamilyGroup> groups) {
   var keys=new HashSet<string>(groups.Select(g=>g.Key),StringComparer.OrdinalIgnoreCase);
   foreach(var k in Assignments.Keys.Where(k=>!keys.Contains(k)).ToArray())Assignments.Remove(k);
  }
  public void Reset(){Assignments.Clear();Styles.Clear();}
 }
 public sealed class ProjectModel {
  public readonly List<PartNode> Roots=new List<PartNode>();
  public readonly HashSet<string> Atomic=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  public readonly Dictionary<string,FamilyGroup> Groups=new Dictionary<string,FamilyGroup>(StringComparer.OrdinalIgnoreCase);
  public IEnumerable<PartNode> AllNodes() {foreach(var root in Roots) foreach(var n in Walk(root)) yield return n;}
  static IEnumerable<PartNode> Walk(PartNode n){yield return n;foreach(var c in n.Children)foreach(var p in Walk(c))yield return p;}
  public void Rebuild() {
   Groups.Clear();var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(var root in Roots) Cut(root,seen);
  }
  void Cut(PartNode node,HashSet<string> seen) {
   if(node.IsAssembly&&!Atomic.Contains(node.FamilyKey)){foreach(var child in node.Children)Cut(child,seen);return;}
   if(!seen.Add(node.Id))return;
   if(!Groups.TryGetValue(node.FamilyKey,out var group)) {
    group=new FamilyGroup{Key=node.FamilyKey,Name=node.FamilyName,WholeAssembly=node.IsAssembly};Groups.Add(group.Key,group);
   }
   group.Members.Add(node);
  }
 }
 public static class Palette {
  public static readonly string[] Names={"Siyah","Beyaz","Kırmızı","Sarı","Yeşil","Camgöbeği","Mavi","Magenta","Turuncu","Gri"};
  public static readonly Color[] Colors={Color.Black,Color.White,Color.Red,Color.Yellow,Color.Lime,Color.Cyan,Color.Blue,Color.Magenta,Color.FromArgb(255,128,0),Color.Gray};
  public static readonly Dictionary<string,Inventor.LineTypeEnum> NativeLines=CreateLines();
  public static readonly string[] Lines=NativeLines.Keys.ToArray();
  static Dictionary<string,Inventor.LineTypeEnum> CreateLines(){var result=new Dictionary<string,Inventor.LineTypeEnum>(StringComparer.OrdinalIgnoreCase){{"Continuous",Inventor.LineTypeEnum.kContinuousLineType},{"Dashed",Inventor.LineTypeEnum.kDashedLineType},{"Hidden",Inventor.LineTypeEnum.kDashedHiddenLineType},{"Chain",Inventor.LineTypeEnum.kChainLineType},{"Dotted",Inventor.LineTypeEnum.kDottedLineType}};foreach(var value in Enum.GetValues<Inventor.LineTypeEnum>()){if(value==Inventor.LineTypeEnum.kDefaultLineType||value==Inventor.LineTypeEnum.kCustomLineType||result.Values.Contains(value))continue;string name=value.ToString();name=name.Substring(1,name.Length-1-"LineType".Length);name=Regex.Replace(name,"([a-z])([A-Z])","$1 $2");result.Add(name,value);}return result;}

 }
}
