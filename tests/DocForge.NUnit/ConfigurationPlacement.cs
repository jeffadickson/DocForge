using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ConfigurationPlacement
{
 [Test]public void ConfigurationCannotBeReplacedByItsOwnBuild(){var p=new TestProject();var build=p.Load();foreach(string root in new[]{build.OutputRoot,build.CacheRoot})Expect.Error("DOC_CONFIG_OVERLAP",()=>PathRules.ValidateRoots(build with{Document=build.Document with{FilePath=Path.Combine(root,"docforge.json")}}));}

}
