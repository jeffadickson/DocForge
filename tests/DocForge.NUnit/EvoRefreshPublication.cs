using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoRefreshPublication
{
 [Test]public async Task CompetingWriterFailsBeforeTransport(){var p=new TestProject();string target=Path.Combine(p.Root,"input");using var held=new FileStream(target+".refresh.lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);bool called=false;using var handler=new RefreshTransport((_,_)=>{called=true;return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));});await Expect.ErrorAsync("DOC_INPUT_BUSY",()=>InputRefresh.RefreshWithHandlerAsync(new("https://example.test/input"),target,10,1024,CancellationToken.None,handler));Assert.That(called,Is.False);}
 [Test]public async Task ReceiptFailureRestoresPreviousBytes(){var p=new TestProject();string target=Path.Combine(p.Root,"input");p.Write("input","previous");Directory.CreateDirectory(target+".receipt.json");await Expect.ErrorAsync("DOC_INPUT_WRITE",()=>InputRefresh.RefreshWithHandlerAsync(new("https://example.test/input"),target,10,1024,CancellationToken.None,RefreshTransport.Bytes([1,2,3])));Assert.That(File.ReadAllText(target),Is.EqualTo("previous"));Assert.That(Directory.GetFiles(p.Root,"*.tmp*"),Is.Empty);}
 [Test]public async Task DirectoryTargetFailsBeforeTransport(){var p=new TestProject();bool called=false;using var handler=new RefreshTransport((_,_)=>{called=true;return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));});await Expect.ErrorAsync("DOC_INPUT_DESTINATION",()=>InputRefresh.RefreshWithHandlerAsync(new("https://example.test/input"),p.Root,10,1024,CancellationToken.None,handler));Assert.That(called,Is.False);}
 [Test]public async Task UrlFragmentsAreRejected(){var p=new TestProject();await Expect.ErrorAsync("DOC_REFRESH_POLICY",()=>InputRefresh.RefreshWithHandlerAsync(new("https://example.test/input#unsent"),Path.Combine(p.Root,"input"),10,1024,CancellationToken.None,RefreshTransport.Bytes([1])));}
}
