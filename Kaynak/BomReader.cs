using System;
using System.Collections.Generic;
using System.Linq;
using Inv=Inventor;

namespace OtomatikLayer {
 // Native extraction and context binding are separate, so repeated assemblies can be tested without COM.
 public sealed class BomRecord {
  public string PartNumber="",Description="",StockNumber="",Revision="",Structure="",UnitQuantity="",Quantity="";
  public bool Assembly,Virtual;
  public Inv.BOMRow Native;
  public Inv.Document Document;
  public readonly HashSet<string> ModelKeys=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  public readonly HashSet<string> OccurrenceNames=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  public readonly List<BomRecord> Children=new List<BomRecord>();
 }
 public static class BomReader {
  const string Tracking="{32853F0F-3444-11D1-9E93-0060B03C1CA6}",Summary="{F29F85E0-4FF9-1068-AB91-08002B27B3D9}";
  static string Property(Inv.PropertySets sets,string set,int id){try{return Convert.ToString(sets[set].ItemByPropId[id].Value)??"";}catch{return "";}}
  static void Properties(BomRecord record,Inv.PropertySets sets){record.PartNumber=Property(sets,Tracking,(int)Inv.PropertiesForDesignTrackingPropertiesEnum.kPartNumberDesignTrackingProperties);record.Description=Property(sets,Tracking,(int)Inv.PropertiesForDesignTrackingPropertiesEnum.kDescriptionDesignTrackingProperties);record.StockNumber=Property(sets,Tracking,(int)Inv.PropertiesForDesignTrackingPropertiesEnum.kStockNumberDesignTrackingProperties);record.Revision=Property(sets,Summary,(int)Inv.PropertiesForSummaryInformationEnum.kRevisionSummaryInformation);}
  // UnitQuantity is empty for plain "Each" items in Inventor 2027; show it the way the BOM editor does.
  static string UnitQty(Inv.BOMQuantity q){try{string u=q.UnitQuantity;if(!string.IsNullOrWhiteSpace(u))return u;}catch{}try{q.GetBaseQuantity(out Inv.BOMQuantityTypeEnum type,out object value);if(type==Inv.BOMQuantityTypeEnum.kEachBOMQuantity)return I18n.S("Adet","Each");return Convert.ToString(value)??"";}catch{return "";}}
  static string Structure(Inv.BOMStructureEnum value)=>value.ToString().Replace("k","").Replace("BOMStructure","");
  static List<BomRecord> Extract(Inv.BOMRowsEnumerator rows,Dictionary<string,BomRecord> metadata){var result=new List<BomRecord>();if(rows==null)return result;
   foreach(Inv.BOMRow row in rows){var r=new BomRecord{Native=row,Structure=Structure(row.BOMStructure),Quantity=row.TotalQuantity??""};var defs=row.ComponentDefinitions;
    for(int i=1;i<=defs.Count;i++){
     object definition=defs[i];
     if(definition is Inv.VirtualComponentDefinition virtualDef){r.Virtual=true;if(i==1){Properties(r,virtualDef.PropertySets);r.UnitQuantity=UnitQty(virtualDef.BOMQuantity);}}
     else{var def=(Inv.ComponentDefinition)definition;var doc=(Inv.Document)def.Document;string key=doc.FullDocumentName;r.ModelKeys.Add(key);r.Assembly|=doc is Inv.AssemblyDocument;if(i==1){r.Document=doc;if(!metadata.TryGetValue(key,out var values)){values=new BomRecord();Properties(values,doc.PropertySets);values.UnitQuantity=UnitQty(def.BOMQuantity);metadata.Add(key,values);}r.PartNumber=values.PartNumber;r.Description=values.Description;r.StockNumber=values.StockNumber;r.Revision=values.Revision;r.UnitQuantity=values.UnitQuantity;}}
    }
    try{foreach(Inv.ComponentOccurrence occurrence in row.ComponentOccurrences)r.OccurrenceNames.Add(occurrence.Name);}catch{/* Definition + parent context remains usable; duplicate binding below is rejected. */}
    if(r.PartNumber==""&&r.Document!=null)r.PartNumber=System.IO.Path.GetFileNameWithoutExtension(r.Document.FullFileName);
    r.Children.AddRange(Extract(row.ChildRows,metadata));result.Add(r);
   }return result;
  }
  public static BomCatalog Read(ScanData data){var catalog=new BomCatalog();int unmatched=0;
   var metadata=new Dictionary<string,BomRecord>(StringComparer.OrdinalIgnoreCase);foreach(var root in data.Model.Roots){var doc=root.ModelDocument;var record=new BomRecord{Document=doc,PartNumber=root.Name,Description=root.Description,Assembly=root.IsAssembly,Quantity="1"};Properties(record,doc.PropertySets);if(record.PartNumber=="")record.PartNumber=root.Name;
    List<BomRecord> records=new List<BomRecord>();
    if(doc is Inv.AssemblyDocument assembly){var def=assembly.ComponentDefinition;record.Structure=Structure(def.BOMStructure);record.UnitQuantity=UnitQty(def.BOMQuantity);Inv.BOMView view=null;
     foreach(Inv.BOMView candidate in def.BOM.BOMViews)if(candidate.ViewType==Inv.BOMViewTypeEnum.kModelDataBOMViewType){view=candidate;break;}
     if(view==null)throw new InvalidOperationException(I18n.T("noBom",doc.DisplayName));
     // Reading Model Data never enables/restructures the source BOM or changes its active state.
     string bomState=view.ModelStateMemberName??"",drawingState=data.Views.First(v=>v.SourceId==root.SourceId).State??"";
     if(bomState!=""&&drawingState!=""&&!bomState.Trim('[',']').Equals(drawingState.Trim('[',']'),StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException(I18n.T("bomStateMismatch",doc.DisplayName,bomState,drawingState));
     records=Extract(view.BOMRows,metadata);
    }else if(doc is Inv.PartDocument part){record.Structure=Structure(part.ComponentDefinition.BOMStructure);record.UnitQuantity=UnitQty(part.ComponentDefinition.BOMQuantity);}
    var entry=From(record,root.Id+"/BOM",null);entry.IsRoot=true;entry.IsAssembly=root.IsAssembly;entry.Expanded=true;entry.RuleKey=BomPlanning.Key(root);entry.Members.Add(root);catalog.Roots.Add(entry);
    BindChildren(records,entry,root.Children,ref unmatched);
   }
   catalog.CacheLeaves();if(unmatched>0)data.Notes.Add(I18n.T("unmappedBom",unmatched));return catalog;
  }
  static BomEntry From(BomRecord r,string id,BomEntry parent)=>new BomEntry{Id=id,PartNumber=r.PartNumber,Description=r.Description,StockNumber=r.StockNumber,Revision=r.Revision,Structure=r.Structure,UnitQuantity=r.UnitQuantity,Quantity=r.Quantity,IsAssembly=r.Assembly,Parent=parent,NativeRow=r.Native,Document=r.Document,RuleKey=(r.Assembly?"A|":"P|")+Names.Family(r.PartNumber)};
  public static void BindChildren(IEnumerable<BomRecord> records,BomEntry parent,IEnumerable<PartNode> candidates,ref int unmatched){var index=candidates.ToLookup(n=>n.ModelKey,StringComparer.OrdinalIgnoreCase);var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);int i=0;
   foreach(var r in records){var entry=From(r,parent.Id+"/"+(++i),parent);parent.Children.Add(entry);
    var matching=r.ModelKeys.SelectMany(key=>index[key]);
    if(r.OccurrenceNames.Count>0)matching=matching.Where(n=>r.OccurrenceNames.Contains(n.OccurrenceName));
    foreach(var n in matching){if(!used.Add(n.Id))throw new InvalidOperationException(I18n.T("ambiguousBom",entry.PartNumber));entry.Members.Add(n);}
    if(entry.Members.Count==0&&!r.Virtual)unmatched++;
    if(entry.Members.Count>0){entry.RuleKey=entry.Members[0].FamilyKey;entry.IsAssembly=entry.Members[0].IsAssembly;}
    BindChildren(r.Children,entry,entry.Members.SelectMany(n=>n.Children),ref unmatched);
   }
  }
 }
}
