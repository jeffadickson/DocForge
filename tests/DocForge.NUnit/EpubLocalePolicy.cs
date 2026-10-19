using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EpubLocalePolicy
{
 [Test]public async Task ScopedFrenchChapterKeepsLanguage(){var page=MarkdownFrontend.Parse("fr/x.md","/fr/x.md","# Bonjour",new());page.Route="fr/x.html";page.Scope=new("p","1","fr","/fr","fr");var doc=await EpubFixture.Chapter(page);Assert.That((string?)doc.Root!.Attribute(System.Xml.Linq.XNamespace.Xml+"lang"),Is.EqualTo("fr"));}

}
