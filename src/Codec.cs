using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Linq;
using System.Diagnostics;
using System.Text;

public static partial class Engine {
 public const string BaseHash="bf64cd6162fe6aac53fe2e30f39d41122cae9f8b7db8e0b752863e778ceaf66e";
 const string DbHash="f1d5957c4d0b423706b20a01682e1e77781a3cf6f7aa01a3955b7bf0b63f4edc";
 const long Total=2731990412L;
 const int Index=0x246c0, Start=0x8b10c, Payload=0x8573c, OriginalSize=7807, Span=61856;
 public const string Game="NINJA GAIDEN 3 Razor's Edge";
 public const string Backup=".ng3re-hp50.original";
 public static void Check(bool t,string msg){if(!t)throw new InvalidDataException(msg);}
 static int I(byte[] d,int o){return BitConverter.ToInt32(d,o);}
 static void Put(byte[] d,int o,int v){Buffer.BlockCopy(BitConverter.GetBytes(v),0,d,o,4);}
 static byte[] Read(Stream f,long o,int n){
   byte[] v=new byte[n]; f.Position=o; int a=0;
   while(a<n){int got=f.Read(v,a,n-a);if(got==0)throw new EndOfStreamException();a+=got;}return v;
 }
 public static string Hash(Stream s){s.Position=0;using(var h=new SHA256Cng())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","").ToLowerInvariant();}
 static uint Adler(byte[] d){uint a=1,b=0;foreach(byte v in d){a=(a+v)%65521;b=(b+a)%65521;}return (b<<16)|a;}
 static byte[] Inflate(byte[] d){
   Check(d.Length>=8 && d[0]==120 && (d[0]*256+d[1])%31==0,"zlib 格式不符");
   using(var z=new DeflateStream(new MemoryStream(d,2,d.Length-6),CompressionMode.Decompress)){
    var data=new byte[Span];int p=0;
    while(p<Span){int n=z.Read(data,p,Span-p);Check(n>0,"角色表截断");p+=n;}
    Check(z.ReadByte()==-1 && Adler(data)==(uint)System.Net.IPAddress.NetworkToHostOrder(I(d,d.Length-4)),"角色表校验失败");return data;
   }
 }
 static byte[] Pack(byte[] data){
  using(var output=new MemoryStream()){
   output.WriteByte(120);output.WriteByte(156);
   using(var z=new DeflateStream(output,CompressionLevel.Optimal,true))z.Write(data,0,data.Length);
   byte[] a=BitConverter.GetBytes(Adler(data));Array.Reverse(a);output.Write(a,0,4);
   var result=output.ToArray();Check(Inflate(result).SequenceEqual(data),"压缩回读失败");return result;
  }
 }
 public static int[] Stock(){return Enumerable.Repeat(100,85).ToArray();}
 public static int[] Preset(int rate){
  var p=Stock();foreach(var item in Boss.List)if(item.Category<3)p[item.Key]=rate;return p;
 }
 public static int Scale(int value,int percent){return value<=100?value:(value*percent+50)/100;}
 static byte[] Build(byte[] db,int[] rates){
  Check(Hash(new MemoryStream(db))==DbHash && rates.Length==85,"角色数据库或配置不符");
  byte[] v=(byte[])db.Clone();
  foreach(var item in Boss.List){
   int k=item.Key,rate=rates[k];
   Check(rate>=25 && rate<=item.Max && rate%5==0,"倍率超出范围");
   int row=0xa500+16*k,ptr=I(db,row),count=I(db,row+8);
   Check(ptr>=0x9dd0 && count>0 && count<=8 && ptr+count*12<=0xa500,"参数地址无效");
   for(int j=0;j<count*3;j++){
    int at=ptr+j*4,x=I(db,at),y=Scale(x,rate);
    Check(y>=0 && y<=65535 && I(v,at)==x,"参数越界或重复");
    Put(v,at,y);
   }
  }
  return v;
 }
 static int[] Decode(byte[] db,byte[] actual){
  var result=Stock();
  Check(actual.Length==Span,"资源大小异常");
  foreach(var item in Boss.List){
   int row=0xa500+16*item.Key,ptr=I(db,row),n=I(db,row+8)*3;
   int found=0;
   for(int rate=25;rate<=item.Max;rate+=5){
    bool match=true;
    for(int j=0;j<n;j++)if(Scale(I(db,ptr+4*j),rate)!=I(actual,ptr+4*j)){match=false;break;}
    if(match){found=rate;break;}
   }
   Check(found!=0,"无法辨认的参数组 "+item.Key+"，停止以保护已有修改。");
   result[item.Key]=found;
  }
  Check(actual.SequenceEqual(Build(db,result)),"发现本工具范围之外的修改，已停止。");
  return result;
 }
 static byte[] Original(Stream f){
  Check(f.Length==Total,"文件大小不符。仅适配 Steam 6998163 的已核对封包。");
  var db=Inflate(Read(f,Start,OriginalSize));
  Check(Hash(new MemoryStream(db))==DbHash,"数据库与适配版本不同");return db;
 }
 static void WriteAt(Stream s,long pos,byte[] data){s.Position=pos;s.Write(data,0,data.Length);}
 // Prove equality outside the single resource by hashing a virtual reconstruction.
 static int[] Identify(Stream f,Stream orig){
  var db=Original(orig);var idx=Read(f,Index,16);int n=I(idx,12);
  Check(n>6 && n<65536,"资源长度无效");
  long pos=n>OriginalSize?Total:Start;
  Check(f.Length==(pos==Total?Total+n:Total) && (uint)I(idx,0)==pos-Payload && I(idx,4)==0 && I(idx,8)==Span,"资源地址不符");
  var result=Decode(db,Inflate(Read(f,pos,n)));
  var prefix=Read(f,0,Start+OriginalSize);
  Buffer.BlockCopy(Read(orig,Index,16),0,prefix,Index,16);
  if(pos==Start)Buffer.BlockCopy(Read(orig,Start,n),0,prefix,Start,n);
  using(var sha=new SHA256Cng()){
   sha.TransformBlock(prefix,0,prefix.Length,null,0);byte[] buf=new byte[1024*1024];
   long left=Total-prefix.Length;
   while(left>0){int k=f.Read(buf,0,(int)Math.Min(left,buf.Length));Check(k>0,"文件截断");sha.TransformBlock(buf,0,k,null,0);left-=k;}
   sha.TransformFinalBlock(buf,0,0);
   Check(BitConverter.ToString(sha.Hash).Replace("-","").ToLowerInvariant()==BaseHash,"检测到其他改动，拒绝覆盖。");
  }
  return result;
 }
 static FileStream Open(string path){
  Check((File.GetAttributes(path)&FileAttributes.ReparsePoint)==0,"请使用实际文件，不能是链接");
  return new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,1024*1024);
 }
}
