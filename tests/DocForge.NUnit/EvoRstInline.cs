using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class EvoRstInline
{
 static (string Text,DiagnosticBag Diagnostics) Convert(string text){var d=new DiagnosticBag();return(RstInline.Convert(text,new("part.rst",1,1),d,new Dictionary<string,string>{{"name","expanded"}}),d);}
 [Test]public void InlineCodeIsNotMarkup(){var result=Convert("``:unknown:`bad` |name|``");Assert.That(result.Text,Does.Contain("|name|"));Assert.That(result.Diagnostics.Items,Is.Empty);}
 [Test]public void StandardRolesHaveSemanticMarkup(){foreach(string role in new[]{"emphasis","strong","title-reference","literal","code"}){var result=Convert(":"+role+":`value`");Assert.That(result.Diagnostics.Items,Is.Empty);var page=MarkdownFrontend.Parse("part.md","part.md",result.Text,new());string html=MarkdownFrontend.Render(page);Assert.That(html,Does.Contain(role=="strong"?"<strong>":role is "code" or "literal"?"<code>":"<em>"));}}
 [Test]public void AbbreviationTitlesAreEscaped(){var result=Convert(":abbr:`API (a \"quoted\" <term>)`");Assert.That(result.Text,Does.Contain("&quot;quoted&quot;"));Assert.That(result.Text,Does.Contain("&lt;term&gt;"));Assert.That(result.Diagnostics.Items,Is.Empty);}
}
