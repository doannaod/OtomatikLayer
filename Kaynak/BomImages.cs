using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace OtomatikLayer {
 public sealed class BomImages : IDisposable {
  readonly Dictionary<string,Bitmap> cache=new Dictionary<string,Bitmap>(StringComparer.OrdinalIgnoreCase);
  readonly LinkedList<string> order=new LinkedList<string>();
  readonly Func<BomEntry,Image> reader;
  public string PinnedId="";
  public BomImages(Func<BomEntry,Image> read=null){reader=read??Read;}
  static Image Read(BomEntry entry){object picture=null;try{picture=entry.NativeRow?.Thumbnail;}catch{}if(picture==null&&entry.Document!=null)picture=entry.Document.Thumbnail;return picture==null?null:Bridge.Convert(picture);}
  public Bitmap Get(BomEntry entry){if(cache.TryGetValue(entry.Id,out var found)){order.Remove(entry.Id);order.AddLast(entry.Id);return found;}Bitmap result=null;
   try{using(var source=reader(entry)){if(source!=null){result=new Bitmap(128,96);using(var g=Graphics.FromImage(result)){g.Clear(Color.White);float scale=Math.Min(128f/source.Width,96f/source.Height);float w=source.Width*scale,h=source.Height*scale;g.DrawImage(source,(128-w)/2,(96-h)/2,w,h);}}}}catch{result?.Dispose();result=null;}
   cache[entry.Id]=result;order.AddLast(entry.Id);while(order.Count>192){string key=order.First.Value;order.RemoveFirst();if(key==PinnedId){order.AddLast(key);continue;}cache[key]?.Dispose();cache.Remove(key);}return result;
  }
  public void Clear(){foreach(var value in cache.Values)value?.Dispose();cache.Clear();order.Clear();}
  public void Dispose()=>Clear();
  sealed class Bridge:AxHost {Bridge():base(""){}public static Image Convert(object picture)=>GetPictureFromIPictureDisp(picture);}
 }
}
