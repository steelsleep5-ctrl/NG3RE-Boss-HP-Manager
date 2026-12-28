using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Collections.Generic;

public static partial class Engine {
 public const string Journal=".ng3re-hp11.state";
 const int Entries=12422;
 static string Digest(byte[] b){return Hash(new MemoryStream(b,false));}
 static byte[] Bytes(string s){return Encoding.UTF8.GetBytes(s);}
 static long Offset(byte[] b,int i){return BitConverter.ToInt64(b,i);}
 static int Ptr(byte[] db,int k){return I(db,0xa500+16*k);}
 static void Idle(){Check(!Process.GetProcessesByName(Game).Any(),"请完全退出游戏后再操作。");}
 public static int[] Values(byte[] unused,int key){return Ref[key].Where(x=>x>0).Distinct().ToArray();}
 static bool Matches(byte[] db,int k,int rate){
   int ptr=Ptr(db,k);
   for(int i=0;i<Ref[k].Length;i++)
    if(Ref[k][i]!=0 && I(db,ptr+4*i)!=Scale(Ref[k][i],rate))return false;
   return true;
 }
 static void Layout(byte[] db){
   Check(db.Length==Span && Offset(db,0)==0xf140 && Offset(db,8)==0xf150 &&
     Digest(db.Skip(0xa500).Take(85*16).ToArray())==LayoutHash,
     "角色表布局与 Steam 6998163 不符，已停止。");
   foreach(var b in Boss.List){
    int k=b.Key, p=Ptr(db,k);
    Check(p>=0x9dd0 && p+Ref[k].Length*4<=0xa500 && Offset(db,0xa508+k*16)*3==Ref[k].Length,"血量表越界。");
   }
 }
 sealed class Entry {
   public byte[] Db,IndexBytes;
   public long Pos;public int Size;
   public Entry(Stream f){
    Check(f.Length>=Payload+16,"封包不完整。");
    var h=Read(f,0,Payload);
    Check(I(h,0)==1 && I(h,16)==32 && I(h,20)==Payload-32 && I(h,32)==Entries && I(h,40)==Entries,
       "不支持此封包目录结构。需要 Steam 6998163 兼容布局。");
    IndexBytes=h.Skip(Index).Take(16).ToArray();
    long off=Offset(h,Index);Size=I(h,Index+12);
    Check(off>=0 && off<=f.Length-Payload && I(h,Index+8)==Span && Size>=8 && Size<=65536,
       "角色资源的位置、格式或长度不受支持。");
    Pos=Payload+off;
    for(int i=0;i<Entries;i++){
      int loc=0x24680+32*i;
      Check(I(h,48+4*i)==loc-32,"封包目录位置不受支持。");
      long addr=Offset(h,loc);int n=I(h,loc+12);
      Check(n>=0 && (n==0 || (addr>=0 && addr<=f.Length-Payload-n)),"资源目录越界 #"+i);
      if(i!=2 && n>0)Check(addr+n<=off || off+Size<=addr,"角色资源与其他资源重叠 #"+i);
    }
    Db=Inflate(Read(f,Pos,Size));Layout(Db);
   }
 }
 public sealed class Snapshot {
   public int[] Rates=Stock(); public bool[] Locked=new bool[85];
   public byte[] Source; public string Basis,Last,Token;public bool Clean,Legacy,OldIgnored;
   public int Conflicts {get{return Locked.Count(x=>x);}}
   public bool HasBackup {get{return Rates.Any(x=>x!=100);}}
   public int[] Allowed(int[] rr){
     var v=(int[])rr.Clone();
     foreach(var b in Boss.List)if(Locked[b.Key])v[b.Key]=100;
     return v;
   }
 }
 static bool Hex(string s){return s.Length==64 && s.All(c=>"abcdef0123456789".Contains(c));}
 static string Bak(string path,Snapshot s){
   return s.Legacy?path+Backup:path+".ng3re-hp11."+s.Basis.Substring(0,16)+".bak";
 }
 // A staged record and two DB digests make interrupted two-file commits unambiguous.
 static string Record(Snapshot s,string before,string after){
   string line=String.Join("|","HP11",s.Basis,s.Last,s.Clean?"1":"0",s.Legacy?"1":"0",
       String.Join(",",s.Rates),before,after);
   return line+"|"+Digest(Bytes(line));
 }
 static Snapshot Parse(string file,out string before,out string after){
   string line;
   using(var f=Open(file)){Check(f.Length<4096,"记录文件过大。");line=Encoding.UTF8.GetString(Read(f,0,(int)f.Length));}
   string[] v=line.Split('|');
   Check(v.Length==9 && v[0]=="HP11" && Hex(v[1]) && Hex(v[2]) && Hex(v[6]) && Hex(v[7]) &&
      Digest(Bytes(String.Join("|",v.Take(8))))==v[8],"倍率记录损坏，请保留封包、记录及备份。");
   var r=v[5].Split(',').Select(x=>int.Parse(x)).ToArray();
   Check(r.Length==85 && r.Select((x,i)=>x==100 || Boss.List.Any(b=>b.Key==i && x>=25 && x<=b.Max && x%5==0)).All(x=>x),"倍率记录无效。");
   before=v[6];after=v[7];
   return new Snapshot{Rates=r,Basis=v[1],Last=v[2],Clean=v[3]=="1",Legacy=v[4]=="1",Token=v[8]};
 }
 static Snapshot Inspect(string path,FileStream f,Entry e){
   string state=path+Journal,temp=state+".next",dbHash=Digest(e.Db),prev,next;
   Snapshot s=null;
   if(File.Exists(temp)){
     var pending=Parse(temp,out prev,out next);
     Check(dbHash==prev || dbHash==next,"上次操作中断且角色表已改变。请保留 .state、.next 及备份，暂勿继续。");
     if(dbHash==next)s=pending;
   }
   if(s==null && File.Exists(state))s=Parse(state,out prev,out next);
   if(s==null){
    s=new Snapshot();
    if(File.Exists(path+Backup)){
      s.OldIgnored=true;
      try{
       using(var orig=Open(path+Backup)){
        if(orig.Length==Total && Hash(orig)==BaseHash){
         var rates=Identify(f,orig);
         if(rates.Any(x=>x!=100)){
           s.Rates=rates;s.Basis=BaseHash;s.Last=Hash(f);s.Clean=true;s.Legacy=true;s.OldIgnored=false;
         }
        }
       }
      }catch(InvalidDataException){}catch(IOException){}catch(UnauthorizedAccessException){}
    }
   }
   s.Source=e.Db;
   foreach(var b in Boss.List){
     int k=b.Key;
     if(!Matches(e.Db,k,s.Rates[k])){
       s.Locked[k]=!Matches(e.Db,k,100);
       s.Rates[k]=100;
     }
   }
   if(s.HasBackup)Check(File.Exists(Bak(path,s)),"找不到本次安装的备份，请放回 "+Path.GetFileName(Bak(path,s)));
   return s;
 }
 public static Snapshot State(string path){
   using(var f=Open(path))return Inspect(path,f,new Entry(f));
 }
 internal static byte[] Edit(Snapshot s,int[] r){
   Check(r.Length==85,"倍率数量不正确。");
   var result=(byte[])s.Source.Clone();
   for(int k=0;k<r.Length;k++)if(r[k]!=100)Check(Boss.List.Any(b=>b.Key==k && r[k]>=25 && r[k]<=b.Max && r[k]%5==0),"无效倍率 #"+k);
   foreach(var b in Boss.List){
      int k=b.Key;
      if(s.Rates[k]==r[k])continue;
      Check(!s.Locked[k] && Matches(s.Source,k,s.Rates[k]),"血量冲突："+b.Zh);
      int ptr=Ptr(s.Source,k);
      for(int j=0;j<Ref[k].Length;j++)if(Ref[k][j]!=0){
        int value=Scale(Ref[k][j],r[k]);
        Check(value>=0 && value<=65535,"生命参数超出范围。");
        Put(result,ptr+4*j,value);
      }
   }
   return result;
 }
 static void WriteResource(FileStream f,Entry entry,byte[] target){
   byte[] packed=Pack(target);
   long pos=packed.Length<=entry.Size?entry.Pos:f.Length;
   Check(pos-Payload<=uint.MaxValue,"封包过大，无法安全追加。");
   var index=(byte[])entry.IndexBytes.Clone();
   Put(index,0,unchecked((int)(pos-Payload)));Put(index,12,packed.Length);
   WriteAt(f,pos,packed);WriteAt(f,Index,index);
 }
 // Compare all bytes outside the compressed payload and its index against the input.
 static void Same(Stream a,Stream b,long from,long to){
   if(to<=from)return;
   a.Position=b.Position=from;
   using(var left=new SHA256Cng())using(var right=new SHA256Cng()){
    byte[] buf=new byte[1024*1024];
    foreach(var h in new[]{left,right}){
      Stream f=h==left?a:b;
      long n=to-from;
      while(n>0){int got=f.Read(buf,0,(int)Math.Min(n,buf.Length));Check(got>0,"文件截断");h.TransformBlock(buf,0,got,buf,0);n-=got;}
      h.TransformFinalBlock(buf,0,0);
    }
    Check(left.Hash.SequenceEqual(right.Hash),"检测到目标以外的字节变化。");
   }
 }
 static void VerifyCopy(Stream a,Stream b,Entry now){
   Check(b.Length==(now.Pos==a.Length?a.Length+now.Size:a.Length),"写入长度异常。");
   Same(a,b,0,Index);Same(a,b,Index+16,now.Pos);Same(a,b,now.Pos+now.Size,a.Length);
 }
 static void CommitRecord(string state){
   if(File.Exists(state))File.Replace(state+".next",state,null);
   else File.Move(state+".next",state);
 }
 public static Snapshot Save(string path,Snapshot expected,int[] requested){
   using(var gate=new Mutex(false,@"Local\NG3RE_WildTea_HP11")){
     bool entered=false;
     try{
       try{entered=gate.WaitOne(0);}catch(AbandonedMutexException){entered=true;}
       Check(entered,"另一管理器正在写入。");return SaveCore(path,expected,(int[])requested.Clone());
     }finally{if(entered)gate.ReleaseMutex();}
   }
 }
 static Snapshot SaveCore(string path,Snapshot expected,int[] r){
   Idle();
   string id=Guid.NewGuid().ToString("N"),tmp=path+".hp11-"+id,state=path+Journal,stage=tmp+".record";
   string backup=null;
   long oldLength;DateTime stamp;
   try{
    using(var input=Open(path)){
     var entry=new Entry(input);var s=Inspect(path,input,entry);
     Check(s.Token==expected.Token && s.Source.SequenceEqual(expected.Source) && s.Rates.SequenceEqual(expected.Rates) &&
       s.Locked.SequenceEqual(expected.Locked),"读取后血量或角色表已变化。请重新校验。");
     var target=Edit(s,r);Check(!target.SequenceEqual(s.Source),"没有可应用的变更。");
     bool restore=r.All(x=>x==100);
     oldLength=input.Length;stamp=File.GetLastWriteTimeUtc(path);
     var currentHash=Hash(input);
     if(!s.HasBackup){
       s.Basis=currentHash;s.Legacy=false;s.Clean=true;
       var name=Bak(path,s);
       if(File.Exists(name)){using(var b=Open(name))Check(Hash(b)==s.Basis,"同名备份内容不匹配。");}
       else backup=name;
     }else{
       s.Clean=s.Clean && currentHash==s.Last;
       using(var b=Open(Bak(path,s)))Check(Hash(b)==s.Basis,"备份内容不匹配，请保留现有文件。");
     }
     using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,1024*1024)){
       if(restore && s.Clean){
         // Only byte-identical manager output may be reverted to the full baseline.
         using(var b=Open(Bak(path,s)))b.CopyTo(output,1024*1024);
         output.Flush(true);s.Last=Hash(output);
         Check(s.Last==s.Basis && new Entry(output).Db.SequenceEqual(target),"备份与预期还原结果不同。");
       }else{
         input.Position=0;input.CopyTo(output,1024*1024);
         WriteResource(output,entry,target);output.Flush(true);
         var now=new Entry(output);Check(now.Db.SequenceEqual(target),"角色表回读失败。");
         VerifyCopy(input,output,now);s.Last=Hash(output);
       }
     }
     s.Rates=r;
     var bytes=Bytes(Record(s,Digest(entry.Db),Digest(target)));
     using(var writer=new FileStream(stage,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
       writer.Write(bytes,0,bytes.Length);writer.Flush(true);
     }
     if(File.Exists(state+".next")){
       string a,b;Parse(state+".next",out a,out b);
       if(Digest(entry.Db)==b)CommitRecord(state);
       else {Check(Digest(entry.Db)==a,"待处理记录不一致。");File.Delete(state+".next");}
     }
     File.Move(stage,state+".next");
    }
    Idle();
    Check(File.GetLastWriteTimeUtc(path)==stamp && new FileInfo(path).Length==oldLength,"封包已变化，请重新校验。");
    Check(backup==null || !File.Exists(backup),"备份路径已存在。");
    File.Replace(tmp,path,backup);
    CommitRecord(state);
    return State(path);
   }finally{
     if(File.Exists(tmp))File.Delete(tmp);
     if(File.Exists(stage))File.Delete(stage);
   }
 }
}

