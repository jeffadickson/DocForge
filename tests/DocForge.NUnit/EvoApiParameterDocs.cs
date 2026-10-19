using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiParameterDocs
{
 [Test]public void OverrideParameterNamesReplaceBaseNames(){var result=EvoApiFixture.Extract("public class Base { /// <summary>Uses <paramref name=\"value\"/>.</summary><param name=\"value\">Input.</param>\n public virtual void Run(int value){} } public class Derived:Base { /// <inheritdoc/>\n public override void Run(int item){} }",o=>o with{ExpandInheritdoc=true});string xml=result.Members.Single(m=>m.Id=="M:Derived.Run(System.Int32)").Xml;Assert.That(xml,Does.Contain("name=\"item\""));Assert.That(xml,Does.Not.Contain("name=\"value\""));}

}
