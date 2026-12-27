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

public class PointSample { public int ms,level; public PointSample(int t,int y){ms=t;level=y;} }
public class Burst {
 public string utc, result="Insufficient evidence";
 public int referenceRpm,durationMs,samples,peakCount,estimatedRpm,nearestMode;
 public double score, gap,intervalAgreement;
 public int maxSampleGapMs,peakPermille,activeOutputs,gameAudioSessions,meterErrors;
 public string build;
 public string Verdict(){
  if(estimatedRpm==0)return result;
  return nearestMode==referenceRpm?"Matches selected reference":"Differs from selected reference";
 }
 public List<int> onsetMs=new List<int>();
 public static Burst Analyze(List<PointSample> a) {
  var b=new Burst{samples=a.Count,utc=Log.Now()};
  if(a.Count==0)return b;
  for(int i=0;i<a.Count;i++){
   b.peakPermille=Math.Max(b.peakPermille,a[i].level);
   if(i>0)b.maxSampleGapMs=Math.Max(b.maxSampleGapMs,a[i].ms-a[i-1].ms);
  }
  b.durationMs=a[a.Count-1].ms;
  if(b.maxSampleGapMs>60){b.result="Sampling interrupted";return b;}
  if(a.Count<120||b.durationMs<1800 || b.durationMs>9000)return b;
  if(b.peakPermille==0){b.result="Silent playback";return b;}
  var x=new double[1+b.durationMs/4];
  int idx=0;
  for(int i=0;i<x.Length;i++){
   int t=i*4;
   while(idx+1<a.Count && a[idx+1].ms<=t)idx++;
   if(t-a[idx].ms>60){ b.result="Sample gap"; return b; }
   x[i]=a[idx].level;
  }
  double[] y=new double[x.Length];
  double total=0;
  for(int i=1;i<x.Length;i++){ y[i]=Math.Max(0,x[i]-x[i-1]);total+=y[i]*y[i]; }
  if(total<1500)return b;
  double threshold=Math.Max(6,Math.Sqrt(total/y.Length)*1.35);
  int last=-100;
  for(int i=1;i<y.Length-1;i++){
   if(y[i]>=threshold && y[i]>=y[i-1] && y[i]>y[i+1] && i*4-last>=34){
    last=i*4;b.onsetMs.Add(last);
   }
  }
  b.peakCount=b.onsetMs.Count;
  if(b.peakCount<15)return b;
  // Fit a pulse-train frequency without forcing a match to a known setting.
  double best=0,next=0;
  var scores=new double[1301];
  for(int rpm=560;rpm<=1300;rpm+=2){
   double re=0,im=0,w=0,k=2*Math.PI*rpm/60000;
   foreach(int t in b.onsetMs){re+=Math.Cos(k*t);im+=Math.Sin(k*t);w++;}
   scores[rpm]=Math.Sqrt(re*re+im*im)/w;
   if(scores[rpm]>best){best=scores[rpm];b.estimatedRpm=rpm;}
  }
  for(int rpm=560;rpm<=1300;rpm+=2)if(Math.Abs(rpm-b.estimatedRpm)>45)next=Math.Max(next,scores[rpm]);
  b.score=Math.Round(best,3);b.gap=Math.Round(best-next,3);
  if(best<0.57 || best-next<0.15 || b.onsetMs[b.peakCount-1]-b.onsetMs[0]<1350){
   b.estimatedRpm=0;b.result="Inconclusive rhythm";return b;
  }
  // A strong spectral peak can be twice the actual cadence. Require direct
  // inter-onset evidence, without looking at the user's selected reference.
  double period=60000.0/b.estimatedRpm;
  int agreeing=0;
  for(int i=1;i<b.peakCount;i++){
   int distance=b.onsetMs[i]-b.onsetMs[i-1];
   if(Math.Abs(distance-period)<=Math.Max(13,period*0.22))agreeing++;
  }
  b.intervalAgreement=Math.Round(agreeing/(double)(b.peakCount-1),3);
  if(b.intervalAgreement<0.6){b.result="Ambiguous beat spacing";b.estimatedRpm=0;return b;}
  foreach(int mode in new[]{700,850,1150}) if(Math.Abs(mode-b.estimatedRpm)<mode*.045)b.nearestMode=mode;
  b.result="Audio estimate only";return b;
 }
}
public class EventRow { public string utc,kind,detail; }
public class Sample { public string utc;public long workingSetMiB=-1; public int threads=-1;public double cpuSeconds=-1; }
public class TrialSummary {
 public int referenceRpm,attempts,estimated,matched,unresolved;
 public double? medianRpm;
 public static TrialSummary For(List<Burst> bursts,int reference){
  var result=new TrialSummary{referenceRpm=reference};
  var rates=new List<int>();
  foreach(var b in bursts){
   if(b.referenceRpm!=reference)continue;
   result.attempts++;
   if(b.estimatedRpm==0){result.unresolved++;continue;}
   rates.Add(b.estimatedRpm);result.estimated++;
   if(b.nearestMode==reference)result.matched++;
  }
  rates.Sort();
  if(rates.Count>0)result.medianRpm=(rates[(rates.Count-1)/2]+rates[rates.Count/2])/2.0;
  return result;
 }
}
public class Log {
 public List<TrialSummary> comparison=new List<TrialSummary>();
 public string app="HDE "+Updates.VersionText,schema="hde.session.2",target="M-105 Stalwart",steamApp="553850",build="Unknown",windows=Environment.OSVersion.Version.ToString();
 public string startedUtc=Now(),exportedUtc,gameFileVersion="Unknown",gameState="Waiting",source,liveStatAccess="Unavailable";
 public string method="Non-invasive process samples. Optional Windows HD2 playback session peak timing. No audio, game memory, user names or file paths. No automatic weapon identification. Onsets are ms after test start, not confirmed shots.";
 public int cores=Environment.ProcessorCount;
 public int[] referenceRpm={700,850,1150};
 public List<EventRow> events=new List<EventRow>();
 public List<Sample> samples=new List<Sample>();
 public List<Burst> bursts=new List<Burst>();
 public static string Now(){return DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture);}
 public void Add(string kind,string detail){events.Add(new EventRow{utc=Now(),kind=kind,detail=detail}); if(events.Count>1500)events.RemoveAt(0);}
 public void SampleGame(Process p) {
  var s=new Sample{utc=Now()};
  try{s.workingSetMiB=p.WorkingSet64/1048576;s.threads=p.Threads.Count;s.cpuSeconds=Math.Round(p.TotalProcessorTime.TotalSeconds,2);}catch{}
  samples.Add(s);if(samples.Count>7200)samples.RemoveAt(0);
 }
 public string Export(string dir){
  if(String.IsNullOrWhiteSpace(dir)||!Directory.Exists(dir))throw new DirectoryNotFoundException();
  comparison.Clear();
  foreach(int reference in referenceRpm)comparison.Add(TrialSummary.For(bursts,reference));
  exportedUtc=Now();
  string name="HDE-Stalwart-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"Z.json";
  string path=Path.Combine(dir,name);
  using(var mem=new MemoryStream()){
   new DataContractJsonSerializer(typeof(Log)).WriteObject(mem,this);
   string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
    using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
     mem.WriteTo(f);f.Flush(true);
    }
    File.Move(tmp,path);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
  return path;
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
