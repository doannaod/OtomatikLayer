using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
namespace OtomatikLayer {
 public sealed class LibraryData {public int Version {get;set;}=1;public List<SavedLayer> Layers {get;set;}=new List<SavedLayer>();}
 public sealed class LasImport {public List<LayerSpec> Layers=new List<LayerSpec>();public List<string> Notes=new List<string>();}
 public static class LayerLibrary {
  public static string Folder=>Path.Combine(LocalStore.Folder,"Kutuphane");
  public static SavedLayer Pack(LayerSpec s)=>new SavedLayer{Name=s.Name,Color=s.ColorIndex,Line=s.Line,LinFile=s.LinFile,Rgb=s.Rgb,Aci=s.Aci,WeightMm=s.WeightMm};
  public static LayerSpec Unpack(SavedLayer s)=>new LayerSpec{Name=s.Name,ColorIndex=s.Color,Line=s.Line,LinFile=s.LinFile,Rgb=s.Rgb,Aci=s.Aci,WeightMm=s.WeightMm};
  public static string CacheLin(string file){Directory.CreateDirectory(Path.Combine(Folder,"Lin"));var hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(file)));string dest=Path.Combine(Folder,"Lin",hash+".lin");if(!File.Exists(dest))File.Copy(file,dest);return dest;}
  public static string ReadText(string path){var b=File.ReadAllBytes(path);try{return new UTF8Encoding(false,true).GetString(b).TrimStart('\ufeff');}catch(DecoderFallbackException){Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);return Encoding.GetEncoding(1254).GetString(b);}}
  public static Dictionary<string,string> LinTypes(string file){var found=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);foreach(string line in ReadText(file).Split('\n')){var t=line.Trim();if(!t.StartsWith("*"))continue;int comma=t.IndexOf(',');string n=t.Substring(1,comma<0?t.Length-1:comma-1).Trim();if(n!="")found[n]=file;}return found;}
  public static Color AciColor(int index){if(index<1||index>255)throw new ArgumentOutOfRangeException(nameof(index));Color[] basic={Color.Empty,Color.Red,Color.Yellow,Color.Lime,Color.Cyan,Color.Blue,Color.Magenta,Color.White,Color.FromArgb(128,128,128),Color.FromArgb(192,192,192)};if(index<10)return basic[index];if(index>=250){int v=new[]{51,80,105,130,190,255}[index-250];return Color.FromArgb(v,v,v);}int slot=(index-10)%10;double h=((index-10)/10)*15.0,s=slot%2==0?1:0.5,vv=new[]{255,165,127,76,38}[slot/2];double c=vv*s,x=c*(1-Math.Abs(h/60%2-1)),m=vv-c;double r=0,g=0,b=0;if(h<60){r=c;g=x;}else if(h<120){r=x;g=c;}else if(h<180){g=c;b=x;}else if(h<240){g=x;b=c;}else if(h<300){r=x;b=c;}else{r=c;b=x;}return Color.FromArgb((int)(r+m),(int)(g+m),(int)(b+m));}
  public static LasImport ReadLas(string file,IEnumerable<string> linFiles){var result=new LasImport();var types=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);foreach(var f in linFiles.Where(File.Exists))foreach(var p in LinTypes(f))types.TryAdd(p.Key,p.Value);
   var text=ReadText(file).Replace("\r","").Split('\n').ToList();while(text.Count>0&&text[text.Count-1]=="")text.RemoveAt(text.Count-1);if(text.Count%2!=0)throw new InvalidDataException(I18n.S("LAS satır çiftleri eksik.","Incomplete LAS group pairs."));if(!text.Any(t=>t.Trim()=="LAYERSTATEDICTIONARY"))throw new InvalidDataException("Not a layer-state LAS file.");
   LayerSpec current=null;string rawLine="Continuous";bool done=false;
   void Flush(){if(current==null)return;try{Names.CheckLayer(current.Name);if(!rawLine.Equals("Continuous",StringComparison.OrdinalIgnoreCase)){if(types.TryGetValue(rawLine,out var f)){current.Line=rawLine;current.LinFile=f;}else{result.Notes.Add(current.Name+": "+rawLine+I18n.S(" alınamadı; Continuous kullanılıyor."," unavailable; using Continuous."));}}current.Validate();if(result.Layers.Any(s=>s.Name.Equals(current.Name,StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("Duplicate layer: "+current.Name);result.Layers.Add(current);}catch(InvalidOperationException ex){result.Notes.Add(current.Name+": "+ex.Message);}current=null;}
   for(int i=0;i<text.Count;i+=2){if(!int.TryParse(text[i].Trim(),out var code))throw new InvalidDataException("Invalid LAS group code.");string value=text[i+1].Trim();if(code==8){Flush();current=new LayerSpec{Name=value};rawLine="Continuous";done=true;continue;}if(current==null)continue;
    switch(code){case 62:int aci=Math.Abs(int.Parse(value,CultureInfo.InvariantCulture));if(aci>=1&&aci<=255){current.Aci=aci;current.Rgb=AciColor(aci).ToArgb()&0xffffff;}else throw new InvalidDataException("Invalid ACI: "+value);break;case 420:current.Rgb=int.Parse(value,CultureInfo.InvariantCulture)&0xffffff;current.Aci=null;break;case 370:int w=int.Parse(value,CultureInfo.InvariantCulture);current.WeightMm=w>=0?w/100.0:null;break;case 6:rawLine=value;break;}
   }Flush();if(!done)throw new InvalidDataException("No LAS layers.");return result;
  }
 }
}
