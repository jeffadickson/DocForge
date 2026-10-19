using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EpubSemanticTargets
{
 [Test]public async Task FigureAliasesDoNotDuplicateIds(){var page=MarkdownFrontend.Parse("x.md","/x.md","# Heading",new());page.Route="x.html";page.LocalSymbols.Add(new("std","figure","figure","figure","Figure 1",new("x.md",1,1)));page.LocalSymbols.Add(new("std","label","figure","figure","Figure 1",new("x.md",1,1)));var doc=await EpubFixture.Chapter(page);Assert.That(doc.Descendants().Count(e=>(string?)e.Attribute("id")=="figure"),Is.EqualTo(1));}

}
