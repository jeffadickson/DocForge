using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class PreviewHttpHeaders
{
 [Test]public async Task HeadHasLengthAndNoBody(){await using var preview=await PreviewFixture.Start();using var client=new HttpClient();using var result=await client.SendAsync(new HttpRequestMessage(HttpMethod.Head,preview.Url+"index.html"));Assert.That((int)result.StatusCode,Is.EqualTo(200));Assert.That(result.Content.Headers.ContentLength,Is.GreaterThan(0));Assert.That((await result.Content.ReadAsByteArrayAsync()),Is.Empty);Assert.That(result.Headers.CacheControl?.NoStore,Is.True);Assert.That(result.Headers.GetValues("X-Content-Type-Options").Single(),Is.EqualTo("nosniff"));}

}
