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
[assembly: AssemblyVersion("0.3.0.0")]
[assembly: AssemblyInformationalVersion("0.3.0")]
public class App:Form{
 readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=1000};
 Log log=new Log{source="Waiting for launch"};
 Audit audit=new Audit();
 Catalog db=new Catalog();
 int pid,seconds,nextSample,ticks;
 bool loading,updating,waiting,exited,dirty,removing;
 DateTime requested,gameStarted;
 Channel channel;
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
 public App(){
  Text="HDE   /   Stat editor";AutoScaleMode=AutoScaleMode.None;
  ClientSize=new Size(1092,700);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(19,22,28);
  Font=new Font("Segoe UI",10);
  var title=LabelAt("HDE    /    STAT EDITOR",20,15,281);title.Font=new Font("Segoe UI",16,FontStyle.Bold);title.ForeColor=Color.White;
  game=LabelAt("",308,16,318);
  launch=Btn("Launch HD2",635,14,126,Launch,true);
  update=Btn("Updates   /   0.3.0",770,14,162,Check);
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
  Btn("Clear draft",446,492,120,delegate{if(MessageBox.Show("Discard every draft value?","HDE",MessageBoxButtons.YesNo)==DialogResult.Yes){db.draft.Clear();dirty=false;Filter();}});
  Btn("Send to SHODAN",582,492,180,SendPreset);LabelAt("Preset only  /  No live writes",779,493,294);
  reader=LabelAt("Readback   /   Open an HFE research ZIP or watch session-events.json.",20,536,1050);
  Btn("Watch HFE file",20,576,162,Watch);
  Btn("Open HFE ZIP",192,576,150,OpenZip);
  Btn("Open SSEO config",352,576,180,OpenConfig);
  Btn("Readbacks",542,576,132,delegate{search.Clear();category.SelectedIndex=2;});
  Btn("Mismatches",684,576,135,delegate{search.Clear();category.SelectedIndex=3;});
  Btn("Export to Desktop",829,576,242,Export,true);
  status=LabelAt("",20,621,1050);status.ForeColor=Color.White;
  LabelAt("HFE catalog 25480438    /    SHODAN Offline 4.6.0    /    Readbacks belong to the selected capture and may be from another build.",20,658,1050);
  category.SelectedIndexChanged+=delegate{Filter();};search.TextChanged+=delegate{Filter();};
  Shown+=delegate{Filter();log.CheckInstall();Poll();RefreshStatus();timer.Tick+=delegate{Poll();if(++ticks%2==0)Scan();RefreshStatus();};timer.Start();};
  FormClosing+=delegate(object s,FormClosingEventArgs e){
   if(loading||updating||(!removing&&dirty&&MessageBox.Show("Close and discard unsaved draft changes?","HDE",MessageBoxButtons.YesNo)!=DialogResult.Yes)){e.Cancel=true;return;}timer.Stop();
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
  dirty=true;search.Clear();category.SelectedIndex=1;Filter();
 }
 void SendPreset(){
  using(var m=new MemoryStream()){
   int n=db.Save(m,true);
   if(MessageBox.Show("Create a new SHODAN import preset with "+n+" numeric edits? "+(db.draft.Count-n)+" excluded. Load it in SHODAN Offline. Installation requires closing HD2.","SHODAN import",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
   string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SHODAN","StatEditor","import");
   Directory.CreateDirectory(home);
   string path=Path.Combine(home,"HDE-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".txt");
   using(var f=new FileStream(path+".tmp",FileMode.CreateNew,FileAccess.Write)){m.WriteTo(f);f.Flush(true);}
   File.Move(path+".tmp",path);message="Preset queued. Reopen SHODAN Offline and check Presets. HD2 is unchanged.";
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
    message=n+" saved, "+skip+" excluded.";dirty=skip>0;
   }
  }
 }
 void Watch(){
  if(loading)return;
  string p=Pick("HFE session events|session-events.json");if(p==null)return;
  var initial=Catalog.Load(p);
  reader.Text=db.Observe(initial,"Watching HFE");
  watch=p;stamp="";audit=new Audit();Scan();
 }
 async void OpenZip(){
  if(loading)return;
  string p=Pick("HFE research ZIP|*.zip");if(p==null)return;
  loading=true;reader.Text="Reading HFE session and catalog...";
  try{
   var c=await Task.Run(()=>Catalog.Load(p));
   var extra=await Task.Run(()=>Catalog.ExtraFields(p));
   var checks=await Task.Run(()=>Audit.Archive(p));
   reader.Text=db.Observe(c,"HFE archive");watch="";audit=checks;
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
   reader.Text=db.Observe(Catalog.Load(watch),"Watching HFE");stamp=token;AfterRead();audit.Tail(Path.Combine(f.DirectoryName,"research-values.jsonl"));grid.Invalidate();
  }catch{reader.Text="Waiting for a complete HFE snapshot. Previous results may be stale.";stamp="";}
 }
 void AfterRead(){
  foreach(var e in db.history)if(!db.rows.ContainsKey(e.id))db.rows.Add(e.id,new[]{"Capture only",e.id.Split('|').First(),e.id,e.id,"u64","","","","", "0","",""});
  if(category.SelectedIndex==2||category.SelectedIndex==3)Filter();else grid.Invalidate();
  message=db.history.Count+" events read. Select Readbacks to review the latest value per field.";
 }
 [STAThread]
 static void Main(){
  if(Environment.OSVersion.Platform==PlatformID.Win32NT) SetProcessDPIAware();
  System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  bool created;using(var m=new Mutex(true,"Local\\HDE_Stalwart_Research_010",out created)){
   if(!created){MessageBox.Show("HDE is already open.");return;} Application.Run(new App());
  }
 }
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 void Launch(){
  if(pid!=0 || waiting)return;
  if(log.events.Count>0 && MessageBox.Show("Start a fresh session? Export first to keep your current results.","HDE",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
  log=new Log{source="HDE Steam launch"};clock="--:--";
  seconds=0;exited=false;requested=DateTime.UtcNow;
  log.Add("launch_requested","steam://rungameid/553850");log.CheckInstall();
  try{Process.Start(new ProcessStartInfo("steam://rungameid/553850"){UseShellExecute=true});
   waiting=true;log.gameState="Starting";message="Steam request sent. Watching for HD2...";log.Add("steam_dispatch","Accepted by Windows");
  }catch(Exception e){message="Steam launch failed. Check Steam, then retry.";log.Add("launch_failed",e.GetType().Name);log.gameState="Failed";}
  Invalidate();
 }
 void Poll(){
  try{
   Process[] games=Process.GetProcessesByName("helldivers2");
   try{
    if(games.Length==0){
     if(pid!=0){log.Add("game_exited","Process no longer present");pid=0;exited=true;log.gameState="Ended";message="Session ended. Your research is ready to export.";}
     if(waiting && (DateTime.UtcNow-requested).TotalSeconds>180){waiting=false;log.gameState="Timeout";message="HD2 was not seen in 3 minutes. Still watching.";log.Add("timeout","Steam startup");}
    }else{
     Process game=games[0];
     if(pid!=game.Id){
      if(pid!=0){log.Add("restart","HD2 process changed");}
      if(!waiting && !exited && pid==0)log.source="Detected externally launched game";
      pid=game.Id;seconds=nextSample=0;gameStarted=DateTime.UtcNow;waiting=false;exited=false;log.gameState="Running";
      log.CheckInstall();log.Add("game_detected","helldivers2.exe");message="HD2 detected. Preset drafts remain separate from game data.";
     }
     seconds=Math.Max(0,(int)(DateTime.UtcNow-gameStarted).TotalSeconds);
     log.gameState="Running";
     if(seconds>=nextSample){log.SampleGame(game);nextSample=seconds+5;}
     clock=String.Format("{0:00}:{1:00}",seconds/60,seconds%60);
    }
   }finally{foreach(var game in games)game.Dispose();}
  }catch(Exception e){if(log.gameState!="Query failed")log.Add("process_query",e.GetType().Name);log.gameState="Query failed";}
  Invalidate();
 }
 void Export(){
  try{
   if(loading){message="Wait for the selected archive to finish loading.";return;}
   log.auditFields=audit.latest.Count;log.auditPages=audit.pages;
   log.auditRequests=audit.requests;
   log.draftEvidence=db.draft.Keys.Where(k=>audit.latest.ContainsKey(k)).Select(k=>audit.latest[k]).ToList();
   log.readbacks=db.history;log.edits=db.Edits();log.captureSource=db.source;log.Add("export_requested","Session snapshot");
   string name=log.Export(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
   message="Desktop  /  "+Path.GetFileName(name);
  }catch(Exception e){message="Export failed ("+e.GetType().Name+"). Check Desktop access and retry.";}
 }
 void Check(){
  if(updating)return;
  updating=true;var c=channel;
  message=c==null?"Contacting GitHub...":"Downloading and checking the release...";
  ThreadPool.QueueUserWorkItem(delegate{
   string msg;Channel found=null;
   try{
    if(c==null){found=Updates.Check();msg=found==null?"HDE is up to date.":"Version "+found.version+" available.";}
    else{Updates.Install(c,Application.ExecutablePath);msg="Update installed. Close and reopen HDE. Keep the .previous backup for rollback.";}
   }catch(Exception e){msg="Update unavailable ("+e.GetType().Name+"). Check connectivity and folder permissions.";}
   BeginInvoke((Action)delegate{updating=false;channel=found;update.Text=found==null?"Check updates":"Install "+found.version;message=msg;RefreshStatus();Invalidate();});
  });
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
