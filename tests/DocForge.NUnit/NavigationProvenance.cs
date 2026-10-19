using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class NavigationProvenance
{
 [Test]public async Task MissingNavigationReportsRelativeConfig(){var p=new TestProject();p.Configure(c=>c["navigation"]=new System.Text.Json.Nodes.JsonArray(new System.Text.Json.Nodes.JsonObject{["page"]="absent.md"}));var result=await p.Build();var error=result.Diagnostics.Single(d=>d.Code=="DOC_NAV_MISSING");Assert.That(error.Source!.Path,Is.EqualTo("docforge.json"));Assert.That(error.Source.Line,Is.EqualTo(1));}

}
