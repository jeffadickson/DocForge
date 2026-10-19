using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class BasePathMarkupPolicy
{
 [TestCase("/bad\"/")][TestCase("/bad'/")][TestCase("/bad</")][TestCase("/bad>/")][TestCase("/bad`/")]
 public void RawMarkupCannotEnterAttributes(string prefix){var p=new TestProject();p.Configure(c=>c["basePath"]=prefix);Expect.Error("DOC_CONFIG_BASEPATH",()=>PathRules.ValidateRoots(p.Load()));}
 [Test]public void EncodedPunctuationRemainsSafe(){var p=new TestProject();p.Configure(c=>c["basePath"]="/a%22b/");Assert.DoesNotThrow(()=>PathRules.ValidateRoots(p.Load()));}

}
