using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ThemeRenderingPolicy
{
 [Test]public void AuthorMetadataIsEscaped(){var p=new TestProject();var d=new DiagnosticBag();var page=MarkdownFrontend.Parse("x.md","/x.md","# \\<danger\\>",d);page.Route="x.html";var theme=new ThemePackage("<title>{{title}}</title>{{content}}",[],new Dictionary<string,byte[]>(),"f");string html=theme.Render(page,p.Load(),"<p>body</p>",null);Assert.That(html,Does.Contain("&lt;danger&gt;"));Assert.That(html,Does.Contain("<p>body</p>"));}
 [Test]public void UnknownTokenIsDiagnosed(){var p=new TestProject();var page=MarkdownFrontend.Parse("x.md","/x.md","# X",new());Expect.Error("DOC_THEME_TOKEN",()=>new ThemePackage("{{bad}}",[],new Dictionary<string,byte[]>(),"f").Render(page,p.Load(),"",null));}

}
