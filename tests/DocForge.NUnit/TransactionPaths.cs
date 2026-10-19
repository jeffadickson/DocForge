using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class TransactionPaths
{
 [Test]public void RelativeOutputHasAbsoluteStagingAndCleansUp(){var p=new TestProject();string relative=Path.GetRelativePath(Environment.CurrentDirectory,p.Output);string stage;using(var transaction=new OutputTransaction(relative)){stage=transaction.StageRoot;Assert.That(Path.IsPathFullyQualified(stage),Is.True);}Assert.That(Directory.Exists(stage),Is.False);}
 [Test]public void CancelledPublishLeavesNoOutput(){var p=new TestProject();using var transaction=new OutputTransaction(p.Output);using var c=new CancellationTokenSource();c.Cancel();Assert.Throws<OperationCanceledException>(()=>transaction.Publish(c.Token));Assert.That(Directory.Exists(p.Output),Is.False);}

}
