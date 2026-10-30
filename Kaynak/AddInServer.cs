using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Inv=Inventor;

[assembly: AssemblyTitle("Otomatik Layer")]
[assembly: AssemblyDescription("Inventor 2027 gerçek BOM ağacından layer ataması")]
[assembly: AssemblyVersion("1.7.0.0")]
[assembly: AssemblyFileVersion("1.7.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETCoreApp,Version=v10.0",FrameworkDisplayName=".NET 10.0")]
[assembly: System.Runtime.Versioning.SupportedOSPlatform("windows")]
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
  object smallPicture,largePicture;

  // Inventor startup must never be disturbed by this add-in. Every step is guarded and
  // nothing heavy (windows, documents, files beyond the small settings file) is touched here.
  public void Activate(Inv.ApplicationAddInSite site,bool firstTime) {
   try {
    app=site.Application;
    try{I18n.Load();}catch{}
    I18n.LanguageChanged+=LanguageChanged;
    try{using(var s16=Icon(16))smallPicture=IconPicture.Convert(s16);using(var s32=Icon(32))largePicture=IconPicture.Convert(s32);}catch(Exception ex){smallPicture=largePicture=null;SafeLog("ICON",ex);}
    MakeButton();
    try{uiEvents=app.UserInterfaceManager.UserInterfaceEvents;uiEvents.OnResetRibbonInterface+=ResetRibbon;}catch(Exception ex){SafeLog("UI EVENTS",ex);}
    try{MakeRibbon(false);}catch(Exception ex){SafeLog("RIBBON",ex);}
   }catch(Exception ex){SafeLog(I18n.S("EKLENTİ YÜKLEME HATASI","ADD-IN LOADING ERROR"),ex);}
  }
  static void SafeLog(string title,Exception ex){try{LocalStore.Log(title+"\n"+ex);}catch{}}
  void MakeButton(){
   if(button!=null){try{button.OnExecute-=OnExecute;}catch{}}
   string name=Command+"."+I18n.Language;
   Inv.ButtonDefinition found=null;
   try{found=(Inv.ButtonDefinition)app.CommandManager.ControlDefinitions[name];}catch{}
   if(found==null){
    try{found=app.CommandManager.ControlDefinitions.AddButtonDefinition(I18n.T("ribbonButton"),name,Inv.CommandTypesEnum.kShapeEditCmdType,Client,I18n.T("ribbonTip"),I18n.T("brand"),smallPicture??Type.Missing,largePicture??Type.Missing,Inv.ButtonDisplayEnum.kDisplayTextInLearningMode);}
    catch(Exception ex){SafeLog("BUTTON",ex);found=app.CommandManager.ControlDefinitions.AddButtonDefinition(I18n.T("ribbonButton"),name,Inv.CommandTypesEnum.kShapeEditCmdType,Client,I18n.T("ribbonTip"),I18n.T("brand"),Type.Missing,Type.Missing,Inv.ButtonDisplayEnum.kDisplayTextInLearningMode);}
   }
   button=found;button.OnExecute+=OnExecute;
  }
  void MakeRibbon(bool recreate) {
   if(button==null)return;
   var ribbon=app.UserInterfaceManager.Ribbons["Drawing"];
   if(recreate){try{ribbon.RibbonTabs[TabName].Delete();}catch{}}
   Inv.RibbonTab tab=null;
   try{tab=ribbon.RibbonTabs[TabName];}catch{}
   if(tab==null)tab=ribbon.RibbonTabs.Add(I18n.T("brand"),TabName,Client);
   Inv.RibbonPanel panel=null;
   try{panel=tab.RibbonPanels[PanelName];}catch{}
   if(panel==null)panel=tab.RibbonPanels.Add(I18n.T("ribbonPanel"),PanelName,Client);
   foreach(Inv.CommandControl control in panel.CommandControls){try{if(control.ControlDefinition.InternalName==button.InternalName)return;}catch{}}
   panel.CommandControls.AddButton(button,true,true);
  }
  void LanguageChanged(){languageRefresh=true;}
  void RefreshLanguage(){if(app==null||running||!languageRefresh)return;try{MakeButton();MakeRibbon(true);languageRefresh=false;}catch(Exception ex){SafeLog("LANGUAGE",ex);}}
  void ResetRibbon(Inv.NameValueMap context){try{MakeRibbon(false);}catch(Exception ex){SafeLog(I18n.S("MENÜ HATASI","RIBBON ERROR"),ex);}}
  IWin32Window Owner(){try{return new InventorOwner(new IntPtr(app.MainFrameHWND));}catch{return null;}}
  void OnExecute(Inv.NameValueMap context) {
   if(running||app==null)return;
   running=true;
   try {
    if(!(app.ActiveDocument is Inv.DrawingDocument drawing)){Dialogs.Show(Owner(),I18n.T("brand"),I18n.T("selectDrawing"));return;}
    using(var window=new LayerWindow(app,drawing)) window.ShowDialog(Owner());
   }catch(Exception ex){string report="";try{report=LocalStore.Log(ex.ToString());}catch{}try{Dialogs.Show(Owner(),I18n.T("brand"),ex.Message+(report==""?"":"\n\n"+I18n.T("report")+": "+report),true);}catch{}}
   finally{running=false;}
   // Runs on Inventor's UI thread after the window has closed; no message pumping is needed.
   if(languageRefresh)RefreshLanguage();
  }
  public void Deactivate() {
   try{I18n.LanguageChanged-=LanguageChanged;}catch{}
   try{if(button!=null)button.OnExecute-=OnExecute;}catch{}
   try{if(uiEvents!=null)uiEvents.OnResetRibbonInterface-=ResetRibbon;}catch{}
   ReleaseCom(ref uiEvents);ReleaseCom(ref button);ReleaseCom(ref smallPicture);ReleaseCom(ref largePicture);
   app=null;
  }
  static void ReleaseCom<T>(ref T value) where T:class{try{if(value!=null&&Marshal.IsComObject(value))Marshal.ReleaseComObject(value);}catch{}value=null;}
  public void ExecuteCommand(int commandID){OnExecute(null);}
  public object Automation {get{return null;}}
  static Bitmap Icon(int size) {
   var bitmap=new Bitmap(size,size,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
   using(var g=Graphics.FromImage(bitmap)) {
    g.Clear(Color.Transparent);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    var colors=new[]{Color.FromArgb(93,111,130),Color.FromArgb(65,143,190),Color.FromArgb(107,174,214)};
    float unit=size/32f;
    for(int i=0;i<3;i++){float y=(18-i*6)*unit;using(var b=new SolidBrush(colors[i]))g.FillPolygon(b,new[]{new PointF(3*unit,y),new PointF(16*unit,y-6*unit),new PointF(29*unit,y),new PointF(16*unit,y+6*unit)});}
   }return bitmap;
  }
  // Same conversion as 1.6.4 (known to look right on the Inventor ribbon); only used twice at startup.
  sealed class IconPicture : AxHost {IconPicture():base(""){}public static object Convert(Image image){return GetIPictureDispFromPicture(image);}}
  sealed class InventorOwner : IWin32Window {public IntPtr Handle{get;}public InventorOwner(IntPtr handle){Handle=handle;}}
 }
}
