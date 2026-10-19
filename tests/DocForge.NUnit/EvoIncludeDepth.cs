using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoIncludeDepth
{
 [Test]public void DeepAcyclicChainIsBounded(){var p=new TestProject();for(int i=0;i<66;i++)p.Write($"docs/part{i}.rst",i==65?"last":$".. include:: part{i+1}.rst");var build=p.Load();Expect.Error("DOC_INCLUDE_DEPTH",()=>NativeSourceReader.Read(build,InputSnapshot.Capture(build),Path.Combine(build.SourceRoot,"part0.rst")));}
}
