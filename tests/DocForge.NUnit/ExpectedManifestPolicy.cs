using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ExpectedManifestPolicy
{
 [Test]public async Task NullCategoriesNeverBuild(){var p=new TestProject();p.Write("expected.json","{\"schemaVersion\":1,\"builder\":\"native\",\"pages\":null,\"targets\":[],\"references\":[],\"navigation\":[],\"assets\":[],\"diagnostics\":[]}");await Expect.ErrorAsync("DOC_MANIFEST_SCHEMA",()=>BuildSemantics.BuildAndCompareAsync(p.Load(),Path.Combine(p.Root,"expected.json"),CancellationToken.None));Assert.That(Directory.Exists(p.Output),Is.False);}
 [TestCase(2,"native")][TestCase(1,"other")]public void UnknownContractFails(int schema,string builder){Expect.Error("DOC_MANIFEST_SCHEMA",()=>BuildSemantics.ValidateExpected(new(){SchemaVersion=schema,Builder=builder}));}

}
