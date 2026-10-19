using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiSourceBudget
{
 [Test]public void OversizedSourceIsDiagnosedBeforeParsing(){var result=EvoApiFixture.Extract("public class A{}",o=>o with{MaxSourceBytes=4});Assert.That(result.Members,Is.Empty);Assert.That(result.Diagnostics.Items.Select(d=>d.Code),Does.Contain("DOC_API_SOURCE_LIMIT"));}
 [Test]public void InvalidBudgetIsConfigurationFailure(){Expect.Error("DOC_API_CONFIG",()=>EvoApiFixture.Extract("public class A{}",o=>o with{MaxSourceBytes=0}));}

}
