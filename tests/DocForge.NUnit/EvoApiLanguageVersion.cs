using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiLanguageVersion
{
 [Test]public void OlderLanguageVersionRejectsNewerCollectionSyntax(){var result=EvoApiFixture.Extract("public class A{public int[] Values=>[1,2];}",o=>o with{LanguageVersion="9.0"});Assert.That(result.Diagnostics.Items.Select(d=>d.Code),Does.Contain("DOC_API_COMPILATION"));}
 [Test]public void UnknownLanguageVersionIsConfigurationFailure(){Expect.Error("DOC_API_CONFIG",()=>EvoApiFixture.Extract("public class A{}",o=>o with{LanguageVersion="unknown-language"}));}

}
