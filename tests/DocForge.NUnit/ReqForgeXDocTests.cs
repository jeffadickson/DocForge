using System.Text.Json.Nodes;
using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ReqForgeXDocTests
{
 /// <summary>Verifies DocForge renders ReqForge XDoc closure tags with full HTML escaping.</summary>
 /// <verifies id="DOC-098@v1" />
 /// <verifies id="DOC-101@v1" />
 [Test]
 public void RendersReqForgeXDocClosureTagsSafely()
 {
  var diagnostics = new DiagnosticBag();
  string xml = """
   <member>
    <summary>Validates packet framing.</summary>
    <satisfies id="DOC-098@v1" />
    <verifies id="DOC-099@v1" />
    <proves id="DOC-101@v1" />
    <refines id="DOC-001" />
    <req kind="impl" id="DOC-098" version="v2">Handles &lt;escaped&gt; note</req>
   </member>
   """;
  string html = ApiDocumentation.Render(new("M:Sample.Validate", "Validate", "void Validate()", xml, new("api.cs", 1, 1)), diagnostics);
  Assert.That(diagnostics.Items, Is.Empty);
  Assert.That(html, Does.Contain("class=\"api-requirement\""));
  Assert.That(html, Does.Contain("data-req-kind=\"impl\" data-req-id=\"DOC-098\""));
  Assert.That(html, Does.Contain("<code>DOC-098@v1</code>"));
  Assert.That(html, Does.Contain("data-req-kind=\"verify\" data-req-id=\"DOC-099\""));
  Assert.That(html, Does.Contain("data-req-kind=\"formal\" data-req-id=\"DOC-101\""));
  Assert.That(html, Does.Contain("data-req-kind=\"refines\" data-req-id=\"DOC-001\""));
  Assert.That(html, Does.Contain("Handles &lt;escaped&gt; note"));

  var traces = ApiDocumentation.RequirementTraces(xml);
  Assert.That(traces.Count, Is.EqualTo(5));
  Assert.That(traces[0], Is.EqualTo(new RequirementTrace("impl", "DOC-098", "v1", null)));
  Assert.That(traces[4], Is.EqualTo(new RequirementTrace("impl", "DOC-098", "v2", "Handles <escaped> note")));

  // Missing comments still emit DOC_API_COMMENT_MISSING (DOC-101)
  var missingDiag = new DiagnosticBag();
  string emptyHtml = ApiDocumentation.Render(new("M:Sample.Undoc", "Undoc", "void Undoc()", "", new("api.cs", 2, 1)), missingDiag);
  Assert.That(emptyHtml, Is.Empty);
  Assert.That(missingDiag.Items.Select(d => d.Code), Does.Contain("DOC_API_COMMENT_MISSING"));
 }

 /// <summary>Verifies generated API pages render XDoc requirement badges and clickable closure links.</summary>
 /// <verifies id="DOC-099@v1" />
 [Test]
 public async Task GeneratedApiPagesLinkReqForgeRequirementBadges()
 {
  var p = new TestProject();
  p.Write("code/Traced.cs", """
   namespace Sample;
   /// <summary>Traced service.</summary>
   /// <satisfies id="DOC-098@v1" />
   public class TracedService
   {
    /// <summary>Runs traced operation.</summary>
    /// <satisfies id="DOC-099@v1" />
    public void Run(int value) {}
   }
   """);
  p.Configure(c => {
   c["strict"] = false;
   c["api"] = new JsonObject {
    ["sources"] = new JsonArray("code/Traced.cs"),
    ["references"] = new JsonArray(typeof(object).Assembly.Location),
    ["output"] = "api/reference.md",
    ["referenceLinks"] = new JsonObject {
     ["req:item:DOC-099"] = "https://reqforge.example/requirements.html#req-doc-099"
    }
   };
  });
  p.Write("docs/index.md", "# Home {#home}\n\n[Run](xref:dotnet:member:M:Sample.TracedService.Run(System.Int32))");
  var result = await p.Build();
  Assert.That(result.Success, Is.True, string.Join("\n", result.Diagnostics));
  string apiHtml = p.ReadOutput("api/reference.html");
  Assert.That(apiHtml, Does.Contain("data-req-id=\"DOC-098\""));
  Assert.That(apiHtml, Does.Contain("data-req-id=\"DOC-099\""));
  Assert.That(apiHtml, Does.Contain("https://reqforge.example/requirements.html#req-doc-099"));
 }

 [Test]
 public async Task ResolvesReqForgeSphinxInventoryXrefs()
 {
  var p = new TestProject();
  byte[] invBytes = SphinxInventory.Write(new("DocForge", "0.1.0", [
   new("DOC-098", "req", "item", "requirements.html#req-doc-098", "Roslyn API metadata")
  ]));
  File.WriteAllBytes(Path.Combine(p.Root, "objects.inv"), invBytes);
  p.Configure(c => c["inventories"] = JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(
   new[] { new InventoryInput("reqforge", "objects.inv", RenderCache.Hash(invBytes), "https://reqs.example/", "DocForge", "0.1.0", "en") },
   ConfigurationJson.Options)));
  p.Write("docs/index.md", "# Home {#home}\n\n[DOC-098](xref:req:item:@reqforge/DOC-098)");
  var result = await p.Build();
  Assert.That(result.Success, Is.True, string.Join("\n", result.Diagnostics));
  Assert.That(p.ReadOutput("index.html"), Does.Contain("https://reqs.example/requirements.html#req-doc-098"));
 }
}
