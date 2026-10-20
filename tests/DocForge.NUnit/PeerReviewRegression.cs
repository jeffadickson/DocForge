using NUnit.Framework;
using DocForge.Tests;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using AngleSharp.Html.Parser;
using System.Net;
using System.Net.Sockets;
namespace DocForge.NUnitTests;
public sealed class PeerReviewRegression
{
 [Test]public async Task PrintQueryLinksStayInBookAndNetworkUrlsStayExternal(){
  var p=new TestProject();p.Write("docs/index.md","# Home\n\n[Topic](guide.md?view=print#topic)\n\n[External](//example.test/guide)\n\n![Remote](//cdn.example.test/image.png)");p.Write("docs/guide.md","# Topic {#topic}");
  p.Configure(c=>c["book"]=new JsonObject{["title"]="Book",["chapters"]=new JsonArray("index.md","guide.md"),["printHtml"]=true});Assert.That((await p.Build()).Success,Is.True);
  var doc=new HtmlParser().ParseDocument(p.ReadOutput("_docforge/book/print.html"));var first=doc.QuerySelector("article")!;string chapter=doc.QuerySelectorAll("article")[1].Id!;
  Assert.That(first.QuerySelector("a")!.GetAttribute("href"),Is.EqualTo("#"+chapter+"-topic"));Assert.That(first.QuerySelectorAll("a")[1].GetAttribute("href"),Is.EqualTo("//example.test/guide"));Assert.That(first.QuerySelector("img")!.GetAttribute("src"),Is.EqualTo("//cdn.example.test/image.png"));
 }
 [TestCase(false)][TestCase(true)]public async Task ComponentToctreesRespectTheirOwnRoot(bool escape){
  var p=new TestProject();Assert.That((await p.Build()).Success,Is.True);string before=p.OutputHashes();p.Write("component/index.rst","Library\n=======\n\n.. toctree::\n\n   "+(escape?"../guide":"/guide\n   nested/start"));p.Write("component/guide.rst","Library guide\n=============");p.Write("component/nested/start.rst","Start\n=====\n\n.. toctree::\n\n   ../guide");
  string root=Path.Combine(p.Root,"component"),digest=ComponentSources.Digest(root,Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories).Select(path=>new KeyValuePair<string,byte[]>(path,File.ReadAllBytes(path))));p.Configure(c=>c["components"]=JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new[]{new ComponentInput("component","library","https://example.test/repo","0123456789abcdef",digest,"library","1","en")},ConfigurationJson.Options)));
  if(escape){await Expect.ErrorAsync("DOC_TOCTREE_PATH",()=>p.Build());Assert.That(p.OutputHashes(),Is.EqualTo(before));return;}
  var result=await p.Build();Assert.That(result.Success,Is.EqualTo(!escape),string.Join("\n",result.Diagnostics));if(escape)Assert.That(result.Diagnostics.Any(d=>d.Code=="DOC_TOCTREE_PATH"),Is.True);else{Assert.That(p.ReadOutput("library/index.html"),Does.Contain("/library/guide.html"));Assert.That(p.ReadOutput("library/nested/start.html"),Does.Contain("/library/guide.html"));}
 }
 [TestCase("method")][TestCase("property")][TestCase("interface")][TestCase("multilevel")][TestCase("renamed")]
 public void MemberInheritdocSubstitutesContainingTypeArguments(string kind){
  string code=kind switch{
   "property"=>"public class Base<T>{ /// <summary>Gets <typeparamref name=\"T\"/>.</summary>\npublic virtual T Value=>default; } public class Derived:Base<int>{ /// <inheritdoc/>\npublic override int Value=>0; }",
   "interface"=>"public interface IContract<T>{ /// <summary>Processes <typeparamref name=\"T\"/>.</summary>\nvoid Run(); } public class Derived:IContract<int>{ /// <inheritdoc/>\npublic void Run(){} }",
   _=>"public class Base<T>{ /// <summary>Processes <typeparamref name=\"T\"/>.</summary>\npublic virtual void Run(){} } "+(kind=="multilevel"?"public class Middle<U>:Base<U>{ /// <inheritdoc/>\npublic override void Run(){} } ":"")+"public class Derived"+(kind=="renamed"?"<U>":"")+":"+(kind=="multilevel"?"Middle<int>":kind=="renamed"?"Base<U>":"Base<int>")+"{ /// <inheritdoc/>\npublic override void Run(){} }"};
  var result=EvoApiFixture.Extract(code,o=>o with{ExpandInheritdoc=true});var member=result.Members.Single(m=>m.Id.StartsWith(kind=="property"?"P:Derived.Value":"M:Derived",StringComparison.Ordinal));var xml=XElement.Parse(member.Xml);Assert.That(xml.Descendants("typeparamref").Any(e=>(string?)e.Attribute("name")=="T"),Is.False);if(kind=="renamed")Assert.That((string?)xml.Descendants("typeparamref").Single().Attribute("name"),Is.EqualTo("U"));else Assert.That(xml.Element("summary")!.Value,Does.Contain("int"));
 }
 [TestCase(false)][TestCase(true)]public void MethodAndContainingTypeParametersDoNotCaptureEachOther(bool parentShadow){
  string parentName=parentShadow?"T":"U",derivedName=parentShadow?"U":"T";
  string code="public class Base<T>{ /// <summary>"+(parentShadow?"Item <typeparamref name=\"T\"/>.":"Container <typeparamref name=\"T\"/>; item <typeparamref name=\"U\"/>.")+"</summary><typeparam name=\""+parentName+"\">Item contract.</typeparam>\npublic virtual void Run<"+parentName+">(){} } public class Derived:Base<int>{ /// <inheritdoc/>\npublic override void Run<"+derivedName+">(){} }";
  var result=EvoApiFixture.Extract(code,o=>o with{ExpandInheritdoc=true});var xml=XElement.Parse(result.Members.Single(m=>m.Id.StartsWith("M:Derived.Run",StringComparison.Ordinal)).Xml);Assert.That((string?)xml.Descendants("typeparamref").Single().Attribute("name"),Is.EqualTo(derivedName));Assert.That((string?)xml.Element("typeparam")!.Attribute("name"),Is.EqualTo(derivedName));if(parentShadow)Assert.That(xml.Descendants("c"),Is.Empty);else Assert.That(xml.Descendants("c").Single().Value,Is.EqualTo("int"));
 }
 [TestCase(false)][TestCase(true)]public void IntroducedContainingTypeNamesRemainDistinctAcrossEdges(bool multilevel){
  string code="public class Base<T>{ /// <summary>Container <typeparamref name=\"T\"/>; item <typeparamref name=\"U\"/>.</summary><typeparam name=\"U\">Item.</typeparam>\npublic virtual void Run<U>(){} } "+(multilevel?"public class Middle<W>:Base<W>{ /// <inheritdoc/>\npublic override void Run<X>(){} } ":"")+"public class Derived<U>:"+(multilevel?"Middle<U>":"Base<U>")+"{ /// <inheritdoc/>\npublic override void Run<V>(){} }";
  var result=EvoApiFixture.Extract(code,o=>o with{ExpandInheritdoc=true});var xml=XElement.Parse(result.Members.Single(m=>m.Id.StartsWith("M:Derived",StringComparison.Ordinal)).Xml);Assert.That(xml.Element("summary")!.Descendants("typeparamref").Select(e=>(string?)e.Attribute("name")),Is.EqualTo(new[]{"U","V"}));Assert.That((string?)xml.Element("typeparam")!.Attribute("name"),Is.EqualTo("V"));
 }
 [Test]public async Task ExceptionTypesAndAvailableReferencesAreVisible(){
  var p=new TestProject();p.Write("api.cs","/// <summary>First.</summary>\npublic class First:System.Exception{} /// <summary>Second.</summary>\npublic class Second:System.Exception{} /// <summary>Worker.</summary>\npublic class Worker{ /// <summary>Run.</summary><exception cref=\"First\">First failure.</exception><exception cref=\"Second\">Second failure.</exception><exception cref=\"System.InvalidOperationException\">External failure.</exception>\npublic void Run(){} }");p.Configure(c=>c["api"]=JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new ApiOptions(["api.cs"],[typeof(object).Assembly.Location]),ConfigurationJson.Options)));var result=await p.Build();Assert.That(result.Success,Is.True,string.Join("\n",result.Diagnostics));var doc=new HtmlParser().ParseDocument(p.ReadOutput("api/reference.html"));var contracts=doc.QuerySelectorAll("section strong").Select(e=>e.TextContent).ToArray();Assert.That(contracts,Does.Contain("exception T:First"));Assert.That(contracts,Does.Contain("exception T:Second"));Assert.That(contracts,Does.Contain("exception T:System.InvalidOperationException"));foreach(string id in new[]{"T:First","T:Second"})Assert.That(doc.QuerySelectorAll("a").Any(a=>(a.GetAttribute("href")??"").EndsWith("#api-"+RenderCache.HashText(id)[..24],StringComparison.Ordinal)),Is.True);
 }
 [TestCase(typeof(ThrowContractPlugin))][TestCase(typeof(ThrowNamePlugin))][TestCase(typeof(ThrowOrderPlugin))][TestCase(typeof(ThrowDependenciesPlugin))]
 public async Task PluginMetadataFailuresAreContentDiagnostics(Type type){var p=new TestProject();ConfigurePlugin(p,type);await Expect.ErrorAsync("DOC_PLUGIN_LOAD",()=>p.Build());Assert.That(Directory.Exists(p.Output),Is.False);}
 [Test]public async Task PluginMetadataIsReadOncePerLoad(){var p=new TestProject();ConfigurePlugin(p,typeof(OnceMetadataPlugin));Assert.That((await p.Build()).Success,Is.True);Assert.That((await p.Build()).CacheHits,Is.EqualTo(2));}
 static void ConfigurePlugin(TestProject p,Type type)=>p.Configure(c=>c["plugins"]=JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new[]{new PluginOptions(type.Assembly.Location,type.FullName!,[])},ConfigurationJson.Options)));
 [Test]public void WatchInitializationFailureReleasesBoundPort(){
  var p=new TestProject();var probe=new TcpListener(IPAddress.Loopback,0);probe.Start();int port=((IPEndPoint)probe.LocalEndpoint).Port;probe.Stop();bool called=false;
  var server=new PreviewServer(_=>{called=true;throw new IOException("Injected watch initialization failure");});Assert.ThrowsAsync<IOException>(async()=>await server.RunAsync(p.Load(),"127.0.0.1",port,new(_=>{},(_,_)=>{},_=>{}),CancellationToken.None));Assert.That(called,Is.True);var replacement=new TcpListener(IPAddress.Loopback,port);try{Assert.DoesNotThrow(()=>replacement.Start());}finally{replacement.Stop();}
 }
}
public class MetadataPlugin:IDocForgePlugin{public virtual int ContractVersion=>1;public virtual string Name=>"metadata";public virtual int Order=>0;public virtual bool CompleteDependencies=>true;public void Transform(PluginContext context){}}
public sealed class ThrowContractPlugin:MetadataPlugin{public override int ContractVersion=>throw new InvalidOperationException("Bad contract");}
public sealed class ThrowNamePlugin:MetadataPlugin{public override string Name=>throw new InvalidOperationException("Bad name");}
public sealed class ThrowOrderPlugin:MetadataPlugin{public override int Order=>throw new InvalidOperationException("Bad order");}
public sealed class ThrowDependenciesPlugin:MetadataPlugin{public override bool CompleteDependencies=>throw new InvalidOperationException("Bad dependencies");}
public sealed class OnceMetadataPlugin:MetadataPlugin{int contract,name,order,dependencies;public override int ContractVersion=>++contract==1?1:throw new InvalidOperationException("Contract read twice");public override string Name=>++name==1?"once":throw new InvalidOperationException("Name read twice");public override int Order=>++order==1?0:throw new InvalidOperationException("Order read twice");public override bool CompleteDependencies=>++dependencies==1?true:throw new InvalidOperationException("Dependencies read twice");}
