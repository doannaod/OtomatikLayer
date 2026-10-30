using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Inv=Inventor;
namespace OtomatikLayer {
 public sealed class ExportRequest {
  public string File="",Version="2018";public double Scale=1;
  public static double ParseScale(string text){if(!double.TryParse((text??"").Trim().Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out var f)||!double.IsFinite(f)||f<=0)throw new InvalidDataException(I18n.S("Ölçek sıfırdan büyük, sonlu bir sayı olmalı.","Scale must be a finite number greater than zero."));return f;}
  public static int SaveType(string version)=>version switch{"2004"=>24,"2007"=>36,"2010"=>48,"2013"=>60,"2018"=>64,_=>throw new InvalidDataException("Unsupported DWG version")};
 }
 public sealed class ExportWindow : Form {
  TextBox path,scale;ComboBox version;public ExportRequest Result;
  public ExportWindow(string drawingName){NativeUi.Init(this,"AutoCAD'e Gönder","Send To AutoCAD",new Size(650,300));FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;
   var root=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(14),ColumnCount=2,RowCount=5};root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));for(int i=0;i<5;i++)root.RowStyles.Add(new RowStyle(SizeType.AutoSize));Controls.Add(root);
   void Label(string tr,string en,int row)=>root.Controls.Add(new Label{Text=I18n.S(tr,en),AutoSize=true,Anchor=AnchorStyles.Left,Margin=new Padding(4,9,14,9)},0,row);
   Label("DWG Dosyası","DWG File",0);var row=NativeUi.Row();path=new TextBox{Width=340,Margin=new Padding(4,9,4,4)};row.Controls.Add(path);row.Controls.Add(NativeUi.Button("Seç…","Browse…",(s,e)=>{using(var dlg=new SaveFileDialog{Filter="AutoCAD DWG (*.dwg)|*.dwg",FileName=Path.GetFileNameWithoutExtension(drawingName)+"_AutoCAD.dwg",OverwritePrompt=true})if(dlg.ShowDialog(this)==DialogResult.OK)path.Text=dlg.FileName;}));root.Controls.Add(row,1,0);
   Label("DWG Sürümü","DWG Version",1);version=new ComboBox{Width=220,DropDownStyle=ComboBoxStyle.DropDownList,Margin=new Padding(4,8,4,8)};version.Items.AddRange(new object[]{"2018","2013","2010","2007","2004"});version.SelectedIndex=0;root.Controls.Add(version,1,1);
   Label("Ölçek Katsayısı","Scale Factor",2);scale=new TextBox{Text="1",Width=220,Margin=new Padding(4,8,4,8)};root.Controls.Add(scale,1,2);
   var note=new Label{Text=I18n.S("1: aynı boyut · 0,001: 1000 kat küçült · 1000: 1000 kat büyüt\nAntet dahil tüm çizim ölçeklenir. Layer kalınlıkları ölçeklenmez.\nSon işlem ve DWG'yi açmak için kurulu AutoCAD gerekir.","1: unchanged · 0.001: reduce 1000× · 1000: enlarge 1000×\nThe entire drawing, including the title block, is scaled. Lineweights are unchanged.\nInstalled AutoCAD is required to finalize and open the DWG."),AutoSize=true,MaximumSize=new Size(610,0),Margin=new Padding(4,10,4,10)};root.Controls.Add(note,0,3);root.SetColumnSpan(note,2);
   var footer=NativeUi.Row();footer.FlowDirection=FlowDirection.RightToLeft;var cancel=NativeUi.Button("İptal","Cancel");cancel.DialogResult=DialogResult.Cancel;footer.Controls.Add(cancel);var send=NativeUi.Button("DWG Oluştur ve Aç","Create And Open DWG",(s,e)=>{try{var f=Path.GetFullPath(path.Text);if(!f.EndsWith(".dwg",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("DWG");if(!Directory.Exists(Path.GetDirectoryName(f)))throw new DirectoryNotFoundException(Path.GetDirectoryName(f));if(System.IO.File.Exists(f)&&MessageBox.Show(this,I18n.S("Mevcut dosya değiştirilsin mi?","Replace the existing file?"),Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;Result=new ExportRequest{File=f,Version=version.Text,Scale=ExportRequest.ParseScale(scale.Text)};DialogResult=DialogResult.OK;Close();}catch(Exception ex){NativeUi.Error(this,ex);}});footer.Controls.Add(send);root.Controls.Add(footer,0,4);root.SetColumnSpan(footer,2);AcceptButton=send;CancelButton=cancel;
  }
 }
 public static class DwgExporter {
  public static int ScaleDrawing(dynamic doc,double factor){if(!double.IsFinite(factor)||factor<=0)throw new InvalidDataException("Invalid scale.");double[] origin={0,0,0};int count=0;foreach(dynamic block in doc.Blocks){if(!(bool)block.IsLayout)continue;foreach(dynamic entity in block){string type=(string)entity.ObjectName;if(factor!=1&&type!="AcDbViewport")entity.ScaleEntity(origin,factor);count++;}}return count;}
  public static void Export(Inv.Application app,Inv.DrawingDocument document,ExportRequest request,IEnumerable<LayerSpec> styles,Action<string> status){
   if(!string.IsNullOrWhiteSpace(document.FullFileName)&&string.Equals(Path.GetFullPath(request.File),Path.GetFullPath(document.FullFileName),StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException(I18n.S("Kaynak çizimin üzerine yazılamaz. Başka dosya adı seçin.","Cannot overwrite the source drawing. Choose another filename."));
   var prog=Type.GetTypeFromProgID("AutoCAD.Application");if(prog==null)throw new InvalidOperationException(I18n.S("AutoCAD kurulu veya COM kaydı etkin değil.","AutoCAD is not installed or COM registration is unavailable."));
   int saveType=ExportRequest.SaveType(request.Version);string temp=Path.Combine(LocalStore.Folder,"Export",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);string raw=Path.Combine(temp,"Drawing.dwg"),ini=Path.Combine(temp,"Export.ini"),stage=Path.Combine(Path.GetDirectoryName(request.File),"."+Guid.NewGuid().ToString("N")+".dwg");
   dynamic acad=null,doc=null;bool saved=false;
   try {
    status(I18n.S("Inventor DWG oluşturuyor…","Inventor is creating the DWG…"));
    File.WriteAllText(ini,"[EXPORT SELECT OPTIONS]\r\nAUTOCAD VERSION=AutoCAD 2018\r\nCREATE AUTOCAD MECHANICAL=No\r\nUSE TRANSMITTAL=No\r\nUSE CUSTOMIZE=No\r\nCREATE LAYER GROUP=No\r\nPARTS ONLY=No\r\n[EXPORT DESTINATION]\r\nSPACE=Model\r\nSCALING=Geometry\r\nMAPPING=MapsBest\r\nMODEL GEOMETRY ONLY=No\r\nEXPLODE DIMENSIONS=No\r\nSYMBOLS ARE BLOCKED=Yes\r\nDESTINATION DXF=No\r\n",System.Text.Encoding.ASCII);
    var translator=(Inv.TranslatorAddIn)app.ApplicationAddIns.ItemById["{C24E3AC2-122E-11D5-8E91-0010B541CD80}"];if(!translator.Activated)translator.Activate();var context=app.TransientObjects.CreateTranslationContext();context.Type=Inv.IOMechanismEnum.kFileBrowseIOMechanism;var options=app.TransientObjects.CreateNameValueMap();if(!translator.HasSaveCopyAsOptions[document,context,options])throw new InvalidOperationException("DWG export options unavailable.");options.Value["Export_Acad_IniFile"]=ini;var medium=app.TransientObjects.CreateDataMedium();medium.FileName=raw;translator.SaveCopyAs(document,context,options,medium);
    var outputs=Directory.GetFiles(temp,"*.dwg").OrderBy(f=>f,StringComparer.OrdinalIgnoreCase).ToArray();if(outputs.Length==0)throw new IOException("Inventor DWG output missing.");
    var jobs=new List<(string Source,string Stage,string Final)>();
    for(int i=0;i<outputs.Length;i++){string final=outputs.Length==1?request.File:Path.Combine(Path.GetDirectoryName(request.File),Path.GetFileNameWithoutExtension(request.File)+"_"+(i+1).ToString("00")+".dwg");if(outputs.Length>1&&File.Exists(final))throw new IOException(I18n.S("Dosya mevcut. Farklı çıktı adı seçin: ","File already exists. Choose another output name: ")+final);jobs.Add((outputs[i],Path.Combine(temp,"Final_"+i+".dwg"),final));}
    status(I18n.S("AutoCAD çizimi ölçekliyor ve layer özelliklerini hazırlıyor…","AutoCAD is scaling the drawing and preparing layer properties…"));
    // Separate AutoCAD instance: never touches a user's already-open document.
    acad=Activator.CreateInstance(prog);acad.Visible=true;
    foreach(var job in jobs){doc=acad.Documents.Open(job.Source,false);ScaleDrawing(doc,request.Scale);
     foreach(var spec in styles){dynamic layer=null;try{layer=doc.Layers.Item(spec.Name);}catch(COMException){continue;}if(spec.Aci.HasValue)layer.Color=spec.Aci.Value;else{dynamic color=layer.TrueColor;var c=spec.EffectiveColor;color.SetRGB((int)c.R,(int)c.G,(int)c.B);layer.TrueColor=color;}if(spec.WeightMm.HasValue)layer.Lineweight=(int)Math.Round(spec.WeightMm.Value*100);
      if(spec.LinFile!=""){try{var existing=doc.Linetypes.Item(spec.Line);}catch(COMException){doc.Linetypes.Load(spec.Line,spec.LinFile);}layer.Linetype=spec.Line;}}
     status(I18n.S("DWG kaydediliyor…","Saving DWG…"));doc.Regen(1);doc.SaveAs(job.Stage,saveType);doc.Close(false);doc=null;if(!File.Exists(job.Stage)||new FileInfo(job.Stage).Length==0)throw new IOException("DWG output missing.");
    }
    // Publish only after all sheets have completed native conversion and scaling.
    foreach(var job in jobs){File.Copy(job.Stage,stage,true);File.Move(stage,job.Final,jobs.Count==1);}
    saved=true;foreach(var job in jobs)acad.Documents.Open(job.Final,false);acad.ZoomExtents();status(I18n.S("DWG oluşturuldu: ","DWG created: ")+string.Join(", ",jobs.Select(j=>j.Final)));

   } catch(Exception ex){throw new InvalidOperationException(I18n.S("DWG aktarımı tamamlanamadı. Kaynak çizim değiştirilmedi. Ara dosyalar: ","DWG transfer did not finish. Source drawing was not changed. Intermediate files: ")+temp+"\n"+ex.Message,ex);}
   finally{if(doc!=null)try{doc.Close(false);}catch{}if(!saved&&acad!=null)try{acad.Quit();}catch{}if(File.Exists(stage))try{File.Delete(stage);}catch{}}
  }
 }
}
