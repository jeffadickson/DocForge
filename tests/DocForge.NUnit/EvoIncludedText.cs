using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoIncludedText
{
 static IReadOnlyList<MappedLine> Source(string text)=>SourceText.From("part.txt","part.txt",text).Lines;
 static Dictionary<string,string> Options(params string[] pairs)=>Enumerable.Range(0,pairs.Length/2).ToDictionary(i=>pairs[2*i],i=>pairs[2*i+1]);
 [Test]public void LineSlicesKeepCoordinates(){var result=IncludedText.Lines(Source("one\ntwo\nthree\nfour"),Options("start-line","1","end-line","-1"));Assert.That(result.Select(x=>x.Text),Is.EqualTo(new[]{"two","three"}));Assert.That(result[0].Line,Is.EqualTo(2));}
 [Test]public void StartMarkerKeepsUnicodeColumn(){var result=IncludedText.Markers(Source("skip\n😀BEGINvalue\nlast"),Options("start-after","BEGIN"));Assert.That(result[0].Text,Is.EqualTo("value"));var mapped=new SourceText("part.txt","part.txt",result,new HashSet<string>());Assert.That(mapped.Position(0,0).Column,Is.EqualTo(7));Assert.That(result[0].Line,Is.EqualTo(2));}
 [Test]public void EndMarkerKeepsTextBeforeMarker(){var result=IncludedText.Markers(Source("keep\nvalue END hidden\nafter"),Options("end-before","END"));Assert.That(result.Select(x=>x.Text),Is.EqualTo(new[]{"keep","value "}));Expect.Error("DOC_INCLUDE_MARKER",()=>IncludedText.Markers(Source("text"),Options("end-before","missing")));}
 [Test]public void InclusiveMarkersRetainBoundaryLines(){var result=IncludedText.Markers(Source("before\nBEGIN\nvalue\nEND\nafter"),Options("start-at","BEGIN","end-at","END"),true);Assert.That(result.Select(x=>x.Text),Is.EqualTo(new[]{"BEGIN","value","END"}));Expect.Error("DOC_INCLUDE_MARKER",()=>IncludedText.Markers(Source("BEGIN"),Options("start-at","BEGIN","start-after","BEGIN"),true));}
 [Test]public void DedentRetainsSourceOffsets(){var result=IncludedText.Dedent(Source("    first\n      second\n"),Options("dedent",""));Assert.That(result.Select(x=>x.Text),Is.EqualTo(new[]{"first","  second",""}));Assert.That(result[1].ColumnOffset,Is.EqualTo(4));Expect.Error("DOC_LITERAL_DEDENT",()=>IncludedText.Dedent(Source("x"),Options("dedent","-1")));}
 [Test]public void AuthoredAffixesKeepDirectiveLocation(){var directive=new MappedLine(".. literalinclude:: part","index.rst","index.rst",8,".. literalinclude:: part");var result=IncludedText.Affix(Source("body"),Options("prepend","start","append","end"),directive);Assert.That(result.Select(x=>x.Text),Is.EqualTo(new[]{"start","body","end"}));Assert.That(result[0].Path,Is.EqualTo("index.rst"));Assert.That(result[0].Line,Is.EqualTo(8));Assert.That(result[1].Path,Is.EqualTo("part.txt"));}
 [Test]public void EncodingBoundaryIsExplicit(){IncludedText.Encoding(Options("encoding","UTF-8"));Expect.Error("DOC_INCLUDE_ENCODING",()=>IncludedText.Encoding(Options("encoding","latin-1")));}
}
