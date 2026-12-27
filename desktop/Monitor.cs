using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;

public class Incident {
 public string utc,phase,kind,detail,exitCode;
 public int pid,attempt;
 public Reading recentHfe;
 public double? secondsSinceHfeReceived;
}
public class Trace {
 public string utc,kind,phase,field;
 public int pid,attempt;
 public double? draft;
 public Reading hfe;
}
public class FollowUp {
 public int pid,attempt,seq,watch;
 public string field,phase,receivedUtc,action,readback="not observed",outcome="monitoring";
 public double? requested,observed;
 public bool? accepted;
 public double secondsObserved;
}
public class MonitorData {
 public List<FollowUp> followUps=new List<FollowUp>();
 public void UpdateChecks(bool ended,bool unresponsive){
  DateTime now=DateTime.UtcNow;
  for(int j=followUps.Count-1;j>=0;j--){
   var f=followUps[j];
   if(f.pid!=pid||f.attempt!=attempt)break;
   if(f.outcome!="monitoring")continue;
   f.secondsObserved=Math.Round(Math.Max(0,(now-DateTime.Parse(f.receivedUtc,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind)).TotalSeconds),3);
   if(ended)f.outcome="process ended";
   else if(unresponsive)f.outcome="window unresponsive";
   else if(f.secondsObserved>=30)f.outcome="process present after 30 s";
  }
 }
 public List<Trace> changes=new List<Trace>();
 public List<Incident> incidents=new List<Incident>();
 public int watch,attempt,pid,discardedChanges,discardedIncidents;
 public string phase="before launch";
 public string note="HFE times are receipt times for new watched events. Relative event times are kept separately. A time association cannot establish cause. Exit codes alone do not establish a forced close or crash.";
 public string windowsLog="pending",processTrace="pending";
 public string lastSignal="Waiting for HD2";
 public static string Scene(int code){
  string[] names={"unknown","splash","title","ship","mission","loading ship","loading mission"};
  return code>=0&&code<names.Length?names[code]:"unknown";
 }
 public void Change(string kind,string id,double? value,Reading r=null){
  changes.Add(new Trace{utc=Log.Now(),phase=phase,kind=kind,field=id,draft=value,hfe=r,pid=pid,attempt=attempt});
  if(changes.Count>16384){changes.RemoveAt(0);discardedChanges++;}
 }
 public Incident Mark(string kind,string detail,int process=0,string code=null,DateTime? time=null){
  DateTime when=time??DateTime.UtcNow;
  var i=new Incident{kind=kind,phase=phase,utc=when.ToString("o",CultureInfo.InvariantCulture),pid=process==0?pid:process,exitCode=code,detail=detail,attempt=attempt};
  if(i.pid!=0){
   var t=changes.LastOrDefault(x=>x.attempt==attempt&&x.pid==i.pid&&x.hfe!=null&&
    (x.kind=="tuner_apply"||x.kind=="tuner_reset"||x.kind=="tuner_readback"||x.kind=="reset_readback"||x.kind=="setting")&&
    String.CompareOrdinal(x.utc,i.utc)<=0);
   if(t!=null){
    double delta=(when-DateTime.Parse(t.utc,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind)).TotalSeconds;
    if(delta>=0&&delta<=120){i.recentHfe=t.hfe;i.secondsSinceHfeReceived=Math.Round(delta,3);}
   }
  }
  incidents.Add(i);if(incidents.Count>1024){incidents.RemoveAt(0);discardedIncidents++;}
  lastSignal=kind.Replace('_',' ')+"   /   "+phase+(code==null?"":"   /   "+code);
  return i;
 }
 public Incident SignalEvent(Signal s){
  var previous=incidents.LastOrDefault(x=>s.pid!=0&&x.pid==s.pid&&x.kind=="process_detected");
  var result=Mark(s.kind,s.detail,s.pid,s.code,s.time);
  if(s.pid==0||s.detail.StartsWith("steam.exe")||previous==null||previous.attempt!=attempt||pid!=0&&s.pid!=pid){
   result.pid=s.pid;result.recentHfe=null;result.secondsSinceHfeReceived=null;
   if(previous!=null&&previous.attempt!=attempt){
    result.attempt=previous.attempt;result.phase="prior process / delayed evidence";
   }else if(s.pid==0||s.detail.StartsWith("steam.exe")||pid!=0)result.phase="unlinked process";
  }
  return result;
 }
 public void Request(){attempt++;pid=0;phase="before process";Mark("launch_requested","Steam");}
 public void Start(int id){pid=id;phase="startup";Mark("process_detected","HD2");}
 public void End(string code){
  UpdateChecks(true,false);
  Mark(code==null?"process_disappeared":code=="0x00000000"?"zero_exit":"nonzero_exit","Cause unknown",pid,code);
  pid=0;
 }
 public void Receive(Reading e){
  if(e.kind=="game_state"&&e.scene_code.HasValue&&pid!=0){phase="HFE "+Scene(e.scene_code.Value);Mark("scene_reported","Watched file, process association unverified");}
  Change(e.kind,e.id,null,e);
  if(pid==0||String.IsNullOrEmpty(e.id))return;
  if(e.kind=="tuner_apply"||e.kind=="tuner_reset"||e.kind=="setting"){
   followUps.Add(new FollowUp{watch=watch,pid=pid,attempt=attempt,seq=e.seq,phase=phase,field=e.id,action=e.kind,requested=e.requested_value,accepted=e.accepted,receivedUtc=Log.Now()});
   // HFE may read the SDK result inside apply(), before console.cpp logs the outcome.
   if(changes.Count>1){
    var previous=changes[changes.Count-2];var r=previous.hfe;
    var current=followUps.Last();
    if(previous.pid==pid&&previous.attempt==attempt&&r!=null&&r.seq+1==e.seq&&r.id==e.id&&
       ((e.kind=="tuner_apply"&&r.kind=="tuner_readback"&&r.requested_value==e.requested_value)||(e.kind=="tuner_reset"&&r.kind=="reset_readback"))){
     current.readback=r.status??"reported";current.observed=r.observed_value;
    }
   }
   if(followUps.Count>4096)followUps.RemoveAt(0);
  }else if(e.kind=="tuner_readback"||e.kind=="reset_readback"||e.kind=="setting_readback"){
   string action=e.kind=="tuner_readback"?"tuner_apply":e.kind=="reset_readback"?"tuner_reset":"setting";
   var f=followUps.LastOrDefault(x=>x.watch==watch&&x.field==e.id&&x.pid==pid&&x.attempt==attempt&&x.action==action);
   if(f!=null&&f.readback=="not observed"&&f.seq<e.seq&&(!f.requested.HasValue||!e.requested_value.HasValue||f.requested==e.requested_value)){
    f.readback=e.status??"reported";f.observed=e.observed_value;
   }
  }
 }
}
public class WatchCursor {
 int high=-1;
 public static bool Relevant(Reading r){
  return r!=null&&r.kind!=null&&(r.kind.StartsWith("tuner_",StringComparison.Ordinal)||r.kind.StartsWith("setting",StringComparison.Ordinal)||r.kind=="configuration_readback"||r.kind=="pre_edit_readback"||r.kind=="reset_readback"||r.kind=="game_state"||r.kind=="spawn_guard"||r.kind=="restore");
 }
 public void Feed(Capture c,MonitorData data){
  int max=c.events.Where(e=>e!=null).Select(e=>e.seq).DefaultIfEmpty(0).Max();
  if(high<0||max<high){high=max;data.watch++;data.Change("watch_baseline",null,null);data.Mark("watch_baseline","Historical events excluded through seq "+max);return;}
  foreach(var e in c.events.Where(Relevant).Where(x=>x.seq>high).OrderBy(x=>x.seq))data.Receive(e);
  high=max;
 }
}
public class Signal {
 public DateTime time;
 public int pid;
 public string kind,detail,code;
}
public class WindowsSignals {
 readonly Queue<Signal> pending=new Queue<Signal>();
 readonly DateTime since=DateTime.UtcNow;
 public volatile string traceStatus="pending",logStatus="pending";
 public volatile bool closed;
 void Push(Signal s){lock(pending){if(pending.Count<1024)pending.Enqueue(s);}}
 public Signal[] Drain(){lock(pending){var a=pending.ToArray();pending.Clear();return a;}}
 public void Start(){
  var thread=new Thread(TraceStops){IsBackground=true};thread.Start();
  var logs=new Thread(WatchErrors){IsBackground=true};logs.Start();
 }
 // Load the optional Windows WMI provider only on platforms where it exists.
 void TraceStops(){
  try{
   var type=Type.GetType("System.Management.ManagementEventWatcher, System.Management, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a",true);
   using(var watcher=(IDisposable)Activator.CreateInstance(type,new object[]{"SELECT * FROM Win32_ProcessStopTrace WHERE ProcessName='helldivers2.exe'"})){
    var wait=type.GetMethod("WaitForNextEvent",Type.EmptyTypes);
    while(!closed){
     traceStatus="listening";
     using(var ev=(IDisposable)wait.Invoke(watcher,null)){
      var item=ev.GetType().GetProperty("Item",new Type[]{typeof(string)});
      Func<string,object> get=k=>item.GetValue(ev,new object[]{k});
      var status=get("ExitStatus");
      Push(new Signal{kind="windows_process_stop",time=DateTime.FromFileTimeUtc(Convert.ToInt64(get("TIME_CREATED"))),pid=Convert.ToInt32(get("ProcessID")),code=status==null?null:"0x"+Convert.ToUInt32(status).ToString("X8"),detail="WMI stop trace. Cause unknown."});
     }
    }
   }
  }catch(Exception e){traceStatus="unavailable / "+e.GetBaseException().GetType().Name;}
 }
 public static Signal Parse(int id,string source,string[] a,DateTime time){
  bool hang=id==1002&&source=="Application Hang";
  if(!(hang||id==1000&&source=="Application Error")||a==null||a.Length==0)return null;
  string exe=Path.GetFileName(a[0]??"").ToLowerInvariant();
  if(exe!="helldivers2.exe"&&exe!="steam.exe")return null;
  int pid=0;int index=hang?2:8;
  if(a.Length>index&&!String.IsNullOrEmpty(a[index])){
   var raw=a[index];bool hex=raw.StartsWith("0x",StringComparison.OrdinalIgnoreCase);
   int.TryParse(hex?raw.Substring(2):raw,hex?NumberStyles.HexNumber:NumberStyles.Integer,CultureInfo.InvariantCulture,out pid);
  }
  string detail=exe+" / "+id;
  if(!hang&&a.Length>6){
   string mod=Path.GetFileName(a[3]??"");
   if(System.Text.RegularExpressions.Regex.IsMatch(mod,@"^[\w. -]{1,100}$"))detail+=" / "+mod;
   if(System.Text.RegularExpressions.Regex.IsMatch(a[6]??"",@"^(0x)?[a-fA-F0-9]{1,8}$"))detail+=" / "+a[6];
  }
  return new Signal{kind=hang?"windows_hang":"windows_application_error",detail=detail,time=time,pid=pid};
 }
 void WatchErrors(){
  int last=-1;
  while(!closed){
   try{
    using(var log=new EventLog("Application")){
     var entries=log.Entries;int n=entries.Count;
     int latest=n==0?-1:entries[n-1].Index;
     if(latest<last)last=-1;
     for(int i=n-1;i>=0&&i>=n-1024;i--){
      var entry=entries[i];if(entry.Index<=last||entry.TimeGenerated.ToUniversalTime()<since.AddSeconds(-1))break;
      int id=(int)(entry.InstanceId&65535);
      if(id!=1000&&id!=1002)continue;
      var s=Parse(id,entry.Source,entry.ReplacementStrings,entry.TimeGenerated.ToUniversalTime());if(s!=null)Push(s);
     }
     last=latest;logStatus="listening";
    }
   }catch(Exception e){logStatus="unavailable / "+e.GetType().Name;}
   Thread.Sleep(2000);
  }
 }
}
