using System.Text.Json;
namespace DocForge.Tests;
public static class SiteCases
{
 public static void Register()
 {
  Suite.AddAsync("two-page site resolves semantic links under a URL prefix", ["DOC-039", "DOC-040"], async () => {
   var p = new TestProject(); p.Configure(j => j["basePath"] = "/manual/"); var result = await p.Build(); Expect.True(result.Success);
   string index = p.ReadOutput("index.html"), guide = p.ReadOutput("guide.html");
   Expect.Contains("/manual/guide.html#installation", index); Expect.Contains("/manual/index.html#home", guide); Expect.Contains("id=\"installation\"", guide);
   Expect.Contains("Skip to content", index); Expect.Contains("lang=\"en\"", index); Expect.Contains("/manual/_docforge/search.js", index);
   using var search = JsonDocument.Parse(p.ReadOutput("_docforge/search.json")); Expect.Equal(2, search.RootElement.GetArrayLength());
  });
  Suite.AddAsync("missing and duplicate targets fail a strict build", ["DOC-053", "DOC-117"], async () => {
   var p = new TestProject(); p.Write("docs/guide.md", "# Guide {#installation}\n[broken](xref:std:label:unknown)"); var result = await p.Build();
   Expect.True(!result.Success); Expect.True(result.Diagnostics.Any(d => d.Code == "DOC_REF_MISSING"));
   p.Write("docs/guide.md", "# Guide {#home}\n"); result = await p.Build(); Expect.True(!result.Success); Expect.True(result.Diagnostics.Any(d => d.Code == "DOC_LABEL_DUPLICATE"));
  });
  Suite.AddAsync("unlisted pages build and search without reading-order links", ["DOC-054", "DOC-056"], async () => {
   var p = new TestProject(); p.Write("docs/extra.md", "# Extra\nUnlisted searchable words."); var result = await p.Build(); Expect.True(result.Success);
   string extra = p.ReadOutput("extra.html"); Expect.True(!extra.Contains("rel=\"prev\"", StringComparison.Ordinal)); Expect.True(!extra.Contains("rel=\"next\"", StringComparison.Ordinal));
   Expect.Contains("Extra", p.ReadOutput("_docforge/search.json"));
  });
  Suite.AddAsync("source-relative images are copied and missing navigation fails", ["DOC-045", "DOC-057"], async () => {
   var p = new TestProject(); p.Write("docs/images/icon.svg", "<svg xmlns=\"http://www.w3.org/2000/svg\"/>"); p.Write("docs/index.md", "# Home {#home}\n![icon](images/icon.svg)");
   Expect.True((await p.Build()).Success); Expect.Contains("images/icon.svg", p.ReadOutput("index.html")); Expect.True(File.Exists(Path.Combine(p.Output, "images/icon.svg")));
   p.Configure(j => j["navigation"]![0]!["page"] = "missing.md"); var result = await p.Build(); Expect.True(!result.Success); Expect.True(result.Diagnostics.Any(d => d.Code == "DOC_NAV_MISSING"));
  });
  Suite.AddAsync("published symbol inventory has stable source-independent URLs", ["DOC-014", "DOC-028"], async () => {
   var p = new TestProject(); Expect.True((await p.Build()).Success); string symbols = p.ReadOutput("_docforge/symbols.json");
   Expect.Contains("installation", symbols); Expect.True(!symbols.Contains(p.Root, StringComparison.Ordinal)); Expect.Contains("guide.html#installation", symbols);
  });
 }
}
