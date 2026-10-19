using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class VariantPolicy
{
 [TestCase("https://example.test/v1/?secret=yes")][TestCase("https://example.test/v1/#anchor")][TestCase("https://example.test/v1")]
 public void InvalidVariantFails(string url){var c=new BuildConfig {Publishing=new("https://example.test/",[new("1","en",url,"One")])};Expect.Error("DOC_PUBLISHING_VARIANTS",()=>ConfigurationValidator.Validate(new(c,"x.json",new HashSet<string>())));}
 [Test] public void NfcDuplicateVariantsFail(){var c=new BuildConfig{Publishing=new("https://example.test/",[new("é","en","https://example.test/a/","A"),new("e\u0301","en","https://example.test/b/","B")])};Expect.Error("DOC_PUBLISHING_VARIANTS",()=>ConfigurationValidator.Validate(new(c,"x.json",new HashSet<string>())));}

}
