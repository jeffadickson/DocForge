using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ApiCommentPolicy
{
 [Test]public void CommentMarkupIsEscapedAndSupportedSectionsRemainReadable(){var d=new DiagnosticBag();var xml="<member><summary>A &lt;tag&gt; with <c>code</c>.</summary><param name=\"value\">Value.</param><returns>Result.</returns><inheritdoc/></member>";var text=ApiDocumentation.Render(new("M:A","A","A()",xml,new("a.cs",1,1)),d);Assert.That(text,Does.Contain("&lt;tag&gt;"));Assert.That(text,Does.Contain("<code>code</code>"));Assert.That(text,Does.Contain("Result."));Assert.That(d.Items.Select(x=>x.Code),Does.Contain("DOC_API_INHERITDOC_UNSUPPORTED"));}
 [Test]public void MalformedXmlCannotInventReferences(){Assert.That(ApiDocumentation.References("<member><see"),Is.Empty);var d=new DiagnosticBag();ApiDocumentation.Render(new("T:A","A","A","<member>",new("a.cs",1,1)),d);Assert.That(d.Items.Select(x=>x.Code),Does.Contain("DOC_API_XML"));}

}
