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
  // Dialog work is isolated; all Inventor calls are explicitly marshalled to its original UI thread.
  public sealed class WindowOwner : IWin32Window {public IntPtr Handle {get;}public WindowOwner(IntPtr handle){Handle=handle;}}
  public static T InvokeOn<T>(Control owner,Func<Action<ExportProgress>,T> action,Action<ExportProgress> report)=>Run<T>(send=>{try{return (T)owner.Invoke(new Func<T>(()=>action(send)));}catch(System.Reflection.TargetInvocationException ex){if(ex.InnerException!=null)ExceptionDispatchInfo.Capture(ex.InnerException).Throw();throw;}},report);
  public static T Run<T>(Func<Action<ExportProgress>,T> work,Action<ExportProgress> report){
   var queue=new ConcurrentQueue<ExportProgress>();T result=default;Exception error=null;
   using(var done=new ManualResetEventSlim(false)){
    var thread=new Thread(()=>{try{result=work(p=>queue.Enqueue(p));}catch(Exception ex){error=ex;}finally{done.Set();}}){IsBackground=true,Name="OtomatikLayer DWG UI"};
    thread.SetApartmentState(ApartmentState.STA);thread.Start();
    Exception reportError=null;void Drain(){ExportProgress latest=null;while(queue.TryDequeue(out var p))latest=p;if(latest!=null&&reportError==null)try{report?.Invoke(latest);}catch(Exception ex){reportError=ex;}}
    // Keep the calling UI pumping while another STA performs dialog or dispatch work.
    while(!done.Wait(40)){Drain();Application.DoEvents();}thread.Join();Drain();
    if(error!=null)ExceptionDispatchInfo.Capture(error).Throw();if(reportError!=null)ExceptionDispatchInfo.Capture(reportError).Throw();return result;
   }
  }
 }
}
