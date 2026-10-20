using NUnit.Framework;
using DocForge.Tests;
using System.Text;
using System.Text.Json;
namespace DocForge.NUnitTests;
public sealed class EvoSourceCapture
{
 [Test]public void CurrentSnapshotMatchesActualSources(){string run=Environment.GetEnvironmentVariable("DOCFORGE_RUN_DIR")??"";if(run!="iterations/runs/evolution-20261019")Assert.Ignore("Evolution capture applies only to its own scheduled run.");int number=int.Parse(Environment.GetEnvironmentVariable("DOCFORGE_CHECKPOINT")!);using var snapshot=JsonDocument.Parse(File.ReadAllText(Path.Combine(Suite.Root,run,"checkpoints",$"{number:000}-inputs.json")));foreach(var input in snapshot.RootElement.GetProperty("files").EnumerateObject()){byte[] bytes=File.ReadAllBytes(Path.Combine(Suite.Root,input.Name));string hash;try{hash=RenderCache.HashText(new UTF8Encoding(false,true).GetString(bytes).TrimStart('\uFEFF').Replace("\r\n","\n"));}catch(DecoderFallbackException){hash=RenderCache.Hash(bytes);}Assert.That(hash,Is.EqualTo(input.Value.GetString()),input.Name);}}
}
