using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ComponentPrefixPolicy
{
 [Test]public void CanonicallyEquivalentPrefixesCannotCompose(){var config=new BuildConfig{Components=[new("one","é","origin","revision",new string('a',64),"one","1","en"),new("two","e\u0301","origin","revision",new string('b',64),"two","1","en")]};Expect.Error("DOC_COMPONENT_CONFIG",()=>ConfigurationValidator.Validate(new(config,"x.json",new HashSet<string>())));}

}
