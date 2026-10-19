using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiDocPrecedence
{
 [Test]public void AuthoredSummaryWinsOverInheritedSummary(){var result=EvoApiFixture.Extract("/// <summary>Base.</summary><remarks>Details.</remarks>\npublic class Base{} /// <summary>Own.</summary><inheritdoc/>\npublic class Derived:Base{}",o=>o with{ExpandInheritdoc=true});string xml=result.Members.Single(m=>m.Id=="T:Derived").Xml;Assert.That(xml,Does.Contain("Own."));Assert.That(xml,Does.Not.Contain("Base."));Assert.That(xml,Does.Contain("Details."));}
 [Test]public void InlineInheritdocCopiesOnlyTheMatchingSection(){var result=EvoApiFixture.Extract("/// <summary>Base.</summary><remarks>Other.</remarks>\npublic class Base{} /// <summary>Before <inheritdoc/> After</summary>\npublic class Derived:Base{}",o=>o with{ExpandInheritdoc=true});string xml=result.Members.Single(m=>m.Id=="T:Derived").Xml;Assert.That(xml,Does.Contain("Before Base. After"));Assert.That(xml,Does.Not.Contain("Other."));}

}
