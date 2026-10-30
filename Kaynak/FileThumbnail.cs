using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;

namespace OtomatikLayer {
 // Reads the thumbnail stored in an Inventor file (OLE compound file, Summary Information, PIDSI_THUMBNAIL).
 // Inventor 2027 stores a PNG inside a VT_CF clipboard value. The file is opened read-only with full sharing,
 // so files already open in Inventor (or on a network share) are read without locking them.
 public static class FileThumbnail {
  const int MaxStream=16*1024*1024;
  public static Bitmap Get(string path){
   foreach(var clip in Clips(path)){
    try{var bitmap=Decode(clip.Item1,clip.Item2);if(bitmap!=null)return bitmap;}catch{}
   }
   return null;
  }
  // Kept for diagnostics: the first clipboard payload of the file.
  public static byte[] ReadClipData(string path,out int format){foreach(var c in Clips(path)){format=c.Item2;return c.Item1;}format=0;return null;}
  // Every VT_CF payload of every property set in the file (Inventor 2027 keeps the picture in its own
  // property set, older files in Summary Information). Malformed streams are skipped.
  static IEnumerable<Tuple<byte[],int>> Clips(string path){
   var found=new List<Tuple<byte[],int>>();
   using(var fs=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,4096,FileOptions.RandomAccess)){
    var cfb=new Cfb(fs);
    foreach(var entry in cfb.Streams()){
     if(entry.Name.Length==0||entry.Name[0]!='\u0005'||entry.Size<48||entry.Size>MaxStream)continue;
     try{FindClips(cfb.Read(entry),found);}catch{}
     if(found.Count>=8)break;
    }
   }
   return found;
  }
  static void FindClips(byte[] s,List<Tuple<byte[],int>> found){
   if(s.Length<48||BitConverter.ToUInt16(s,0)!=0xFFFE)return;
   int sections=BitConverter.ToInt32(s,24);
   for(int i=0;i<sections&&i<8;i++){
    long at=28+i*20L;if(at+20>s.Length)return;
    long offset=BitConverter.ToInt32(s,(int)at+16);
    if(offset<0||offset+8>s.Length)continue;
    int count=BitConverter.ToInt32(s,(int)offset+4);
    for(int p=0;p<count&&p<4096;p++){
     long entry=offset+8+p*8L;if(entry+8>s.Length)break;
     long pos=offset+BitConverter.ToInt32(s,(int)entry+4);if(pos<0||pos+12>s.Length)continue;
     int vt=BitConverter.ToInt32(s,(int)pos)&0xFFFF;if(vt!=71)continue; // VT_CF
     long size=BitConverter.ToInt32(s,(int)pos+4);int clip=BitConverter.ToInt32(s,(int)pos+8);int format=0;
     long start=pos+12,length=size-4;
     if(clip==-1||clip==-2){if(start+4>s.Length)continue;format=BitConverter.ToInt32(s,(int)start);start+=4;length-=4;}
     else if(clip==-3){start+=16;length-=16;}
     else if(clip>0){start+=clip;length-=clip;}
     if(start<0||start>=s.Length)continue;
     if(length<=0||start+length>s.Length)length=s.Length-start;
     var result=new byte[length];Buffer.BlockCopy(s,(int)start,result,0,(int)length);found.Add(Tuple.Create(result,format));
    }
   }
  }
  public static Bitmap Decode(byte[] data,int format){
   // Embedded PNG/JPEG (Inventor 2014+ writes PNG after an 8-byte METAFILEPICT header).
   int png=IndexOf(data,new byte[]{0x89,0x50,0x4E,0x47,0x0D,0x0A,0x1A,0x0A});
   if(png>=0)return FromBytes(data,png);
   int jpg=IndexOf(data,new byte[]{0xFF,0xD8,0xFF});
   if(jpg>=0&&jpg<64)return FromBytes(data,jpg);
   if(format==8||format==17)return FromDib(data);                 // CF_DIB / CF_DIBV5
   if(format==14){try{using(var ms=new MemoryStream(data))using(var meta=new System.Drawing.Imaging.Metafile(ms))return Render(meta);}catch{}} // CF_ENHMETAFILE
   if(format==3&&data.Length>8){try{using(var ms=new MemoryStream(Placeable(data,8)))using(var meta=new System.Drawing.Imaging.Metafile(ms))return Render(meta);}catch{}} // CF_METAFILEPICT
   return null;
  }
  static Bitmap FromBytes(byte[] data,int offset){try{using(var ms=new MemoryStream(data,offset,data.Length-offset))using(var img=Image.FromStream(ms))return new Bitmap(img);}catch{return null;}}
  static Bitmap FromDib(byte[] dib){
   try{if(dib.Length<40)return null;int header=BitConverter.ToInt32(dib,0);short bits=BitConverter.ToInt16(dib,14);int colors=BitConverter.ToInt32(dib,32);if(colors==0&&bits<=8)colors=1<<bits;int compression=BitConverter.ToInt32(dib,16);int masks=compression==3&&header==40?12:0;int offset=14+header+masks+colors*4;
    var file=new byte[14+dib.Length];file[0]=(byte)'B';file[1]=(byte)'M';BitConverter.GetBytes(file.Length).CopyTo(file,2);BitConverter.GetBytes(offset).CopyTo(file,10);Buffer.BlockCopy(dib,0,file,14,dib.Length);return FromBytes(file,0);}catch{return null;}
  }
  static byte[] Placeable(byte[] data,int skip){
   // Wraps raw WMF bits in an Aldus placeable header so GDI+ can load them.
   var header=new byte[22];BitConverter.GetBytes(0x9AC6CDD7).CopyTo(header,0);BitConverter.GetBytes((short)0).CopyTo(header,6);BitConverter.GetBytes((short)0).CopyTo(header,8);BitConverter.GetBytes((short)1000).CopyTo(header,10);BitConverter.GetBytes((short)1000).CopyTo(header,12);BitConverter.GetBytes((short)1440).CopyTo(header,14);
   ushort sum=0;for(int i=0;i<20;i+=2)sum^=BitConverter.ToUInt16(header,i);BitConverter.GetBytes(sum).CopyTo(header,20);
   var result=new byte[22+data.Length-skip];Buffer.BlockCopy(header,0,result,0,22);Buffer.BlockCopy(data,skip,result,22,data.Length-skip);return result;
  }
  static Bitmap Render(Image meta){int w=Math.Clamp(meta.Width,16,600),h=Math.Clamp(meta.Height,16,600);var b=new Bitmap(w,h);using(var g=Graphics.FromImage(b)){g.Clear(Color.White);g.DrawImage(meta,0,0,w,h);}return b;}
  static int IndexOf(byte[] data,byte[] pattern){for(int i=0;i+pattern.Length<=data.Length&&i<4096;i++){int j=0;while(j<pattern.Length&&data[i+j]==pattern[j])j++;if(j==pattern.Length)return i;}return -1;}

  // Minimal read-only reader for the Compound File Binary format (MS-CFB), versions 3 and 4.
  sealed class Cfb {
   public sealed class Entry {public string Name;public int Type;public uint Start;public long Size;}
   readonly Stream s;readonly int sectorSize,miniSectorSize;readonly uint miniCutoff;readonly uint[] fat;uint[] miniFat;readonly List<Entry> entries=new List<Entry>();byte[] miniStream;Entry root;
   const uint EndOfChain=0xFFFFFFFE,FreeSect=0xFFFFFFFF;
   public Cfb(Stream stream){
    s=stream;var h=ReadAt(0,512);
    if(BitConverter.ToUInt64(h,0)!=0xE11AB1A1E011CFD0)throw new InvalidDataException("Not a compound file.");
    int shift=BitConverter.ToUInt16(h,0x1E);if(shift!=9&&shift!=12)throw new InvalidDataException("Bad sector size.");
    sectorSize=1<<shift;miniSectorSize=1<<BitConverter.ToUInt16(h,0x20);
    uint fatSectors=BitConverter.ToUInt32(h,0x2C),dirStart=BitConverter.ToUInt32(h,0x30);miniCutoff=BitConverter.ToUInt32(h,0x38);
    uint miniFatStart=BitConverter.ToUInt32(h,0x3C),miniFatCount=BitConverter.ToUInt32(h,0x40),difatStart=BitConverter.ToUInt32(h,0x44),difatCount=BitConverter.ToUInt32(h,0x48);
    long maxSectors=Math.Max(1,stream.Length/sectorSize+1);if(fatSectors>65536||fatSectors>maxSectors)throw new InvalidDataException("FAT too large.");
    var difat=new List<uint>();for(int i=0;i<109;i++){uint v=BitConverter.ToUInt32(h,0x4C+i*4);if(v<0xFFFFFFFA)difat.Add(v);}
    uint next=difatStart;for(uint i=0;i<difatCount&&next<0xFFFFFFFA&&i<4096;i++){var d=ReadSector(next);int per=sectorSize/4-1;for(int k=0;k<per;k++){uint v=BitConverter.ToUInt32(d,k*4);if(v<0xFFFFFFFA)difat.Add(v);}next=BitConverter.ToUInt32(d,per*4);}
    var fatList=new List<uint>();foreach(var sec in difat){if(fatList.Count/(sectorSize/4)>=fatSectors)break;var d=ReadSector(sec);for(int k=0;k<sectorSize/4;k++)fatList.Add(BitConverter.ToUInt32(d,k*4));}
    fat=fatList.ToArray();
    var dir=ReadChain(dirStart,long.MaxValue,8*1024*1024);
    for(int i=0;i+128<=dir.Length;i+=128){int len=BitConverter.ToUInt16(dir,i+64);int type=dir[i+66];if(type==0||len<2||len>64)continue;
     var e=new Entry{Name=Encoding.Unicode.GetString(dir,i,len-2),Type=type,Start=BitConverter.ToUInt32(dir,i+116),Size=(long)(BitConverter.ToUInt64(dir,i+120)&(sectorSize==512?0xFFFFFFFFUL:ulong.MaxValue))};
     entries.Add(e);if(type==5)root=e;}
    if(miniFatCount>0&&miniFatStart<0xFFFFFFFA){var mf=ReadChain(miniFatStart,long.MaxValue,16*1024*1024);miniFat=new uint[mf.Length/4];for(int k=0;k<miniFat.Length;k++)miniFat[k]=BitConverter.ToUInt32(mf,k*4);}
   }
   public IEnumerable<Entry> Streams(){foreach(var e in entries)if(e.Type==2)yield return e;}
   public byte[] Read(Entry e){
    if(e.Size<miniCutoff){
     if(miniFat==null||root==null)throw new InvalidDataException("No mini stream.");
     if(miniStream==null){if(root.Size>MaxStream*4L)throw new InvalidDataException("Mini stream too large.");miniStream=ReadChain(root.Start,root.Size);}
     var result=new byte[e.Size];uint sec=e.Start;long done=0;int guard=0;
     while(done<e.Size&&sec<0xFFFFFFFA&&sec<miniFat.Length&&guard++<miniFat.Length+1){long src=(long)sec*miniSectorSize;int n=(int)Math.Min(miniSectorSize,e.Size-done);if(src+n>miniStream.Length)break;Buffer.BlockCopy(miniStream,(int)src,result,(int)done,n);done+=n;sec=miniFat[sec];}
     if(done<e.Size)throw new InvalidDataException("Truncated mini stream.");
     return result;
    }
    return ReadChain(e.Start,e.Size);
   }
   byte[] ReadChain(uint start,long size,long limit=MaxStream*4L){
    if(size!=long.MaxValue&&size>limit)throw new InvalidDataException("Stream too large.");
    var ms=new MemoryStream();uint sec=start;long guard=0,maxSteps=Math.Min(fat.Length,s.Length/sectorSize+1);
    while(sec<0xFFFFFFFA&&sec<fat.Length&&guard++<maxSteps&&ms.Length<size&&ms.Length<limit){var d=ReadSector(sec);int n=(int)Math.Min(sectorSize,size-ms.Length);ms.Write(d,0,n);sec=fat[sec];}
    if(size!=long.MaxValue&&ms.Length<size)throw new InvalidDataException("Truncated stream.");
    return ms.ToArray();
   }
   byte[] ReadSector(uint sector)=>ReadAt(((long)sector+1)*sectorSize,sectorSize);
   byte[] ReadAt(long offset,int count){var b=new byte[count];s.Position=offset;int read=0;while(read<count){int n=s.Read(b,read,count-read);if(n<=0)break;read+=n;}if(read<count&&offset==0)throw new InvalidDataException("File too short.");return b;}
  }
 }
}
