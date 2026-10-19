using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class RefreshFailurePolicy
{
 [Test]public async Task OversizeResponsePreservesPreviousInput(){var p=new TestProject();string target=Path.Combine(p.Root,"input");p.Write("input","previous");await Expect.ErrorAsync("DOC_INPUT_LIMIT",()=>InputRefresh.RefreshWithHandlerAsync(new("https://example.test/"),target,10,4,CancellationToken.None,RefreshTransport.Bytes(new byte[100])));Assert.That(File.ReadAllText(target),Is.EqualTo("previous"));}
 [Test]public async Task HttpErrorIsOperational(){var p=new TestProject();using var transport=new RefreshTransport((_,_)=>Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.BadGateway)));var error=await Expect.ErrorAsync("DOC_INPUT_DOWNLOAD",()=>InputRefresh.RefreshWithHandlerAsync(new("https://example.test/"),Path.Combine(p.Root,"input"),10,1024,CancellationToken.None,transport));Assert.That(error.Operational,Is.True);}
 [Test]public void CallerCancellationRemainsCancellation(){var p=new TestProject();using var source=new CancellationTokenSource();source.Cancel();Assert.ThrowsAsync<OperationCanceledException>(()=>InputRefresh.RefreshWithHandlerAsync(new("https://example.test/"),Path.Combine(p.Root,"input"),10,1024,source.Token,RefreshTransport.Bytes([1])));}

}
