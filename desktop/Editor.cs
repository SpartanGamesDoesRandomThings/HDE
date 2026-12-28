using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;

public class Edit {public string id,shodan; public double value;}
public class Reading {
 public int seq,elapsed_ms; public int? scene_code;
 public string kind,id,status;
 public double? requested_value,observed_value,first_pre_edit_effective,sdk_effective_baseline;
 public bool? accepted;
}
public class Capture {public string schema; public int dropped_oldest;public Reading[] events;}
public class Pair { public string key; public object value; }
public class Preset {
 public string format="hd2r-editor-preset",name="HDE",description="HDE draft";
 public int version=1;
 public List<Pair> fields=new List<Pair>();
 public Dictionary<string,double> hellforgeExpansion=new Dictionary<string,double>();
}
public class Catalog {
 public Dictionary<string,string[]> rows=new Dictionary<string,string[]>();
 public Dictionary<string,string> sh=new Dictionary<string,string>(),standard=new Dictionary<string,string>();
 public Dictionary<string,double> draft=new Dictionary<string,double>();
 public Dictionary<string,Reading> last=new Dictionary<string,Reading>();
 public List<Reading> history=new List<Reading>();
 public string source="None";
 public static CultureInfo Inv=CultureInfo.InvariantCulture;
 public static string Str(double n){return n.ToString("R",Inv);}
 public Catalog(){
  using(var raw=typeof(Catalog).Assembly.GetManifestResourceStream("fields.gz"))
  using(var sr=new StreamReader(new GZipStream(raw,CompressionMode.Decompress))){
   string line;
   while((line=sr.ReadLine())!=null){
    var r=line.Split(new[]{'\t'});rows.Add(r[3],r);
    if(r[10]!="")sh.Add(r[10],r[3]);
    if(r[11]!="")standard[r[11]]=standard.ContainsKey(r[11])?null:r[3];
   }
  }
 }
 public static bool Valid(string[] r,double n){
  if(double.IsNaN(n)||double.IsInfinity(n)||r[4]=="u64")return false;
  if(r[4]=="raw")return Math.Abs(n)<=9007199254740991d;
  if(r[4]=="f32"){if(Math.Abs(n)>float.MaxValue)return false;}
  else if(n!=Math.Truncate(n)||n<(r[4]=="i32"?int.MinValue:0)||n>(r[4]=="i32"?2147483647d:r[4]=="u8"?255d:r[4]=="u16"?65535d:4294967295d))return false;
  return (r[5]==""||n>=double.Parse(r[5],Inv))&&(r[6]==""||n<=double.Parse(r[6],Inv));
 }
 static DataContractJsonSerializer Json(Type type){
  return new DataContractJsonSerializer(type,new DataContractJsonSerializerSettings{UseSimpleDictionaryFormat=true,MaxItemsInObjectGraph=3000000});
 }
 public static T Read<T>(Stream stream){return (T)Json(typeof(T)).ReadObject(stream);}
 public List<Edit> Edits(){return draft.Select(k=>new Edit{id=k.Key,value=k.Value,shodan=rows[k.Key][10]}).ToList();}
 public int Save(Stream stream,bool txt){
  if(!txt){
   var extras=draft.Where(x=>!x.Key.StartsWith("SSEO|")).ToDictionary(x=>x.Key,x=>x.Value);
   if(extras.Count==0)throw new InvalidDataException("These fields are SHODAN only. Save as TXT.");
   Json(typeof(Preset)).WriteObject(stream,new Preset{hellforgeExpansion=extras});return extras.Count;
  }
  var lines=new List<string>{"name HDE "+DateTime.Now.ToString("yyyyMMdd-HHmmss")};
  foreach(var e in Edits())if(e.shodan!="")lines.Add(e.shodan+" "+Str(e.value));
  if(lines.Count<=1)throw new InvalidDataException("No unambiguous SHODAN mappings.");
  var bytes=Encoding.UTF8.GetBytes(string.Join("\r\n",lines)+"\r\n");stream.Write(bytes,0,bytes.Length);return lines.Count-1;
 }
 public string Import(Stream stream,bool txt){
  var next=new Dictionary<string,double>();int skip=0;
  Action<string,double> add=(k,n)=>{if(k!=null&&(!k.StartsWith("SSEO|")||txt)&&rows.ContainsKey(k)&&Valid(rows[k],n))next[k]=n;else skip++;};
  if(txt){
   using(var reader=new StreamReader(stream)){
    string line;
    while((line=reader.ReadLine())!=null){
     string str=line.Split(new[]{'#'})[0].Trim();
     if(str==""||str.StartsWith("name ")||str.StartsWith("desc "))continue;
     var a=Regex.Split(str,@"\s+");string id;double v;
     if(a.Length==3&&Regex.IsMatch(a[0],"^[0-9A-Fa-f]{16}$")&&Regex.IsMatch(a[1],"^[A-Za-z0-9_]{1,128}$")&&double.TryParse(a[2],NumberStyles.Float,Inv,out v)){
      string hash=a[0].ToUpperInvariant(),key=hash+" "+a[1];
      if(!sh.TryGetValue(key,out id)){
       id="SSEO|"+hash+"|"+a[1];
       rows[id]=new[]{"SHODAN only",hash,a[1],id,"raw","","","","offline","?",key,""};
      }
      add(id,v);
     }
     else skip++;
    }
   }
  }else{
   var p=Read<Preset>(stream);
   if(p.format!="hd2r-editor-preset"||p.version!=1||p.fields==null)throw new InvalidDataException("Expected an HFE preset.");
   foreach(var pair in p.fields){
    string id;
    if(pair!=null&&pair.key!=null&&standard.TryGetValue(pair.key,out id)&&pair.value is ValueType&&!(pair.value is bool))add(id,Convert.ToDouble(pair.value,Inv));else skip++;
   }
   if(p.hellforgeExpansion!=null)foreach(var kv in p.hellforgeExpansion)add(kv.Key,kv.Value);
  }
  foreach(var kv in next)draft[kv.Key]=kv.Value;
  return next.Count+" merged into draft, "+skip+" skipped. No game writes.";
 }
 public class Group {public string schema;public Tuner[] tuners;}
 public class Tuner {public string id,item,name,category,unit,timing; public int storage_type;public double? min,max;}
 public static Dictionary<string,string[]> ExtraFields(string path){
  var extra=new Dictionary<string,string[]>();
  string[] types={"","u8","u16","u32","i32","f32","u64"};
  long size=0;
  using(var f=File.OpenRead(path))
  using(var z=new ZipArchive(f,ZipArchiveMode.Read)){
   foreach(var e in z.Entries){
    if(!e.FullName.Replace('\\','/').Contains("catalog/categories/")||!e.Name.EndsWith(".json"))continue;
    if(e.Length>4194304||(size+=e.Length)>180000000)throw new InvalidDataException("Catalog size limit exceeded.");
    Group g;using(var data=e.Open())g=Read<Group>(data);
    if(g.schema!="hfe.catalog.category.v2"||g.tuners==null)continue;
    foreach(var t in g.tuners){
     if(t.id==null||t.storage_type<1||t.storage_type>6||t.id.StartsWith("SSEO|"))continue;
     extra[t.id]=new[]{"Archive / "+t.category,t.item??"",t.name??"",t.id,types[t.storage_type],t.min.HasValue?Str(t.min.Value):"",t.max.HasValue?Str(t.max.Value):"",t.unit??"",t.timing??"","?","",""};
    }
   }
  }
  return extra;
 }
 public static Capture Load(string path){
  using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
   if(path.EndsWith(".zip",StringComparison.OrdinalIgnoreCase)){
    using(var z=new ZipArchive(f,ZipArchiveMode.Read)){
     var e=z.Entries.Single(x=>x.Name=="session-events.json");
     if(e.Length>33554432)throw new InvalidDataException();
     using(var data=e.Open())return Read<Capture>(data);
    }
   }
   if(f.Length>33554432)throw new InvalidDataException();
   return Read<Capture>(f);
  }
 }
 public string Observe(Capture c,string origin){
  if(c.schema!="hfe.session.events.v2"||c.events==null)throw new InvalidDataException("Expected HFE session events v2.");
  var events=c.events.Where(x=>x!=null&&x.id!=null&&(x.kind=="tuner_readback"||x.kind=="reset_readback"||x.kind=="pre_edit_readback")).OrderBy(x=>x.seq).ToList();
  var result=new Dictionary<string,Reading>();
  foreach(var x in events)result[x.id]=x;
  history=events;last=result;source=origin;
  return origin+" | "+events.Count(x=>x.status=="matched")+" matched, "+events.Count(x=>x.status=="mismatch")+" mismatched, "+events.Count(x=>!x.observed_value.HasValue)+" unavailable, "+c.dropped_oldest+" dropped";
 }
}
