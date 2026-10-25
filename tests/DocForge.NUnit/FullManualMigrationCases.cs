using DocForge.ManualMigration;
using DocForge.Tests;
using NUnit.Framework;
using System.Text.Json;
using AngleSharp.Html.Parser;
namespace DocForge.NUnitTests;

/// <summary>Complete pinned-manual acceptance, separate from the historical four-page subset.</summary>
public sealed class FullManualMigrationCases
{
 private static (string Root,ResolvedBuild Build) Create()
 {
  string root=Path.Combine(Suite.Artifacts,"full-manual-"+Guid.NewGuid().ToString("N"));
  string config=PinnedManual.Materialize(Suite.Root,root);
  return(root,ResolvedBuild.Load(root,CommandLine.Parse(["build","--config",config])));
 }
 private static string Hashes(string root)=>JsonSerializer.Serialize(Directory.GetFiles(root,"*",SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToDictionary(p=>Path.GetRelativePath(root,p),p=>RenderCache.Hash(File.ReadAllBytes(p))));

 [Test]public async Task Closure018_A_CompletePinnedNativeManual()
 {
  var p=Create();PinnedManual.VerifyApiInputs(Suite.Root,p.Root);
  var result=await new BuildEngine().BuildAsync(p.Build);
  Assert.That(result.Success,Is.True,string.Join("\n",result.Diagnostics));
  Assert.That(result.Pages,Is.EqualTo(11));Assert.That(result.Diagnostics,Is.Empty);
  Assert.That(ManualAcceptance.Check(Suite.Root,p.Build.OutputRoot),Is.Empty);
  string before=Hashes(p.Build.OutputRoot);
  Assert.That((await new BuildEngine().BuildAsync(p.Build)).Success,Is.True);
  Assert.That(Hashes(p.Build.OutputRoot),Is.EqualTo(before));
  var parser=new HtmlParser();
  var index=parser.ParseDocument(File.ReadAllText(Path.Combine(p.Build.OutputRoot,"index.html")));
  Assert.That(index.QuerySelectorAll("main img"),Has.Length.EqualTo(6));
  Assert.That(index.QuerySelector("a[href='/en/latest/LICENSE'] img"),Is.Not.Null);
  Assert.That(index.QuerySelectorAll("details.tab-item summary").Select(e=>e.TextContent),Is.EqualTo(new[]{"404 page using this extension","404 page without this extension"}));
  var projects=parser.ParseDocument(File.ReadAllText(Path.Combine(p.Build.OutputRoot,"who-is-using-it.html")));
  Assert.That(projects.QuerySelectorAll("main img"),Has.Length.EqualTo(7));
  foreach(string emoji in new[]{"📚","🌏","⚙️","🎨"})Assert.That(projects.Body!.TextContent,Does.Contain(emoji));
  var events=parser.ParseDocument(File.ReadAllText(Path.Combine(p.Build.OutputRoot,"how-it-works.html")));
  Assert.That(events.QuerySelectorAll("a.footnote-ref"),Has.Length.EqualTo(4));
  Assert.That(events.QuerySelectorAll("a[href*='__init__.py']"),Has.Length.EqualTo(2));
  File.Copy(Path.Combine(p.Build.OutputRoot,"_docforge/build.json"),Path.Combine(Suite.Artifacts,"full-manual-native.json"),true);
 }

 [Test]public async Task Closure018_B_IndependentPinnedSphinxReference()
 {
  if(Environment.GetEnvironmentVariable("DOCFORGE_MANUAL_BRIDGE")!="1")Assert.Ignore("Full upstream reference requires explicit DOCFORGE_MANUAL_BRIDGE=1 and a prepared pinned Python wheel environment.");
  string python=Environment.GetEnvironmentVariable("DOCFORGE_MANUAL_PYTHON")??throw new InvalidOperationException("DOCFORGE_MANUAL_PYTHON is required.");
  string wheels=Environment.GetEnvironmentVariable("DOCFORGE_MANUAL_WHEELS")??throw new InvalidOperationException("DOCFORGE_MANUAL_WHEELS is required.");
  string root=Path.Combine(Suite.Artifacts,"sphinx-manual-"+Guid.NewGuid().ToString("N"));
  var build=await ReferenceBridge.BuildAsync(Suite.Root,root,python,wheels,CancellationToken.None);
  Assert.That(BridgeAcceptance.Check(Suite.Root,build.OutputRoot),Is.Empty);
  Assert.That(File.ReadAllText(Path.Combine(root,"bridge.log")),Does.Not.Contain("WARNING:"));
  File.Copy(Path.Combine(build.OutputRoot,"_docforge/build.json"),Path.Combine(Suite.Artifacts,"full-manual-sphinx.json"),true);
  File.Copy(Path.Combine(root,"python.lock.json"),Path.Combine(Suite.Artifacts,"full-manual-python.lock.json"),true);
  var snapshot=InputSnapshot.Capture(build);string before=Hashes(build.OutputRoot);
  File.AppendAllText(Path.Combine(root,"notfound/utils.py"),"\n# changed after capture\n");
  Expect.Error("DOC_INPUT_CHANGED",()=>snapshot.Verify(build));
  // Strict mode rejects unresolved references and preserves the earlier complete reference.
  File.AppendAllText(Path.Combine(root,"docs/index.rst"),"\n:doc:`missing-reference-target`\n");
  var strict=build with{Document=build.Document with{Config=build.Config with{Strict=true}}};
  var failureLog=new System.Text.StringBuilder();
  var failed=await new SphinxBridge().BuildAsync(strict,line=>{lock(failureLog)failureLog.AppendLine(line);},CancellationToken.None);
  Assert.That(failed.Success,Is.False);Assert.That(Hashes(build.OutputRoot),Is.EqualTo(before));
  Assert.That(failureLog.ToString(),Does.Contain("missing-reference-target"));
  string apiFile=Path.Combine(build.OutputRoot,"autoapi/notfound/index.html"),original=File.ReadAllText(apiFile);
  File.WriteAllText(apiFile,original.Replace("1.1.0","9.9.9"));Assert.That(BridgeAcceptance.Check(Suite.Root,build.OutputRoot),Is.Not.Empty);File.WriteAllText(apiFile,original);
  string index=Path.Combine(build.OutputRoot,"index.html");original=File.ReadAllText(index);
  File.WriteAllText(index,original.Replace("href=\"https://www.sphinx-doc.org/\"","data-removed=\"https://www.sphinx-doc.org/\""));Assert.That(BridgeAcceptance.Check(Suite.Root,build.OutputRoot),Is.Not.Empty);File.WriteAllText(index,original);
 }

 [Test]public void BridgeDeclaredApiRootsAreCapturedAndConfined()
 {
  var p=new TestProject();p.Write("notfound/input.py","value = 1");
  p.Write("bridge.json",System.Text.Json.JsonSerializer.Serialize(new{schemaVersion=1,mode="sphinx",source="docs",includeRoots=new[]{"notfound"},python=new{enabled=true,executable="python",environmentLock="python.lock.json",timeoutSeconds=30}}));
  var build=ResolvedBuild.Load(p.Root,CommandLine.Parse(["build","--config",Path.Combine(p.Root,"bridge.json")]));
  var snapshot=InputSnapshot.Capture(build);Assert.That(snapshot.Files.Keys,Does.Contain(Path.Combine(p.Root,"notfound","input.py")));
  p.Write("notfound/input.py","value = 2");Expect.Error("DOC_INPUT_CHANGED",()=>snapshot.Verify(build));
  var overlap=build with{Document=build.Document with{Config=build.Config with{IncludeRoots=["_site"]}}};
  Expect.Error("DOC_INCLUDE_OVERLAP",()=>InputSnapshot.Capture(overlap));
 }
 [Test]public void InstalledExtensionAliasesMustAllMatchPinnedBytes()
 {
  var p=Create();string environment=Path.Combine(p.Root,"environment");
  foreach(string library in new[]{"lib","lib64"})foreach(string module in new[]{"__init__.py","extension.py","utils.py"})
  {
   string path=Path.Combine(environment,library,"python","site-packages","notfound",module);
   Directory.CreateDirectory(Path.GetDirectoryName(path)!);File.Copy(Path.Combine(p.Root,"notfound",module),path);
  }
  string python=Path.Combine(environment,"bin","python");
  Assert.DoesNotThrow(()=>ReferenceBridge.VerifyInstalledExtension(p.Root,python));
  File.AppendAllText(Path.Combine(environment,"lib64/python/site-packages/notfound/utils.py"),"# changed alias");
  Assert.Throws<InvalidDataException>(()=>ReferenceBridge.VerifyInstalledExtension(p.Root,python));
 }

 [TestCase("page")][TestCase("asset")][TestCase("target")][TestCase("navigation")][TestCase("prose")][TestCase("signature")][TestCase("search")][TestCase("code")][TestCase("asset-bytes")][TestCase("parameter")][TestCase("indentation")]
 public async Task GateRejectsDamagedPublication(string defect)
 {
  var p=Create();Assert.That((await new BuildEngine().BuildAsync(p.Build)).Success,Is.True);
  string path=Path.Combine(p.Build.OutputRoot,"index.html");string text=File.ReadAllText(path);
  switch(defect)
  {
   case "page":File.Delete(Path.Combine(p.Build.OutputRoot,"faq.html"));break;
   case "asset":File.Delete(Path.Combine(p.Build.OutputRoot,"404-using-this-extension.png"));break;
   case "asset-bytes":File.WriteAllText(Path.Combine(p.Build.OutputRoot,"404-using-this-extension.png"),"wrong image");break;
   case "code":path=Path.Combine(p.Build.OutputRoot,"installation.html");File.WriteAllText(path,File.ReadAllText(path).Replace("pip install sphinx-notfound-page","pip install wrong-package"));break;
   case "indentation":path=Path.Combine(p.Build.OutputRoot,"faq.html");File.WriteAllText(path,File.ReadAllText(path).Replace("    extra_extensions:","extra_extensions:"));break;
   case "parameter":path=Path.Combine(p.Build.OutputRoot,"autoapi/notfound/utils/index.html");File.WriteAllText(path,File.ReadAllText(path).Replace("node attribute to be replaced","wrong description"));break;
   case "navigation":File.WriteAllText(path,text.Replace("/en/latest/installation.html","/en/latest/faq.html"));break;
   case "prose":File.WriteAllText(path,text.Replace("Sphinx does not create a 404 page by default.","Removed paragraph."));break;
   case "signature":path=Path.Combine(p.Build.OutputRoot,"autoapi/notfound/extension/index.html");File.WriteAllText(path,File.ReadAllText(path).Replace("finalize_media(app, pagename, templatename, context, doctree)","finalize_media()"));break;
   case "target":path=Path.Combine(p.Build.OutputRoot,"autoapi/notfound/extension/index.html");File.WriteAllText(path,File.ReadAllText(path).Replace("id=\"object-","id=\"removed-"));break;
   case "search":File.WriteAllText(Path.Combine(p.Build.OutputRoot,"_docforge/search.json"),"[]");break;
  }
  Assert.That(ManualAcceptance.Check(Suite.Root,p.Build.OutputRoot),Is.Not.Empty,defect);
 }
 [Test]public async Task ChangedPythonInputInvalidatesFrozenApi()
 {
  var p=Create();Assert.That((await new BuildEngine().BuildAsync(p.Build)).Success,Is.True);string before=Hashes(p.Build.OutputRoot);File.AppendAllText(Path.Combine(p.Root,"notfound/utils.py"),"\n# changed input\n");
  Assert.Throws<InvalidDataException>(()=>PinnedManual.VerifyApiInputs(Suite.Root,p.Root));
  var error=Assert.ThrowsAsync<DocForgeException>(async()=>await new BuildEngine().BuildAsync(p.Build))!;
  Assert.That(error.Diagnostic.Code,Is.EqualTo("DOC_INPUT_HASH"));Assert.That(Hashes(p.Build.OutputRoot),Is.EqualTo(before));
 }
 [Test]public async Task MissingGeneratedApiPreservesPreviousPublication()
 {
  var p=Create();Assert.That((await new BuildEngine().BuildAsync(p.Build)).Success,Is.True);string before=Hashes(p.Build.OutputRoot);
  File.Delete(Path.Combine(p.Root,"docs/autoapi/notfound/utils/index.rst"));
  Assert.That((await new BuildEngine().BuildAsync(p.Build)).Success,Is.False);
  Assert.That(Hashes(p.Build.OutputRoot),Is.EqualTo(before));
 }
 [Test]public async Task SearchMetadataDoesNotExcludeOrdinaryOrphanPages()
 {
  var p=new TestProject();p.Write("docs/hidden.rst",":orphan:\n:nosearch:\n\nHidden\n======\n\nHidden text.");p.Write("docs/orphan.rst",":orphan:\n\nOrphan\n======\n\nVisible text.");
  Assert.That((await p.Build()).Success,Is.True);
  string search=p.ReadOutput("_docforge/search.json");Assert.That(search,Does.Not.Contain("hidden.html"));Assert.That(search,Does.Contain("orphan.html"));
  Assert.That(p.ReadOutput("hidden.html"),Does.Not.Contain(":nosearch:"));
 }
 [TestCase("javascript:alert(1)")][TestCase("file:///etc/passwd")][TestCase("data:text/html,bad")]
 public void UnsupportedBadgeTargetSchemeIsExplicit(string target)
 {
  var source=SourceText.From("index.rst",Path.Combine(Suite.Artifacts,"index.rst"),".. |badge| image:: https://example.test/badge.svg\n   :target: "+target);
  var error=Assert.Throws<DocForgeException>(()=>ReStructuredTextFrontend.Parse(source,new DiagnosticBag()))!;
  Assert.That(error.Diagnostic.Code,Is.EqualTo("DOC_RST_SUBSTITUTION_TARGET"));
 }
 [Test]public async Task RandomizedLocalBadgeTargetsRemainLinks()
 {
  // A fixed seed makes filename/escaping counterexamples reproducible.
  var random=new Random(18024);var p=new TestProject();
  var lines=new List<string>{"Badges","======",""};
  for(int i=0;i<24;i++){string name=$"license {random.Next():x}({i}).txt";p.Write("docs/"+name,"license");lines.Add($"|badge{i}|");lines.Add("");lines.Add($".. |badge{i}| image:: https://example.test/{i}.svg");lines.Add("   :target: "+name);lines.Add("");}
  p.Write("docs/badges.rst",string.Join("\n",lines));Assert.That((await p.Build()).Success,Is.True);
  var html=new HtmlParser().ParseDocument(p.ReadOutput("badges.html"));Assert.That(html.QuerySelectorAll("main a img"),Has.Length.EqualTo(24));
 }
}
