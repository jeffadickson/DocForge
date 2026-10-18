using System.Text.Json;
namespace DocForge.Tests;
public static class CliCases
{
 public static void Register()
 {
  Suite.AddAsync("CLI emits a single finite result and native build needs no Python PATH", ["DOC-001", "DOC-067"], async () => {
   var p = new TestProject(); string restrictedPath = Path.GetDirectoryName(ProcessRunner.Host) ?? "";
   var r = await ProcessRunner.Run(ProcessRunner.Host, p.Root, [ProcessRunner.Cli, "build", "--diagnostics", "json"], new Dictionary<string,string> { ["PATH"] = restrictedPath });
   Expect.Equal(0, r.ExitCode); using var json = JsonDocument.Parse(r.Output); Expect.Equal("success", json.RootElement.GetProperty("outcome").GetString()); Expect.Equal(2, json.RootElement.GetProperty("pages").GetInt32());
  });
  Suite.AddAsync("CLI preserves structured errors and reports nonoverwriting init", ["DOC-036", "DOC-065"], async () => {
   var p = new TestProject(); var r = await ProcessRunner.Dotnet(p.Root, ProcessRunner.Cli, "init", "--diagnostics", "json"); Expect.Equal(1, r.ExitCode);
   using var json = JsonDocument.Parse(r.Output); Expect.Equal("DOC_INIT_EXISTS", json.RootElement.GetProperty("diagnostics")[0].GetProperty("code").GetString());
   var bad = await ProcessRunner.Dotnet(p.Root, ProcessRunner.Cli, "build", "--unknown", "--diagnostics", "json"); Expect.Equal(1, bad.ExitCode); using var error = JsonDocument.Parse(bad.Output); Expect.Equal("content-failure", error.RootElement.GetProperty("outcome").GetString());
  });
  Suite.AddAsync("CLI resolves explicit config from a separate working directory", ["DOC-032", "DOC-039"], async () => {
   var p = new TestProject(); string elsewhere = Path.Combine(p.Root, "elsewhere"); Directory.CreateDirectory(elsewhere);
   var result = await ProcessRunner.Dotnet(elsewhere, ProcessRunner.Cli, "build", "--config", "../docforge.json", "--strict", "--diagnostics", "json"); Expect.Equal(0, result.ExitCode); Expect.True(File.Exists(Path.Combine(p.Output, "guide.html")));
  });
 }
}
