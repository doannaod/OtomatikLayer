using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Inv=Inventor;

[assembly: AssemblyTitle("Otomatik Layer")]
[assembly: AssemblyDescription("Inventor 2027 gerçek BOM ağacından layer ataması")]
[assembly: AssemblyVersion("1.6.2.0")]
[assembly: AssemblyFileVersion("1.6.2.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETCoreApp,Version=v10.0",FrameworkDisplayName=".NET 10.0")]
[assembly: ComVisible(false)]

namespace OtomatikLayer {
 [ComVisible(true)]
 [Guid("F4354DD5-18C3-4DD8-AD54-476E5A48972E")]
 [ProgId("OtomatikLayer.Inventor2027")]
 [ClassInterface(ClassInterfaceType.None)]
 public sealed class AddInServer : Inv.ApplicationAddInServer {
  const string Client="{F4354DD5-18C3-4DD8-AD54-476E5A48972E}";
  const string Command="OtomatikLayer.Run",TabName="OtomatikLayer.Tab",PanelName="OtomatikLayer.Panel";
  Inv.Application app;
  Inv.ButtonDefinition button;
  Inv.UserInterfaceEvents uiEvents;
  bool running;
  bool languageRefresh;
  Control dispatch;
  Bitmap small,large;
  public void Activate(Inv.ApplicationAddInSite site,bool firstTime) {
   app=site.Application;
   try {
    I18n.Load();dispatch=new Control();var handle=dispatch.Handle;I18n.LanguageChanged+=LanguageChanged;
    small=Icon(16);large=Icon(32);
    MakeButton();
    uiEvents=app.UserInterfaceManager.UserInterfaceEvents;uiEvents.OnResetRibbonInterface+=ResetRibbon;
    MakeRibbon(true);
   }catch(Exception ex){try{LocalStore.Log(I18n.S("EKLENTİ YÜKLEME HATASI\n","ADD-IN LOADING ERROR\n")+ex);}catch{}throw;}
  }
  void MakeButton(){
   if(button!=null)button.OnExecute-=OnExecute;
   string name=Command+"."+I18n.Language;
   try{button=(Inv.ButtonDefinition)app.CommandManager.ControlDefinitions[name];}
   catch{button=app.CommandManager.ControlDefinitions.AddButtonDefinition(I18n.T("ribbonButton"),name,Inv.CommandTypesEnum.kShapeEditCmdType,Client,I18n.T("ribbonTip"),I18n.T("brand"),Picture.Convert(small),Picture.Convert(large),Inv.ButtonDisplayEnum.kDisplayTextInLearningMode);}
   button.OnExecute+=OnExecute;
  }
  void MakeRibbon(bool recreate=false) {
   var ribbon=app.UserInterfaceManager.Ribbons["Drawing"];
   if(recreate){try{ribbon.RibbonTabs[TabName].Delete();}catch{}}
   Inv.RibbonTab tab;
   try{tab=ribbon.RibbonTabs[TabName];}catch{tab=ribbon.RibbonTabs.Add(I18n.T("brand"),TabName,Client);}
   Inv.RibbonPanel panel;
   try{panel=tab.RibbonPanels[PanelName];}catch{panel=tab.RibbonPanels.Add(I18n.T("ribbonPanel"),PanelName,Client);}
   foreach(Inv.CommandControl control in panel.CommandControls)if(control.ControlDefinition.InternalName==button.InternalName)return;
   panel.CommandControls.AddButton(button,true,true);
  }
  void LanguageChanged(){languageRefresh=true;}
  void RefreshLanguage(){if(app==null||running||!languageRefresh)return;try{MakeButton();MakeRibbon(true);languageRefresh=false;}catch(Exception ex){try{LocalStore.Log(ex.ToString());}catch{}}}
  void ResetRibbon(Inv.NameValueMap context){try{MakeRibbon();}catch(Exception ex){try{LocalStore.Log(I18n.S("MENÜ HATASI\n","RIBBON ERROR\n")+ex);}catch{}}}
  void OnExecute(Inv.NameValueMap context) {
   if(running)return;
   if(!(app.ActiveDocument is Inv.DrawingDocument drawing)){Dialogs.Show(new InventorOwner(new IntPtr(app.MainFrameHWND)),I18n.T("brand"),I18n.T("selectDrawing"));return;}
   running=true;
   try {
    using(var window=new LayerWindow(app,drawing)) {
     var owner=new InventorOwner(new IntPtr(app.MainFrameHWND));
     window.ShowDialog(owner);
    }
   }catch(Exception ex){string report="";try{report=LocalStore.Log(ex.ToString());}catch{}Dialogs.Show(new InventorOwner(new IntPtr(app.MainFrameHWND)),I18n.T("brand"),ex.Message+(report==""?"":"\n\n"+I18n.T("report")+": "+report),true);}
   finally{running=false;if(languageRefresh&&dispatch!=null&&!dispatch.IsDisposed)dispatch.BeginInvoke(new Action(RefreshLanguage));}
  }
  public void Deactivate() {
   I18n.LanguageChanged-=LanguageChanged;dispatch?.Dispose();dispatch=null;
   if(button!=null){button.OnExecute-=OnExecute;}
   if(uiEvents!=null)uiEvents.OnResetRibbonInterface-=ResetRibbon;
   uiEvents=null;button=null;app=null;small?.Dispose();large?.Dispose();small=null;large=null;
  }
  public void ExecuteCommand(int commandID){OnExecute(null);}
  public object Automation {get{return null;}}
  static Bitmap Icon(int size) {
   var bitmap=new Bitmap(size,size);
   using(var g=Graphics.FromImage(bitmap)) {
    g.Clear(Color.Transparent);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    var colors=new[]{Color.FromArgb(93,111,130),Color.FromArgb(65,143,190),Color.FromArgb(107,174,214)};
    float unit=size/32f;
    for(int i=0;i<3;i++){float y=(18-i*6)*unit;using(var b=new SolidBrush(colors[i]))g.FillPolygon(b,new[]{new PointF(3*unit,y),new PointF(16*unit,y-6*unit),new PointF(29*unit,y),new PointF(16*unit,y+6*unit)});}
   }return bitmap;
  }
  sealed class Picture : AxHost {Picture():base(""){}public static object Convert(Image image){return GetIPictureDispFromPicture(image);}}
  sealed class InventorOwner : IWin32Window {public IntPtr Handle{get;}public InventorOwner(IntPtr handle){Handle=handle;}}
 }
}
