using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
namespace DocForge;
public sealed record InputReceipt(int SchemaVersion,string Origin,string Sha256,long Bytes);
public static class InputRefresh
{
 public static Task<InputReceipt> RefreshAsync(Uri origin,string destination,int timeoutSeconds,int maxBytes,CancellationToken token)=>RefreshWithHandlerAsync(origin,destination,timeoutSeconds,maxBytes,token,null);
 internal static async Task<InputReceipt> RefreshWithHandlerAsync(Uri origin,string destination,int timeoutSeconds,int maxBytes,CancellationToken token,HttpMessageHandler? handler)
 {
  if (origin.Scheme != "https" || !string.IsNullOrEmpty(origin.UserInfo) || timeoutSeconds is < 1 or > 300 || maxBytes is < 1 or > 64*1024*1024) throw new DocForgeException("DOC_REFRESH_POLICY","Refresh requires HTTPS without credentials, a 1..300 second timeout and a size limit up to 64 MiB.");
  using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token); deadline.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
  using var client = new HttpClient(handler??new HttpClientHandler { AllowAutoRedirect = false, AutomaticDecompression = DecompressionMethods.None });
  try {
   using var response = await client.GetAsync(origin,HttpCompletionOption.ResponseHeadersRead,deadline.Token); response.EnsureSuccessStatusCode();
   if (response.Content.Headers.ContentLength > maxBytes) throw new DocForgeException("DOC_INPUT_LIMIT","External input exceeds configured limit.",operational:true);
   using var input = await response.Content.ReadAsStreamAsync(deadline.Token); using var output = new MemoryStream(); byte[] buffer = new byte[8192]; int n;
   while ((n = await input.ReadAsync(buffer,deadline.Token)) > 0) { if (output.Length + n > maxBytes) throw new DocForgeException("DOC_INPUT_LIMIT","External input exceeds configured limit.",operational:true); output.Write(buffer,0,n); }
   byte[] bytes = output.ToArray(); var receipt = new InputReceipt(1,origin.AbsoluteUri,Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),bytes.LongLength);
   string target = Path.GetFullPath(destination); Directory.CreateDirectory(Path.GetDirectoryName(target)!); string temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
   string receiptTemp=temp+".receipt.json";
   try { await File.WriteAllBytesAsync(temp,bytes,deadline.Token); await File.WriteAllTextAsync(receiptTemp,JsonSerializer.Serialize(receipt,ConfigurationJson.Options),deadline.Token); deadline.Token.ThrowIfCancellationRequested(); File.Move(temp,target,true); File.Move(receiptTemp,target+".receipt.json",true); }
   finally { if(File.Exists(temp))File.Delete(temp);if(File.Exists(receiptTemp))File.Delete(receiptTemp); }
   return receipt;
  } catch (OperationCanceledException) when (!token.IsCancellationRequested) { throw new DocForgeException("DOC_INPUT_TIMEOUT","External refresh timed out.",operational:true); }
  catch (HttpRequestException e) { throw new DocForgeException("DOC_INPUT_DOWNLOAD",e.Message,operational:true); }
 }
}
