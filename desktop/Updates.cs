using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.Serialization.Json;

public class Channel { public string version,sha256; }
public static class Updates {
 public const string VersionText="0.3.2";
 public const string Owner="SpartanGamesDoesRandomThings";
 static byte[] Read(string url,int limit,string accept) {
  var req=(HttpWebRequest)WebRequest.Create(url);
  req.Accept=accept;req.UserAgent="HDE-Desktop/"+VersionText;req.Timeout=18000;req.ReadWriteTimeout=18000;
  req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
  using(var response=req.GetResponse())
  using(var stream=response.GetResponseStream())
  using(var buf=new MemoryStream()){
   if(response.ResponseUri.Scheme!="https"||response.ResponseUri.Host!="api.github.com")throw new InvalidDataException();
   byte[] bytes=new byte[16384];int n;
   while((n=stream.Read(bytes,0,bytes.Length))>0){if(buf.Length+n>limit)throw new InvalidDataException();buf.Write(bytes,0,n);}
   return buf.ToArray();
  }
 }
 static string Repo(){
  string body=Encoding.UTF8.GetString(Read("https://api.github.com/repositories/1513571640",100000,"application/vnd.github+json"));
  var m=Regex.Match(body,"\"full_name\"\\s*:\\s*\"([a-zA-Z0-9_.-]+/[a-zA-Z0-9_.-]+)\"");
  if(!m.Success||!m.Groups[1].Value.StartsWith(Owner+"/",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
  return "https://api.github.com/repos/"+m.Groups[1].Value+"/contents/desktop/";
 }
 public static Channel Check(){
  byte[] data=Read(Repo()+"channel.json?ref=main",4096,"application/vnd.github.raw+json");
  using(var mem=new MemoryStream(data)){
   var c=(Channel)new DataContractJsonSerializer(typeof(Channel)).ReadObject(mem);
   if(!Regex.IsMatch(c.version,@"^\d+\.\d+\.\d+$")||!Regex.IsMatch(c.sha256,"^[0-9a-f]{64}$"))throw new InvalidDataException();
   return new Version(c.version)>new Version(VersionText)?c:null;
  }
 }
 public static string Hash(byte[] data){
  using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(data)).Replace("-","").ToLowerInvariant();
 }
 public static byte[] Download(Channel c){
  var data=Read(Repo()+"HDE.exe?ref=main",15000000,"application/vnd.github.raw+json");
  Verify(data,c.sha256);return data;
 }
 public static void Verify(byte[] data,string digest){
  if(data.Length<4096||data[0]!=77||data[1]!=90||Hash(data)!=digest)
   throw new InvalidDataException("The package does not match the published checksum. Check for updates again.");
 }
 public static string State(string token){
  if(!Regex.IsMatch(token,"^[a-f0-9]{32}$"))throw new InvalidDataException("Invalid session.");
  return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HDE","Restart-"+token+".json");
 }
 static string Name(string token,string state){return @"Local\HDE-"+token+"-"+state;}
 static string Suffix(string token){return "."+token+".updater.exe";}
 static Process Run(string file,string args){
  return Process.Start(new ProcessStartInfo(file,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(file)});
 }
 public static void Prepare(string path,Channel c,byte[] data,RestartState state){
  Verify(data,c.sha256);
  string token=Guid.NewGuid().ToString("N"),helper=path+Suffix(token);
  string snapshot=State(token);
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(snapshot));
   state.Save(snapshot);
   using(var f=new FileStream(helper,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(data,0,data.Length);f.Flush(true);}
   if(FileVersionInfo.GetVersionInfo(helper).ProductVersion!=c.version)throw new InvalidDataException("Downloaded version differs from the release.");
   using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,Name(token,"ready")))
   using(var allow=new EventWaitHandle(false,EventResetMode.ManualReset,Name(token,"allow")))
   using(var self=Process.GetCurrentProcess())
   using(var proc=Run(helper,"--handoff "+token+" "+self.Id)){
    if(!ready.WaitOne(15000)||proc.HasExited)throw new IOException("The restart helper could not open. HDE is still running.");
    allow.Set();
   }
  }catch{TryDelete(snapshot);TryDelete(helper);throw;}
 }
 public static void Swap(string path,string replacement,string backup,string expected){
  Verify(File.ReadAllBytes(replacement),expected);
  if(File.Exists(backup))throw new IOException("Backup name already used.");
  File.Replace(replacement,path,backup);
 }
 static void TryDelete(string path){try{File.Delete(path);}catch{}}
 public static void Handoff(string token,int parent){
  string helper=Application.ExecutablePath,suffix=Suffix(token);
  if(!helper.EndsWith(suffix,StringComparison.OrdinalIgnoreCase))return;
  string path=helper.Substring(0,helper.Length-suffix.Length);
  string stage=helper+".new",backup=path+"."+token+".previous";
  bool swapped=false,launched=false;
  try{
   var state=RestartState.Load(State(token));
   if(state.next!=VersionText||!path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return;
   using(var old=Process.GetProcessById(parent))
   using(var ready=EventWaitHandle.OpenExisting(Name(token,"ready")))
   using(var allow=EventWaitHandle.OpenExisting(Name(token,"allow"))){
    if(!string.Equals(old.MainModule.FileName,path,StringComparison.OrdinalIgnoreCase))return;
    ready.Set();if(!allow.WaitOne(20000))return;
    if(!old.WaitForExit(30000))throw new IOException("Close HDE and retry the update.");
   }
   File.Copy(helper,stage);
   Swap(path,stage,backup,state.hash);swapped=true;
   using(var shown=new EventWaitHandle(false,EventResetMode.ManualReset,Name(token,"shown")))
   using(var child=Run(path,"--resume "+token)){
    launched=true;
    for(int n=0;n<240;n++){
     if(shown.WaitOne(250))return;
     if(child.HasExited){launched=false;throw new IOException("The updated application exited before displaying the editor.");}
    }
    MessageBox.Show("HDE started but has not confirmed its window. Check the running version. Your backup is at "+backup,"HDE update");
   }
  }catch(Exception e){
   string error=e.Message;
   if(!launched){
    try{
     if(swapped)File.Replace(backup,path,null);
     if(File.Exists(path)&&Process.GetProcessesByName(Path.GetFileNameWithoutExtension(path)).Length==0)
      using(Run(path,"--rollback "+token)){}
    }catch(Exception ex){error+="\n"+ex.Message;}
   }
   MessageBox.Show(error+"\nCheck your original copy at "+path,"HDE update failed");
  }finally{TryDelete(stage);}
 }
 public static void Confirm(string token){
  try{using(var e=EventWaitHandle.OpenExisting(Name(token,"shown")))e.Set();}catch(WaitHandleCannotBeOpenedException){}
  string helper=Application.ExecutablePath+Suffix(token);
  ThreadPool.QueueUserWorkItem(delegate{
   for(int n=0;n<40&&File.Exists(helper);n++){Thread.Sleep(250);TryDelete(helper);}
  });
 }
}
public class RestartState {
 public string prior,next,hash,query,category,field,input,watch;
 public bool dirty;
 public List<string[]> fields=new List<string[]>();
 public Log session;
 static DataContractJsonSerializer Codec(){return new DataContractJsonSerializer(typeof(RestartState),new DataContractJsonSerializerSettings{MaxItemsInObjectGraph=12000000});}
 public void Save(string path){
  using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){Codec().WriteObject(f,this);f.Flush(true);}
 }
 public static RestartState Load(string path){
  using(var f=File.OpenRead(path))return (RestartState)Codec().ReadObject(f);
 }
 public void Restore(Catalog db){
  foreach(var r in fields)if(r.Length==12&&!db.rows.ContainsKey(r[3]))db.rows.Add(r[3],r);
  foreach(var e in session.edits){
   if(!db.rows.ContainsKey(e.id)||!Catalog.Valid(db.rows[e.id],e.value))throw new InvalidDataException("A draft field is incompatible with this version.");
   db.draft[e.id]=e.value;
  }
  db.source=session.captureSource;db.history=session.readbacks;
  foreach(var r in db.history)if(r.id!=null)db.last[r.id]=r;
 }
}
