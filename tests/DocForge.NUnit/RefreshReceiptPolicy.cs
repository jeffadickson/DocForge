using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class RefreshReceiptPolicy
{
 [Test]public async Task ExplicitRefreshRecordsExactBytesAndOrigin(){var p=new TestProject();byte[] data=System.Text.Encoding.UTF8.GetBytes("inventory bytes");string target=Path.Combine(p.Root,"remote.inv");var receipt=await InputRefresh.RefreshWithHandlerAsync(new("https://example.test/objects.inv"),target,10,1024,CancellationToken.None,RefreshTransport.Bytes(data));Assert.That(File.ReadAllBytes(target),Is.EqualTo(data));Assert.That(receipt.Sha256,Is.EqualTo(RenderCache.Hash(data)));Assert.That(receipt.Origin,Is.EqualTo("https://example.test/objects.inv"));Assert.That(File.ReadAllText(target+".receipt.json"),Does.Contain(receipt.Sha256));}

}
