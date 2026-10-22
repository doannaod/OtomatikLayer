using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace OtomatikLayer {
 public sealed class ThumbnailCache : IDisposable {
  readonly Dictionary<string,Bitmap> cache=new Dictionary<string,Bitmap>(StringComparer.OrdinalIgnoreCase);
  readonly LinkedList<string> order=new LinkedList<string>();
  readonly Func<PartNode,Image> read;
  public ThumbnailCache(Func<PartNode,Image> reader=null){read=reader??ReadDocumentPicture;}
  public Bitmap Get(PartNode node) {
   string key=string.IsNullOrWhiteSpace(node.ModelKey)?(string.IsNullOrWhiteSpace(node.File)?node.Id:node.File):node.ModelKey;
   if(cache.TryGetValue(key,out var existing)){order.Remove(key);order.AddLast(key);return existing;}
   Bitmap result=null;try{using(var image=read(node)){if(image!=null)result=new Bitmap(image);}}catch{result=null;}
   cache[key]=result;order.AddLast(key);
   while(order.Count>64){string first=order.First.Value;order.RemoveFirst();cache[first]?.Dispose();cache.Remove(first);}
   return result;
  }
  static Image ReadDocumentPicture(PartNode node) {
   if(node.ModelDocument==null)return null;
   object picture=node.ModelDocument.Thumbnail;
   return picture==null?null:PictureBridge.FromPicture(picture);
  }
  public void Clear(){foreach(var image in cache.Values)image?.Dispose();cache.Clear();order.Clear();}
  public void Dispose()=>Clear();
  sealed class PictureBridge : AxHost {PictureBridge():base(""){}public static Image FromPicture(object value)=>GetPictureFromIPictureDisp(value);}
 }
}
