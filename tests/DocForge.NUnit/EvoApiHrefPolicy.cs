using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiHrefPolicy
{
 [Test]public void SafeExternalHrefRetainsItsTitle(){var d=new DiagnosticBag();var links=ApiDocumentation.ExternalReferences("<member><seealso href=\"https://example.test/api\">API manual</seealso></member>",d,new("a.cs",1,1));Assert.That(links.Single().Title,Is.EqualTo("API manual"));Assert.That(d.Items,Is.Empty);}
 [Test]public void UnsafeHrefCannotRenderAnExecutableLink(){var d=new DiagnosticBag();Assert.That(ApiDocumentation.ExternalReferences("<member><see href=\"javascript:alert(1)\"/></member>",d,new("a.cs",1,1)),Is.Empty);Assert.That(d.Items.Select(x=>x.Code),Does.Contain("DOC_LINK_SCHEME"));}

}
