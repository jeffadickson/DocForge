using System.Net;
using System.Net.Sockets;
using System.Text;
namespace DocForge;
public sealed record PreviewCallbacks(Action<string> Ready, Action<BuildResult, long> Build, Action<string> Log);
public sealed class PreviewServer
{
 private readonly Func<ResolvedBuild,PreviewWatch> createWatch;
 public PreviewServer():this(build=>new PreviewWatch(build)){}
 internal PreviewServer(Func<ResolvedBuild,PreviewWatch> createWatch){this.createWatch=createWatch;}
 private string status = "{}";
 private readonly SemaphoreSlim connections = new(32);
 public async Task<BuildResult> RunAsync(ResolvedBuild build, string host, int port, PreviewCallbacks callbacks, CancellationToken token)
 {
  if (host == "localhost") host = "127.0.0.1";
  if (!IPAddress.TryParse(host, out var address)) throw new DocForgeException("DOC_PREVIEW_HOST", "Preview host must be an IP address or localhost.");
  var listener = new TcpListener(address, port);
  try { listener.Start(); } catch (SocketException error) { throw new DocForgeException("DOC_PREVIEW_BIND", error.Message, operational: true); }
  var requests = new List<Task>();
  Task? watchTask = null;
  using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(token); token = lifetime.Token;
  try
  {
   using var watch = createWatch(build);
   var result = await new BuildEngine().BuildAsync(build, token);
   status = Reporting.Serialize(new(result.Success ? "success" : "content-failure", result.Diagnostics, result.Pages, result.CacheHits));
   if (!result.Success && !File.Exists(Path.Combine(build.OutputRoot, OutputTransaction.Marker))) return result;
   string url = $"http://{(address.AddressFamily == AddressFamily.InterNetworkV6 ? "[" + host + "]" : host)}:{port}{build.Config.BasePath}";
   callbacks.Ready(url); callbacks.Build(result, 0);
   watchTask = watch.RunAsync(build, callbacks, r => Volatile.Write(ref status, Reporting.Serialize(new(r.Success ? "success" : "content-failure", r.Diagnostics, r.Pages, r.CacheHits))), token);
   while (true)
   {
    token.ThrowIfCancellationRequested();
    var accept=listener.AcceptTcpClientAsync(token).AsTask();
    if(await Task.WhenAny(accept,watchTask)==watchTask){await watchTask;throw new DocForgeException("DOC_WATCH_STOPPED","Preview watcher stopped unexpectedly.",operational:true);}
    var client = await accept;
    requests.RemoveAll(t => t.IsCompleted);
    if (!connections.Wait(0)) { client.Dispose(); continue; }
    requests.Add(HandleAsync(client, build, callbacks, token));
   }
  }
  finally { lifetime.Cancel(); listener.Stop(); try { await Task.WhenAll(requests); if (watchTask is not null) await watchTask; } catch (OperationCanceledException) { } }
 }
 private async Task HandleAsync(TcpClient client, ResolvedBuild build, PreviewCallbacks callbacks, CancellationToken token)
 {
  using (client)
  using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
  {
   timeout.CancelAfter(TimeSpan.FromSeconds(15)); token = timeout.Token;
   try
   {
    var stream = client.GetStream();
    string? headers = await ReadHeaders(stream, token);
    if (headers is null) { await Respond(stream, 400, "text/plain", [], false, token); return; }
    string[] request = headers.Split("\r\n", StringSplitOptions.None)[0].Split(' ');
    if(request.Length!=3 || request[2] is not ("HTTP/1.0" or "HTTP/1.1")){await Respond(stream,400,"text/plain",[],false,token);return;}
    if (request[0] is not ("GET" or "HEAD")) { await Respond(stream, 405, "text/plain", Encoding.UTF8.GetBytes("Method not allowed"), false, token); return; }
    string? relative = StaticPaths.RequestFile(request[1].Split('?')[0], build.Config.BasePath);
    if (relative is null) { await Respond(stream, 404, "text/plain", [], request[0] == "HEAD", token); return; }
    if (relative == "_docforge/status.json") { await Respond(stream, 200, "application/json", Encoding.UTF8.GetBytes(Volatile.Read(ref status)), request[0] == "HEAD", token); return; }
    string path = PathRules.Confined(build.OutputRoot, relative);
    if (!File.Exists(path)) { await Respond(stream, 404, "text/plain", [], request[0] == "HEAD", token); return; }
    await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 8192, FileOptions.Asynchronous);
    if (input.Length > 32 * 1024 * 1024) { await Respond(stream, 413, "text/plain", [], request[0] == "HEAD", token); return; }
    using var content = new MemoryStream(); await input.CopyToAsync(content, token);
    await Respond(stream, 200, StaticPaths.ContentType(path), content.ToArray(), request[0] == "HEAD", token);
   }
   catch (Exception error) when (error is IOException or SocketException or DocForgeException or ArgumentException) { callbacks.Log($"Preview request failed: {error.Message}"); }
   catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
   catch (OperationCanceledException) { }
   finally { connections.Release(); }
  }
 }
 private static async Task<string?> ReadHeaders(NetworkStream stream, CancellationToken token)
 {
  var buffer = new byte[16384]; int count = 0;
  while (count < buffer.Length)
  {
   int read = await stream.ReadAsync(buffer.AsMemory(count, buffer.Length - count), token);
   if (read == 0) return null;
   count += read; string text = Encoding.ASCII.GetString(buffer, 0, count);
   if (text.Contains("\r\n\r\n", StringComparison.Ordinal)) return text[..text.IndexOf("\r\n\r\n", StringComparison.Ordinal)];
  }
  return null;
 }
 private static async Task Respond(NetworkStream stream, int statusCode, string contentType, byte[] body, bool head, CancellationToken token)
 {
  string reason = statusCode switch { 200 => "OK", 404 => "Not Found", 405 => "Method Not Allowed", 400 => "Bad Request", 413 => "Content Too Large", _ => "Error" };
  byte[] headers = Encoding.ASCII.GetBytes($"HTTP/1.1 {statusCode} {reason}\r\n{(statusCode==405?"Allow: GET, HEAD\r\n":"")}Content-Type: {contentType}\r\nContent-Length: {body.Length}\r\nConnection: close\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\n\r\n");
  await stream.WriteAsync(headers, token); if (!head) await stream.WriteAsync(body, token);
 }
}
