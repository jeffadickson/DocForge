using NUnit.Framework;
using DocForge.Tests;
using System.Text.Json;
namespace DocForge.NUnitTests;
public sealed class EvoEvidenceIntegrity
{
 [Test]public void PassingAndFailedAttemptsRetainTheirOwnEvidence(){string root=Path.Combine(Suite.Root,"iterations/runs/evolution-20261019/checkpoints");foreach(string name in new[]{"050","050-attempt001"}){using var report=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,name+".json")));foreach(var artifact in report.RootElement.GetProperty("artifacts").EnumerateObject())Assert.That(RenderCache.Hash(File.ReadAllBytes(Path.Combine(root,name,artifact.Name))),Is.EqualTo(artifact.Value.GetString()),name+"/"+artifact.Name);Assert.That(RenderCache.Hash(File.ReadAllBytes(Path.Combine(root,name,"reportgenerator-summary.json"))),Is.EqualTo(report.RootElement.GetProperty("reportGeneratorSummarySha256").GetString()));}using var failure=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"050-attempt001.json")));Assert.That(failure.RootElement.GetProperty("outcome").GetString(),Is.EqualTo("failed"));}
}
