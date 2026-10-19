using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiSignatureFidelity
{
 [Test]public void PublicGenericContractsRetainConstraints(){var result=EvoApiFixture.Extract("public class Box<T> where T:class { public virtual void Run(ref int value){} }");Assert.That(result.Members.Single(m=>m.Id=="T:Box\u00601").Signature,Does.Contain("where T : class"));var method=result.Members.Single(m=>m.Id.StartsWith("M:Box",StringComparison.Ordinal));Assert.That(method.Signature,Does.Contain("public"));Assert.That(method.Signature,Does.Contain("ref int value"));}

}
