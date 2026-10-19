using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class CorpusHashPolicy
{
 [Test]public async Task SyntheticMetadataNeverBecomesRealManualEvidence()
 {var p=new TestProject();p.Write("docs/LICENSE","Synthetic fixture license");p.Write("docs/conf.py","raise RuntimeError('not executed')");p.Write("docs/included.rst","included text");var hashes=new Dictionary<string,string>();foreach(string path in new[]{"LICENSE","conf.py","included.rst"})hashes[path]=RenderCache.Hash(File.ReadAllBytes(Path.Combine(p.Root,"docs",path)));var corpus=new CorpusDescriptor{SchemaVersion=1,Kind="synthetic",SourceRevision="fixture-1",LicenseFile="LICENSE",FileHashes=hashes};p.Write("corpus.json",System.Text.Json.JsonSerializer.Serialize(corpus,ConfigurationJson.Options));string descriptor=Path.Combine(p.Root,"corpus.json");Assert.That((await CorpusProvenance.VerifyAsync(p.Load(),descriptor,false,CancellationToken.None)).Kind,Is.EqualTo("synthetic"));await Expect.ErrorAsync("DOC_CORPUS_SYNTHETIC",()=>CorpusProvenance.VerifyAsync(p.Load(),descriptor,true,CancellationToken.None));p.Write("docs/included.rst","changed");await Expect.ErrorAsync("DOC_CORPUS_HASH",()=>CorpusProvenance.VerifyAsync(p.Load(),descriptor,false,CancellationToken.None));}

}
