using System;
using System.Linq;
using System.Threading.Tasks;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Reflection;
using System.Collections.Generic;
using System.Threading;
using System.Globalization;
using System.Runtime.InteropServices;
[assembly: AssemblyTitle("HDE")]
[assembly: AssemblyProduct("HDE")]
[assembly: AssemblyVersion("0.3.3.0")]
[assembly: AssemblyInformationalVersion("0.3.3")]
public class App:Form{
 readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=1000};
 Log log=new Log{source="Waiting for launch"};
 Audit audit=new Audit();
 Catalog db=new Catalog();
 int pid,seconds,nextSample;
 bool loading,updating,waiting,exited,dirty,removing;
 DateTime requested,gameStarted;
 bool restarting;
 string message="Select a field and enter a value. Drafts do not write to HD2.",clock="--:--";
 string watch="",stamp="",selected="";
 List<string[]> visible=new List<string[]>();
 TextBox search=new TextBox(),input=new TextBox();
 ComboBox category=new ComboBox();
 ListView grid=new ListView();
 Label status,detail,reader,count,game;
 Button update,launch;
 Color panel=Color.FromArgb(38,43,52),muted=Color.FromArgb(184,198,215),accent=Color.FromArgb(184,41,53);
 T Put<T>(T control,int x,int y,int w,int h) where T:Control{
  control.SetBounds(x,y,w,h);control.BackColor=panel;control.ForeColor=Color.WhiteSmoke;Controls.Add(control);return control;
 }
 Label LabelAt(string title,int x,int y,int w){
  var a=Put(new Label{Text=title,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true},x,y,w,30);
  a.BackColor=BackColor;a.ForeColor=muted;return a;
 }
 Button Btn(string title,int x,int y,int w,Action run,bool primary=false){
  var a=Put(new Button{Text=title,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand},x,y,w,34);
  a.FlatAppearance.BorderSize=0;if(primary)a.BackColor=accent;
  a.Click+=delegate{try{run();}catch(Exception e){message=e.Message;}RefreshStatus();};return a;
 }
 void RefreshStatus(){status.Text=message;game.Text=log.gameState+"    /    "+log.build+"    /    "+clock;launch.Enabled=pid==0&&!waiting;}
 public App(string[] args){
  Text="HDE "+Updates.VersionText+"   /   Stat editor";AutoScaleMode=AutoScaleMode.None;
  ClientSize=new Size(1092,700);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(19,22,28);
  Font=new Font("Segoe UI",10);
  var title=LabelAt("HDE    /    STAT EDITOR",20,15,281);title.Font=new Font("Segoe UI",16,FontStyle.Bold);title.ForeColor=Color.White;
  game=LabelAt("",308,16,318);
  launch=Btn("Launch HD2",635,14,126,Launch,true);
  update=Btn("Updates   /   "+Updates.VersionText,770,14,162,Check);
  Btn("Remove HDE",941,14,130,Remove);
  LabelAt("CATEGORY",20,60,200);LabelAt("SEARCH   /   ITEM, STAT OR ID",248,60,366);
  count=LabelAt("",630,60,445);
  Put(category,20,92,214,30);category.DropDownStyle=ComboBoxStyle.DropDownList;
  category.Items.AddRange(new object[]{"All categories","Draft","Readbacks","Mismatches","SHODAN mapped","SHODAN only"});
  foreach(var cat in db.rows.Values.Select(x=>x[0]).Distinct().OrderBy(x=>x))category.Items.Add(cat);
  category.SelectedIndex=0;
  Put(search,248,92,366,30);search.Text="Stalwart";
  Btn("Clear filter",630,87,120,delegate{category.SelectedIndex=0;search.Clear();});
  Btn("Import preset",760,87,142,Import);
  Btn("Save preset",912,87,159,Save,true);
  Put(grid,20,137,1051,315);grid.View=View.Details;grid.VirtualMode=true;grid.FullRowSelect=true;grid.MultiSelect=false;grid.HideSelection=false;grid.BorderStyle=BorderStyle.None;
  string[] names={"Item","Field","Draft","Before","Requested","Observed","Audit","HFE result","Timing"};
  int[] widths={162,198,80,79,94,90,90,126,90};
  for(int i=0;i<names.Length;i++)grid.Columns.Add(names[i],widths[i]);
  grid.RetrieveVirtualItem+=delegate(object o,RetrieveVirtualItemEventArgs e){
   if(e.ItemIndex>=visible.Count){e.Item=new ListViewItem("");return;}
   var r=visible[e.ItemIndex];Reading x;db.last.TryGetValue(r[3],out x);double n;
   AuditRow a;audit.latest.TryGetValue(r[3],out a);
   var item=new ListViewItem(new[]{r[1],r[2],db.draft.TryGetValue(r[3],out n)?Catalog.Str(n):"",x==null?"":Num(x.first_pre_edit_effective),x==null?"":Num(x.requested_value),x==null?"":Num(x.observed_value),a==null?"":Num(a.observed_value),x==null?(a==null?"":a.status):x.status,r[8]});
   if(x!=null&&x.status=="mismatch"||a!=null&&a.request_check=="value_mismatch")item.ForeColor=Color.Salmon;else if(db.draft.ContainsKey(r[3]))item.ForeColor=Color.LightSkyBlue;
   e.Item=item;
  };
  grid.SelectedIndexChanged+=delegate{if(grid.SelectedIndices.Count==0)return;
   int i=grid.SelectedIndices[0];if(i>=visible.Count)return;var r=visible[i];selected=r[3];
   detail.Text=selected+"   /   "+r[4]+"   "+r[5]+" .. "+r[6]+" "+r[7]+(r[9]=="1"?"   /   SHARED":r[9]=="?"?"   /   Unverified":"")+(r[10]==""?"":"   /   "+r[10]);
   double n;input.Text=db.draft.TryGetValue(selected,out n)?Catalog.Str(n):"";
  };
  grid.DoubleClick+=delegate{input.Focus();input.SelectAll();};
  detail=LabelAt("",20,457,1050);
  Put(input,20,497,150,31);input.KeyDown+=delegate(object o,KeyEventArgs e){if(e.KeyCode==Keys.Enter){Stage(false);e.SuppressKeyPress=true;}};
  Btn("Stage value",180,492,131,delegate{Stage(false);},true);
  Btn("Undo field",322,492,113,delegate{Stage(true);});
  Btn("Clear draft",446,492,120,delegate{if(MessageBox.Show("Discard every draft value?","HDE",MessageBoxButtons.YesNo)==DialogResult.Yes){log.monitor.Change("draft_cleared",null,null);db.draft.Clear();dirty=false;Filter();}});
  Btn("Send to SHODAN",582,492,180,SendPreset);LabelAt("Preset only  /  No live writes",779,493,294);
  reader=LabelAt("Readback   /   Open an HFE research ZIP or watch session-events.json.",20,536,1050);
  Btn("Watch HFE file",20,576,162,Watch);
  Btn("Open HFE ZIP",192,576,150,OpenZip);
  Btn("Open SSEO config",352,576,180,OpenConfig);
  Btn("Readbacks",542,576,132,delegate{search.Clear();category.SelectedIndex=2;});
  Btn("Mismatches",684,576,135,delegate{search.Clear();category.SelectedIndex=3;});
  Btn("Export to Desktop",829,576,242,Export,true);
  status=LabelAt("",20,621,1050);status.ForeColor=Color.White;
  monitorLabel=LabelAt("",20,658,682);
  Btn("Mark gameplay",710,656,154,delegate{if(pid!=0){log.monitor.phase="gameplay (user)";log.monitor.Mark("gameplay_mark","User confirmed gameplay");}else message="Waiting for HD2.";});
  Btn("Last incident",876,656,195,delegate{
   if(!File.Exists(recovery)){message="No previous incident report found.";return;}
   string dest=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"HDE-Incident-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".json");
   File.Copy(recovery,dest);message="Saved "+Path.GetFileName(dest)+" on Desktop.";
  });
  category.SelectedIndexChanged+=delegate{Filter();};search.TextChanged+=delegate{Filter();};
  Shown+=delegate{Startup.Log("Window shown");signals.Start();Filter();RestoreUpdate(args);log.CheckInstall();Poll();RefreshStatus();timer.Tick+=delegate{Scan();Poll();RefreshStatus();};timer.Start();Startup.Log("Editor ready");};
  FormClosing+=delegate(object s,FormClosingEventArgs e){
   if(loading||updating||(!restarting&&!removing&&dirty&&MessageBox.Show("Close and discard unsaved draft changes?","HDE",MessageBoxButtons.YesNo)!=DialogResult.Yes)){e.Cancel=true;return;}timer.Stop();signals.closed=true;if(tracked!=null)tracked.Dispose();
  };
 }
 static string Num(double? n){return n.HasValue?Catalog.Str(n.Value):"";}
 void Filter(){
  var q=search.Text.Trim().Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
  int mode=category.SelectedIndex;string cat=category.Text;
  var list=db.rows.Values.Where(r=>mode==0||mode==1&&db.draft.ContainsKey(r[3])||mode==2&&db.last.ContainsKey(r[3])||mode==3&&(db.last.ContainsKey(r[3])&&db.last[r[3]].status=="mismatch"||audit.latest.ContainsKey(r[3])&&audit.latest[r[3]].request_check=="value_mismatch")||mode==4&&r[10]!=""&&r[4]!="raw"||r[0]==cat);
  var filtered=list.Where(r=>q.All(word=>(r[1]+" "+r[2]+" "+r[3]+" "+r[10]).IndexOf(word,StringComparison.OrdinalIgnoreCase)>=0)).ToList();
  grid.SelectedIndices.Clear();selected="";detail.Text="";input.Clear();visible=filtered;grid.VirtualListSize=visible.Count;grid.Invalidate();Counts();
 }
 void Counts(){count.Text=visible.Count.ToString("N0")+" fields    /    "+db.draft.Count+" staged    /    "+db.sh.Count+" SHODAN mappings";}
 void Stage(bool clear){
  if(selected==""){message="Select a row first.";RefreshStatus();return;}
  double n;
  if(clear)db.draft.Remove(selected);
  else if(!double.TryParse(input.Text,NumberStyles.Float,Catalog.Inv,out n)||!Catalog.Valid(db.rows[selected],n)){message="Invalid or unsupported value. Check the type and range. Use a decimal point. 64-bit references are read-only.";RefreshStatus();return;}
  else db.draft[selected]=n;
  log.monitor.Change(clear?"draft_removed":"draft_staged",selected,clear?(double?)null:db.draft[selected]);
  dirty=true;message=clear?"Removed from draft.":"Draft updated. Save a preset to use it in the corresponding editor.";
  if(clear){input.Clear();if(category.SelectedIndex==1)Filter();}grid.Invalidate();Counts();RefreshStatus();
 }
 string Pick(string filter){
  using(var f=new OpenFileDialog{Filter=filter})return f.ShowDialog()==DialogResult.OK?f.FileName:null;
 }
 void Import(){var p=Pick("HFE or SHODAN preset|*.json;*.txt");if(p!=null)Merge(p);}
 void OpenConfig(){Merge(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SHODAN","StatEditor","config.txt"));}
 void Merge(string p){
  using(var f=File.OpenRead(p)){if(f.Length>16777216)throw new InvalidDataException();message=db.Import(f,p.EndsWith(".txt",StringComparison.OrdinalIgnoreCase));}
  log.monitor.Change("preset_merged",null,db.draft.Count);dirty=true;search.Clear();category.SelectedIndex=1;Filter();
 }
 void SendPreset(){
  using(var m=new MemoryStream()){
   int n=db.Save(m,true);
   if(MessageBox.Show("Create a new SHODAN import preset with "+n+" numeric edits? "+(db.draft.Count-n)+" excluded. Load it in SHODAN Offline. Installation requires closing HD2.","SHODAN import",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
   string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SHODAN","StatEditor","import");
   Directory.CreateDirectory(home);
   string path=Path.Combine(home,"HDE-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".txt");
   using(var f=new FileStream(path+".tmp",FileMode.CreateNew,FileAccess.Write)){m.WriteTo(f);f.Flush(true);}
   File.Move(path+".tmp",path);log.monitor.Change("shodan_queued",null,n);message="Preset queued. Reopen SHODAN Offline and check Presets. HD2 is unchanged.";
  }
 }
 void Save(){
  if(db.draft.Count==0){message="Stage a value before saving.";return;}
  using(var d=new SaveFileDialog{Filter="HFE preset|*.json|SHODAN numeric preset|*.txt",FileName="HDE-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"),OverwritePrompt=true}){
   if(d.ShowDialog()!=DialogResult.OK)return;
   bool txt=d.FilterIndex==2;
   if(!d.FileName.EndsWith(txt?".txt":".json",StringComparison.OrdinalIgnoreCase)||Path.GetFileName(d.FileName).Equals("config.txt",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Save a new preset with the selected extension.");
   using(var m=new MemoryStream()){
    int n=db.Save(m,txt);int skip=db.draft.Count-n;
    if(skip>0&&MessageBox.Show(skip+" fields are unavailable in this format. Save only the "+n+" mapped fields?","HDE",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
    using(var f=new FileStream(d.FileName,FileMode.CreateNew,FileAccess.Write))m.WriteTo(f);
    log.monitor.Change(txt?"shodan_saved":"hfe_saved",null,n);message=n+" saved, "+skip+" excluded.";dirty=skip>0;
   }
  }
 }
 void Watch(){
  if(loading)return;
  string p=Pick("HFE session events|session-events.json");if(p==null)return;
  var initial=Catalog.Load(p);
  reader.Text=db.Observe(initial,"Watching HFE");
  cursor=new WatchCursor();cursor.Feed(initial,log.monitor);log.archiveEvents.Clear();watch=p;stamp="";audit=new Audit();Scan();
 }
 async void OpenZip(){
  if(loading)return;
  string p=Pick("HFE research ZIP|*.zip");if(p==null)return;
  loading=true;reader.Text="Reading HFE session and catalog...";
  try{
   var c=await Task.Run(()=>Catalog.Load(p));
   var extra=await Task.Run(()=>Catalog.ExtraFields(p));
   var checks=await Task.Run(()=>Audit.Archive(p));
   reader.Text=db.Observe(c,"HFE archive");log.archiveEvents=c.events.Where(WatchCursor.Relevant).ToList();watch="";audit=checks;
   int added=0;
   foreach(var kv in extra){
    if(db.rows.ContainsKey(kv.Key)&&db.rows[kv.Key][0]!="Capture only")continue;
    db.rows[kv.Key]=kv.Value;added++;
    if(!category.Items.Contains(kv.Value[0]))category.Items.Add(kv.Value[0]);
   }
   Filter();AfterRead();message+=" Added "+added+" archive fields.";
  }catch(Exception e){reader.Text="Archive could not be loaded. "+e.Message;}
  finally{loading=false;RefreshStatus();}
 }
 void Scan(){
  if(watch==""||loading)return;
  try{
   var f=new FileInfo(watch);string token=f.LastWriteTimeUtc.Ticks+"/"+f.Length;
   if(token==stamp){
    if(audit.Tail(Path.Combine(f.DirectoryName,"research-values.jsonl"))){if(category.SelectedIndex==3)Filter();else grid.Invalidate();message=audit.latest.Count+" distinct audit fields read.";}
    return;
   }
   var capture=Catalog.Load(watch);reader.Text=db.Observe(capture,"Watching HFE");cursor.Feed(capture,log.monitor);if(exited)savePending=true;stamp=token;AfterRead();audit.Tail(Path.Combine(f.DirectoryName,"research-values.jsonl"));grid.Invalidate();
  }catch{reader.Text="Waiting for a complete HFE snapshot. Previous results may be stale.";stamp="";}
 }
 void AfterRead(){
  foreach(var e in db.history)if(!db.rows.ContainsKey(e.id))db.rows.Add(e.id,new[]{"Capture only",e.id.Split(new[]{'|'}).First(),e.id,e.id,"u64","","","","", "0","",""});
  if(category.SelectedIndex==2||category.SelectedIndex==3)Filter();else grid.Invalidate();
  message=db.history.Count+" events read. Select Readbacks to review the latest value per field.";
 }
 internal static void RunEditor(string[] args){
  if(Environment.OSVersion.Platform==PlatformID.Win32NT) SetProcessDPIAware();
  System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  int parent;
  if(args.Length==3&&args[0]=="--handoff"&&int.TryParse(args[2],out parent)){Updates.Handoff(args[1],parent);return;}
  bool created;using(var m=new Mutex(true,"Local\\HDE_Stalwart_Research_010",out created)){
   if(!created){MessageBox.Show("HDE is already open.");return;} Startup.Log("Building editor");Application.Run(new App(args));Startup.Log("Closed normally");
  }
 }
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 void Launch(){
  if(pid!=0 || waiting)return;
  log.source="HDE Steam launch";clock="--:--";log.monitor.Request();
  log.launchDrafts.Add(new LaunchDraft{attempt=log.monitor.attempt,edits=db.Edits()});if(log.launchDrafts.Count>8)log.launchDrafts.RemoveAt(0);
  seconds=0;exited=false;requested=lastRequest=DateTime.UtcNow;
  log.Add("launch_requested","steam://rungameid/553850");log.CheckInstall();
  try{Process.Start(new ProcessStartInfo("steam://rungameid/553850"){UseShellExecute=true});
   waiting=true;log.gameState="Starting";message="Steam request sent. Watching for HD2...";log.Add("steam_dispatch","Accepted by Windows");
  }catch(Exception e){message="Steam launch failed. Check Steam, then retry.";log.Add("launch_failed",e.GetType().Name);log.gameState="Failed";log.monitor.Mark("launch_failed",e.GetType().Name);savePending=true;}
  Invalidate();
 }
 [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr handle);
 readonly WindowsSignals signals=new WindowsSignals();
 WatchCursor cursor=new WatchCursor();
 Process tracked;
 bool windowSeen,hung;
 int hungTicks;
 Label monitorLabel;
 DateTime lastRequest=DateTime.MinValue;
 string recovery=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HDE","Last-incident.json");
 bool savePending;
 void StartGame(Process game){
  pid=game.Id;tracked=game;windowSeen=hung=false;hungTicks=0;
  try{tracked.EnableRaisingEvents=true;}catch{log.Add("exit_handle","unavailable");}
  seconds=nextSample=0;gameStarted=DateTime.UtcNow;
  if(!waiting&&(exited||log.monitor.attempt==0))log.monitor.attempt++;
  waiting=false;exited=false;log.gameState="Running";
  log.monitor.Start(pid);log.CheckInstall();log.Add("game_detected","helldivers2.exe");
  message="HD2 detected. Watching launch, responsiveness and exit.";
 }
 void CloseGame(){
  string code=null;
  try{if(tracked.HasExited)code="0x"+unchecked((uint)tracked.ExitCode).ToString("X8");}catch{}
  if(tracked!=null)tracked.Dispose();tracked=null;
  log.monitor.End(code);log.Add("game_exited",code??"Exit code unavailable");pid=0;exited=true;log.gameState="Ended";
  message="HD2 ended. Keep HDE open for late Windows reports, then export.";savePending=true;
 }
 void Window(Process game){
  try{
   var h=game.MainWindowHandle;if(h==IntPtr.Zero)return;
   if(!windowSeen){windowSeen=true;log.monitor.Mark("window_seen","A window does not confirm gameplay.");}
   if(IsHungAppWindow(h)){
    if(++hungTicks>=3&&!hung){hung=true;log.monitor.Mark("window_unresponsive","Three consecutive checks");savePending=true;}
   }else{
    hungTicks=0;
    if(hung){hung=false;log.monitor.Mark("window_recovered","Responding again");savePending=true;}
   }
  }catch{}
 }
 void DrainSignals(){
  var data=log.monitor;data.processTrace=signals.traceStatus;data.windowsLog=signals.logStatus;
  foreach(var s in signals.Drain().OrderBy(x=>x.time)){
   if(s.detail.StartsWith("steam.exe")&&(s.time<lastRequest||s.time>lastRequest.AddMinutes(3)))continue;
   if(s.kind=="windows_process_stop"&&waiting&&pid==0&&s.time>=requested&&!data.incidents.Any(x=>x.pid==s.pid&&x.kind=="process_detected"&&x.attempt<data.attempt)){
    waiting=false;exited=true;log.gameState="Ended";data.phase="startup / process missed by poll";
   }
   data.SignalEvent(s);
   savePending=true;
  }
 }
 void Poll(){
  try{
   Process[] games=Process.GetProcessesByName("helldivers2");
   try{
    Process game=games.FirstOrDefault(g=>g.Id==pid)??games.FirstOrDefault();
    if(pid!=0&&(game==null||pid!=game.Id))CloseGame();
    if(game==null){
     if(waiting&&(DateTime.UtcNow-requested).TotalSeconds>180){waiting=false;log.gameState="Timeout";message="HD2 was not detected within 3 minutes. Still watching.";log.Add("timeout","Steam startup");log.monitor.Mark("launch_timeout","No process observed");savePending=true;}
    }else{
     if(pid==0){
      if(!waiting&&!exited)log.source="Detected externally launched game";
      StartGame(game);
     }
     seconds=Math.Max(0,(int)(DateTime.UtcNow-gameStarted).TotalSeconds);
     if(seconds>=60&&log.monitor.phase=="startup"){log.monitor.phase="running / scene unknown";log.monitor.Mark("running","60 seconds since detection");}
     Window(game);log.monitor.UpdateChecks(false,hung);log.gameState=hung?"Unresponsive":"Running";
     if(seconds>=nextSample){log.SampleGame(game);nextSample=seconds+2;}
     clock=String.Format("{0:00}:{1:00}",seconds/60,seconds%60);
    }
   }finally{foreach(var g in games)if(g!=tracked)g.Dispose();}
  }catch(Exception e){if(log.gameState!="Query failed")log.Add("process_query",e.GetType().Name);log.gameState="Query failed";}
  DrainSignals();
  if(savePending&&!loading){
   try{Snapshot();Directory.CreateDirectory(Path.GetDirectoryName(recovery));log.Write(recovery,true);savePending=false;}
   catch{message="Could not write recovery report. Use Export to Desktop.";savePending=false;}
  }
  monitorLabel.Text=log.monitor.lastSignal+"    |    "+log.monitor.changes.Count+" changes    |    "+log.monitor.incidents.Count+" events";
 }
 void Snapshot(){
  log.auditFields=audit.latest.Count;log.auditPages=audit.pages;
  log.auditRequests=audit.requests;
  log.draftEvidence=db.draft.Keys.Where(k=>audit.latest.ContainsKey(k)).Select(k=>audit.latest[k]).ToList();
  log.readbacks=db.history;log.edits=db.Edits();log.captureSource=db.source;
 }
 void Export(){
  try{
   if(loading){message="Wait for the selected archive to finish loading.";return;}
   Scan();DrainSignals();Snapshot();log.Add("export_requested","Session snapshot");
   string name=log.Export(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
   message="Desktop  /  "+Path.GetFileName(name);
  }catch(Exception e){message="Export failed ("+e.GetType().Name+"). Check Desktop access and retry.";}
 }
 void RestoreUpdate(string[] args){
  if(args.Length!=2||(args[0]!="--resume"&&args[0]!="--rollback"))return;
  string token=args[1],file=null;
  try{
   file=Updates.State(token);
   var state=RestartState.Load(file);
   bool rollback=args[0]=="--rollback";
   if((rollback?state.prior:state.next)!=Updates.VersionText)throw new InvalidDataException("Restart version mismatch.");
   state.Restore(db);log=state.session;dirty=state.dirty;log.app="HDE "+Updates.VersionText;
   log.Add("update_restart",state.prior+" to "+Updates.VersionText);
   audit.requests=log.auditRequests??new List<AuditRow>();audit.pages=log.auditPages;
   foreach(var r in log.draftEvidence??new List<AuditRow>())audit.latest[r.id]=r;
   watch=state.watch??"";
   foreach(var r in state.fields)if(!category.Items.Contains(r[0]))category.Items.Add(r[0]);
   if(category.Items.Contains(state.category))category.SelectedItem=state.category;
   search.Text=state.query;Filter();
   int index=visible.FindIndex(r=>r[3]==state.field);
   if(index>=0){grid.SelectedIndices.Add(index);grid.EnsureVisible(index);input.Text=state.input;}
   if(watch!=""){stamp="";audit=new Audit();Scan();}
   else if(db.history.Count>0)reader.Text="Restored readbacks. Reopen the archive to reload the full audit.";
   message=(rollback?"Update rolled back. Running ":"Updated and restarted. Running ")+"HDE "+Updates.VersionText+"   /   "+db.draft.Count+" draft values restored.";
   status.ForeColor=rollback?Color.Salmon:Color.LightGreen;
   try{File.Delete(file);}catch{}
   Updates.Confirm(token);
  }catch(Exception ex){
   message="Restart recovery failed. "+ex.Message;
   MessageBox.Show(this,message+"\nYour recovery file was retained at "+file,"HDE restart");
  }
 }
 async void Check(){
  if(updating||loading){message="Wait for the current operation to finish.";return;}
  updating=true;update.Enabled=false;update.Text="Checking...";status.ForeColor=Color.White;
  message="Checking for updates. Running HDE "+Updates.VersionText+".";RefreshStatus();
  try{
   var c=await Task.Run(()=>Updates.Check());
   if(c==null){message="HDE "+Updates.VersionText+" is up to date.";MessageBox.Show(this,message,"HDE updates");return;}
   if(loading){message="Finish loading the archive before updating.";return;}
   if(MessageBox.Show(this,"Update HDE "+Updates.VersionText+" to "+c.version+" and restart HDE now?\n\nStaged edits will be restored. HD2 stays open. Monitoring pauses during restart.","Update available",MessageBoxButtons.YesNo,MessageBoxIcon.Information)!=DialogResult.Yes){message="Update postponed.";return;}
   Enabled=false;update.Text="Downloading...";message="Downloading HDE "+c.version+"...";RefreshStatus();
   var data=await Task.Run(()=>Updates.Download(c));
   update.Text="Restarting...";message="Saving your draft and starting HDE "+c.version+"...";RefreshStatus();Refresh();
   timer.Stop();Snapshot();
   var state=new RestartState{prior=Updates.VersionText,next=c.version,hash=c.sha256,session=log,dirty=dirty,query=search.Text,category=category.Text,field=selected,input=input.Text,watch=watch};
   foreach(var key in db.draft.Keys)state.fields.Add(db.rows[key]);
   string path=Application.ExecutablePath;
   await Task.Run(()=>Updates.Prepare(path,c,data,state));
   restarting=true;updating=false;Close();
  }catch(Exception ex){
   message="Update failed. "+ex.Message;
   MessageBox.Show(this,message+"\nRunning HDE "+Updates.VersionText+". Check your connection and write access to the app folder.","HDE updates",MessageBoxButtons.OK,MessageBoxIcon.Warning);
  }finally{
   if(!restarting){updating=false;Enabled=true;update.Enabled=true;update.Text="Updates   /   "+Updates.VersionText;timer.Start();RefreshStatus();}
  }
 }
 void Remove(){
  if(loading||updating)return;
  if(MessageBox.Show("Close HDE and remove this copy? Confirm the exact file in the Windows prompt. Unsaved results will be lost. Exports and backups are kept.","Remove HDE",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  try{
   var psi=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"cmd.exe"));
   psi.UseShellExecute=false;
   psi.EnvironmentVariables["HDE_PORTABLE_EXE"]=Application.ExecutablePath;
   psi.Arguments="/d /v:off /c timeout /t 3 /nobreak >nul & del /p \"%HDE_PORTABLE_EXE%\"";
   Process.Start(psi);removing=true;Close();
  }catch{message="Remove HDE.exe manually after closing the app.";}
 }
}
