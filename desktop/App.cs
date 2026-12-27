using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Reflection;
using System.Collections.Generic;
using System.Threading;
using System.Runtime.InteropServices;
[assembly: AssemblyTitle("HDE")]
[assembly: AssemblyProduct("HDE")]
[assembly: AssemblyVersion("0.2.0.0")]
[assembly: AssemblyInformationalVersion("0.2.0")]
public class App:Form{
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mods,int vk);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
 readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=1000};
 Log log=new Log{source="Waiting for launch"};
 int current,target,remaining;
 bool reverse,stepping;
 Stopwatch age=new Stopwatch();
 int pid,seconds,nextSample,refMode=850,tab;
 bool busy,armed,updating,waiting,exited;
 volatile bool cancel;
 DateTime requested,gameStarted;
 Channel channel;
 string updateText="Check this project's GitHub channel for new builds.";
 string message="Ready. Launch from HDE to capture the request.";
 string result="No burst measured";
 string clock="--:--";
 class Hit{public Rectangle R;public Action Click;}
 readonly List<Hit> hits=new List<Hit>();
 public App(){
  Text="HDE   /   Stalwart controls"; AutoScaleMode=AutoScaleMode.None;
  ClientSize=new Size(920,664); FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  StartPosition=FormStartPosition.CenterScreen; DoubleBuffered=true;
  BackColor=Color.FromArgb(18,20,24);
  Shown+=delegate{log.CheckInstall();Poll();timer.Tick+=delegate{Poll();};timer.Start();};
  FormClosing+=delegate(object s,FormClosingEventArgs e){
   if(updating){e.Cancel=true;return;}
   cancel=true;Disarm();
  };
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
  if(pid!=0 || waiting || busy)return;
  if(log.events.Count>0 && MessageBox.Show("Start a fresh session? Export first to keep your current results.","HDE",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
  log=new Log{source="HDE Steam launch"}; result="No burst measured";clock="--:--";
  seconds=0;exited=false;requested=DateTime.UtcNow;
  log.Add("launch_requested","steam://rungameid/553850");log.CheckInstall();
  try{Process.Start(new ProcessStartInfo("steam://rungameid/553850"){UseShellExecute=true});
   waiting=true;log.gameState="Starting";message="Steam request sent. Watching for HD2...";log.Add("steam_dispatch","Accepted by Windows");
  }catch(Exception e){message="Steam launch failed. Check Steam, then retry.";log.Add("launch_failed",e.GetType().Name);log.gameState="Failed";}
  Invalidate();
 }
 void Poll(){
  if(remaining>0 && age.ElapsedMilliseconds>=30000){StopRate();message="F9 expired. Check the current rate before retrying.";}
  try{
   Process[] games=Process.GetProcessesByName("helldivers2");
   try{
    if(games.Length==0){
     if(pid!=0){log.Add("game_exited","Process no longer present");pid=0;exited=true;cancel=true;log.gameState="Ended";message="Session ended. Your research is ready to export.";Disarm();}
     if(waiting && (DateTime.UtcNow-requested).TotalSeconds>180){waiting=false;log.gameState="Timeout";message="HD2 was not seen in 3 minutes. Still watching.";log.Add("timeout","Steam startup");}
    }else{
     Process game=games[0];
     if(pid!=game.Id){
      if(pid!=0){cancel=true;Disarm();log.Add("restart","HD2 process changed");}
      if(!waiting && !exited && pid==0)log.source="Detected externally launched game";
      pid=game.Id;seconds=nextSample=0;gameStarted=DateTime.UtcNow;waiting=false;exited=false;log.gameState="Running";
      log.CheckInstall();log.Add("game_detected","helldivers2.exe");message="HD2 detected. Arm F8 to test while the game has focus.";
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
 void StopRate(){
  if(remaining>0)UnregisterHotKey(Handle,106);
  stepping=false;remaining=0;current=0;age.Reset();
 }
 void Plan(){
  if(remaining>0){StopRate();message="F9 cancelled.";return;}
  int count=Rate.Steps(current,target,reverse);
  if(pid==0||busy||count==0)return;
  if(!RegisterHotKey(Handle,106,0x4000,(int)Keys.F9)){message="F9 is unavailable. Check other shortcuts.";return;}
  remaining=count;age=Stopwatch.StartNew();
  log.Add("rate_requested",current+" to "+target+" RPM, "+count+" steps, reverse="+reverse);
  message="Return to HD2 with Stalwart equipped. Press F9 once within 30 seconds.";
 }
 async void Step(){
  if(stepping)return;
  stepping=true;
  var plan=age;
  while(remaining>0 && plan==age){
  string error=Rate.Tap(pid,age);
  if(error!=null){StopRate();message=error;log.Add("rate_cancelled",error);}
  else{
   log.Add("rate_input","F6 sent, game response unverified");
   if(remaining==1){
    StopRate();refMode=target;
    message="Input sent. Check the weapon wheel and select the observed RPM in the Current row.";
   }else{remaining--;await System.Threading.Tasks.Task.Delay(260);}
  }
  if(IsDisposed)return;
  }
  Invalidate();
 }
 void Disarm(){StopRate();if(armed){UnregisterHotKey(Handle,105);armed=false;}}
 void Arm(){
  if(pid==0)return;
  if(armed){Disarm();message="F8 released.";return;}
  armed=RegisterHotKey(Handle,105,0x4000,(int)Keys.F8);
  message=armed?"F8 armed. Press it in HD2, then fire continuously for 4–5 seconds.":"F8 unavailable. Use delayed capture.";
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x312 && m.WParam.ToInt32()==106 && remaining>0){Step();return;}
  if(m.Msg==0x312 && m.WParam.ToInt32()==105 && armed){CaptureBurst(0);return;}
  base.WndProc(ref m);
 }
 void CaptureBurst(int delay){
  if(pid==0||busy||remaining>0)return;
  int game=pid,mode=refMode;cancel=false;busy=true;
  log.Add("trial_requested","User reference "+mode+" RPM, delay "+delay+" s");
  message=delay>0?"Return to HD2. Capture starts in 5 seconds and lasts 6 seconds.":"Measuring HD2 playback peaks for 6 seconds...";
  result="Waiting for sample";Invalidate();
  ThreadPool.QueueUserWorkItem(delegate{
   if(delay>0)Thread.Sleep(delay*1000);
   var b=cancel?null:Meter.Read(game,delegate{return cancel;});
   if(IsDisposed||!IsHandleCreated)return;
   try{BeginInvoke((Action)delegate{
    busy=false;
    if(cancel||b==null||pid!=game){log.Add("trial_cancelled","Game ended or restarted");return;}
    b.referenceRpm=mode;b.build=log.build;
    log.bursts.Add(b);log.Add("trial_completed",b.result);
    result=b.estimatedRpm>0?b.estimatedRpm+" RPM  /  estimate":b.result;
    message=b.estimatedRpm>0?b.Verdict()+" ("+mode+" RPM). Other game sounds can affect the estimate.":
     b.gameAudioSessions==0?"Check that HD2 audio is playing, then retry. The report includes meter diagnostics.":
     "No reliable estimate. Try a sustained burst away from other gunfire.";
    Invalidate();
   });}catch(InvalidOperationException){}
  });
 }
 void Export(){
  try{
   log.Add("export_requested",busy?"Snapshot during pending test":"Session snapshot");
   string name=log.Export(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
   message="Desktop  /  "+Path.GetFileName(name);
  }catch(Exception e){message="Export failed ("+e.GetType().Name+"). Check Desktop access and retry.";}
 }
 void Check(){
  if(updating)return;
  updating=true;var c=channel;
  updateText=c==null?"Contacting GitHub...":"Downloading and checking the release...";
  ThreadPool.QueueUserWorkItem(delegate{
   string msg;Channel found=null;
   try{
    if(c==null){found=Updates.Check();msg=found==null?"HDE is up to date.":"Version "+found.version+" available.";}
    else{Updates.Install(c,Application.ExecutablePath);msg="Update installed. Close and reopen HDE. Keep the .previous backup for rollback.";}
   }catch(Exception e){msg="Update unavailable ("+e.GetType().Name+"). Check connectivity and folder permissions.";}
   BeginInvoke((Action)delegate{updating=false;channel=found;updateText=msg;Invalidate();});
  });
 }
 void Remove(){
  if(busy||updating)return;
  if(MessageBox.Show("Close HDE and remove this copy? Confirm the exact file in the Windows prompt. Unsaved results will be lost. Exports and backups are kept.","Remove HDE",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  try{
   var psi=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"cmd.exe"));
   psi.UseShellExecute=false;
   psi.EnvironmentVariables["HDE_PORTABLE_EXE"]=Application.ExecutablePath;
   psi.Arguments="/d /v:off /c timeout /t 3 /nobreak >nul & del /p \"%HDE_PORTABLE_EXE%\"";
   Process.Start(psi);Close();
  }catch{message="Remove HDE.exe manually after closing the app.";}
 }
 protected override void OnPaint(PaintEventArgs e){
  hits.Clear();PaintDashboard(e.Graphics);
 }
 protected override void OnMouseMove(MouseEventArgs e){
  Cursor=hits.Exists(h=>h.R.Contains(e.Location))?Cursors.Hand:Cursors.Default;
 }
 protected override void OnMouseClick(MouseEventArgs e){
  if(e.Button!=MouseButtons.Left)return;
  foreach(var h in hits)if(h.R.Contains(e.Location)){h.Click();Invalidate();break;}
 }
 readonly Color paper=Color.FromArgb(244,244,243),sub=Color.FromArgb(170,178,191),red=Color.FromArgb(249,73,78),panel=Color.FromArgb(28,31,37),line=Color.FromArgb(51,55,63);
 Graphics canvas;
 void Box(int x,int y,int w,int h,Color c){using(var b=new SolidBrush(c))canvas.FillRectangle(b,x,y,w,h);}
 void Txt(string t,int x,int y,int width,int size,Color c,bool bold=false){
  using(var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  using(var b=new SolidBrush(c))
  using(var format=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap}){
   canvas.DrawString(t,f,b,new RectangleF(x,y,width,size*2+6),format);
  }
 }
 void Btn(string label,int x,int y,int w,Action a,bool highlight=false,bool enabled=true){
  Box(x,y,w,42,enabled?(highlight?Color.FromArgb(191,38,49):line):Color.FromArgb(40,42,47));
  Txt(label,x+13,y+10,w-20,15,enabled?paper:Color.FromArgb(126,130,137),true);
  if(enabled)hits.Add(new Hit{R=new Rectangle(x,y,w,42),Click=a});
 }
 void Metric(int x,string label,string value){
  Box(x,144,270,88,panel);Txt(label,x+16,156,240,13,sub,true);Txt(value,x+15,179,240,24,paper,true);
 }
 void PaintDashboard(Graphics g){
  canvas=g;g.Clear(BackColor);g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
  Box(0,0,920,4,red);
  for(int i=0;i<3;i++)using(var b=new SolidBrush(red))g.FillPolygon(b,new[]{new Point(34+i*12,50),new Point(44+i*12,22),new Point(52+i*12,22),new Point(42+i*12,50)});
  Txt("HDE",84,15,105,31,paper,true);Txt("STALWART   /   0.2.0",183,28,270,14,sub,true);
  Btn(pid!=0?"HD2 running":waiting?"Opening Steam...":"Launch HD2",694,17,192,Launch,true,pid==0&&!waiting&&!busy);
  string[] tabs={"Stalwart control","Burst test","Diagnostics","Updates & removal"};
  for(int i=0;i<4;i++){int id=i,x=34+i*216;Txt(tabs[i],x,84,194,16,i==tab?paper:sub,true);
   if(tab==i)Box(x,116,176,3,red);hits.Add(new Hit{R=new Rectangle(x,74,190,44),Click=delegate{if(id!=0&&remaining>0){StopRate();message="F9 cancelled.";}tab=id;}});}
  Box(34,119,852,1,line);
  Metric(34,"GAME STATUS",log.gameState);Metric(325,"STEAM BUILD",log.build);Metric(616,"SESSION TIME",clock);
  Box(34,250,852,280,panel);
  if(tab==0){
   Txt("M-105 Stalwart",54,263,510,25,paper,true);
   Txt("STOCK RATES   /   EXPERIMENTAL",560,272,310,14,red,true);
   Txt("In HD2, bind F6 to the quick weapon function that cycles RPM. Test F6 first.",54,302,816,16,paper);
   Txt("Select the rate you see on the weapon wheel and the rate you want.",54,327,816,15,sub);
   Txt("Current",54,367,110,16,sub,true);Txt("Target",54,419,110,16,sub,true);
   int left=165;
   foreach(int value in new[]{700,850,1150}){
    int rpm=value;
    Btn(rpm+" RPM",left,357,123,delegate{current=rpm;log.Add("rate_observed","User reported "+rpm+" RPM");message="Current rate recorded from your selection.";},current==rpm,remaining==0);
    Btn(rpm+" RPM",left,409,123,delegate{target=rpm;},target==rpm,remaining==0);
    left+=135;
   }
   int count=Rate.Steps(current,target,reverse);
   Btn(reverse?"F6 order   1150 > 850 > 700":"F6 order   700 > 850 > 1150",583,357,280,delegate{reverse=!reverse;},false,remaining==0);
   Btn(remaining>0?"Cancel F9   /   "+(30-age.ElapsedMilliseconds/1000)+" s":count==0?"Arm F9":"Arm F9   /   "+count+" step"+(count==1?"":"s"),583,409,280,Plan,true,remaining>0||(pid!=0&&!busy&&count>0));
   Txt(remaining>0?"F9 armed   /   "+remaining+" step(s). Press F9 once with the Stalwart equipped.":"Click the order to reverse it if F6 cycles the other way. Arm F9 and return to HD2.",54,464,815,15,paper);
   Txt("F9 sends one or two F6 taps. Verify in game. HDE cannot identify the equipped weapon.",54,490,818,15,sub);
  }else if(tab==1){
   Txt("M-105 Stalwart",54,266,510,25,paper,true);
   Txt("RESEARCH ONLY",670,275,205,14,red,true);
   Txt("Choose the matching rate in the game. These labels do not change the weapon.",54,310,816,16,sub);
   int x=54;
   foreach(int m in new[]{700,850,1150}){int mode=m;Btn(mode+" RPM",x,348,135,delegate{refMode=mode;log.Add("manual_reference",mode+" RPM");},m==refMode,!busy);x+=145;}
   Txt("LAST TEST",510,342,335,12,sub,true);Txt(result,510,364,362,18,paper,true);
   Txt("Arm F8, return to HD2 and press F8 just before a sustained burst. Avoid other gunfire.",54,409,810,15,paper);
   Txt("Six seconds of game playback levels only. No audio recording or microphone.",54,435,810,15,sub);
   Btn(armed?"Release F8":"Arm F8",54,472,155,Arm,armed,pid!=0&&!busy);
   Btn("Capture after 5 s",222,472,209,delegate{CaptureBurst(5);},false,pid!=0&&!busy);
   var stats=TrialSummary.For(log.bursts,refMode);
   Txt(refMode+" RPM    "+stats.estimated+" estimates    "+stats.unresolved+" unclear",511,484,350,15,sub);
  }else if(tab==2){
   Txt("Session timeline",54,266,400,24,paper,true);
   Txt(log.samples.Count+" performance samples",590,273,265,15,sub);
   int start=Math.Max(0,log.events.Count-6);
   if(log.events.Count==0)Txt("Waiting for launch or a running HD2 session.",54,326,780,16,sub);
   for(int i=start;i<log.events.Count;i++){
    var row=log.events[i];int y=318+31*(i-start);
    Txt(row.utc.Substring(11,8)+" UTC",54,y,140,14,sub);
    Txt(row.kind.Replace('_',' '),206,y,230,15,paper,true);Txt(row.detail,443,y,410,14,sub);
   }
  }else{
   Txt("Application updates",54,266,605,24,paper,true);
   Txt(updateText,54,307,810,15,sub);Btn(channel==null?"Check for updates":"Install "+channel.version,54,343,221,Check,true,!updating);
   Box(54,402,812,1,line);Txt("Portable app",54,420,490,20,paper,true);
   Txt("Only the running copy is removed. Exports and backups stay.",54,457,563,15,sub);
   Btn("Remove HDE",650,444,205,Remove,false,!updating&&!busy);
  }
  Txt(message,34,546,853,15,paper);
  Box(34,582,852,1,line);Txt("ONE JSON REPORT",34,599,476,13,red,true);
  Txt("Timeline, build, performance and Stalwart measurements",34,620,526,14,sub);
  Btn("Export to Desktop",616,600,270,Export,true,!busy);
 }
}
