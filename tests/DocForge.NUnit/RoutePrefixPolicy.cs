using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class RoutePrefixPolicy
{
 [TestCase("assets","assets/image.png")][TestCase("assets/image.png","assets")][TestCase("ASSETS","assets/x.html")]
 public void FileDirectoryConflictsAreContentErrors(string first,string second){var d=new DiagnosticBag();var routes=new RouteRegistry(d);routes.Add(first,"one");routes.Add(second,"two");Assert.That(d.Items.Select(x=>x.Code),Does.Contain("DOC_ROUTE_COLLISION"));}
 [Test]public void SimilarPrefixesRemainDistinct(){var d=new DiagnosticBag();var routes=new RouteRegistry(d);routes.Add("guide.html","one");routes.Add("guide-extra.html","two");Assert.That(d.Items,Is.Empty);}

}
