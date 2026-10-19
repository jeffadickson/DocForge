using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EntityTextPolicy
{
 [Test]public async Task EntitiesRemainPartOfSemanticTitles(){var page=MarkdownFrontend.Parse("x.md","/x.md","# A &amp; B\n\n&lt;literal&gt;",new());page.Route="x.html";Assert.That(page.Title,Is.EqualTo("A & B"));var doc=await EpubFixture.Chapter(page);Assert.That(doc.Root!.Value,Does.Contain("<literal>"));}
 [Test]public void AutolinksContributePlainText(){var page=MarkdownFrontend.Parse("x.md","/x.md","# <https://example.test/>",new());Assert.That(page.Title,Is.EqualTo("https://example.test/"));}

}
