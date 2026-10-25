using DocForge.Build;
using DocForge.Tests;
using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class ClosurePlanCases
{
 [Test]public void PlanBindsEveryDedicatedAcceptanceMethod(){var ledger=Data.Read(Path.Combine(Suite.Root,ClosureEvidence.Ledger));var rows=Requirements.Read(Suite.Root).ToDictionary(r=>Data.Text(r!["id"]),r=>r!);var methods=new[]{typeof(ClosureAcceptanceCases),typeof(FullManualMigrationCases)}.SelectMany(t=>t.GetMethods()).Where(m=>m.Name.StartsWith("Closure",StringComparison.Ordinal)).Select(m=>m.Name).ToHashSet(StringComparer.Ordinal);var claims=ledger["requirements"]!.AsObject();Assert.That(claims.Count,Is.EqualTo(21));Assert.That(methods.Count,Is.EqualTo(42));var bound=claims.SelectMany(p=>p.Value!["tests"]!.AsArray().Select(Data.Text)).ToHashSet(StringComparer.Ordinal);Assert.That(bound.SetEquals(methods),Is.True);foreach(var (id,claim) in claims){Assert.That(Data.Text(claim!["acceptance"]),Is.EqualTo(Data.Text(rows[id]["acceptance"])));Assert.That(Data.Text(claim["requirementSha256"]),Is.EqualTo(ClosureEvidence.AcceptanceHash(Data.Text(rows[id]["requirement"]))));}}
}