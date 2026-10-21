using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
namespace DocForge.Build;

public static class Data
{
 public static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
 public static JsonNode Read(string path) => JsonNode.Parse(File.ReadAllText(path)) ?? throw new InvalidDataException(path);
 public static void Write(string path, object value) {
  string json=JsonSerializer.Serialize(value,Json)+"\n";path=Path.GetFullPath(path);Directory.CreateDirectory(Path.GetDirectoryName(path)!);
  string temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try {File.WriteAllText(temporary,json,new UTF8Encoding(false));File.Move(temporary,path,true);}
  finally {if(File.Exists(temporary))File.Delete(temporary);}
 }
 public static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
 public static string HashStream(Stream stream)=>Convert.ToHexStringLower(SHA256.HashData(stream));
 public static string HashFile(string path) { using var stream=File.OpenRead(path);return Convert.ToHexStringLower(SHA256.HashData(stream)); }
 public static string Relative(string root, string path) => Path.GetRelativePath(root,path).Replace('\\','/');
 public static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
 public static IEnumerable<string> Files(string directory) => Directory.Exists(directory) ? Directory.EnumerateFiles(directory,"*",SearchOption.AllDirectories).Order(StringComparer.Ordinal) : [];
 public static IEnumerable<string> Numbered(string directory) => Directory.Exists(directory) ? Directory.EnumerateFiles(directory,"*.json").Where(p=>Regex.IsMatch(Path.GetFileName(p),@"^[0-9]{3}\.json$")).Order(StringComparer.Ordinal) : [];
 public static string Text(JsonNode? node) => node?.GetValue<string>() ?? "";
}
public sealed record CommandResult(int ExitCode,string Output,string Error,bool OutputTruncated=false,bool ErrorTruncated=false);
public static class Commands
{
 static async Task<(string Text,bool Truncated)> Drain(TextReader reader,int limit,CancellationToken token){var text=new StringBuilder();var buffer=new char[4096];bool truncated=false;int count;while((count=await reader.ReadAsync(buffer.AsMemory(),token))>0){int take=Math.Min(count,limit-text.Length);text.Append(buffer,0,take);truncated|=count>take;}if(truncated)text.Append("\n[output truncated]");return(text.ToString(),truncated);}
 public static async Task<CommandResult> Run(string root,string executable,IEnumerable<string> args, CancellationToken token=default,int timeoutSeconds=600, IReadOnlyDictionary<string,string>? environment=null,int captureCharacters=1048576)
 {
  token.ThrowIfCancellationRequested();if(timeoutSeconds is <1 or >4294967)throw new ArgumentOutOfRangeException(nameof(timeoutSeconds));if(captureCharacters<1)throw new ArgumentOutOfRangeException(nameof(captureCharacters));
  var start=new ProcessStartInfo(executable){WorkingDirectory=root,RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false,CreateNoWindow=true};
  foreach(var arg in args) start.ArgumentList.Add(arg);
  if(environment is not null) foreach(var (key,value) in environment) start.Environment[key]=value;
  using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
  using var process=new Process{StartInfo=start}; process.Start();
  var output=Drain(process.StandardOutput,captureCharacters,timeout.Token);var error=Drain(process.StandardError,captureCharacters,timeout.Token);
  try { await process.WaitForExitAsync(timeout.Token);await Task.WhenAll(output,error).WaitAsync(timeout.Token); }
  catch(Exception failure) { try{if(!process.HasExited) process.Kill(true);}catch(InvalidOperationException)when(process.HasExited){} await process.WaitForExitAsync(CancellationToken.None);process.StandardOutput.Dispose();process.StandardError.Dispose();_ = Task.WhenAll(output,error).ContinueWith(t=>{_ = t.Exception;},TaskContinuationOptions.OnlyOnFaulted);if(failure is OperationCanceledException&&!token.IsCancellationRequested)throw new TimeoutException($"{executable} exceeded {timeoutSeconds} seconds.",failure);throw; }
  var result=new CommandResult(process.ExitCode,(await output).Text,(await error).Text,(await output).Truncated,(await error).Truncated);
  if(result.ExitCode!=0) throw new InvalidOperationException($"{executable} exited {result.ExitCode}: {result.Output}\n{result.Error}");
  return result;
 }
 public static string Git(string root,params string[] args)=>Run(root,"git",new[]{"-c","core.longpaths=true"}.Concat(args)).GetAwaiter().GetResult().Output.Trim();
 public static byte[] GitBytes(string root,params string[] args)
 {
  var start=new ProcessStartInfo("git"){WorkingDirectory=root,RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false,CreateNoWindow=true};start.ArgumentList.Add("-c");start.ArgumentList.Add("core.longpaths=true");foreach(string arg in args)start.ArgumentList.Add(arg);
  using var process=Process.Start(start)!;using var data=new MemoryStream();var error=process.StandardError.ReadToEndAsync();process.StandardOutput.BaseStream.CopyTo(data);process.WaitForExit();
  if(process.ExitCode!=0)throw new InvalidOperationException(error.GetAwaiter().GetResult());return data.ToArray();
 }
}
public static class Program
{
 public static async Task<int> Main(string[] args)
 {
  try {
   var options=new BuildArguments(args);string root=options.Root;string command=options.Command;
   string Option(string key,string fallback)=>options.Get(key,fallback);
   switch(command){
    case "requirements-closure": Console.WriteLine("Eligible closures: "+string.Join(", ",ClosureEvidence.Validate(root,Requirements.Read(root)).Order(StringComparer.Ordinal)));break;
    case "requirements": Requirements.Execute(root,options.Has("--generate"));break;
    case "evidence-index": Data.Write(options.PathOption("--output","iterations/evidence-index.json"),EvidenceIndex.Generate(root));break;
    case "audit": HistoricalAudit.Execute(root,Option("--ref",HistoricalAudit.Frozen));break;
    case "capture": Verification.Capture(root,options.PathOption("--directory","build/verification/current"));break;
    case "source-check": Verification.Check(root,options.PathOption("--directory","build/verification/current"));break;
    case "report": return Verification.Report(options.PathOption("--directory","build/verification/current"));
    case "verify-artifacts": Verification.VerifyArtifacts(options.PathOption("--directory","build/verification/current"));break;
    case "documentation": Documentation.Check(root);break;
    case "release-pair": await ReleasePair.Execute(root,options.PathOption("--directory",Path.Combine("build/release-pair",Guid.NewGuid().ToString("N"))),Option("--baseline-ref",ReleasePair.Baseline),options.Jobs);break;
    default: Console.WriteLine("DocForge C# build helpers: requirements-closure, requirements [--generate], evidence-index [--output FILE], audit [--ref SHA], documentation, capture/source-check/report/verify-artifacts --directory DIR, release-pair [--jobs N]. All accept --root DIR.");return command=="help"?0:2;
   }
   Console.WriteLine($"PASS: {command}");return 0;
  } catch(ArgumentException error){Console.Error.WriteLine(error.Message);return 2;} catch(Exception error){Console.Error.WriteLine(error.ToString());return 1;}
 }
}
