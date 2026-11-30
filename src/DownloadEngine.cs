using System.Diagnostics;
using System.IO;
namespace Downloader;
public sealed class DownloadEngine
{
 public static string Tool(string name) { var local=Path.Combine(AppContext.BaseDirectory,name+".exe"); return File.Exists(local)?local:name; }
 public async Task<int> RunAsync(IEnumerable<string> args, Action<string> output, CancellationToken token)
 {
  var info=new ProcessStartInfo(Tool("yt-dlp")) { UseShellExecute=false, RedirectStandardOutput=true, RedirectStandardError=true, CreateNoWindow=true };
  foreach(var arg in args) info.ArgumentList.Add(arg);
  using var p=new Process { StartInfo=info };
  p.OutputDataReceived+=(_,e)=>{if(e.Data!=null) output(e.Data);};
  p.ErrorDataReceived+=(_,e)=>{if(e.Data!=null) output(e.Data);};
  p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
  using var registration=token.Register(()=>{try{if(!p.HasExited)p.Kill(true);}catch(InvalidOperationException){}});
  await p.WaitForExitAsync(); p.WaitForExit(); token.ThrowIfCancellationRequested(); return p.ExitCode;
 }
}