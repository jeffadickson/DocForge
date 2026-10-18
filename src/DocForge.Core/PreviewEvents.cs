using System.Text.Json;
namespace DocForge;
public sealed class PreviewEvents(bool json, TextWriter output, TextWriter error)
{
 private long sequence;
 private readonly object gate = new();
 public bool IsReady { get; private set; }
 private void Emit(string type, object payload)
 {
  lock (gate) {
   if (json) output.WriteLine(JsonSerializer.Serialize(new { schemaVersion = 1, sequence = ++sequence, type, payload }));
  }
 }
 public void Ready(string url) { IsReady = true; if (!json) error.WriteLine($"Preview: {url}"); Emit("ready", new { url }); }
 public void Build(BuildResult result, long generation)
 {
  var report = new OutcomeReport(result.Success ? "success" : "content-failure", result.Diagnostics, result.Pages, result.CacheHits);
  if (!json) Reporting.Write(report, false, error, error);
  Emit(result.Success ? "rebuild-complete" : "rebuild-failed", new { generation, result = JsonSerializer.Deserialize<JsonElement>(Reporting.Serialize(report)) });
 }
 public void Shutdown(string outcome) => Emit("shutdown", new { outcome });
}
