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
}
