namespace DocForge.Tests;
public static class BuildSafetyCases
{
 public static void Register()
 {
  Suite.AddAsync("warm builds reuse render outputs and match clean publication", ["DOC-064", "DOC-010"], async () => {
   var p = new TestProject(); Expect.True((await p.Build()).Success); string first = p.OutputHashes(); var warm = await p.Build(); Expect.Equal(2, warm.CacheHits); Expect.Equal(first, p.OutputHashes());
  });
  Suite.AddAsync("content failure preserves the last successful generation", ["DOC-111", "DOC-027"], async () => {
   var p = new TestProject(); Expect.True((await p.Build()).Success); string first = p.OutputHashes();
   p.Write("docs/guide.md", "# Installation {#installation}\n[bad](xref:std:label:missing)"); Expect.True(!(await p.Build()).Success); Expect.Equal(first, p.OutputHashes());
  });
  Suite.AddAsync("deleted unlisted pages and assets leave no stale output", ["DOC-063", "DOC-112"], async () => {
   var p = new TestProject(); p.Write("docs/extra.md", "# Extra\n"); Expect.True((await p.Build()).Success); Expect.True(File.Exists(Path.Combine(p.Output, "extra.html")));
   File.Delete(Path.Combine(p.Root, "docs/extra.md")); Expect.True((await p.Build()).Success); Expect.True(!File.Exists(Path.Combine(p.Output, "extra.html")));
  });
  Suite.AddAsync("unrelated pages retain cache hits", ["DOC-007", "DOC-062"], async () => {
   var p = new TestProject(); p.Write("docs/extra.md", "# Extra\nFirst."); Expect.True((await p.Build()).Success);
   p.Write("docs/extra.md", "# Extra\nSecond."); var result = await p.Build(); Expect.True(result.Success); Expect.Equal(2, result.CacheHits);
  });
  Suite.AddAsync("changed captured inputs reject publication", ["DOC-120", "DOC-027"], async () => {
   var p = new TestProject(); Expect.True((await p.Build()).Success); string before = p.OutputHashes(); var pipeline = new ExtensionPipeline();
   pipeline.Register(new Mutator(p)); await Expect.ErrorAsync("DOC_INPUT_CHANGED", () => new BuildEngine(pipeline).BuildAsync(p.Load())); Expect.Equal(before, p.OutputHashes());
  });
  Suite.Add("writer leases reject concurrent ownership and recover after disposal", ["DOC-118", "DOC-119"], () => {
   var p = new TestProject(); var b = p.Load(); using (var lease = BuildLease.Acquire(b)) Expect.True(Expect.Error("DOC_BUILD_BUSY", () => BuildLease.Acquire(b)).Operational);
   using var again = BuildLease.Acquire(b);
  });
  Suite.AddAsync("render failures dispose staged output and preserve publication", ["DOC-111", "DOC-009"], async () => {
   var p = new TestProject(); Expect.True((await p.Build()).Success); string first = p.OutputHashes();
   p.Write("theme/docforge-theme.json", "{\"schemaVersion\":1,\"engineContract\":1}"); p.Write("theme/style.css", "body{color:black}"); p.Write("theme/page.html", "{{content}}{{unknown}}");
   p.Configure(j => j["theme"] = System.Text.Json.Nodes.JsonNode.Parse("{\"path\":\"theme\"}")); await Expect.ErrorAsync("DOC_THEME_TOKEN", () => p.Build()); Expect.Equal(first, p.OutputHashes());
  });
  Suite.AddAsync("damaged cached HTML is regenerated", ["DOC-007", "DOC-010"], async () => {
   var p = new TestProject(); Expect.True((await p.Build()).Success); File.WriteAllText(Path.Combine(p.Output, "guide.html"), "tampered");
   var result = await p.Build(); Expect.True(result.Success); Expect.True(!p.ReadOutput("guide.html").Contains("tampered", StringComparison.Ordinal));
  });
 }
 private sealed class Mutator(TestProject project) : IBuildExtension
 {
  private bool changed; public string Name => "mutate"; public int Order => 0; public int ContractVersion => 1; public bool DeclaresDependencies => true;
  public void Transform(DocPage page, BuildConfig config) { if (!changed) { project.Write("docs/guide.md", "# Installation {#installation}\nChanged after capture."); changed = true; } }
 }
}
