using System;
using System.Collections.Generic;
using System.Linq;

namespace OtomatikLayer {
 public sealed class BomEntry {
  public string Id="",PartNumber="",Description="",StockNumber="",Revision="",Structure="",UnitQuantity="",Quantity="",RuleKey="";
  public bool IsRoot,IsAssembly,Expanded;
  public BomEntry Parent;
  public Inventor.BOMRow NativeRow;
  public Inventor.Document Document;
  public readonly List<BomEntry> Children=new List<BomEntry>();
  public readonly List<PartNode> Members=new List<PartNode>();
  public readonly List<PartNode> Leaves=new List<PartNode>();
  public bool Assignable=>Leaves.Count>0;
  public IEnumerable<BomEntry> Walk(){yield return this;foreach(var c in Children)foreach(var n in c.Walk())yield return n;}
 }
 public sealed class BomCatalog {
  public readonly List<BomEntry> Roots=new List<BomEntry>();
  public IEnumerable<BomEntry> All=>Roots.SelectMany(r=>r.Walk());
  public void CacheLeaves(){foreach(var e in All){e.Leaves.Clear();var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(var n in e.Members)foreach(var leaf in n.Leaves())if(seen.Add(leaf.Id))e.Leaves.Add(leaf);}}
 }
 public sealed class BomState {
  public readonly HashSet<string> Targets=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  public bool Assigned=>Targets.Any(s=>s!="");
  public bool Unassigned=>Targets.Contains("");
  public string Uniform=>Targets.Count==1?Targets.First():"";
  public string Text=>Targets.Count>1?I18n.T("mixed"):Uniform==""?I18n.T("notAssigned"):Uniform;
 }
 // Rule keys keep family assignment global; an explicitly assigned ancestor owns its subtree.
 public sealed class BomPlanning {
  public readonly LayerPlan Rules=new LayerPlan();
  readonly Dictionary<string,string> owners=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  readonly Dictionary<string,BomState> states=new Dictionary<string,BomState>(StringComparer.OrdinalIgnoreCase);
  public int AssignedLeafCount=>owners.Values.Count(k=>k!="");
  public static string Key(PartNode n)=>n.Parent==null&&n.IsAssembly?"R|"+n.SourceId:n.FamilyKey;
  public string Owner(PartNode n){var path=new Stack<PartNode>();for(var p=n;p!=null;p=p.Parent)path.Push(p);while(path.Count>0){var p=path.Pop();string k=Key(p);if(Rules.Assignments.ContainsKey(k))return k;}return "";}
  public string Target(PartNode n)=>Rules.Target(Owner(n));
  public void Recalculate(BomCatalog catalog){owners.Clear();states.Clear();foreach(var e in catalog.All){var state=new BomState();foreach(var leaf in e.Leaves){if(!owners.TryGetValue(leaf.Id,out var owner)){owner=Owner(leaf);owners[leaf.Id]=owner;}state.Targets.Add(Rules.Target(owner));}states[e.Id]=state;}}
  public BomState State(BomEntry e)=>states.TryGetValue(e.Id,out var state)?state:new BomState();
  public BomEntry[] Normalize(IEnumerable<BomEntry> entries){var unique=entries.Where(e=>e.Assignable).GroupBy(e=>e.Id,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).ToArray();var ids=new HashSet<string>(unique.Select(e=>e.Id),StringComparer.OrdinalIgnoreCase);var assemblyKeys=new HashSet<string>(unique.Where(e=>e.IsAssembly).Select(e=>e.RuleKey),StringComparer.OrdinalIgnoreCase);bool Covered(PartNode n){for(var p=n.Parent;p!=null;p=p.Parent)if(assemblyKeys.Contains(Key(p)))return true;return false;}return unique.Where(e=>{for(var p=e.Parent;p!=null;p=p.Parent)if(ids.Contains(p.Id))return false;return !e.Members.All(Covered);}).ToArray();}
  public int Assign(IEnumerable<BomEntry> entries,string layer,int color,string line){var selected=Normalize(entries);if(selected.Length==0)throw new InvalidOperationException(I18n.T("chooseFirst"));
   // Validate the entire selection before changing any in-memory rule.
   var keys=new HashSet<string>(selected.Select(e=>e.RuleKey),StringComparer.OrdinalIgnoreCase);
   foreach(var e in selected)foreach(var n in e.Members){string owner=Owner(n);if(owner!=""&&owner!=e.RuleKey&&!keys.Contains(owner))throw new InvalidOperationException(I18n.T("parentOwns",e.PartNumber,Rules.Target(owner)));}
   var probe=new LayerPlan();probe.Assign("check",layer,color,line);
   foreach(var key in keys)Rules.Assign(key,layer,color,line);return keys.Count;
  }
  public int Remove(IEnumerable<BomEntry> entries){var selected=Normalize(entries);var keys=new HashSet<string>(selected.Select(e=>e.RuleKey),StringComparer.OrdinalIgnoreCase);foreach(var e in selected)foreach(var n in e.Members){string owner=Owner(n);if(owner!=""&&owner!=e.RuleKey&&!keys.Contains(owner))throw new InvalidOperationException(I18n.T("parentOwns",e.PartNumber,Rules.Target(owner)));}int count=0;foreach(var key in keys)if(Rules.Assignments.Remove(key))count++;return count;}
  public int AutoAssign(ScanData data,BomCatalog catalog,IEnumerable<BomEntry> checkedEntries){int count=0,next=1;
   string Next(){string name;do{name="Layer"+next++;}while(Rules.Styles.ContainsKey(name));return name;}
   // Checked assembly rows declare whole equipment boundaries without a second dialog.
   foreach(var e in Normalize(checkedEntries).Where(e=>e.IsAssembly)){if(Rules.Target(e.RuleKey)!="")continue;if(e.Members.Any(n=>Owner(n)!=""))continue;Rules.Assign(e.RuleKey,Next(),0,"Continuous");count++;}
   foreach(var n in data.Model.AllNodes().Where(n=>!n.IsAssembly).OrderBy(n=>n.FamilyKey,StringComparer.OrdinalIgnoreCase)){if(Owner(n)!="")continue;Rules.Assign(n.FamilyKey,Next(),0,"Continuous");count++;}
   Recalculate(catalog);return count;
  }
  public ScanData Execution(ScanData source){var result=new ScanData{DrawingName=source.DrawingName,InternalName=source.InternalName,BoundariesReviewed=true,Suppressed=source.Suppressed,Virtual=source.Virtual};result.Views.AddRange(source.Views);result.Notes.AddRange(source.Notes);result.Model.Roots.AddRange(source.Model.Roots);var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   void Cut(PartNode n){string key=Key(n),target=Rules.Target(key);if(target==""){foreach(var child in n.Children)Cut(child);return;}if(!seen.Add(n.Id))return;if(!result.Model.Groups.TryGetValue(key,out var group)){group=new FamilyGroup{Key=key,Name=n.Parent==null?n.Name:n.FamilyName,WholeAssembly=n.IsAssembly};result.Model.Groups[key]=group;}group.Members.Add(n);}
   foreach(var root in source.Model.Roots)Cut(root);return result;
  }
  public LayerPlan ExecutionPlan(ScanData execution){var result=new LayerPlan();foreach(var key in execution.Model.Groups.Keys){string name=Rules.Target(key);var style=Rules.Styles[name];result.Assign(key,name,style.ColorIndex,style.Line);result.Styles[name]=style.Clone();}return result;}
 }
}
