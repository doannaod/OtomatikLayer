using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
namespace OtomatikLayer {
 public sealed class ColumnView {public string Name {get;set;}="";public int Width {get;set;}public int Order {get;set;}}
 public sealed class WindowView {public int Version {get;set;}=1;public int X {get;set;}public int Y {get;set;}public int Width {get;set;}public int Height {get;set;}public int Dpi {get;set;}=96;public bool Maximized {get;set;}public string Screen {get;set;}="";public List<ColumnView> Columns {get;set;}=new List<ColumnView>();}
 public static class ViewPreferences {
  public static string FileName=>Path.Combine(LocalStore.Folder,"WindowView.json");
  public static WindowView Capture(Form form,DataGridView grid){var r=form.WindowState==FormWindowState.Normal?form.Bounds:form.RestoreBounds;return new WindowView{X=r.X,Y=r.Y,Width=r.Width,Height=r.Height,Dpi=Math.Max(96,form.DeviceDpi),Maximized=form.WindowState==FormWindowState.Maximized,Screen=System.Windows.Forms.Screen.FromRectangle(form.Bounds).DeviceName,Columns=grid.Columns.Cast<DataGridViewColumn>().Select(c=>new ColumnView{Name=c.Name,Width=c.Width,Order=c.DisplayIndex}).ToList()};}
  public static WindowView Load(){if(!File.Exists(FileName))return null;var view=JsonSerializer.Deserialize<WindowView>(File.ReadAllText(FileName));if(view==null||view.Version!=1||view.Width<100||view.Height<100||view.Dpi<48||view.Dpi>1000)throw new InvalidDataException(I18n.S("Pencere ayarları okunamadı.","Window preferences could not be read."));return view;}
  public static void Save(Form form,DataGridView grid){var view=Capture(form,grid);Directory.CreateDirectory(Path.GetDirectoryName(FileName));string tmp=FileName+"."+Guid.NewGuid().ToString("N")+".tmp";try{File.WriteAllText(tmp,JsonSerializer.Serialize(view));File.Move(tmp,FileName,true);}finally{if(File.Exists(tmp))File.Delete(tmp);}}
  public static Rectangle Fit(WindowView view,Rectangle workingArea,Size minimum,int dpi){double f=(double)dpi/view.Dpi;int width=Math.Clamp((int)Math.Round(view.Width*f),Math.Min(minimum.Width,workingArea.Width),workingArea.Width),height=Math.Clamp((int)Math.Round(view.Height*f),Math.Min(minimum.Height,workingArea.Height),workingArea.Height);return new Rectangle(Math.Clamp(view.X,workingArea.Left,workingArea.Right-width),Math.Clamp(view.Y,workingArea.Top,workingArea.Bottom-height),width,height);}
  public static void Restore(Form form,DataGridView grid,WindowView view,Screen fallback){var screen=Screen.AllScreens.FirstOrDefault(s=>s.DeviceName==view.Screen)??fallback;var area=screen.WorkingArea;form.MinimumSize=new Size(Math.Min(form.MinimumSize.Width,area.Width),Math.Min(form.MinimumSize.Height,area.Height));form.WindowState=FormWindowState.Normal;form.Bounds=Fit(view,area,form.MinimumSize,form.DeviceDpi);double scale=(double)form.DeviceDpi/view.Dpi;foreach(var saved in view.Columns??new List<ColumnView>()){if(!grid.Columns.Contains(saved.Name)||saved.Width<1)continue;var c=grid.Columns[saved.Name];c.Width=Math.Clamp((int)Math.Round(saved.Width*scale),c.MinimumWidth,2000);}var order=(view.Columns??new List<ColumnView>()).Where(c=>grid.Columns.Contains(c.Name)).OrderBy(c=>c.Order).Select(c=>c.Name).Distinct().ToArray();for(int i=0;i<order.Length;i++)grid.Columns[order[i]].DisplayIndex=i;if(view.Maximized)form.WindowState=FormWindowState.Maximized;}
 }
}
