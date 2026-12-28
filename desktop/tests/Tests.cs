using System;
using System.IO;
using System.Linq;
using System.Text;
class Tests{
 static void Check(bool b,string name){if(!b)throw new Exception(name);}
 static MemoryStream From(string text){return new MemoryStream(Encoding.UTF8.GetBytes(text));}
 static void CheckUpdater(Catalog db){
  var dir=Path.Combine(Path.GetTempPath(),"HDE test "+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  try{
   var path=Path.Combine(dir,"HDE portable.exe");var stage=path+".new";var backup=path+".previous";
   var bytes=File.ReadAllBytes("HDE.exe");var hash=Updates.Hash(bytes);
   Check(System.Diagnostics.FileVersionInfo.GetVersionInfo("HDE.exe").ProductVersion==Updates.VersionText,"version");
   File.WriteAllText(path,"old");File.WriteAllBytes(stage,bytes);
   try{Updates.Swap(path,stage,backup,new string('0',64));throw new Exception("bad package accepted");}catch(InvalidDataException){}
   Check(File.ReadAllText(path)=="old"&&!File.Exists(backup),"bad hash did not replace");
   Updates.Swap(path,stage,backup,hash);
   Check(File.ReadAllText(backup)=="old"&&Updates.Hash(File.ReadAllBytes(path))==hash,"swap and backup");
   File.Replace(backup,path,null);
   Check(File.ReadAllText(path)=="old","rollback");
   var state=new RestartState{session=new Log(),dirty=true,query="Stalwart",input="123.5",category="Draft",next=Updates.VersionText};
   db.Import(From("0123456789ABCDEF health 21.5"),true);
   state.session.edits=db.Edits();
   foreach(var key in db.draft.Keys)state.fields.Add(db.rows[key]);
   string session=Path.Combine(dir,"state.json");state.Save(session);
   var loaded=RestartState.Load(session);var restored=new Catalog();loaded.Restore(restored);
   Check(loaded.dirty&&loaded.query=="Stalwart"&&loaded.input=="123.5"&&restored.draft.Count==db.draft.Count&&db.draft.All(x=>restored.draft[x.Key]==x.Value),"restart state");
   Console.WriteLine("Verified checksum rejection, swap, backup, rollback and restart with "+restored.draft.Count+" fields");
  }finally{Directory.Delete(dir,true);}
 }
 static void Main(string[] args){
  var mlog=new Log();
  var monitor=mlog.monitor;
  monitor.Request();
  Check(monitor.phase=="before process","launch");
  var early=monitor.SignalEvent(new Signal{pid=311,kind="windows_process_stop",code="0x00000001",detail="WMI",time=DateTime.UtcNow});
  Check(early.pid==311&&early.recentHfe==null,"early process stop");
  monitor.Start(27);
  var cursor=new WatchCursor();
  var snap=new Capture{events=new[]{new Reading{seq=2,kind="tuner_apply",requested_value=121}}};
  cursor.Feed(snap,monitor);
  Check(monitor.changes.Count==1,"historical edits excluded");
  snap.events=new[]{new Reading{seq=3,kind="game_state",scene_code=4},new Reading{seq=4,kind="tuner_apply",requested_value=400,id="capacity",accepted=true}};
  cursor.Feed(snap,monitor);cursor.Feed(snap,monitor);
  Check(monitor.phase=="HFE mission"&&monitor.changes.Count==3,"phase and dedup");
  monitor.Change("draft_staged","capacity",250);
  monitor.End("0xC0000005");
  Check(monitor.incidents.Last().recentHfe.requested_value==400&&monitor.incidents.Last().kind=="nonzero_exit","exit evidence");
  var fault=WindowsSignals.Parse(1000,"Application Error",new[]{"helldivers2.exe","","",@"C:\bin\game.dll","","","c0000005","","0x1B"},DateTime.UtcNow);
  Check(fault.pid==27&&fault.kind=="windows_application_error"&&!fault.detail.Contains("bin"),"fault filter");
  Check(WindowsSignals.Parse(1000,"Application Error",new[]{"other.exe"},DateTime.UtcNow)==null,"ignore unrelated apps");
  Check(WindowsSignals.Parse(1002,"Application Hang",new[]{"helldivers2.exe"},DateTime.UtcNow).kind=="windows_hang","hang");
  Check(monitor.followUps.Single().outcome=="process ended"&&monitor.followUps.Single().readback=="not observed","exit without readback");
  monitor.Request();monitor.Start(28);
  var late=monitor.SignalEvent(fault);
  Check(late.attempt==1&&late.recentHfe==null,"late evidence");
  monitor.End(null);Check(monitor.incidents.Last().kind=="process_disappeared"&&monitor.incidents.Last().recentHfe==null,"unknown exit");
  monitor.Request();monitor.Start(29);
  monitor.Receive(new Reading{seq=12,kind="tuner_apply",id="damage",requested_value=50});
  monitor.Receive(new Reading{seq=13,kind="tuner_readback",id="damage",requested_value=50,observed_value=40,status="mismatch"});
  monitor.followUps.Last().receivedUtc=DateTime.UtcNow.AddSeconds(-31).ToString("o");
  monitor.UpdateChecks(false,false);
  Check(monitor.followUps.Last().readback=="mismatch"&&monitor.followUps.Last().observed==40&&monitor.followUps.Last().outcome=="process present after 30 s","follow-up");
  monitor.Receive(new Reading{seq=14,kind="tuner_readback",id="mag",requested_value=400,observed_value=400,status="matched"});
  monitor.Receive(new Reading{seq=15,kind="tuner_apply",id="mag",requested_value=400,accepted=true});
  Check(monitor.followUps.Last().observed==400,"HFE readback before apply");
  var recover=Path.GetTempFileName();
  mlog.Write(recover,true);mlog.Write(recover,true);
  using(var file=File.OpenRead(recover))Check(Catalog.Read<Log>(file).monitor.incidents.Count==monitor.incidents.Count,"incident recovery");
  File.Delete(recover);
  Console.WriteLine("Launch / edits / crash / hang / retry / recovery passed");
  var db=new Catalog();
  string prefix="F8|weapons|M-105 Stalwart|",cap=prefix+"weapon.capacity";
  Console.WriteLine(db.rows.Count+" fields "+db.sh.Count+" links");
  Check(db.sh["A6A735ACCB4A327F capacity"]==cap,"carried");
  Check(!db.sh.ContainsKey("B43235DBD493750C capacity"),"mounted");
  Check(!Catalog.Valid(db.rows[cap],2048)&&!Catalog.Valid(db.rows[cap],-1)&&!Catalog.Valid(db.rows[cap],3.1),"range");
  Console.WriteLine(db.Import(From("name alpha\nA6A735ACCB4A327F capacity 400 # comment\nA6A735ACCB4A327F one_handed 1\nA6A735ACCB4A327F capacity NaN\n"),true));
  Check(db.draft.Count==2&&db.draft[cap]==400,"import");
  foreach(bool txt in new[]{true,false}){
   var m=new MemoryStream();Check(db.Save(m,txt)==2,"save");m.Position=0;db.draft.Clear();db.Import(m,txt);
   Check(db.draft[cap]==400&&db.draft.Count==2,"reload");
  }
  db.Import(From("0123456789ABCDEF health 21.5"),true);
  Check(db.draft.Count==3,"SHODAN only");
  var partial=new MemoryStream();Check(db.Save(partial,false)==2,"no false HFE conversion");
  db.draft.Remove("SSEO|0123456789ABCDEF|health");
  var c=Catalog.Read<Capture>(From("{\"schema\":\"hfe.session.events.v2\",\"events\":[{\"seq\":1,\"kind\":\"tuner_readback\",\"id\":\"test\",\"requested_value\":400,\"observed_value\":250,\"status\":\"mismatch\"}]}"));
  db.Observe(c,"test");Check(db.last["test"].observed_value==250,"actual");
  try{db.Observe(new Capture(),"bad");throw new Exception("invalid accepted");}catch(InvalidDataException){}
  Check(db.last.Count==1,"keep prior");
  var audit=new Audit();string tmp=Path.GetTempFileName();
  File.WriteAllText(tmp,"{\"schema\":\"hfe.research.audit.v2\",\"rows\":[{\"id\":\"a\",\"observed_value\":7}]}");
  Check(!audit.Tail(tmp),"partial line");
  File.AppendAllText(tmp,"\n");Check(audit.Tail(tmp)&&audit.latest["a"].observed_value==7&&!audit.Tail(tmp),"tail once");
  File.Delete(tmp);
  if(args.Length>0){
   audit=Audit.Archive(args[0]);
   Console.WriteLine(audit.pages+" pages, "+audit.latest.Count+" audit fields, "+audit.requests.Count+" requests");
   Check(audit.requests.Any(x=>x.id==cap&&x.observed_value==400),"capacity audit");
   var extra=Catalog.ExtraFields(args[0]);
   Console.WriteLine(extra.Count+" unique archive IDs, "+extra.Keys.Count(k=>!db.rows.ContainsKey(k))+" additional");
   Console.WriteLine(db.Observe(Catalog.Load(args[0]),"HFE archive"));
   Console.WriteLine(db.last.Keys.Count(k=>db.rows.ContainsKey(k))+" known / "+db.last.Count);
   Check(db.last.Keys.All(k=>extra.ContainsKey(k)||db.rows.ContainsKey(k)),"archive mappings");
   Check(db.last[cap].observed_value==400&&db.last[cap].first_pre_edit_effective==250,"archive");
   Check(db.history.Count(x=>x.status=="mismatch")==1,"mismatch");
  }
  var log=new Log{auditRequests=audit.requests,readbacks=db.history,edits=db.Edits()};var path=log.Export(Path.GetTempPath());
  using(var f=File.OpenRead(path)){var saved=Catalog.Read<Log>(f);Check(saved.edits.Count==2&&saved.readbacks.Count==db.history.Count,"report");}
  File.Delete(path);
  db.draft.Clear();
  foreach(var row in db.rows.Values){
   if(row[4]=="raw")continue;
   double n=row[5]!=""?double.Parse(row[5],Catalog.Inv):0;
   if(!Catalog.Valid(row,n))n=row[6]!=""?double.Parse(row[6],Catalog.Inv):1;
   if(Catalog.Valid(row,n))db.draft.Add(row[3],n);
  }
  foreach(bool text in new[]{true,false}){
   var output=new MemoryStream();int saved=db.Save(output,text);
   var expected=db.draft;db.draft=new System.Collections.Generic.Dictionary<string,double>();
   output.Position=0;Console.WriteLine(db.Import(output,text));
   Check(saved==db.draft.Count&&db.draft.All(pair=>expected[pair.Key]==pair.Value),"bulk round trip");
   db.draft=expected;
  }
  CheckUpdater(db);
  Console.WriteLine("Passed");
 }
}
