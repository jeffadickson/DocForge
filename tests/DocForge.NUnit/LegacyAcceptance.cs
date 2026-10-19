using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
[NonParallelizable]
public sealed class LegacyAcceptance
{
 public static IEnumerable<TestCaseData> ExistingCases()
 {
  string root=Environment.GetEnvironmentVariable("DOCFORGE_TEST_ROOT")??throw new InvalidOperationException("Use the scheduled checkpoint script.");
  int checkpoint=int.Parse(Environment.GetEnvironmentVariable("DOCFORGE_CHECKPOINT")??"0",System.Globalization.CultureInfo.InvariantCulture);
  Suite.Prepare(root,checkpoint);
  return Suite.Cases.Select(c=>new TestCaseData(c).SetName("Acceptance: "+c.Name).SetProperty("Requirements",string.Join(",",c.Requirements)));
 }
 [TestCaseSource(nameof(ExistingCases))]
 public async Task Preserve(AcceptanceCase item) { try {await item.Run();}catch(SkipCaseException e){Assert.Ignore(e.Message);} }
}
