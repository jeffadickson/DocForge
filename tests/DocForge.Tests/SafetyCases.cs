namespace DocForge.Tests;
public static class SafetyCases
{
 public static void Register()
 {
  Suite.AddAsync("nonempty unmanaged output is preserved", ["DOC-030", "DOC-027"], async () => {
   var p = new TestProject(); p.Write("_site/sentinel.txt", "keep");
   await Expect.ErrorAsync("DOC_OUTPUT_UNMANAGED", () => p.Build()); Expect.Equal("keep", p.ReadOutput("sentinel.txt"));
  });
  Suite.Add("overlapping roots and source traversal are rejected", ["DOC-122", "DOC-124"], () => {
   var p = new TestProject(); p.Configure(j => j["output"] = "docs/generated");
   Expect.Error("DOC_PATH_OVERLAP", () => PathRules.ValidateRoots(p.Load())); Expect.Error("DOC_PATH_ESCAPE", () => PathRules.Confined(p.Root, "../escape"));
  });
  Suite.AddAsync("unknown extension dependencies disable render reuse", ["DOC-104", "DOC-102"], async () => {
   var p = new TestProject(); Expect.True((await p.Build()).Success); var extensions = new ExtensionPipeline(); extensions.Register(new NoDependencies());
   var next = await new BuildEngine(extensions).BuildAsync(p.Load()); Expect.True(next.Success); Expect.Equal(0, next.CacheHits);
  });
  Suite.Add("extension registration order and version rejection", ["DOC-102", "DOC-103"], () => {
   var trace = new List<string>(); var pipeline = new ExtensionPipeline(); pipeline.Register(new TraceExtension("z", trace)); pipeline.Register(new TraceExtension("a", trace));
   var page = MarkdownFrontend.Parse("test.md", "test.md", "# Test", new()); pipeline.Apply(page, new()); Expect.Equal("a,z", string.Join(",", trace));
   Expect.Error("DOC_EXTENSION_DUPLICATE", () => pipeline.Register(new TraceExtension("a", trace))); Expect.Error("DOC_EXTENSION_VERSION", () => pipeline.Register(new BadVersion()));
  });
  Suite.Add("filesystem links cannot escape source roots", ["DOC-122", "DOC-030"], () => {
   var p = new TestProject(); p.Write("outside/sentinel.txt", "outside"); string target = Path.Combine(p.Root, "docs/link");
   try { Directory.CreateSymbolicLink(target, Path.Combine(p.Root, "outside")); }
   catch (Exception error) when (error is UnauthorizedAccessException or PlatformNotSupportedException or IOException) { throw new SkipCaseException("Filesystem link creation unavailable: " + error.Message); }
   Expect.Error("DOC_PATH_ESCAPE", () => PathRules.SourceFiles(Path.Combine(p.Root, "docs")).ToArray());
  });
 }
 private sealed class NoDependencies : IBuildExtension
 {
  public string Name => "unknown-inputs"; public int Order => 0; public int ContractVersion => 1; public bool DeclaresDependencies => false; public void Transform(DocPage page, BuildConfig config) { }
 }
 private sealed class TraceExtension(string name, List<string> trace) : IBuildExtension
 {
  public string Name => name; public int Order => 1; public int ContractVersion => 1; public bool DeclaresDependencies => true; public void Transform(DocPage page, BuildConfig config) => trace.Add(name);
 }
 private sealed class BadVersion : IBuildExtension
 {
  public string Name => "bad"; public int Order => 0; public int ContractVersion => 2; public bool DeclaresDependencies => true; public void Transform(DocPage page, BuildConfig config) { }
 }
}
