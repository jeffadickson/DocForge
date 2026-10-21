using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
namespace DocForge.Tests;
public sealed record AcceptanceCase(string Name, string[] Requirements, Func<Task> Run);
public sealed class SkipCaseException(string message) : Exception(message);
public static class Suite
{
 public static string Root { get; private set; } = "";
 public static int Checkpoint { get; private set; }
 public static string Artifacts => Path.GetFullPath(Environment.GetEnvironmentVariable("DOCFORGE_TEST_ARTIFACTS") ?? Path.Combine(Root, "build", "checkpoint-data", Checkpoint.ToString("000")));
 public static List<AcceptanceCase> Cases { get; } = [];
 public static void Add(string name, string[] requirements, Action body) => Cases.Add(new(name, requirements, () => { body(); return Task.CompletedTask; }));
 public static void AddAsync(string name, string[] requirements, Func<Task> body) => Cases.Add(new(name, requirements, body));
 public static async Task<int> Main(string[] args)
 {
  if(args.FirstOrDefault()=="--process-fixture"){
   if(args[1]=="flood"){Console.WriteLine(new string('x',10000));Console.Error.WriteLine("err");return 0;}
   if(args[1]=="inherited-pipes"){var start=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false,CreateNoWindow=true};start.ArgumentList.Add(typeof(Suite).Assembly.Location);start.ArgumentList.Add("--process-fixture");start.ArgumentList.Add("sleep");using var child=Process.Start(start)!;File.WriteAllText(args[2],child.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));return 0;}
   if(args[1]=="sleep"){await Task.Delay(TimeSpan.FromMinutes(2));return 0;}
   if(args[1]=="publication-crash"){
    var intent=JsonSerializer.Deserialize<PublicationIntent>(args[2],ConfigurationJson.Options)!;
    using(var stream=new FileStream(args[3],FileMode.Create,FileAccess.Write)){byte[] bytes=System.Text.Encoding.UTF8.GetBytes(args[2]);stream.Write(bytes);stream.Flush(true);}
    Directory.Move(intent.Output,intent.Backup);Environment.Exit(17);
   }
   return 2;
  }
  string Value(string key) { int i = Array.IndexOf(args, key); return i >= 0 && i + 1 < args.Length ? args[i + 1] : throw new ArgumentException($"Missing {key}"); }
  Root = Path.GetFullPath(Value("--root")); Checkpoint = int.Parse(Value("--checkpoint"), System.Globalization.CultureInfo.InvariantCulture);
  if (Checkpoint is not (50 or 100 or 150)) throw new ArgumentException("Only scheduled checkpoints 50, 100 and 150 are permitted.");
  using var last = JsonDocument.Parse(File.ReadLines(Path.Combine(Root, "iterations", "journal.jsonl")).Last());
  if (last.RootElement.GetProperty("pass").GetInt32() != Checkpoint) throw new InvalidOperationException("Run tests only at the current scheduled checkpoint.");
  Directory.CreateDirectory(Artifacts);
  Prepare(Root,Checkpoint);
  var results = new List<object>(); int failed = 0, skipped = 0;
  foreach (var test in Cases)
  {
   var elapsed = Stopwatch.StartNew(); string outcome = "passed"; string? message = null;
   try { await test.Run(); }
   catch (SkipCaseException error) { outcome = "skipped"; message = error.Message; skipped++; }
   catch (Exception error) { outcome = "failed"; message = error.ToString(); failed++; }
   results.Add(new { test.Name, test.Requirements, outcome, message, durationMs = elapsed.ElapsedMilliseconds });
   Console.WriteLine($"{outcome.ToUpperInvariant()}: {test.Name}" + (message is null ? "" : "\n" + message));
  }
  var report = new { sourceCommit = Value("--commit"), checkpoint = Checkpoint, outcome = failed == 0 ? "passed" : "failed", passed = Cases.Count - failed - skipped, failed, skipped, platform = RuntimeInformation.RuntimeIdentifier, framework = RuntimeInformation.FrameworkDescription, utc = DateTimeOffset.UtcNow, scope = "Local acceptance cases; requirement IDs are associations, not blanket or cross-platform verification.", cases = results };
  string target = Path.GetFullPath(Value("--report")); Directory.CreateDirectory(Path.GetDirectoryName(target)!);
  await File.WriteAllTextAsync(target, JsonSerializer.Serialize(report, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true }) + "\n");
  Console.WriteLine($"Checkpoint {Checkpoint}: {Cases.Count - failed - skipped} passed, {failed} failed, {skipped} skipped.");
  return failed == 0 ? 0 : 1;
 }
 public static void Prepare(string root,int checkpoint)
 {
  Root=Path.GetFullPath(root);Checkpoint=checkpoint;
  if(Cases.Count>0)return;
  Directory.CreateDirectory(Artifacts);
  ConfigurationCases.Register();
  ModelCases.Register();
  SiteCases.Register();
  BuildSafetyCases.Register();
  PreviewCases.Register();
  CliCases.Register();
  PackageCases.Register();
  SafetyCases.Register();
  InventoryCases.Register();
  RstCases.Register();
  ApiCases.Register();
  PluginCases.Register();
  BridgeCases.Register();
  ProcessCases.Register();
  AssessmentCases.Register();
  IntegrationCases.Register();
  PublishingCases.Register();
  BookCases.Register();
  ComponentCases.Register();
  RichContentCases.Register();
  OwnershipCases.Register();
  EncodingCases.Register();
  StaticPathCases.Register();
  AdvancedCacheCases.Register();
  AdvancedConfigurationCases.Register();
  FinalCases.Register();
  if(Cases.Select(c=>c.Name).Distinct(StringComparer.Ordinal).Count()!=Cases.Count)throw new InvalidOperationException("Acceptance case names must be unique.");
 }
}
public static class Expect
{
 public static void True(bool value, string message = "Expected true") { if (!value) throw new InvalidOperationException(message); }
 public static void Equal<T>(T expected, T actual) { if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new InvalidOperationException($"Expected {expected}; actual {actual}"); }
 public static void Contains(string expected, string actual) => True(actual.Contains(expected, StringComparison.Ordinal), $"Missing text: {expected}");
 public static DocForgeException Error(string code, Action action) { try { action(); } catch (DocForgeException error) { Equal(code, error.Diagnostic.Code); return error; } throw new InvalidOperationException($"Expected {code}"); }
 public static async Task<DocForgeException> ErrorAsync(string code, Func<Task> action) { try { await action(); } catch (DocForgeException error) { Equal(code, error.Diagnostic.Code); return error; } throw new InvalidOperationException($"Expected {code}"); }
}
