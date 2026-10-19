using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ManualComparisonPolicy
{
 [Test]public void OmissionNeedsAReasonAndDoesNotHideMissingExpectedPage(){var expected=new ExpectedManual{SchemaVersion=1,Builder="native",Pages=["wanted.html"],Omissions=new Dictionary<string,string>{{"page:extra.html","intentional"}}};var actual=new PublishedSemantics("native","",["extra.html"],[],[],[],[],[]);var result=BuildSemantics.Compare(expected,actual);Assert.That(result.Passed,Is.False);Assert.That(result.Differences,Does.Contain("Missing page: wanted.html"));Assert.That(result.Differences.Any(x=>x.Contains("extra.html",StringComparison.Ordinal)),Is.False);}
 [Test]public void ReversedNavigationCannotPass(){var expected=new ExpectedManual{SchemaVersion=1,Builder="native",Navigation=["a","b"]};var result=BuildSemantics.Compare(expected,new("native","",[],[],[],["b","a"],[],[]));Assert.That(result.Differences,Does.Contain("Navigation order differs."));}

}
