using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoIncludeSelection
{
 static SourceText Read(string text,string directive){var p=new TestProject();p.Write("docs/part.txt",text);p.Write("docs/part.rst",directive);var build=p.Load();return NativeSourceReader.Read(build,InputSnapshot.Capture(build),Path.Combine(build.SourceRoot,"part.rst"));}
 [Test]public void LineSelectionRunsBeforeNestedExpansion(){var result=Read(".. include:: missing.rst\nkeep\nlast",".. include:: part.txt\n   :start-line: 1\n   :end-line: 2\n");Assert.That(result.Text,Is.EqualTo("keep"));Assert.That(result.Lines[0].Line,Is.EqualTo(2));}
 [Test]public void MissingMarkersDoNotFallBackToWholeFile(){Expect.Error("DOC_INCLUDE_MARKER",()=>Read("part",".. include:: part.txt\n   :start-after: absent\n"));}
 [Test]public void LiteralFlagDoesNotExpandPayload(){var result=Read(".. include:: missing.rst",".. include:: part.txt\n   :literal:\n");Assert.That(result.Text,Does.Contain(".. include:: missing.rst"));var d=new DiagnosticBag();var page=ReStructuredTextFrontend.Parse(result,d);Assert.That(d.Items,Is.Empty);}
 [Test]public void FencedPayloadCannotExpandIncludes(){var result=Read("unused","```rst\n.. include:: missing.rst\n```\n");Assert.That(result.Text,Does.Contain("missing.rst"));}
}
