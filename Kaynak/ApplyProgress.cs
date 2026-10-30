using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace OtomatikLayer {
 public enum ApplyStage { Preparing, Layers, View, Reading, Assigning, Committing, Redrawing, RollingBack, Completed, RolledBack, Failed }
 // Plain data only: no Inventor COM objects leave the engine callback.
 public sealed class ApplyProgress {
  public ApplyStage Stage;
  public string Sheet="",View="",Part="",Layer="",JournalPath="",JournalError="";
  public int ViewIndex,ViewCount;
  public long WorkDone,WorkTotal,Segments;
  public DateTime TimestampUtc;
  public bool Terminal=>Stage==ApplyStage.Completed||Stage==ApplyStage.RolledBack||Stage==ApplyStage.Failed;
  public string StageText=>I18n.T("phase"+Stage);
  public string Describe()=>I18n.T("progressView",ViewIndex,ViewCount,Sheet,View)+"\n"+
   I18n.T("progressPart",Part,Layer)+"\n"+I18n.T("progressCounts",WorkDone,WorkTotal,Segments);
  public ApplyProgress Copy()=>(ApplyProgress)MemberwiseClone();
 }
 public sealed class ApplyProgressTracker : IDisposable {
  readonly Action<ApplyProgress> observer;
  readonly Stopwatch watch=Stopwatch.StartNew();
  readonly ApplyProgress state=new ApplyProgress();
  StreamWriter writer;
  long lastWrite=-1000;
  bool disposed;
  public string Path=>state.JournalPath;
  public ApplyProgress Snapshot=>state.Copy();
  public ApplyProgressTracker(Action<ApplyProgress> callback,string directory=null){
   observer=callback;
   try{
    directory=directory??System.IO.Path.Combine(LocalStore.Folder,"Raporlar");Directory.CreateDirectory(directory);
    state.JournalPath=System.IO.Path.Combine(directory,"Progress_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+"_"+Guid.NewGuid().ToString("N").Substring(0,8)+".txt");
    writer=new StreamWriter(new FileStream(state.JournalPath,FileMode.CreateNew,FileAccess.Write,FileShare.ReadWrite),new UTF8Encoding(true));
   }catch(Exception ex){state.JournalError=ex.Message;state.JournalPath="";}
   SetStage(ApplyStage.Preparing);
  }
  public void SetTotal(long total,int views){state.WorkTotal=total;state.ViewCount=views;Publish(true);}
  public void SetStage(ApplyStage stage){state.Stage=stage;Publish(true);}
  public void BeginLayer(string layer){state.Layer=layer;SetStage(ApplyStage.Layers);}
  public void BeginView(int index,string sheet,string view){state.ViewIndex=index;state.Sheet=sheet;state.View=view;state.Part="";state.Layer="";SetStage(ApplyStage.View);}
  public void BeginPart(string part,string layer){state.Part=part;state.Layer=layer;state.Stage=ApplyStage.Reading;Publish(false);}
  public void BeginAssigning(){state.Stage=ApplyStage.Assigning;Publish(false);}
  public void BeginBatch(string layer,int count){state.Layer=layer;state.Part=I18n.T("batchPart",count);state.Stage=ApplyStage.Assigning;Publish(false);}
  public void Assigned()=>Assigned(1);
  public void Assigned(int count){if(count<0)throw new ArgumentOutOfRangeException(nameof(count));long before=state.Segments;state.Segments+=count;if(before/32!=state.Segments/32)Publish(false);}
  public void CompletePart(){state.WorkDone++;Publish(false);}
  void Publish(bool force){
   state.TimestampUtc=DateTime.UtcNow;
   if(writer!=null&&(force||watch.ElapsedMilliseconds-lastWrite>=1000)){
    try{
     string text=state.StageText+" | "+state.Describe().Replace("\r"," ").Replace("\n"," | ").Replace('\u001e','/').Replace('\u001f','/');
     writer.WriteLine(state.TimestampUtc.ToString("O")+" | "+text);writer.Flush();lastWrite=watch.ElapsedMilliseconds;
    }catch(Exception ex){state.JournalError=ex.Message;try{writer.Dispose();}catch{}writer=null;}
   }
   // Diagnostics must never turn an otherwise valid layer transaction into a failure.
   try{observer?.Invoke(state.Copy());}catch{}
  }
  public void Dispose(){if(disposed)return;if(!state.Terminal)SetStage(ApplyStage.Failed);disposed=true;try{writer?.Dispose();}catch{}writer=null;watch.Stop();}
 }
}
