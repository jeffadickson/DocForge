using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiCrefInheritance
{
 [Test]public void ExplicitCrefSelectsTheRequestedContract(){var result=EvoApiFixture.Extract("/// <summary>Chosen.</summary>\npublic class A{} /// <inheritdoc cref=\"A\"/>\npublic class B{}",o=>o with{ExpandInheritdoc=true});Assert.That(result.Members.Single(m=>m.Id=="T:B").Xml,Does.Contain("Chosen."));}
 [Test]public void CyclesProduceBoundedDiagnostics(){var result=EvoApiFixture.Extract("/// <inheritdoc cref=\"B\"/>\npublic class A{} /// <inheritdoc cref=\"A\"/>\npublic class B{}",o=>o with{ExpandInheritdoc=true});Assert.That(result.Diagnostics.Items.Select(d=>d.Code),Does.Contain("DOC_API_INHERITDOC_CYCLE"));}

}
