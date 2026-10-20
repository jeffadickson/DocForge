using System.Diagnostics;
namespace DocForge.Tests;
public sealed record ProcessResult(int ExitCode, string Output, string Error);
public static class ProcessRunner
{
 public static string Host => Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? FindHost();
 private static string FindHost()
 {
  string name = OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet";
  foreach (string directory in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)) if (File.Exists(Path.Combine(directory, name))) return Path.Combine(directory, name);
  return "dotnet";
 }
 public static string Cli => Path.Combine(Environment.GetEnvironmentVariable("DOCFORGE_BUILD_ROOT") ?? Path.Combine(Suite.Root,"build"), "bin", "DocForge.Cli", Environment.GetEnvironmentVariable("DOCFORGE_CONFIGURATION") ?? "Release", "net10.0", "DocForge.Cli.dll");
 public static Task<ProcessResult> Dotnet(string directory, params string[] args) {
  if(args.FirstOrDefault()=="pack" && Path.GetFullPath(directory)==Suite.Root && Environment.GetEnvironmentVariable("DOCFORGE_BUILD_ROOT") is {} root)args=[..args,"-p:BuildRoot="+root];
  return Run(Host, directory, args);
 }
 public static async Task<ProcessResult> Run(string file, string directory, IEnumerable<string> args, IReadOnlyDictionary<string, string>? environment = null)
 {
  var info = new ProcessStartInfo(file) { WorkingDirectory = directory, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
  foreach (string arg in args) info.ArgumentList.Add(arg);
  if (environment is not null) foreach (var value in environment) info.Environment[value.Key] = value.Value;
  using var child = Process.Start(info) ?? throw new InvalidOperationException("Child process did not start.");
  Task<string> output = child.StandardOutput.ReadToEndAsync(), error = child.StandardError.ReadToEndAsync();
  using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
  try { await child.WaitForExitAsync(deadline.Token); }
  catch (OperationCanceledException) { child.Kill(true); await child.WaitForExitAsync(); throw new TimeoutException($"Process deadline exceeded: {file}"); }
  return new(child.ExitCode, await output, await error);
 }
}
