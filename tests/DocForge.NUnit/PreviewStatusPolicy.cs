using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class PreviewStatusPolicy
{
 [Test]public async Task StatusIsJsonAndOutsidePrefixIsNotServed(){await using var server=await PreviewFixture.Start();using var client=new HttpClient();using var status=await client.GetAsync(server.Url+"_docforge/status.json");Assert.That((int)status.StatusCode,Is.EqualTo(200));using var json=System.Text.Json.JsonDocument.Parse(await status.Content.ReadAsStringAsync());Assert.That(json.RootElement.GetProperty("outcome").GetString(),Is.EqualTo("success"));var outside=await client.GetAsync(new Uri(new Uri(server.Url),"/index.html"));Assert.That((int)outside.StatusCode,Is.EqualTo(404));}

}
