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
 public static void Write(string path, object value) { Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!); File.WriteAllText(path, JsonSerializer.Serialize(value, Json) + "\n", new UTF8Encoding(false)); }
 public static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
 public static string HashFile(string path) => Hash(File.ReadAllBytes(path));
 public static string Relative(string root, string path) => Path.GetRelativePath(root,path).Replace('\\','/');
 public static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
 public static IEnumerable<string> Files(string directory) => Directory.Exists(directory) ? Directory.EnumerateFiles(directory,"*",SearchOption.AllDirectories).Order(StringComparer.Ordinal) : [];
 public static IEnumerable<string> Numbered(string directory) => Directory.Exists(directory) ? Directory.EnumerateFiles(directory,"*.json").Where(p=>Regex.IsMatch(Path.GetFileName(p),@"^\d{3}\.json$")).Order(StringComparer.Ordinal) : [];
 public static string Text(JsonNode? node) => node?.GetValue<string>() ?? "";
}
public sealed record CommandResult(int ExitCode,string Output,string Error);
public static class Commands
{
 public static async Task<CommandResult> Run(string root,string executable,IEnumerable<string> args, CancellationToken token=default,int timeoutSeconds=600, IReadOnlyDictionary<string,string>? environment=null)
 {
  token.ThrowIfCancellationRequested();
  var start=new ProcessStartInfo(executable){WorkingDirectory=root,RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false,CreateNoWindow=true};
  foreach(var arg in args) start.ArgumentList.Add(arg);
  if(environment is not null) foreach(var (key,value) in environment) start.Environment[key]=value;
  using var process=new Process{StartInfo=start}; process.Start();
  var output=process.StandardOutput.ReadToEndAsync();var error=process.StandardError.ReadToEndAsync();
  using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
  try { await process.WaitForExitAsync(timeout.Token); }
  catch { if(!process.HasExited) process.Kill(true); await process.WaitForExitAsync(CancellationToken.None);await Task.WhenAll(output,error);throw; }
  var result=new CommandResult(process.ExitCode,await output,await error);
  if(result.ExitCode!=0) throw new InvalidOperationException($"{executable} exited {result.ExitCode}: {result.Output}\n{result.Error}");
  return result;
 }
 public static string Git(string root,params string[] args)=>Run(root,"git",args).GetAwaiter().GetResult().Output.Trim();
 public static byte[] GitBytes(string root,params string[] args)
 {
  var start=new ProcessStartInfo("git"){WorkingDirectory=root,RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false,CreateNoWindow=true};foreach(string arg in args)start.ArgumentList.Add(arg);
  using var process=Process.Start(start)!;using var data=new MemoryStream();var error=process.StandardError.ReadToEndAsync();process.StandardOutput.BaseStream.CopyTo(data);process.WaitForExit();
  if(process.ExitCode!=0)throw new InvalidOperationException(error.GetAwaiter().GetResult());return data.ToArray();
 }
}
public static class Program
{
 public static async Task<int> Main(string[] args)
 {
  try {
   string root=Directory.GetCurrentDirectory();
   string Option(string key,string fallback){int i=Array.IndexOf(args,key);return i<0?fallback:i+1<args.Length?args[i+1]:throw new ArgumentException("Missing "+key);}
   root=Path.GetFullPath(Option("--root",root));string command=args.FirstOrDefault()??"help";
   switch(command){
    case "requirements": Requirements.Execute(root,args.Contains("--generate"));break;
    case "evidence-index": Data.Write(Option("--output",Path.Combine(root,"iterations/evidence-index.json")),EvidenceIndex.Generate(root));break;
    case "audit": HistoricalAudit.Execute(root,Option("--ref",HistoricalAudit.Frozen));break;
    case "capture": Verification.Capture(root,Option("--directory","build/verification/current"));break;
    case "source-check": Verification.Check(root,Option("--directory","build/verification/current"));break;
    case "report": return Verification.Report(Option("--directory","build/verification/current"));
    case "documentation": Documentation.Check(root);break;
    case "release-pair": await ReleasePair.Execute(root,Option("--directory",Path.Combine(root,"build/release-pair",Guid.NewGuid().ToString("N"))),Option("--baseline-ref",ReleasePair.Baseline),int.Parse(Option("--jobs",Environment.ProcessorCount.ToString()),System.Globalization.CultureInfo.InvariantCulture));break;
    default: Console.WriteLine("DocForge C# build helpers: requirements [--generate], evidence-index [--output FILE], audit [--ref SHA], documentation, capture/source-check/report --directory DIR, release-pair [--jobs N]. All accept --root DIR.");return command=="help"?0:2;
   }
   Console.WriteLine($"PASS: {command}");return 0;
  } catch(Exception error){Console.Error.WriteLine(error.ToString());return 1;}
 }
}
