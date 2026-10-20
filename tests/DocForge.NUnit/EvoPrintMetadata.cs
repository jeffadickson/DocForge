using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoPrintMetadata
{
 static (ResolvedBuild Build,DocPage Page) Fixture(string text){var p=new TestProject();p.Configure(c=>c["book"]=new System.Text.Json.Nodes.JsonObject{["title"]="Book",["chapters"]=new System.Text.Json.Nodes.JsonArray("index.md")});var page=MarkdownFrontend.Parse("index.md",Path.Combine(p.Root,"docs/index.md"),text,new());page.Route="index.html";return(p.Load(),page);}
 [Test]public void ChapterLanguageComesFromItsScope(){var(build,page)=Fixture("# Bonjour");page.Scope=new("component","1","fr",build.SourceRoot,"");string html=PrintBook.Render(build,[page]);Assert.That(html,Does.Contain("<article lang=\"fr\""));Assert.That(html,Does.Contain("<html lang=\"en\""));}
 [Test]public void DataAttributesAreNotAnchorAttributes(){var(build,page)=Fixture("<div data-id=\"raw\" id=\"actual\">text</div>");string html=PrintBook.Render(build,[page]);Assert.That(html,Does.Contain("data-id=\"raw\""));Assert.That(html,Does.Contain("id=\""+PrintBook.Prefix(page)+"-actual\""));}
}
