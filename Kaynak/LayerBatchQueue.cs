using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace OtomatikLayer {
 // One instance per drawing view: objects from different sheets never mix.
 public sealed class LayerBatchQueue<T> {
  readonly Dictionary<string,List<T>> pending=new Dictionary<string,List<T>>(StringComparer.OrdinalIgnoreCase);
  readonly int capacity;
  readonly Action<string,IReadOnlyList<T>> apply;
  public int PendingCount {get;private set;}
  public int BatchCount {get;private set;}
  public LayerBatchQueue(int limit,Action<string,IReadOnlyList<T>> writer){if(limit<1)throw new ArgumentOutOfRangeException(nameof(limit));capacity=limit;apply=writer??throw new ArgumentNullException(nameof(writer));}
  public void Add(string layer,T item){if(string.IsNullOrWhiteSpace(layer))throw new ArgumentException(nameof(layer));if(item is null)throw new ArgumentNullException(nameof(item));if(!pending.TryGetValue(layer,out var buffer)){buffer=new List<T>(capacity);pending.Add(layer,buffer);}buffer.Add(item);PendingCount++;if(buffer.Count>=capacity)Flush(layer,buffer);}
  void Flush(string layer,List<T> buffer){if(buffer.Count==0)return;apply(layer,buffer);PendingCount-=buffer.Count;buffer.Clear();BatchCount++;}
  public void FlushAll(){foreach(var pair in pending)Flush(pair.Key,pair.Value);}
 }
 public sealed class ApplyMetrics {
  public long ReadTicks,OverrideTicks,CollectionTicks,WriteTicks,CommitTicks,ScreenTicks,TotalTicks;
  public int BatchCalls;
  static double Seconds(long ticks)=>(double)ticks/Stopwatch.Frequency;
  public string Describe()=>string.Format(System.Globalization.CultureInfo.InvariantCulture,
   I18n.S("SÜRELER (sn): çizgileri alma={0:F3}; geçersiz kılmaları temizleme={1:F3}; koleksiyon hazırlama={2:F3}; toplu layer atama={3:F3}; transaction kapatma={4:F3}; ekran yenileme={5:F3}; toplu çağrı={6}; diğer={7:F3}; toplam={8:F3}","TIMINGS (s): read curves={0:F3}; clear overrides={1:F3}; build collections={2:F3}; batch layer writes={3:F3}; commit={4:F3}; screen redraw={5:F3}; batch calls={6}; other={7:F3}; total={8:F3}"),
   Seconds(ReadTicks),Seconds(OverrideTicks),Seconds(CollectionTicks),Seconds(WriteTicks),Seconds(CommitTicks),Seconds(ScreenTicks),BatchCalls,Seconds(Math.Max(0,TotalTicks-ReadTicks-OverrideTicks-CollectionTicks-WriteTicks-CommitTicks-ScreenTicks)),Seconds(TotalTicks));
 }
}
