using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Win32;
using System.Collections.Generic;
using System.Text.RegularExpressions;
partial class Manager {
 public static string Detect(){
   var roots=new List<string>();
   string dir=Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
   if(File.Exists(Path.Combine(dir,Engine.Game+".exe")))return Path.Combine(dir,"databin","databin");
   try{
    var steam=(string)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null);
    if(!string.IsNullOrEmpty(steam)){
     roots.Add(steam);
     var lib=Path.Combine(steam,"steamapps","libraryfolders.vdf");
     if(File.Exists(lib))foreach(Match m in Regex.Matches(File.ReadAllText(lib),"\"path\"\\s+\"([^\"]+)\""))roots.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
    }
   }catch(Exception){}
   foreach(var disk in DriveInfo.GetDrives())if(disk.DriveType==DriveType.Fixed)roots.Add(Path.Combine(disk.Name,"SteamLibrary"));
   foreach(var root in roots.Distinct()){
    var folder=Path.Combine(root,"steamapps","common","[NINJA GAIDEN Master Collection] "+Engine.Game);
    var f=Path.Combine(folder,"databin","databin");
    if(File.Exists(f)&&File.Exists(Path.Combine(folder,Engine.Game+".exe")))return f;
   }
   return null;
 }
}
