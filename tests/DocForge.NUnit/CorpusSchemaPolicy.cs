using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class CorpusSchemaPolicy
{
 [Test]public async Task UnpinnedLicenseCannotSatisfyGate(){var p=new TestProject();p.Write("corpus.json","{\"schemaVersion\":1,\"kind\":\"real-manual\",\"sourceRevision\":\"pinned\",\"licenseFile\":\"LICENSE\",\"fileHashes\":{\"index.md\":\"abc\"}}");await Expect.ErrorAsync("DOC_CORPUS_SCOPE",()=>CorpusProvenance.VerifyAsync(p.Load(),Path.Combine(p.Root,"corpus.json"),true,CancellationToken.None));}
 [Test]public async Task EmptyCorpusSchemaIsRejected(){var p=new TestProject();p.Write("corpus.json","{}");await Expect.ErrorAsync("DOC_CORPUS_SCHEMA",()=>CorpusProvenance.VerifyAsync(p.Load(),Path.Combine(p.Root,"corpus.json"),true,CancellationToken.None));}

}
