using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;

internal static class Startup {
 static string file;
 static bool failed;
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int MessageBoxW(IntPtr owner,string message,string title,uint flags);
 public static void Log(string msg){
  try{
   if(file==null){
    string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HDE");
    Directory.CreateDirectory(dir);file=Path.Combine(dir,"startup.log");
    if(File.Exists(file)&&new FileInfo(file).Length>131072)File.Copy(file,file+".previous",true);
    if(File.Exists(file)&&new FileInfo(file).Length>131072)File.WriteAllText(file,"");
   }
   File.AppendAllText(file,DateTime.UtcNow.ToString("o")+"   "+msg+Environment.NewLine);
  }catch{}
 }
 public static void Error(Exception e){
  Log(e.ToString());
  if(failed)return;failed=true;
  try{MessageBoxW(IntPtr.Zero,e.GetBaseException().Message+"\n\nDiagnostic log\n"+file,"HDE "+Updates.VersionText+" error",0x10010);}catch{}
 }
 [STAThread]
 static void Main(string[] args){
  try{
   Log("Starting HDE "+Updates.VersionText+" on CLR "+Environment.Version);
   AppDomain.CurrentDomain.UnhandledException+=delegate(object sender,UnhandledExceptionEventArgs e){Error(e.ExceptionObject as Exception??new Exception("Unknown runtime error"));};
   Run(args);
  }catch(Exception e){Error(e);Environment.ExitCode=1;}
 }
 static void Run(string[] args){
  Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
  App.RunEditor(args);
 }
}
