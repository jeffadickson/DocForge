using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoExpectedManifest
{
 [Test]public void DuplicateExpectedEntriesAreRejected(){var expected=new ExpectedManual{SchemaVersion=1,Builder="native",Pages=["index.html","index.html"]};Expect.Error("DOC_MANIFEST_SCHEMA",()=>BuildSemantics.ValidateExpected(expected));}
 [Test]public void StaleOmissionsCannotPass(){var expected=new ExpectedManual{SchemaVersion=1,Builder="native",Omissions=new Dictionary<string,string>{{"target:gone","old exception"}}};var actual=new PublishedSemantics("native","",[],[],[],[],[],[]);var result=BuildSemantics.Compare(expected,actual);Assert.That(result.Passed,Is.False);Assert.That(result.Differences,Does.Contain("Unused omission: target:gone"));}
}
