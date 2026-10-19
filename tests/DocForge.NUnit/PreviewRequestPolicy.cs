using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class PreviewRequestPolicy
{
 private static async Task<string> Raw(string url,string request){var uri=new Uri(url);using var client=new System.Net.Sockets.TcpClient();await client.ConnectAsync(uri.Host,uri.Port);await client.GetStream().WriteAsync(System.Text.Encoding.ASCII.GetBytes(request));using var reader=new StreamReader(client.GetStream());return await reader.ReadToEndAsync().WaitAsync(TimeSpan.FromSeconds(10));}
 [Test]public async Task BadMethodsAdvertiseAllowedMethods(){await using var server=await PreviewFixture.Start();string response=await Raw(server.Url,"POST /manual/ HTTP/1.1\r\nHost: localhost\r\n\r\n");Assert.That(response,Does.StartWith("HTTP/1.1 405"));Assert.That(response,Does.Contain("Allow: GET, HEAD\r\n"));}
 [Test]public async Task MalformedRequestIsBadRequest(){await using var server=await PreviewFixture.Start();string response=await Raw(server.Url,"GET /manual/ INVALID\r\n\r\n");Assert.That(response,Does.StartWith("HTTP/1.1 400"));}

}
