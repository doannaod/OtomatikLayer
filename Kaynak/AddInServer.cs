using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Inv=Inventor;

[assembly: AssemblyTitle("Otomatik Layer")]
[assembly: AssemblyDescription("Inventor 2027 aile ve tek kalem montaj layer ataması")]
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]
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
  Bitmap small,large;
  public void Activate(Inv.ApplicationAddInSite site,bool firstTime) {
   app=site.Application;
   try {
    small=Icon(16);large=Icon(32);
    try{button=(Inv.ButtonDefinition)app.CommandManager.ControlDefinitions[Command];}
    catch {button=app.CommandManager.ControlDefinitions.AddButtonDefinition("Layer Ata",Command,Inv.CommandTypesEnum.kShapeEditCmdType,Client,"Aileleri tarar; parçaları ve tek kalem montajları layer'lara atar.","Otomatik Layer",Picture.Convert(small),Picture.Convert(large),Inv.ButtonDisplayEnum.kDisplayTextInLearningMode);}
    button.OnExecute+=OnExecute;
    uiEvents=app.UserInterfaceManager.UserInterfaceEvents;uiEvents.OnResetRibbonInterface+=ResetRibbon;
    MakeRibbon();
   }catch(Exception ex){try{LocalStore.Log("EKLENTİ YÜKLEME HATASI\n"+ex);}catch{}throw;}
  }
  void MakeRibbon() {
   var ribbon=app.UserInterfaceManager.Ribbons["Drawing"];
   Inv.RibbonTab tab;
   try{tab=ribbon.RibbonTabs[TabName];}catch{tab=ribbon.RibbonTabs.Add("Otomatik Layer",TabName,Client);}
   Inv.RibbonPanel panel;
   try{panel=tab.RibbonPanels[PanelName];}catch{panel=tab.RibbonPanels.Add("Layer İşlemleri",PanelName,Client);}
   foreach(Inv.CommandControl control in panel.CommandControls)if(control.ControlDefinition.InternalName==Command)return;
   panel.CommandControls.AddButton(button,true,true);
  }
  void ResetRibbon(Inv.NameValueMap context){try{MakeRibbon();}catch(Exception ex){try{LocalStore.Log("MENÜ HATASI\n"+ex);}catch{}}}
  void OnExecute(Inv.NameValueMap context) {
   if(running)return;
   if(!(app.ActiveDocument is Inv.DrawingDocument drawing)){MessageBox.Show("Bir IDW veya DWG teknik resmi açın.","Otomatik Layer");return;}
   running=true;
   try {
    using(var window=new LayerWindow(app,drawing)) {
     var owner=new InventorOwner(new IntPtr(app.MainFrameHWND));
     while(window.ShowDialog(owner)==DialogResult.OK) {
      try {
       var result=new InventorEngine(app,drawing).Apply(window.Data,window.Plan);
       MessageBox.Show(owner,"ATAMA TAMAMLANDI\n"+result.Members+" parça / ekipman yerleşimi\n"+result.Segments+" çizgi segmenti doğrulandı."+(result.Unseen>0?"\n"+result.Unseen+" alt parçanın görünüşlerde çizgisi yok.":"")+"\n\nÇizimi kaydedip normal DWG dışa aktarma işleminizle devam edebilirsiniz.\n\nRapor: "+result.Report,"Otomatik Layer",MessageBoxButtons.OK,MessageBoxIcon.Information);
       break;
      }catch(Exception ex){
       MessageBox.Show(owner,ex.Message+"\n\nLayer planınız korundu; pencere yeniden açılacak.","Otomatik Layer",MessageBoxButtons.OK,MessageBoxIcon.Error);
       window.DialogResult=DialogResult.None;
      }
     }
    }
   }catch(Exception ex){string report="";try{report=LocalStore.Log(ex.ToString());}catch{}MessageBox.Show(ex.Message+(report==""?"":"\n\nRapor: "+report),"Otomatik Layer",MessageBoxButtons.OK,MessageBoxIcon.Error);}
   finally{running=false;}
  }
  public void Deactivate() {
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
