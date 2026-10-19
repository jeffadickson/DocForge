using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoIncludeRootPolicy
{
 [Test]public void MissingDeclaredRootIsContentFailure(){var p=new TestProject();p.Configure(c=>c["includeRoots"]=new System.Text.Json.Nodes.JsonArray("missing"));Expect.Error("DOC_INCLUDE_ROOT_MISSING",()=>InputSnapshot.Capture(p.Load()));}
 [Test]public void GeneratedCacheCannotBeAnIncludeRoot(){var p=new TestProject();p.Configure(c=>c["includeRoots"]=new System.Text.Json.Nodes.JsonArray(".docforge/cache"));Expect.Error("DOC_INCLUDE_OVERLAP",()=>InputSnapshot.Capture(p.Load()));}

}
