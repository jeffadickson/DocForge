using System.Diagnostics;
using System.Text;
namespace DocForge;
public sealed record ExternalCommand(string Executable, IReadOnlyList<string> Arguments, string Directory, TimeSpan Timeout, Action<string>? Log = null, int CaptureCharacters = 1024 * 1024, IReadOnlyList<string>? SensitiveValues = null);
public sealed record ExternalResult(int? ExitCode, string Output, string Error, bool TimedOut, bool Cancelled, bool Truncated, bool Redacted = false);
public static class ExternalProcess
{
 public static async Task<ExternalResult> RunAsync(ExternalCommand command, CancellationToken token)
 {
  token.ThrowIfCancellationRequested();
  if (!Directory.Exists(command.Directory)) throw new DocForgeException("DOC_PROCESS_DIRECTORY", "Process working directory does not exist.", operational: true);
  if (command.Timeout <= TimeSpan.Zero || command.CaptureCharacters < 1) throw new DocForgeException("DOC_PROCESS_LIMIT", "Process timeout and output budget must be positive.");
  var info = new ProcessStartInfo(command.Executable) { WorkingDirectory = command.Directory, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
  foreach (string argument in command.Arguments) info.ArgumentList.Add(argument);
  using var child = new Process { StartInfo = info };
  try { if (!child.Start()) throw new IOException("Process did not start."); }
  catch (Exception error) when (error is IOException or System.ComponentModel.Win32Exception) { throw new DocForgeException("DOC_PROCESS_LAUNCH", error.Message, operational: true); }
  using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token); deadline.CancelAfter(command.Timeout);
  using var drain = new CancellationTokenSource(); var gate = new object();
  async Task<(string Text,bool Truncated,bool Redacted)> Pump(StreamReader reader)
  {
   var captured = new StringBuilder(); bool truncated = false; char[] buffer = new char[4096]; var filter=new StreamingRedactor(command.SensitiveValues??[]);
   void Accept(string value) { if(value.Length==0)return; if(command.Log is not null)lock(gate)command.Log(value); int keep=Math.Min(value.Length,Math.Max(0,command.CaptureCharacters-captured.Length)); captured.Append(value.AsSpan(0,keep)); if(keep<value.Length)truncated=true; }
   try {
    while (true) {
     int count = await reader.ReadAsync(buffer.AsMemory(), drain.Token); if (count == 0) break;
     Accept(filter.Transform(new string(buffer,0,count)));
    }
   }
   catch (OperationCanceledException) { truncated = true; }
   catch (IOException) { truncated = true; }
   Accept(filter.Transform("",true)); return (captured.ToString(),truncated,filter.Redacted);
  }
  var stdout = Pump(child.StandardOutput); var stderr = Pump(child.StandardError); bool timedOut = false, cancelled = false;
  try { await child.WaitForExitAsync(deadline.Token); }
  catch (OperationCanceledException) {
   cancelled = token.IsCancellationRequested; timedOut = !cancelled;
   try { if (!child.HasExited) child.Kill(true); } catch (InvalidOperationException) { }
   catch (System.ComponentModel.Win32Exception error) { throw new DocForgeException("DOC_PROCESS_CANCEL", error.Message, operational: true); }
   await child.WaitForExitAsync(CancellationToken.None);
  }
  var pumps = Task.WhenAll(stdout, stderr);
  if (await Task.WhenAny(pumps, Task.Delay(TimeSpan.FromSeconds(5), CancellationToken.None)) != pumps) drain.Cancel();
  var output = await stdout; var errorOutput = await stderr;
  return new(child.ExitCode, output.Text, errorOutput.Text, timedOut, cancelled, output.Truncated || errorOutput.Truncated,output.Redacted || errorOutput.Redacted);
 }
}
