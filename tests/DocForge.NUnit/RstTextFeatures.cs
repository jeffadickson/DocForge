using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class RstTextFeatures
{
 [Test]public void SubstitutionsAndFootnotesBecomeSharedMarkup(){var d=new DiagnosticBag();var page=ReStructuredTextFrontend.Parse(SourceText.From("x.rst","/x.rst","Title\n=====\n\n.. |tool| replace:: DocForge\n\n|tool| has a note [1]_.\n\n.. [1] Source note."),d);string html=MarkdownFrontend.Render(page);Assert.That(html,Does.Contain("DocForge"));Assert.That(html,Does.Contain("Source note."));Assert.That(d.Items,Is.Empty);}
 [Test]public void DuplicateSubstitutionsAreDiagnosed(){var d=new DiagnosticBag();ReStructuredTextFrontend.Parse(SourceText.From("x.rst","/x.rst",".. |tool| replace:: One\n.. |tool| replace:: Two"),d);Assert.That(d.Items.Select(x=>x.Code),Does.Contain("DOC_RST_SUBSTITUTION_DUPLICATE"));}

}
