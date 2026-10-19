using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiDefines
{
 [Test]public void DefinesSelectOnlyTheChosenApi(){string source="#if FEATURE\npublic class Enabled{}\n#else\npublic class Disabled{}\n#endif";var result=EvoApiFixture.Extract(source,o=>o with{DefineConstants=["FEATURE"]});Assert.That(result.Members.Select(m=>m.Id),Does.Contain("T:Enabled"));Assert.That(result.Members.Select(m=>m.Id),Does.Not.Contain("T:Disabled"));}
 [Test]public void InvalidDefineIsConfigurationFailure(){Expect.Error("DOC_API_CONFIG",()=>EvoApiFixture.Extract("public class A{}",o=>o with{DefineConstants=["A;B"]}));}

}
