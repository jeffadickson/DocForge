using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class RedactionPolicy
{
 [Test]public void LongestOverlappingSecretWins(){var filter=new StreamingRedactor(["secret","secret-value"]);string result=filter.Transform("secret-")+filter.Transform("value and secret",true);Assert.That(result,Is.EqualTo("[REDACTED] and [REDACTED]"));}
 [Test]public void FinalFlushRetainsNonSecrets(){var filter=new StreamingRedactor(["secret"]);Assert.That(filter.Transform("abc")+filter.Transform("",true),Is.EqualTo("abc"));Assert.That(filter.Redacted,Is.False);}
 [Test]public void OversizedSecretsSuppressOutput(){var filter=new StreamingRedactor([new string('a',65537)]);Assert.That(filter.Transform("unknown log",true),Does.Contain("suppressed"));Assert.That(filter.Redacted,Is.True);}

}
