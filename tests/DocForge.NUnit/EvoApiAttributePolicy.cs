using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiAttributePolicy
{
 [Test]public void ExplicitExcludedAttributeHidesOnlyMarkedMembers(){string source="public class A{[System.Obsolete] public void Hidden(){} public void Visible(){}}";var result=EvoApiFixture.Extract(source,o=>o with{ExcludeAttributes=["System.ObsoleteAttribute"]});Assert.That(result.Members.Any(m=>m.Name.Contains("Hidden",StringComparison.Ordinal)),Is.False);Assert.That(result.Members.Any(m=>m.Name.Contains("Visible",StringComparison.Ordinal)),Is.True);Assert.That(EvoApiFixture.Extract(source).Members.Any(m=>m.Name.Contains("Hidden",StringComparison.Ordinal)),Is.True);}

}
