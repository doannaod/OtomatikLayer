using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Inv=Inventor;

namespace OtomatikLayer {
 // OLE picture <-> GDI+ conversion without AxHost. Every COM picture is released immediately,
 // so its GDI handle is freed at once instead of waiting for the garbage collector.
 public static class PictureConverter {
  [StructLayout(LayoutKind.Sequential)] struct PICTDESC {public int cbSizeofstruct;public int picType;public IntPtr hbitmap;public IntPtr hpal;public int unused;}
  [DllImport("oleaut32.dll",PreserveSig=false)] static extern void OleCreatePictureIndirect(ref PICTDESC desc,ref Guid iid,[MarshalAs(UnmanagedType.Bool)]bool own,[MarshalAs(UnmanagedType.IUnknown)]out object picture);
  [DllImport("gdi32.dll")] internal static extern bool DeleteObject(IntPtr handle);
  static Guid IPictureDispId=new Guid("7BF80981-BF32-101A-8BBB-00AA00300CAB");
  public static object ToPicture(Bitmap image){
   IntPtr h=image.GetHbitmap(Color.FromArgb(0,0,0,0));
   try{var d=new PICTDESC{cbSizeofstruct=Marshal.SizeOf<PICTDESC>(),picType=1,hbitmap=h};OleCreatePictureIndirect(ref d,ref IPictureDispId,true,out object picture);h=IntPtr.Zero;return picture;}
   finally{if(h!=IntPtr.Zero)DeleteObject(h);image.Dispose();}
  }
  // Returns an independent GDI+ copy and releases the COM picture in all cases.
  public static Bitmap FromPicture(object picture){
   if(picture==null)return null;
   try{
    var p=(stdole.IPictureDisp)picture;
    short type=p.Type;IntPtr handle=new IntPtr(p.Handle);
    if(handle==IntPtr.Zero)return null;
    switch(type){
     case 1:{using(var img=Image.FromHbitmap(handle,new IntPtr(p.hPal)))return new Bitmap(img);}
     case 3:{using(var icon=Icon.FromHandle(handle))return icon.ToBitmap();}
     case 4:{using(var meta=new Metafile(handle,false))return Render(meta);}
     case 2:{using(var meta=new Metafile(handle,new WmfPlaceableFileHeader(),false))return Render(meta);}
     default:return null;
    }
   }finally{Release(picture);}
  }
  static Bitmap Render(Image meta){int w=Math.Clamp(meta.Width,16,600),h=Math.Clamp(meta.Height,16,600);var b=new Bitmap(w,h);using(var g=Graphics.FromImage(b)){g.Clear(Color.White);g.DrawImage(meta,0,0,w,h);}return b;}
  public static void Release(object value){try{if(value!=null&&Marshal.IsComObject(value))Marshal.FinalReleaseComObject(value);}catch{}}
 }

 // Reads a model thumbnail from several independent sources; the first that works wins.
 public static class Thumbnails {
  public static string LastError {get;private set;}="";
  static readonly HashSet<string> logged=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  public static Bitmap Read(Inv.Document document,Inv.BOMRow row,Inv.Application app){
   string file="";try{file=document?.FullFileName??"";}catch{}
   var errors=new List<string>();
   Bitmap result=null;
   // 1) The thumbnail stored in the file itself: deterministic, no COM picture, no GDI handle.
   if(file!=""&&File.Exists(file)){try{result=NonBlank(errors,"File",FileThumbnail.Get(file));}catch(Exception ex){errors.Add("File: "+ex.Message);}}
   // 2) Inventor's own pictures (in-process).
   if(result==null)result=Try(errors,"BOMRow",()=>row?.Thumbnail);
   if(result==null)result=Try(errors,"Document",()=>document?.Thumbnail);
   if(result==null&&app!=null&&file!="")result=Try(errors,"FileManager",()=>app.FileManager.GetDocumentThumbnail(file));
   if(result==null&&errors.Count>0){LastError=Path.GetFileName(file)+": "+string.Join("; ",errors);LogOnce(file,LastError);}
   return result;
  }
  static Bitmap Try(List<string> errors,string name,Func<object> source){
   object picture=null;
   try{picture=source();if(picture==null){errors.Add(name+": none");return null;}return NonBlank(errors,name,PictureConverter.FromPicture(picture));}
   catch(Exception ex){PictureConverter.Release(picture);errors.Add(name+": "+ex.Message);return null;}
  }
  static Bitmap NonBlank(List<string> errors,string name,Bitmap b){if(b==null){errors.Add(name+": none");return null;}if(IsBlank(b)){b.Dispose();errors.Add(name+": blank");return null;}return b;}
  // Every pixel is checked: thin parts (pipes, rods) cover only a few pixel columns of the picture.
  static bool IsBlank(Bitmap b){
   try{
    using(var copy=b.Clone(new Rectangle(0,0,b.Width,b.Height),PixelFormat.Format32bppArgb)){
     var data=copy.LockBits(new Rectangle(0,0,copy.Width,copy.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
     try{
      int stride=Math.Abs(data.Stride);var row=new int[copy.Width];int first=0;bool init=false;
      for(int y=0;y<copy.Height;y++){Marshal.Copy(data.Scan0+y*data.Stride,row,0,copy.Width);if(!init){first=row[0];init=true;}for(int x=0;x<row.Length;x++)if(row[x]!=first)return false;}
      return true;
     }finally{copy.UnlockBits(data);}
    }
   }catch{return false;}
  }
  static void LogOnce(string file,string text){
   if(logged.Count>50||!logged.Add(file))return;
   try{string dir=Path.Combine(LocalStore.Folder,"Raporlar");Directory.CreateDirectory(dir);File.AppendAllText(Path.Combine(dir,"Thumbnail_"+DateTime.Now.ToString("yyyyMMdd")+".txt"),DateTime.Now.ToString("HH:mm:ss")+" "+text+Environment.NewLine);}catch{}
  }
  // Fits a source image into a white box of the requested size (aspect ratio kept).
  public static Bitmap Fit(Image source,int width,int height){
   var result=new Bitmap(width,height,PixelFormat.Format24bppRgb);
   using(var g=Graphics.FromImage(result)){g.Clear(Color.White);g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;float scale=Math.Min((float)width/source.Width,(float)height/source.Height);float w=source.Width*scale,h=source.Height*scale;g.DrawImage(source,(width-w)/2,(height-h)/2,w,h);}
   return result;
  }
 }

}
