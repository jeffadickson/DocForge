using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiNamespaces
{
 [Test]public void NamespaceRootsDoNotMatchSimilarPrefixes(){var result=EvoApiFixture.Extract("namespace PublicApi { public class Visible{} } namespace PublicApi.Child { public class Nested{} } namespace PublicApiExtra {public class Hidden{}}",o=>o with{Namespaces=["PublicApi"]});Assert.That(result.Members.Select(m=>m.Id),Does.Contain("T:PublicApi.Visible"));Assert.That(result.Members.Select(m=>m.Id),Does.Contain("T:PublicApi.Child.Nested"));Assert.That(result.Members.Any(m=>m.Id.Contains("Extra",StringComparison.Ordinal)),Is.False);}

}
