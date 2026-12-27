using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Serialization.Json;
using System.Threading;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

public class EventRow { public string utc,kind,detail; }
public class Sample { public int pid,attempt;public string phase; public string utc;public long workingSetMiB=-1; public int threads=-1;public double cpuSeconds=-1; }
public class LaunchDraft { public int attempt;public List<Edit> edits; }
public class Log {
 public MonitorData monitor=new MonitorData();
 public List<LaunchDraft> launchDrafts=new List<LaunchDraft>();
 public List<Reading> archiveEvents=new List<Reading>();
 public int auditPages,auditFields;
 public List<AuditRow> auditRequests,draftEvidence;
 public List<Reading> readbacks=new List<Reading>();
 public List<Edit> edits=new List<Edit>();
 public string captureSource="None",catalogBuild="25480438";
 public string app="HDE "+Updates.VersionText,schema="hde.session.4",target="HFE and SSEO",steamApp="553850",build="Unknown",windows=Environment.OSVersion.Version.ToString();
 public string startedUtc=Now(),exportedUtc,gameFileVersion="Unknown",gameState="Waiting",source,liveStatAccess="Unavailable";
 public string method="Process samples and separate file-based HFE session evidence. Drafts and config values do not confirm game changes. Captures can come from a different game session.";
 public int cores=Environment.ProcessorCount;
 public List<EventRow> events=new List<EventRow>();
 public List<Sample> samples=new List<Sample>();

 public static string Now(){return DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture);}
 public void Add(string kind,string detail){events.Add(new EventRow{utc=Now(),kind=kind,detail=detail}); if(events.Count>1500)events.RemoveAt(0);}
 public void SampleGame(Process p) {
  var s=new Sample{utc=Now(),pid=p.Id,attempt=monitor.attempt,phase=monitor.phase};
  try{s.workingSetMiB=p.WorkingSet64/1048576;s.threads=p.Threads.Count;s.cpuSeconds=Math.Round(p.TotalProcessorTime.TotalSeconds,2);}catch{}
  samples.Add(s);if(samples.Count>7200)samples.RemoveAt(0);
 }
 public string Export(string dir){
  if(String.IsNullOrWhiteSpace(dir)||!Directory.Exists(dir))throw new DirectoryNotFoundException();
  exportedUtc=Now();
  string name="HDE-Research-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"Z.json";
  string path=Path.Combine(dir,name);
  Write(path,false);return path;
 }
 public void Write(string path,bool replace){
  exportedUtc=Now();
  using(var mem=new MemoryStream()){
   new DataContractJsonSerializer(typeof(Log),new DataContractJsonSerializerSettings{MaxItemsInObjectGraph=10000000}).WriteObject(mem,this);
   string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
    using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
     mem.WriteTo(f);f.Flush(true);
    }
    if(replace&&File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
 }
 public static string Field(string text,string field) {
  var m=Regex.Match(text,"\""+field+"\"\\s+\"([^\"]+)\"",RegexOptions.IgnoreCase);
  return m.Success?m.Groups[1].Value:"";
 }
 public void CheckInstall(){
  try {
   string root=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
   if(String.IsNullOrEmpty(root))return;
   var libs=new List<string>{root};
   string vdf=Path.Combine(root,@"steamapps\libraryfolders.vdf");
   if(File.Exists(vdf))foreach(string line in File.ReadLines(vdf)){
    string folder=Field(line,"path").Replace(@"\\",@"\");
    if(Regex.IsMatch(folder,@"^[a-zA-Z]:[\\/]"))libs.Add(folder);
   }
   foreach(string lib in libs){
    string file=Path.Combine(lib,@"steamapps\appmanifest_553850.acf");
    if(!File.Exists(file))continue;
    string data=File.ReadAllText(file),id=Field(data,"buildid"),folder=Field(data,"installdir");
    if(!Regex.IsMatch(id,@"^\d{1,16}$"))continue;
    build=id;
    if(Regex.IsMatch(folder,@"^[A-Za-z0-9 _-]+$")){
     string exe=Path.Combine(lib,@"steamapps\common",folder,@"bin\helldivers2.exe");
     if(File.Exists(exe)){
      var info=FileVersionInfo.GetVersionInfo(exe);
      gameFileVersion=String.Format("{0}.{1}.{2}.{3}",info.FileMajorPart,info.FileMinorPart,info.FileBuildPart,info.FilePrivatePart);
     }
    }
    return;
   }
  }catch{Add("install","Steam build information unavailable");}
 }
}
