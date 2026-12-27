using System;
using System.IO;
using System.Linq;
using System.Text;
class Tests{
 static void Check(bool b,string name){if(!b)throw new Exception(name);}
 static MemoryStream From(string text){return new MemoryStream(Encoding.UTF8.GetBytes(text));}
 static void Main(string[] args){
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
  Console.WriteLine("Passed");
 }
}
