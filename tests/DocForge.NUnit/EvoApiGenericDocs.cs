using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiGenericDocs
{
 [Test]public void GenericOverrideDocsUseDerivedParameterNames(){var result=EvoApiFixture.Extract("public class Base { /// <summary>Uses <typeparamref name=\"T\"/>.</summary><typeparam name=\"T\">Type.</typeparam>\n public virtual void Run<T>(){} } public class Derived:Base { /// <inheritdoc/>\n public override void Run<U>(){} }",o=>o with{ExpandInheritdoc=true});string xml=result.Members.Single(m=>m.Id.StartsWith("M:Derived.Run",StringComparison.Ordinal)).Xml;Assert.That(xml,Does.Contain("name=\"U\""));Assert.That(xml,Does.Not.Contain("name=\"T\""));}

}
