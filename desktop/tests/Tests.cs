using System;
using System.Drawing;
using System.IO;
using System.Collections.Generic;
using System.Runtime.Serialization.Json;
using System.Diagnostics;
class Test{
 static void Assert(bool p){if(!p)throw new Exception("Test failed");}
 static void Main(){
  Console.WriteLine(FileVersionInfo.GetVersionInfo("HDE.exe").ProductVersion);
  foreach(int speed in new[]{700,850,1150,500,425,350,0,-1}){
   var rnd=new Random(999);
   var frames=new List<PointSample>();
   for(int t=0;t<6000;t+=3+rnd.Next(3)){
    int tick=t/10*10;
    int v=speed<0?rnd.Next(700):0;
    if(speed>0&&t>300&&t<5400)v=(int)(730*Math.Exp(-(tick%(60000.0/speed))/21))+rnd.Next(65);
    frames.Add(new PointSample(t,v));
   }
   var result=Burst.Analyze(frames);Console.WriteLine(speed+" -> "+result.estimatedRpm+" "+result.result+" score "+result.score+" gap "+result.gap);
   Assert(result.nearestMode==(speed>=560?speed:0));
   if(speed<560)Assert(result.estimatedRpm==0);
   if(speed==850){
    frames.RemoveAll(pt=>pt.ms>2400 && pt.ms<2600);
    var broken=Burst.Analyze(frames);
    Assert(broken.estimatedRpm==0&&broken.maxSampleGapMs>=200);
   }
  }
  var log=new Log();log.Add("launch_requested","test");log.SampleGame(Process.GetCurrentProcess());
  log.bursts.Add(new Burst{referenceRpm=850,nearestMode=850,estimatedRpm=848});
  log.bursts.Add(new Burst{referenceRpm=850,nearestMode=700,estimatedRpm=700});
  log.bursts.Add(new Burst{referenceRpm=850});
  log.bursts.Add(new Burst{referenceRpm=700,nearestMode=700,estimatedRpm=702});
  var file=log.Export("..");
  using(var f=File.OpenRead(file)){
   var check=(Log)new DataContractJsonSerializer(typeof(Log)).ReadObject(f);
   Assert(check.comparison.Count==3 && check.comparison[2].medianRpm==null);
   var group=check.comparison[1];
   Assert(group.medianRpm==774 && group.matched==1 && group.unresolved==1 && group.estimated==2 && group.attempts==3);
   Assert(check.samples.Count==1&&check.events.Count==1&&check.target=="M-105 Stalwart");
  }
  File.Delete(file);
  Assert(Log.Field("\"buildid\"     \"987\"","buildid")=="987");
  Console.WriteLine("Session JSON, Steam manifest and cadence tests passed.");
 }
}
