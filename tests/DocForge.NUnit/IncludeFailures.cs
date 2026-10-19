using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class IncludeFailures
{
 [Test]public void MissingIncludeIsActionable(){var p=new TestProject();var b=p.Load();Expect.Error("DOC_INCLUDE_MISSING",()=>NativeSourceReader.Resolve(b,b.SourceRoot,"absent.rst"));}
 [Test]public void CycleIncludesTheWholeDependencyChain(){var p=new TestProject();p.Write("docs/a.rst",".. include:: b.rst");p.Write("docs/b.rst",".. include:: c.rst");p.Write("docs/c.rst",".. include:: a.rst");var b=p.Load();var error=Expect.Error("DOC_INCLUDE_CYCLE",()=>NativeSourceReader.Read(b,InputSnapshot.Capture(b),Path.Combine(b.SourceRoot,"a.rst")));foreach(string name in new[]{"a.rst","b.rst","c.rst"})Assert.That(error.Message,Does.Contain(name));}

}
