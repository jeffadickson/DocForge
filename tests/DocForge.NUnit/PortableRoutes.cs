using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class PortableRoutes
{
 [TestCase("COM¹.txt")][TestCase("lpt².png")][TestCase("con.md")][TestCase("NUL")][TestCase("foo.")]public void ReservedSegmentsFail(string value){Assert.That(RouteRegistry.InvalidSegment(value),Is.True);}
 [Test]public void CaseCollisionsFailDeterministically(){var d=new DiagnosticBag();var routes=new RouteRegistry(d);routes.Add("Guide.html","one");routes.Add("guide.html","two");Assert.That(d.Items.Select(x=>x.Code),Does.Contain("DOC_ROUTE_COLLISION"));}

}
