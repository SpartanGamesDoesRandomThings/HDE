using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Text;
public class AuditRow {
 public string id,status,gameplay_status,request_check,phase;
 public double? observed_value,hfe_requested_value,sdk_effective_baseline;
}
public class PageData {public string schema,phase;public AuditRow[] rows;}
public class Audit {
 public Dictionary<string,AuditRow> latest=new Dictionary<string,AuditRow>();
 public List<AuditRow> requests=new List<AuditRow>();
 public int pages;
 public void Add(string line){
  if(line.Length>2097152)throw new InvalidDataException();
  PageData p;
  using(var m=new MemoryStream(Encoding.UTF8.GetBytes(line)))p=Catalog.Read<PageData>(m);
  if(p.schema!="hfe.research.audit.v2"||p.rows==null)throw new InvalidDataException();
  foreach(var r in p.rows){
   if(r==null||String.IsNullOrEmpty(r.id))continue;
   r.phase=p.phase;latest[r.id]=r;
   if(r.hfe_requested_value.HasValue)requests.Add(r);
  }
  pages++;
 }
 public static Audit Archive(string path){
  var a=new Audit();
  using(var f=File.OpenRead(path))
  using(var z=new ZipArchive(f,ZipArchiveMode.Read)){
   var entry=z.Entries.SingleOrDefault(e=>e.Name=="research-values.jsonl");
   if(entry==null)return a;
   if(entry.Length>256L*1024*1024)throw new InvalidDataException("Audit exceeds 256 MiB.");
   using(var r=new StreamReader(entry.Open())){
    string line;while((line=r.ReadLine())!=null)if(line.Length>0)a.Add(line);
   }
  }
  return a;
 }
 long offset;
 public bool Tail(string path){
  if(!File.Exists(path))return false;
  using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
   if(f.Length<offset){offset=0;latest.Clear();requests.Clear();pages=0;}
   if(f.Length==offset)return false;
   f.Position=offset;
   int before=pages;
   using(var m=new MemoryStream()){
    int ch;
    while(pages-before<20&&(ch=f.ReadByte())!=-1){
     if(ch==10){
      if(m.Length>0)Add(Encoding.UTF8.GetString(m.ToArray()).TrimStart('\uFEFF'));
      offset=f.Position;m.SetLength(0);
     }else m.WriteByte((byte)ch);
     if(m.Length>2097152)throw new InvalidDataException();
    }
   }
   return pages!=before;
  }
 }
}
