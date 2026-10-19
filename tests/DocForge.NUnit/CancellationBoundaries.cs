using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class CancellationBoundaries
{
 [Test]public void CancelledExternalCommandNeverLaunches(){using var token=new CancellationTokenSource();token.Cancel();Assert.ThrowsAsync<OperationCanceledException>(async()=>await ExternalProcess.RunAsync(new("absent",[],Suite.Artifacts,TimeSpan.FromSeconds(1)),token.Token));}
 [Test]public void CancelledNativeBuildDoesNotPublish(){var p=new TestProject();using var token=new CancellationTokenSource();token.Cancel();Assert.ThrowsAsync<OperationCanceledException>(async()=>await new BuildEngine().BuildAsync(p.Load(),token.Token));Assert.That(Directory.Exists(p.Output),Is.False);}

}
