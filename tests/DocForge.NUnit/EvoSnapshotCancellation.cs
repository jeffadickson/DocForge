using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoSnapshotCancellation
{
 [Test]public void CancelledSnapshotNeverReadsSourcePayloads(){var p=new TestProject();using var c=new CancellationTokenSource();c.Cancel();Assert.Throws<OperationCanceledException>(()=>InputSnapshot.Capture(p.Load(),c.Token));}
 [Test]public void CancelledVerificationStopsBeforeRecapture(){var p=new TestProject();var b=p.Load();var snapshot=InputSnapshot.Capture(b);using var c=new CancellationTokenSource();c.Cancel();Assert.Throws<OperationCanceledException>(()=>snapshot.Verify(b,c.Token));}

}
