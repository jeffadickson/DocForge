using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class EvoApiDeprecation
{
 [Test]public void ObsoleteMetadataRetainsMessageAndErrorFlag(){var(members,_)=EvoApiFixture.Extract("using System;\n/// <summary>Legacy.</summary>\n[Obsolete(\"Use NewApi\",true)]public class OldApi{}");var obsolete=members.Single(x=>x.Id=="T:OldApi").Deprecation;Assert.That(obsolete,Is.Not.Null);Assert.That(obsolete!.Message,Is.EqualTo("Use NewApi"));Assert.That(obsolete.IsError,Is.True);}
}
