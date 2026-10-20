using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoCorpusLayout
{
 static (TestProject Project,CorpusDescriptor Corpus) Fixture(){var p=new TestProject();p.Write("LICENSE","Synthetic fixture license");p.Write("docs/conf.py","raise RuntimeError('must not execute')");p.Write("extension.py","extension source");var paths=new[]{"LICENSE","docs/conf.py","extension.py"};return(p,new CorpusDescriptor{SchemaVersion=1,Kind="synthetic",SourceRevision="fixture",LicenseFile="LICENSE",CorpusRoot=".",ConfigurationFile="docs/conf.py",FileHashes=paths.ToDictionary(x=>x,x=>RenderCache.Hash(File.ReadAllBytes(Path.Combine(p.Root,x))))});}
 static Task<CorpusDescriptor> Verify(TestProject p,CorpusDescriptor corpus,bool real=false){p.Write("corpus.json",System.Text.Json.JsonSerializer.Serialize(corpus,ConfigurationJson.Options));return CorpusProvenance.VerifyAsync(p.Load(),Path.Combine(p.Root,"corpus.json"),real,CancellationToken.None);}
 [Test]public async Task RepositoryLayoutPinsRootLicenseAndDocsConfig(){var(p,corpus)=Fixture();Assert.That((await Verify(p,corpus)).ConfigurationFile,Is.EqualTo("docs/conf.py"));Assert.That(File.Exists(Path.Combine(p.Root,"executed")),Is.False);}
 [Test]public async Task MalformedHashFailsBeforeComparison(){var(p,corpus)=Fixture();var hashes=new Dictionary<string,string>(corpus.FileHashes){["extension.py"]="invalid"};await Expect.ErrorAsync("DOC_CORPUS_SCHEMA",()=>Verify(p,corpus with{FileHashes=hashes}));}
 [Test]public async Task MovingTagsCannotSatisfyRevisionPin(){var(p,corpus)=Fixture();await Expect.ErrorAsync("DOC_CORPUS_REVISION",()=>Verify(p,corpus with{Kind="real-manual",SourceRevision="v1.0"},true));}
 [Test]public async Task GeneratedFilesCannotCountAsPinnedSources(){var(p,corpus)=Fixture();p.Write("_site/generated.txt","generated");var hashes=new Dictionary<string,string>(corpus.FileHashes){["_site/generated.txt"]=RenderCache.HashText("generated")};await Expect.ErrorAsync("DOC_CORPUS_SCOPE",()=>Verify(p,corpus with{FileHashes=hashes}));}
 [Test]public async Task RealManualNeedsSourceOrigin(){var(p,corpus)=Fixture();await Expect.ErrorAsync("DOC_CORPUS_ORIGIN",()=>Verify(p,corpus with{Kind="real-manual",SourceRevision=new string('a',40)},true));}
}
