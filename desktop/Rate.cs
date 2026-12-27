using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Diagnostics;

public static class Rate {
 public static int Steps(int from,int to,bool reverse){
  int[] modes={700,850,1150};
  int a=Array.IndexOf(modes,from),b=Array.IndexOf(modes,to);
  return a<0||b<0?0:((reverse?a-b:b-a)+3)%3;
 }
 // INPUT on Windows x64. The union starts at byte 8.
 [StructLayout(LayoutKind.Explicit,Size=40)]
 struct Input {
  [FieldOffset(0)] public uint type;
  [FieldOffset(10)] public ushort scan;
  [FieldOffset(12)] public uint flags;
 }
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")] static extern uint SendInput(uint count,Input[] inputs,int size);
 static bool Send(bool up){
  var stroke=new Input{type=1,scan=0x40,flags=up?10u:8u}; // F6
  return SendInput(1,new[]{stroke},Marshal.SizeOf(typeof(Input)))==1;
 }
 public static bool Allowed(int game,uint foreground,bool occupied,bool expired){
  return game>0 && foreground==game && !occupied && !expired;
 }
 public static string Tap(int game,Stopwatch age){
  uint foreground;
  bool held=false;
  foreach(int key in new[]{0x75,16,17,18,91,92})held|=GetAsyncKeyState(key)<0;
  GetWindowThreadProcessId(GetForegroundWindow(),out foreground);
  if(!Allowed(game,foreground,held,age.ElapsedMilliseconds>=30000))
   return "Cancelled. Focus HD2, release modifiers and F6, then arm again.";
  if(!Send(false))return "Windows rejected F6. No change confirmed.";
  bool released=false;
  try{Thread.Sleep(65);}finally{released=Send(true)||Send(true);}
  return released?null:"F6 release failed. Press and release F6 manually.";
 }
}
