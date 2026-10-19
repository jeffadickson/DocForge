using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiXmlReferences
{
 [Test]public void SeeAlsoIsNarrativeResolvable(){string xml="<member><seealso cref=\"T:Other\"/></member>";Assert.That(ApiDocumentation.References(xml),Is.EqualTo(new[]{"T:Other"}));Assert.That(ApiDocumentation.Render(new("T:A","A","A",xml,new("a.cs",1,1)),new()),Does.Contain("T:Other"));}
 [Test]public void IncludeDoesNotReadArbitraryFiles(){var d=new DiagnosticBag();ApiDocumentation.Render(new("T:A","A","A","<member><include file=\"missing.xml\" path=\"*\"/></member>",new("a.cs",1,1)),d);Assert.That(d.Items.Select(x=>x.Code),Does.Contain("DOC_API_INCLUDE_UNSUPPORTED"));}

}
