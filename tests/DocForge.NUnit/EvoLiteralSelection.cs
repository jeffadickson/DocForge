using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoLiteralSelection
{
 [Test]public void MarkersPrecedeRangesAndDedent(){var p=new TestProject();p.Write("docs/snippet.txt","before\nBEGIN\n    one\n    two\nEND\nafter");p.Write("docs/part.rst",".. literalinclude:: snippet.txt\n   :start-after: BEGIN\n   :end-before: END\n   :lines: 2\n   :dedent: 4\n   :prepend: opening\n   :append: closing\n");var build=p.Load();var source=NativeSourceReader.Read(build,InputSnapshot.Capture(build),Path.Combine(build.SourceRoot,"part.rst"));Assert.That(source.Text,Does.Contain("opening\ntwo\nclosing"));Assert.That(source.Lines.Single(l=>l.Text=="two").Line,Is.EqualTo(4));}
}
