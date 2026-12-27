using System;
using System.IO;
using System.Net;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.Serialization.Json;

public class Channel { public string version,sha256; }
public static class Updates {
 public const string VersionText="0.3.1";
 public const string Owner="SpartanGamesDoesRandomThings";
 static byte[] Read(string url,int limit,string accept) {
  var req=(HttpWebRequest)WebRequest.Create(url);
  req.Accept=accept;req.UserAgent="HDE-Desktop/"+VersionText;req.Timeout=18000;req.ReadWriteTimeout=18000;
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
 public static void Install(Channel c,string path){
  var data=Read(Repo()+"HDE.exe?ref=main",15000000,"application/vnd.github.raw+json");
  if(data.Length<4096 || data[0]!=77 || data[1]!=90 || Hash(data)!=c.sha256)throw new InvalidDataException();
  string tmp=path+"."+Guid.NewGuid().ToString("N")+".exe";
  string backup=path+"."+VersionText+".previous";
  using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))f.Write(data,0,data.Length);
  try{
   if(FileVersionInfo.GetVersionInfo(tmp).ProductVersion!=c.version)throw new InvalidDataException();
   if(File.Exists(backup))throw new IOException("Backup already exists");
   File.Move(path,backup);
   try{File.Move(tmp,path);}catch{File.Move(backup,path);throw;}
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
}
