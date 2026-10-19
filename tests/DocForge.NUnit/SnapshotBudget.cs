using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class SnapshotBudget
{
 [Test]public void OversizedInputFailsBeforePublication(){var p=new TestProject();using(var stream=File.Create(Path.Combine(p.Root,"docs/huge.bin")))stream.SetLength(64L*1024*1024+1);Expect.Error("DOC_INPUT_LIMIT",()=>InputSnapshot.Capture(p.Load()));Assert.That(Directory.Exists(p.Output),Is.False);}
 [Test]public void SnapshotDetectsNewInputs(){var p=new TestProject();var b=p.Load();var snapshot=InputSnapshot.Capture(b);p.Write("docs/new.md","# New");Expect.Error("DOC_INPUT_CHANGED",()=>snapshot.Verify(b));}

}
