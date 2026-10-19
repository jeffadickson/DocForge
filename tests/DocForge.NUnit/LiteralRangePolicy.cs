using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class LiteralRangePolicy
{
 [TestCase("9999999999999999999")][TestCase("1-9999999999999999999")][TestCase("2-1")][TestCase("0")][TestCase("1-99")]
 public void BadRangesAreContentFailures(string selection)
 {var p=new TestProject();p.Write("docs/code.txt","one\ntwo");var build=p.Load();var snapshot=InputSnapshot.Capture(build);var line=new MappedLine("","index.rst",Path.Combine(build.SourceRoot,"index.rst"),1,"");Expect.Error("DOC_LITERAL_LINES",()=>LiteralIncludes.Expand(build,snapshot,line,"code.txt",new Dictionary<string,string>{{"lines",selection}},[]));}

}
