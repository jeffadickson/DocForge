using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class OwnershipMarkerPolicy
{
 [TestCase("{\"schemaVersion\":1,\"engine\":\"Other\",\"engine\":\"DocForge\"}")]
 [TestCase("{\"schemaVersion\":\"1\",\"engine\":\"DocForge\"}")]
 [TestCase("{\"schemaVersion\":true,\"engine\":\"DocForge\"}")]
 [TestCase("{\"schemaVersion\":1,\"engine\":null}")][TestCase("[]")][TestCase("{")]
 public void AmbiguousMarkersFail(string json){var p=new TestProject();Directory.CreateDirectory(p.Output);File.WriteAllText(Path.Combine(p.Output,OutputTransaction.Marker),json);Assert.That(OutputTransaction.IsOwned(p.Output),Is.False);}

}
