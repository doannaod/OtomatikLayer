using System;
using System.Collections.Generic;
using System.Drawing;

namespace OtomatikLayer {
 // Used by AssemblyWindow. Returns caller-owned copies so evicted cache entries are never on screen.
 public sealed class ThumbnailCache : IDisposable {
  readonly Dictionary<string,Bitmap> cache=new Dictionary<string,Bitmap>(StringComparer.OrdinalIgnoreCase);
  readonly Func<PartNode,Image> read;
  public ThumbnailCache(Func<PartNode,Image> reader=null){read=reader??(n=>Thumbnails.Read(n.ModelDocument,null,null));}
  public Bitmap Get(PartNode node) {
   string key=string.IsNullOrWhiteSpace(node.ModelKey)?(string.IsNullOrWhiteSpace(node.File)?node.Id:node.File):node.ModelKey;
   if(!cache.TryGetValue(key,out var existing)){
    try{using(var image=read(node)){existing=image==null?null:Thumbnails.Fit(image,BomImages.PreviewWidth,BomImages.PreviewHeight);}}catch{existing=null;}
    if(cache.Count>=64){foreach(var v in cache.Values)v?.Dispose();cache.Clear();}
    cache[key]=existing;
   }
   return existing==null?null:new Bitmap(existing);
  }
  public void Clear(){foreach(var image in cache.Values)image?.Dispose();cache.Clear();}
  public void Dispose()=>Clear();
 }
}
