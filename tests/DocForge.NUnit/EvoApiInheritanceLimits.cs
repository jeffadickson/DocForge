using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiInheritanceLimits
{
 [Test]public void UnsupportedPathsStayExplicit(){var result=EvoApiFixture.Extract("/// <inheritdoc path=\"summary/*\"/>\npublic class A{}",o=>o with{ExpandInheritdoc=true});Assert.That(result.Diagnostics.Items.Select(d=>d.Code),Does.Contain("DOC_API_INHERITDOC_PATH"));}
 [Test]public void MissingParentDocumentationIsNotInvented(){var result=EvoApiFixture.Extract("public class A{} /// <inheritdoc/>\npublic class B:A{}",o=>o with{ExpandInheritdoc=true});Assert.That(result.Diagnostics.Items.Select(d=>d.Code),Does.Contain("DOC_API_INHERITDOC_MISSING"));}

}
