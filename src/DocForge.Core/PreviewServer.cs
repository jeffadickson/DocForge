using System.Net;
using System.Net.Sockets;
using System.Text;
namespace DocForge;
public sealed record PreviewCallbacks(Action<string> Ready, Action<BuildResult, long> Build, Action<string> Log);
public sealed class PreviewServer
{
 private string status = "{}";
 public async Task<BuildResult> RunAsync(ResolvedBuild build, string host, int port, PreviewCallbacks callbacks, CancellationToken token)
 {
  if (host == "localhost") host = "127.0.0.1";
  if (!IPAddress.TryParse(host, out var address)) throw new DocForgeException("DOC_PREVIEW_HOST", "Preview host must be an IP address or localhost.");
  var listener = new TcpListener(address, port);
  try { listener.Start(); } catch (SocketException error) { throw new DocForgeException("DOC_PREVIEW_BIND", error.Message, operational: true); }
  var requests = new List<Task>();
  try
  {
   var result = await new BuildEngine().BuildAsync(build, token);
   status = Reporting.Serialize(new(result.Success ? "success" : "content-failure", result.Diagnostics, result.Pages, result.CacheHits));
   if (!result.Success && !File.Exists(Path.Combine(build.OutputRoot, OutputTransaction.Marker))) return result;
   string url = $"http://{(address.AddressFamily == AddressFamily.InterNetworkV6 ? "[" + host + "]" : host)}:{port}{build.Config.BasePath}";
   callbacks.Ready(url); callbacks.Build(result, 0);
   while (true)
   {
    token.ThrowIfCancellationRequested();
    var client = await listener.AcceptTcpClientAsync(token);
    requests.RemoveAll(t => t.IsCompleted);
    requests.Add(HandleAsync(client, build, callbacks, token));
   }
  }
  finally { listener.Stop(); try { await Task.WhenAll(requests); } catch (OperationCanceledException) { } }
 }
 private async Task HandleAsync(TcpClient client, ResolvedBuild build, PreviewCallbacks callbacks, CancellationToken token)
 {
  using (client)
  {
   try
   {
    var stream = client.GetStream();
    using var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true);
    string? line = await reader.ReadLineAsync(token);
    if (line is null) return;
    string[] request = line.Split(' ');
    while (!string.IsNullOrEmpty(await reader.ReadLineAsync(token))) { }
    if (request.Length != 3 || request[0] is not ("GET" or "HEAD")) { await Respond(stream, 405, "text/plain", Encoding.UTF8.GetBytes("Method not allowed"), false, token); return; }
    string? relative = StaticPaths.RequestFile(request[1].Split('?')[0], build.Config.BasePath);
    if (relative is null) { await Respond(stream, 404, "text/plain", [], request[0] == "HEAD", token); return; }
    if (relative == "_docforge/status.json") { await Respond(stream, 200, "application/json", Encoding.UTF8.GetBytes(Volatile.Read(ref status)), request[0] == "HEAD", token); return; }
    string path = PathRules.Confined(build.OutputRoot, relative);
    if (!File.Exists(path)) { await Respond(stream, 404, "text/plain", [], request[0] == "HEAD", token); return; }
    await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 8192, FileOptions.Asynchronous);
    using var content = new MemoryStream(); await input.CopyToAsync(content, token);
    await Respond(stream, 200, StaticPaths.ContentType(path), content.ToArray(), request[0] == "HEAD", token);
   }
   catch (Exception error) when (error is IOException or SocketException or DocForgeException or ArgumentException) { callbacks.Log($"Preview request failed: {error.Message}"); }
  }
 }
 private static async Task Respond(NetworkStream stream, int statusCode, string contentType, byte[] body, bool head, CancellationToken token)
 {
  string reason = statusCode switch { 200 => "OK", 404 => "Not Found", 405 => "Method Not Allowed", _ => "Error" };
  byte[] headers = Encoding.ASCII.GetBytes($"HTTP/1.1 {statusCode} {reason}\r\nContent-Type: {contentType}\r\nContent-Length: {body.Length}\r\nConnection: close\r\nX-Content-Type-Options: nosniff\r\n\r\n");
  await stream.WriteAsync(headers, token); if (!head) await stream.WriteAsync(body, token);
 }
}
