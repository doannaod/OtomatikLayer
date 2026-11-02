using System;
using System.Collections.Generic;
using System.Drawing;

namespace OtomatikLayer {
 // Grid thumbnails are small and owned by this cache; the preview always receives its own copy,
 // so a control never paints a bitmap that the cache has already disposed.
 public sealed class BomImages : IDisposable {
  public const int GridWidth=96,GridHeight=72,PreviewWidth=300,PreviewHeight=225;
  readonly Lru small=new Lru(600),large=new Lru(24);
  // Failed reads are retried after a short pause instead of being hidden for the rest of the session
  // (a busy Inventor, a network share or a locked file can make one read fail temporarily).
  readonly Dictionary<string,DateTime> failed=new Dictionary<string,DateTime>(StringComparer.OrdinalIgnoreCase);
  static readonly TimeSpan RetryAfter=TimeSpan.FromSeconds(15);
  readonly Func<BomEntry,Image> reader;
  public string PinnedId="";
  /// <summary>When true, no new thumbnail is read from Inventor (used while a transaction runs).</summary>
  public bool Suspended;
  public BomImages(Func<BomEntry,Image> read=null){reader=read??Read;}
  static Inventor.Application application;
  public static void UseApplication(Inventor.Application app){application=app;}
  static Image Read(BomEntry entry)=>Thumbnails.Read(entry.Document,entry.NativeRow,application);
  Bitmap Large(BomEntry entry){
   if(entry==null||string.IsNullOrEmpty(entry.Id))return null;
   var found=large.Get(entry.Id);if(found!=null)return found;
   if(Suspended)return null;
   if(failed.TryGetValue(entry.Id,out var at)&&DateTime.UtcNow-at<RetryAfter)return null;
   Bitmap result=null;
   try{using(var source=reader(entry)){if(source!=null)result=Thumbnails.Fit(source,PreviewWidth,PreviewHeight);}}catch{result?.Dispose();result=null;}
   if(result==null){failed[entry.Id]=DateTime.UtcNow;return null;}
   failed.Remove(entry.Id);
   large.Put(entry.Id,result);return result;
  }
  /// <summary>Small image for the grid. The returned bitmap belongs to the cache.</summary>
  public Bitmap Get(BomEntry entry){
   if(entry==null)return null;
   var found=small.Get(entry.Id);if(found!=null)return found;
   var big=Large(entry);if(big==null)return null;
   var result=Thumbnails.Fit(big,GridWidth,GridHeight);small.Put(entry.Id,result);return result;
  }
  /// <summary>Preview copy; the caller owns and disposes it.</summary>
  public Bitmap Preview(BomEntry entry){var big=Large(entry);return big==null?null:new Bitmap(big);}
  /// <summary>Forgets earlier failures so the next paint reads those thumbnails again.</summary>
  public void RetryFailed(){failed.Clear();}
  public void Clear(){small.Clear();large.Clear();failed.Clear();}
  public void Dispose()=>Clear();
  sealed class Lru {
   readonly int capacity;readonly Dictionary<string,LinkedListNode<KeyValuePair<string,Bitmap>>> map=new Dictionary<string,LinkedListNode<KeyValuePair<string,Bitmap>>>(StringComparer.OrdinalIgnoreCase);readonly LinkedList<KeyValuePair<string,Bitmap>> order=new LinkedList<KeyValuePair<string,Bitmap>>();
   public Lru(int size){capacity=size;}
   public Bitmap Get(string key){if(!map.TryGetValue(key,out var node))return null;if(!Alive(node.Value.Value)){order.Remove(node);map.Remove(key);return null;}order.Remove(node);order.AddLast(node);return node.Value.Value;}
   // A disposed bitmap must never reach the grid: painting it would break the whole grid.
   static bool Alive(Bitmap b){if(b==null)return false;try{return b.Width>0;}catch{return false;}}
   public void Put(string key,Bitmap value){if(map.TryGetValue(key,out var old)){order.Remove(old);old.Value.Value?.Dispose();}var node=order.AddLast(new KeyValuePair<string,Bitmap>(key,value));map[key]=node;while(order.Count>capacity){var first=order.First;order.RemoveFirst();map.Remove(first.Value.Key);first.Value.Value?.Dispose();}}
   public void Clear(){foreach(var n in order)n.Value?.Dispose();order.Clear();map.Clear();}
  }
 }
}
