using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoBridgeSourcePolicy
{
 [Test]public void PythonSourcesAreCapturedAsInputs(){var p=new TestProject();p.Write("docs/localext.py","def setup(app): return {}");var b=p.Load();var snapshot=InputSnapshot.Capture(b);Assert.That(snapshot.ReadText(Path.Combine(b.SourceRoot,"localext.py")),Does.Contain("def setup"));p.Write("docs/localext.py","changed");Expect.Error("DOC_INPUT_CHANGED",()=>snapshot.Verify(b));}

}
