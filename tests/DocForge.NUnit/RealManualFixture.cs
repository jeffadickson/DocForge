using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public static class RealManualFixture
{
 public static string Root=>Path.Combine(Suite.Root,"tests/fixtures/real-manual/sphinx-notfound-page-1.1.0");
 public static CorpusDescriptor Descriptor=>System.Text.Json.JsonSerializer.Deserialize<CorpusDescriptor>(File.ReadAllText(Path.Combine(Root,"corpus.json")),ConfigurationJson.Options)!;
 public static TestProject Materialize(){var p=new TestProject();Directory.Delete(Path.Combine(p.Root,"docs"),true);Directory.CreateDirectory(Path.Combine(p.Root,"docs"));foreach(var input in Descriptor.FileHashes){byte[] bytes=Convert.FromBase64String(File.ReadAllText(Path.Combine(Root,input.Key+".b64")));Assert.That(RenderCache.Hash(bytes),Is.EqualTo(input.Value),input.Key);string destination=PathRules.Confined(p.Root,input.Key);Directory.CreateDirectory(Path.GetDirectoryName(destination)!);File.WriteAllBytes(destination,bytes);}p.Write("corpus.json",System.Text.Json.JsonSerializer.Serialize(Descriptor,ConfigurationJson.Options));p.Configure(c=>{c["entry"]="index.rst";c["navigation"]=null;});return p;}
}
