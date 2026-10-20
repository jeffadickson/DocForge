using NUnit.Framework;
using DocForge.Tests;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Text.Json.Nodes;
namespace DocForge.NUnitTests;
public sealed class ReviewPluginDependencies
{
 static void Compile(string path,string name,string code,params string[] extra){
  var refs=((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Concat(extra).Distinct().Select(p=>MetadataReference.CreateFromFile(p));
  var compilation=CSharpCompilation.Create(name,[CSharpSyntaxTree.ParseText(code)],refs,new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));using var output=new MemoryStream();var result=compilation.Emit(output);Assert.That(result.Success,Is.True,string.Join("\n",result.Diagnostics));File.WriteAllBytes(path,output.ToArray());
 }
 static (TestProject P,string Helper,string Name) Fixture(bool declared){
  var p=new TestProject();string name="Helper"+Guid.NewGuid().ToString("N"),helper=Path.Combine(p.Root,"helper.dll"),plugin=Path.Combine(p.Root,"plugin.dll");
  Compile(helper,name,"public static class Helper { public static string Value => \"first\"; }");
  Compile(plugin,"Plugin"+Guid.NewGuid().ToString("N"),"public sealed class Plugin:DocForge.IDocForgePlugin { public int ContractVersion=>1;public string Name=>Helper.Value;public int Order=>0;public bool CompleteDependencies=>true;public void Transform(DocForge.PluginContext context){} }",helper,typeof(IDocForgePlugin).Assembly.Location);
  p.Configure(c=>c["plugins"]=JsonSerializerNode(new PluginOptions("plugin.dll","Plugin",declared?["helper.dll"]:[])));return(p,helper,name);
 }
 static JsonNode JsonSerializerNode(PluginOptions option)=>JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new[]{option},ConfigurationJson.Options))!;
 [Test]public async Task DeclaredHelperLoadsAndChangedBytesInvalidateReuse(){
  var (p,helper,name)=Fixture(true);Assert.That((await p.Build()).Success,Is.True);Assert.That((await p.Build()).CacheHits,Is.EqualTo(2));Compile(helper,name,"public static class Helper { public static string Value => \"second\"; }");var changed=await p.Build();Assert.That(changed.Success,Is.True);Assert.That(changed.CacheHits,Is.Zero);
 }
 [Test]public async Task UndeclaredSiblingHelperIsNotProbed(){var (p,_,_)=Fixture(false);await Expect.ErrorAsync("DOC_PLUGIN_LOAD",()=>p.Build());Assert.That(Directory.Exists(p.Output),Is.False);}
 [Test]public void DuplicateDeclaredAssemblyNamesAreRejected(){var (p,helper,_)=Fixture(true);File.Copy(helper,Path.Combine(p.Root,"duplicate.dll"));p.Configure(c=>c["plugins"]=JsonSerializerNode(new PluginOptions("plugin.dll","Plugin",["helper.dll","duplicate.dll"])));var b=p.Load();Expect.Error("DOC_PLUGIN_DEPENDENCY",()=>ManagedPlugins.Load(b,InputSnapshot.Capture(b)));}
 [Test]public async Task DeclaredVersionMismatchIsRejected(){var (p,helper,name)=Fixture(true);Compile(helper,name,"[assembly:System.Reflection.AssemblyVersion(\"2.0.0.0\")] public static class Helper {public static string Value=>\"wrong\";}");await Expect.ErrorAsync("DOC_PLUGIN_LOAD",()=>p.Build());}
}
