using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class BridgeGeneration
{
 [Test]public void CapturedPythonSourceChangesAreDetected(){var p=new TestProject();p.Write("docs/conf.py","project='before'");var b=p.Load();var snapshot=InputSnapshot.Capture(b);p.Write("docs/conf.py","project='after'");Expect.Error("DOC_INPUT_CHANGED",()=>snapshot.Verify(b));}
 [Test]public void DeletedSourceCannotBePublishedAsCurrent(){var p=new TestProject();var b=p.Load();var snapshot=InputSnapshot.Capture(b);File.Delete(Path.Combine(b.SourceRoot,"guide.md"));Expect.Error("DOC_INPUT_CHANGED",()=>snapshot.Verify(b));}

}
