using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading;
using System.Runtime.InteropServices;

// Windows Core Audio. Read only the HD2 session meter across active playback devices.
[ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Devices {}
[ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDevices {void Enum(int flow,uint state,out IDeviceCollection devices);void Default(int flow,int role,out IDevice device);}
[ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDeviceCollection {void Count(out uint n);void At(uint index,out IDevice device);}
[ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDevice {void Activate(ref Guid iid,int ctx,IntPtr pp,[MarshalAs(UnmanagedType.IUnknown)]out object manager);}
[ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IManager {void GetControl();void GetVolume();void Sessions(out ISessions sessions);}
[ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ISessions {void Count(out int n);void At(int n,[MarshalAs(UnmanagedType.IUnknown)]out object session);}
[ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ISession {void State(out int state);void Name();void Rename();void Icon();void SetIcon();void Group();void SetGroup();void Register();void Unregister();void Identifier();void Instance();void Pid(out uint pid);}
[ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPeak {void GetPeakValue(out float value);}
static class Meter {
 [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
 [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
 public static Burst Read(int pid,Func<bool> cancel) {
  var objects=new List<object>();bool fine=false;
  var meters=new List<IPeak>();
  var samples=new List<PointSample>();
  int failures=0;uint endpoints=0;
  var started=Log.Now();
  Burst result;
  try{
   var list=(IDevices)new Devices(); objects.Add(list);
   IDeviceCollection devices;list.Enum(0,1,out devices);objects.Add(devices);
   devices.Count(out endpoints);
   for(uint j=0;j<endpoints && !cancel();j++){
    try{
     IDevice dev; devices.At(j,out dev);objects.Add(dev);
     object m;Guid id=typeof(IManager).GUID;dev.Activate(ref id,23,IntPtr.Zero,out m);objects.Add(m);
     ISessions sessions;((IManager)m).Sessions(out sessions);objects.Add(sessions);
     int n;sessions.Count(out n);
     for(int i=0;i<n;i++){
      try{
       object session;sessions.At(i,out session);objects.Add(session);
       uint p;((ISession)session).Pid(out p);
       if(p!=pid)continue;
       int state;((ISession)session).State(out state);
       if(state==1)meters.Add((IPeak)session);
      }catch(COMException){failures++;}
     }
    }catch(COMException){failures++;}
   }
   int matching=meters.Count;
   if(matching==0)result=new Burst{result="No active HD2 session"};
   else{
    fine=timeBeginPeriod(1)==0;
    started=Log.Now();
    var watch=Stopwatch.StartNew();
    while(watch.ElapsedMilliseconds<6000 && !cancel() && meters.Count>0){
     float peak=0;
     for(int k=meters.Count-1;k>=0;k--){
      try{float v;meters[k].GetPeakValue(out v);peak=Math.Max(peak,v);}
      catch(COMException){meters.RemoveAt(k);failures++;}
     }
     samples.Add(new PointSample((int)watch.ElapsedMilliseconds,(int)Math.Round(peak*1000)));
     Thread.Sleep(3);
    }
    result=meters.Count==0?new Burst{result="Playback disconnected"}:Burst.Analyze(samples);
   }
   result.gameAudioSessions=matching;
  }catch(Exception e){result=new Burst{result="Meter error "+e.HResult.ToString("X8")};}
  finally{
   if(fine)timeEndPeriod(1);
   for(int j=objects.Count-1;j>=0;j--){
    try{if(Marshal.IsComObject(objects[j]))Marshal.ReleaseComObject(objects[j]);}
    catch(Exception){failures++;}
   }
  }
  result.utc=started; result.activeOutputs=(int)endpoints;result.meterErrors=failures;
  return result;
 }
}
