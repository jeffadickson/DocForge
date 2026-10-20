using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoEpubCancellation
{
 [Test]public void CancelledBookStopsBeforeMissingOutputIsTouched(){var p=new TestProject();using var cancel=new CancellationTokenSource();cancel.Cancel();Assert.ThrowsAsync<OperationCanceledException>(async()=>await EpubBook.WriteAsync(p.Load(),[],"absent/output",cancel.Token));}
}
