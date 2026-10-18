using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading.Channels;
namespace DocForge.Tests;
public static class PreviewCases
{
 public static void Register()
 {
  Suite.Add("preview event JSON has ordered envelopes and separate logs", ["DOC-071", "DOC-072"], () => {
   using var output = new StringWriter(); using var error = new StringWriter(); var events = new PreviewEvents(true, output, error);
   events.Ready("http://127.0.0.1:8080/"); events.Build(new(true, [], 2), 0); events.Build(new(false, [new("BAD", "bad")], 0), 1); events.Shutdown("cancelled");
   string[] lines = output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries); Expect.Equal(4, lines.Length);
   for (int i = 0; i < lines.Length; i++) { using var json = JsonDocument.Parse(lines[i]); Expect.Equal(i + 1L, json.RootElement.GetProperty("sequence").GetInt64()); Expect.Equal(1, json.RootElement.GetProperty("schemaVersion").GetInt32()); }
   Expect.Equal("", error.ToString());
  });
  Suite.AddAsync("preview port conflicts fail before announcing readiness", ["DOC-059", "DOC-058"], async () => {
   var p = new TestProject(); var occupied = new TcpListener(IPAddress.Loopback, 0); occupied.Start();
   try { int port = ((IPEndPoint)occupied.LocalEndpoint).Port; bool ready = false; var callbacks = new PreviewCallbacks(_ => ready = true, (_, _) => { }, _ => { }); var error = await Expect.ErrorAsync("DOC_PREVIEW_BIND", () => new PreviewServer().RunAsync(p.Load(), "127.0.0.1", port, callbacks, CancellationToken.None)); Expect.True(error.Operational); Expect.True(!ready); }
   finally { occupied.Stop(); }
  });
  Suite.AddAsync("preview serves prefix assets and recovers after a failed rebuild", ["DOC-060", "DOC-121"], async () => {
   var p = new TestProject(); p.Configure(j => j["basePath"] = "/manual/");
   var reserve = new TcpListener(IPAddress.Loopback, 0); reserve.Start(); int port = ((IPEndPoint)reserve.LocalEndpoint).Port; reserve.Stop();
   var ready = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
   var changes = Channel.CreateUnbounded<BuildResult>(); using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(45));
   var callbacks = new PreviewCallbacks(url => ready.TrySetResult(url), (r, generation) => { if (generation > 0) changes.Writer.TryWrite(r); }, _ => { });
   var task = new PreviewServer().RunAsync(p.Load(), "127.0.0.1", port, callbacks, stop.Token);
   try
   {
    string url = await ready.Task.WaitAsync(TimeSpan.FromSeconds(15)); using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
    string initial = await http.GetStringAsync(url); Expect.Contains("Example manual", initial); Expect.Contains("color-scheme", await http.GetStringAsync(url + "_docforge/style.css"));
    p.Write("docs/guide.md", "# Installation {#installation}\n[missing](xref:std:label:unknown)");
    BuildResult failed; do { failed = await changes.Reader.ReadAsync(stop.Token); } while (failed.Success);
    Expect.Equal(initial, await http.GetStringAsync(url));
    p.Write("docs/guide.md", "# Installation {#installation}\nRecovered manual text.\n[Home](xref:std:label:home)");
    BuildResult recovered; do { recovered = await changes.Reader.ReadAsync(stop.Token); } while (!recovered.Success);
    Expect.Contains("Recovered manual text", await http.GetStringAsync(url + "guide.html"));
    using var status = JsonDocument.Parse(await http.GetStringAsync(url + "_docforge/status.json")); Expect.Equal("success", status.RootElement.GetProperty("outcome").GetString());
   }
   finally { stop.Cancel(); try { await task; } catch (OperationCanceledException) { } }
  });
 }
}
