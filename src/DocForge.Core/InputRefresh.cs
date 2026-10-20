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
  if (origin.Scheme != "https" || origin.Fragment.Length>0 || !string.IsNullOrEmpty(origin.UserInfo) || timeoutSeconds is < 1 or > 300 || maxBytes is < 1 or > 64*1024*1024) throw new DocForgeException("DOC_REFRESH_POLICY","Refresh requires HTTPS without credentials or fragments, a 1..300 second timeout and a size limit up to 64 MiB.");
  if(Directory.Exists(Path.GetFullPath(destination)))throw new DocForgeException("DOC_INPUT_DESTINATION","External input destination must be a file.");
  token.ThrowIfCancellationRequested();
  using var writerLease=AcquireWriter(destination);
  using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token); deadline.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
  using var client = new HttpClient(handler??new HttpClientHandler { AllowAutoRedirect = false, AutomaticDecompression = DecompressionMethods.None });
  try {
   using var response = await client.GetAsync(origin,HttpCompletionOption.ResponseHeadersRead,deadline.Token); response.EnsureSuccessStatusCode();
   if (response.Content.Headers.ContentLength > maxBytes) throw new DocForgeException("DOC_INPUT_LIMIT","External input exceeds configured limit.",operational:true);
   using var input = await response.Content.ReadAsStreamAsync(deadline.Token); using var output = new MemoryStream(); byte[] buffer = new byte[8192]; int n;
   while ((n = await input.ReadAsync(buffer,deadline.Token)) > 0) { if (output.Length + n > maxBytes) throw new DocForgeException("DOC_INPUT_LIMIT","External input exceeds configured limit.",operational:true); output.Write(buffer,0,n); }
   byte[] bytes = output.ToArray(); var receipt = new InputReceipt(1,origin.AbsoluteUri,Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),bytes.LongLength);
   string target = Path.GetFullPath(destination); Directory.CreateDirectory(Path.GetDirectoryName(target)!); string temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
   string receiptTemp=temp+".receipt.json",backup=temp+".previous";bool hadTarget=File.Exists(target),installed=false,committed=false;
   try { await File.WriteAllBytesAsync(temp,bytes,deadline.Token); await File.WriteAllTextAsync(receiptTemp,JsonSerializer.Serialize(receipt,ConfigurationJson.Options),deadline.Token); deadline.Token.ThrowIfCancellationRequested();if(hadTarget)File.Copy(target,backup);File.Move(temp,target,true);installed=true;File.Move(receiptTemp,target+".receipt.json",true);committed=true; }
   catch{if(installed&&!committed){if(hadTarget)File.Move(backup,target,true);else if(File.Exists(target))File.Delete(target);}throw;}
   finally { if(File.Exists(temp))File.Delete(temp);if(File.Exists(receiptTemp))File.Delete(receiptTemp);if(File.Exists(backup))File.Delete(backup); }
   return receipt;
  } catch (OperationCanceledException) when (!token.IsCancellationRequested) { throw new DocForgeException("DOC_INPUT_TIMEOUT","External refresh timed out.",operational:true); }
  catch(Exception e) when(e is IOException or UnauthorizedAccessException){throw new DocForgeException("DOC_INPUT_WRITE",e.Message,operational:true);}
  catch (HttpRequestException e) { throw new DocForgeException("DOC_INPUT_DOWNLOAD",e.Message,operational:true); }
 }
 private static FileStream AcquireWriter(string destination)
 {
  string target=Path.GetFullPath(destination);Directory.CreateDirectory(Path.GetDirectoryName(target)!);
  try{return new FileStream(target+".refresh.lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
  catch(IOException e){throw new DocForgeException("DOC_INPUT_BUSY","Could not acquire external refresh writer lease: "+e.Message,operational:true);}
 }
}
