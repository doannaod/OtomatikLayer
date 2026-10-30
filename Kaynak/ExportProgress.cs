using System;
using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;
namespace OtomatikLayer {
 public sealed class ExportProgress {
  public string Message {get;set;}="";
  public long Done {get;set;}
  public long Total {get;set;}
  public static ExportProgress Activity(string text)=>new ExportProgress{Message=text};
 }
 public static class ExportStaWorker {
  // Only the independent AutoCAD instance runs here. Inventor APIs stay on the Inventor UI thread.
  public static T Run<T>(Func<Action<ExportProgress>,T> work,Action<ExportProgress> report){
   var queue=new ConcurrentQueue<ExportProgress>();T result=default;Exception error=null;
   using(var done=new ManualResetEventSlim(false)){
    var thread=new Thread(()=>{try{result=work(p=>queue.Enqueue(p));}catch(Exception ex){error=ex;}finally{done.Set();}}){IsBackground=true,Name="OtomatikLayer DWG"};
    thread.SetApartmentState(ApartmentState.STA);thread.Start();
    Exception reportError=null;void Drain(){ExportProgress latest=null;while(queue.TryDequeue(out var p))latest=p;if(latest!=null&&reportError==null)try{report?.Invoke(latest);}catch(Exception ex){reportError=ex;}}
    // Keep the disabled dialog, native progress bar and elapsed clock painting during AutoCAD calls.
    while(!done.Wait(40)){Drain();Application.DoEvents();}thread.Join();Drain();
    if(error!=null)ExceptionDispatchInfo.Capture(error).Throw();if(reportError!=null)ExceptionDispatchInfo.Capture(reportError).Throw();return result;
   }
  }
 }
}
