using NUnit.Framework;
using DocForge.Tests;
using System.Text.Json;
namespace DocForge.NUnitTests;
public sealed class EvoRunPolicy
{
 [Test]public void CurrentRunHasContiguousRealArtifactRecords(){if(Environment.GetEnvironmentVariable("DOCFORGE_RUN_DIR")!="iterations/runs/evolution-20261019")Assert.Ignore("Evolution run only.");int checkpoint=int.Parse(Environment.GetEnvironmentVariable("DOCFORGE_CHECKPOINT")!);string path=Path.Combine(Suite.Root,"iterations/runs/evolution-20261019/journal.jsonl");int expected=1;foreach(string line in File.ReadLines(path)){using var record=JsonDocument.Parse(line);Assert.That(record.RootElement.GetProperty("iteration").GetInt32(),Is.EqualTo(expected++));Assert.That(record.RootElement.GetProperty("files").GetArrayLength(),Is.GreaterThan(0));Assert.That(record.RootElement.GetProperty("requirements").GetArrayLength(),Is.GreaterThanOrEqualTo(1));}Assert.That(expected-1,Is.EqualTo(checkpoint));}
}
