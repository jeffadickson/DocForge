using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class EvoTabsAliases
{
 [Test]public void AliasesProduceStaticDetails(){var d=new DiagnosticBag();var page=ReStructuredTextFrontend.Parse(SourceText.From("part.rst","part.rst",".. tabs::\n\n   .. tab:: CSharp\n\n      **compiled**\n\n   .. tab:: Python\n\n      interpreted\n"),d);string html=MarkdownFrontend.Render(page);Assert.That(html,Does.Contain("<summary>CSharp</summary>"));Assert.That(html,Does.Contain("<summary>Python</summary>"));Assert.That(html,Does.Contain("<strong>compiled</strong>"));Assert.That(d.Items,Is.Empty);}
}
