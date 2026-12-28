using System;
using System.IO;
using System.Linq;
using System.IO.Compression;
using System.Text;
using System.Security.Cryptography;
// Runs only in a fresh scratch directory. Input archive is read-only.
public static partial class Engine {
 static void Assert(bool ok,string msg){if(!ok)throw new Exception(msg);}
 static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new Exception("expected rejection");}
 static void Fake(string path,Action<byte[]> change,int tag){
   using(var f=new FileStream(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
     var e=new Entry(f);change(e.Db);var p=Pack(e.Db);
     var idx=e.IndexBytes;Put(idx,0,unchecked((int)(f.Length-Payload)));Put(idx,12,p.Length);
     WriteAt(f,f.Length,p);WriteAt(f,Index,idx);
     var marker=Encoding.ASCII.GetBytes("MOD"+tag);
     WriteAt(f,f.Length,marker);WriteAt(f,Payload+50000+tag*10,marker);
   }
 }
 static void Note(string text){Console.WriteLine(DateTime.Now.ToString("HH:mm:ss")+" "+text);}
 static string Sum(string p){using(var f=Open(p))return Hash(f);}
 static void Main(string[] args){
   if(args.Length!=2 || Directory.Exists(args[1]))throw new Exception("Use a NEW scratch directory.");
   Directory.CreateDirectory(args[1]);
   string path=Path.Combine(Path.GetFullPath(args[1]),"databin");
   File.Copy(args[0],path);Assert(Sum(path)==BaseHash,"expected unmodified Steam input");
   var s=State(path);Assert(!s.HasBackup && s.Conflicts==0,"stock");
   int cases=0;
   foreach(var b in Boss.List)for(int rate=25;rate<=b.Max;rate+=5){
      var r=Stock();r[b.Key]=rate;var d=Edit(s,r);
      Assert(Build(s.Source,r).SequenceEqual(d) && Matches(d,b.Key,rate),"reference");cases++;
   }
   Note("roundtrips "+cases);
   var half=Preset(50);var quarter=Stock();quarter[76]=25;
   s=Save(path,s,quarter);Assert(s.Rates[76]==25 && s.Conflicts==0,"Doku");
   Note("Doku 25% installed");
   s=Save(path,s,Stock());Assert(Sum(path)==BaseHash && !s.HasBackup,"exact restore");
   Note("exact restore");
   Fake(path,db=>{db[5000]^=79;Put(db,Ptr(db,53),5000);},1);
   var first=State(path);
   Assert(first.Locked[53] && first.Conflicts==1,"preexisting HP");
   Reject(()=>Save(path,first,half));
   s=Save(path,first,first.Allowed(half));
   Assert(s.Locked[53] && s.Rates[76]==50 && I(s.Source,Ptr(s.Source,53))==5000 && s.Source[5000]==first.Source[5000],"install on mod");
   Note("preinstalled mod + locked Genshin");
   string state=path+Journal;
   File.Move(state,state+".next");
   Assert(State(path).Rates[76]==50,"recover committed");
   CommitRecord(state);
   Fake(path,db=>{db[5500]^=11;for(int i=0;i<3;i++)Put(db,Ptr(db,76)+i*4,2500);},2);
   Reject(()=>Save(path,s,s.Allowed(Preset(200))));
   s=State(path);Assert(s.Locked[76] && s.Locked[53] && s.Conflicts==2,"new HP conflict");
   var foreign=(byte[])s.Source.Clone();
   s=Save(path,s,s.Allowed(Preset(200)));
   Assert(s.Rates[54]==200 && s.Locked[76],"reconfigure");
   Note("later mod + locked Doku + stale UI rejected");
   s=Save(path,s,Stock());
   var want=(byte[])first.Source.Clone();want[5500]^=11;
   for(int i=0;i<3;i++)Put(want,Ptr(want,76)+4*i,2500);
   Assert(s.Source.SequenceEqual(want) && s.Source[5500]==foreign[5500] && s.Conflicts==2 && !s.HasBackup,"selective restore");
   using(var f=Open(path))for(int i=1;i<=2;i++)Assert(Encoding.ASCII.GetString(Read(f,Payload+50000+i*10,4))=="MOD"+i,"marker");
   Note("selective restore + both external markers OK");
   using(var f=new FileStream(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
     var e=new Entry(f);var idx=Read(f,Index+32,16);
     WriteAt(f,Index+32,e.IndexBytes);Reject(()=>new Entry(f));WriteAt(f,Index+32,idx);
     f.SetLength(e.Pos+e.Size-1);Reject(()=>new Entry(f));
   }
   Note("overlap + truncation rejected; PASS");
 }
}
