using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
namespace DocForge;
public sealed record InputReceipt(int SchemaVersion,string Origin,string Sha256,long Bytes);
public static class InputRefresh
{
 public static async Task<InputReceipt> RefreshAsync(Uri origin,string destination,int timeoutSeconds,int maxBytes,CancellationToken token)
 {
  if (origin.Scheme != "https" || !string.IsNullOrEmpty(origin.UserInfo) || timeoutSeconds is < 1 or > 300 || maxBytes is < 1 or > 64*1024*1024) throw new DocForgeException("DOC_REFRESH_POLICY","Refresh requires HTTPS without credentials, a 1..300 second timeout and a size limit up to 64 MiB.");
  using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token); deadline.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
  using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, AutomaticDecompression = DecompressionMethods.None });
  try {
   using var response = await client.GetAsync(origin,HttpCompletionOption.ResponseHeadersRead,deadline.Token); response.EnsureSuccessStatusCode();
   if (response.Content.Headers.ContentLength > maxBytes) throw new DocForgeException("DOC_INPUT_LIMIT","External input exceeds configured limit.",operational:true);
   using var input = await response.Content.ReadAsStreamAsync(deadline.Token); using var output = new MemoryStream(); byte[] buffer = new byte[8192]; int n;
   while ((n = await input.ReadAsync(buffer,deadline.Token)) > 0) { if (output.Length + n > maxBytes) throw new DocForgeException("DOC_INPUT_LIMIT","External input exceeds configured limit.",operational:true); output.Write(buffer,0,n); }
   byte[] bytes = output.ToArray(); var receipt = new InputReceipt(1,origin.AbsoluteUri,Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),bytes.LongLength);
   string target = Path.GetFullPath(destination); Directory.CreateDirectory(Path.GetDirectoryName(target)!); string temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
   try { await File.WriteAllBytesAsync(temp,bytes,deadline.Token); File.Move(temp,target,true); await File.WriteAllTextAsync(target + ".receipt.json",JsonSerializer.Serialize(receipt,ConfigurationJson.Options),deadline.Token); } finally { if (File.Exists(temp)) File.Delete(temp); }
   return receipt;
  } catch (OperationCanceledException) when (!token.IsCancellationRequested) { throw new DocForgeException("DOC_INPUT_TIMEOUT","External refresh timed out.",operational:true); }
  catch (HttpRequestException e) { throw new DocForgeException("DOC_INPUT_DOWNLOAD",e.Message,operational:true); }
 }
}
