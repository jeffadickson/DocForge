using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ScopedLanguage
{
 [Test]public void ComponentLocaleControlsDocumentLanguage(){var p=new TestProject();var b=p.Load();var d=new DiagnosticBag();var page=MarkdownFrontend.Parse("fr/index.md",Path.Combine(b.SourceRoot,"fr/index.md"),"# Bonjour",d);page.Route="fr/index.html";page.Scope=new("p","1","fr",b.SourceRoot,"fr");Assert.That(HtmlRenderer.Render(page,b),Does.Contain("<html lang=\"fr\">"));}

}
