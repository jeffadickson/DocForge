using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiInheritance
{
 private const string Source="public class Base { /// <summary>Base contract.</summary>\n public virtual void Run(){} } public class Derived:Base { /// <inheritdoc/>\n public override void Run(){} }";
 [Test]public void OptInCopiesTheBaseContract(){var result=EvoApiFixture.Extract(Source,o=>o with{ExpandInheritdoc=true});Assert.That(result.Members.Single(m=>m.Id=="M:Derived.Run").Xml,Does.Contain("Base contract."));}
 [Test]public void DisabledExpansionRetainsTheExplicitMarker(){var result=EvoApiFixture.Extract(Source);Assert.That(result.Members.Single(m=>m.Id=="M:Derived.Run").Xml,Does.Contain("inheritdoc"));}

}
