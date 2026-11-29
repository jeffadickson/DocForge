namespace DocForge;
public sealed record BuildResult(bool Success, IReadOnlyList<Diagnostic> Diagnostics, int Pages, int CacheHits = 0, string? Outcome = null, int? RawExitCode = null);
public sealed class BuildEngine
{
 private readonly ExtensionPipeline extensions;
 public Action<string>? Log { get; init; }
 internal Action<DocPage>? RenderObserver { get; init; }
 public int MaxDegreeOfParallelism { get; init; } = Environment.ProcessorCount;
 public BuildEngine() : this(new ExtensionPipeline()) { }
 internal BuildEngine(ExtensionPipeline extensions) => this.extensions = extensions;
 public async Task<BuildResult> BuildAsync(ResolvedBuild build, CancellationToken token = default)
 {
  if(MaxDegreeOfParallelism<1)throw new ArgumentOutOfRangeException(nameof(MaxDegreeOfParallelism));
  ConfigurationValidator.Validate(build.Document);
  PathRules.ValidateRoots(build);
  using var lease = BuildLease.Acquire(build);
  PublicationRecovery.Recover(build.OutputRoot);
  var diagnostics = new DiagnosticBag();
  if (build.Config.Mode == "sphinx") return await new SphinxBridge().BuildAsync(build, Log, token);
  if (!Directory.Exists(build.SourceRoot)) throw new DocForgeException("DOC_SOURCE_MISSING", $"Source directory does not exist: {build.SourceRoot}");
  var snapshot = InputSnapshot.Capture(build,token);
  using var plugins = ManagedPlugins.Load(build,snapshot);
  var external = ExternalSymbols.Load(build,snapshot);
  var theme = ThemePackage.Load(build, snapshot);
  var pages = new List<DocPage>();
  string[] sourceFiles=snapshot.Files.Keys.Where(f => SourceDiscovery.IsDocument(f, build)).Order(StringComparer.Ordinal).ToArray();
  var parsed=new DocPage[sourceFiles.Length];
  await Parallel.ForEachAsync(Enumerable.Range(0,sourceFiles.Length),new ParallelOptions{MaxDegreeOfParallelism=MaxDegreeOfParallelism,CancellationToken=token},(index,pageToken)=>
  {
   string file=sourceFiles[index];
   token.ThrowIfCancellationRequested();
   string text = snapshot.ReadText(file);
   var page = file.EndsWith(".rst", StringComparison.OrdinalIgnoreCase) ? ReStructuredTextFrontend.Parse(NativeSourceReader.Read(build, snapshot, file), diagnostics, build.Config) : MarkdownFrontend.Parse(Path.GetRelativePath(build.SourceRoot, file), file, text, diagnostics);
   page.Route = UrlPaths.RouteFor(page.RelativePath); parsed[index]=page;
   return ValueTask.CompletedTask;
  });
  pages.AddRange(parsed);
  pages.AddRange(ComponentSources.Parse(build,snapshot,diagnostics));
  IReadOnlyList<ApiMember>? apiMembers = build.Config.Api is not null ? ApiExtractor.Extract(build, snapshot, diagnostics, token) : null;
  (IReadOnlyList<DoxygenSymbol> Symbols, string[] XmlFiles)? doxyExtracted = build.Config.Doxygen is not null ? DoxygenApiPages.Extract(build, snapshot, diagnostics) : null;
  (IReadOnlyList<RustdocSymbol> Symbols, string[] Files)? rustExtracted = build.Config.Rustdoc is not null ? RustdocApiPages.Extract(build, snapshot, diagnostics) : null;
  var reqAudit = RequirementEngine.Build(build, snapshot, diagnostics, apiMembers, doxyExtracted?.Symbols, rustExtracted?.Symbols);
  if (reqAudit is not null) pages.Add(reqAudit.Page);
  if (ApiPages.Create(build, snapshot, diagnostics, token, reqAudit?.ById, apiMembers) is { } apiPage) pages.Add(apiPage);
  if (DoxygenApiPages.Create(build, snapshot, diagnostics, reqAudit?.ById, doxyExtracted) is { } doxyResult) pages.Add(doxyResult.Page);
  if (RustdocApiPages.Create(build, snapshot, diagnostics, reqAudit?.ById, rustExtracted) is { } rustResult) pages.Add(rustResult.Page);
  foreach (var page in pages) { extensions.Apply(page, build.Config); plugins.Apply(page,build,snapshot); foreach(var plugin in build.Config.Plugins) foreach(string input in plugin.Inputs.Prepend(plugin.Assembly)) page.Dependencies.Add(PathRules.Canonical(Path.GetFullPath(input,build.Directory))); }
  var routes = new RouteRegistry(diagnostics);
  foreach (var page in pages) routes.Add(page.Route, page.RelativePath);
  var targets = new PageTargets(pages, diagnostics);
  var symbols = new SymbolIndex(build.Config, diagnostics);
  foreach (var page in pages) { symbols.Register(page); symbols.RegisterLocalSymbols(page); }
  var assets = new Dictionary<string, AssetEntry>(StringComparer.Ordinal);
  foreach (var page in pages)
  {
   SemanticResolver.Resolve(page, symbols, build.Config, diagnostics, external);
   ContentLinks.Resolve(page, targets, build, assets, diagnostics);
   HtmlIds.Validate(page,diagnostics);
  }
  foreach (var asset in assets.Values) routes.Add(asset.Route, asset.FullPath);
  if (!build.Document.DeclaredKeys.Contains("navigation") && targets.Find(build.Config.Entry) is { SuggestedNavigation.Count: > 0 } entry) {
   build = build with { Document = build.Document with { Config = build.Config with { Navigation = new[] { new NavigationEntry(build.Config.Entry) }.Concat(entry.SuggestedNavigation).DistinctBy(n => n.Page, StringComparer.Ordinal).ToArray(), NavigationDepth = entry.SuggestedNavigationDepth } } };
  }
  var navigation = NavigationBuilder.Create(build, targets, diagnostics);
  var chapters = BookBuilder.Chapters(build,pages,diagnostics);
  var cache = RenderCache.Open(build); int cacheHits = 0;
  if (diagnostics.Failed(build.Config.Strict)) {
   var failed = new BuildResult(false, diagnostics.Items, pages.Count);
   LastAuditReport = AgentOutputs.CreateAuditReport(build, pages, reqAudit, failed);
   return failed;
  }
  using var publication = new OutputTransaction(build.OutputRoot);
  string destination = publication.StageRoot;
  var rendered=new System.Collections.Concurrent.ConcurrentDictionary<string,(DocPage Page,string Fingerprint,string Output)>(StringComparer.Ordinal);
  await Parallel.ForEachAsync(pages,new ParallelOptions{MaxDegreeOfParallelism=MaxDegreeOfParallelism,CancellationToken=token},async(page,pageToken)=>
  {
   string output = PathRules.Confined(destination, page.Route); Directory.CreateDirectory(Path.GetDirectoryName(output)!);
   string fingerprint = cache.Fingerprint(page, navigation, extra: theme?.Fingerprint ?? "", snapshot: snapshot);
   if (!extensions.RequiresFullRebuild && !plugins.RequiresFullRebuild && cache.Reuse(page, fingerprint, output)) Interlocked.Increment(ref cacheHits);
   else { RenderObserver?.Invoke(page);await File.WriteAllTextAsync(output, HtmlRenderer.Render(page, build, NavigationBuilder.ForPage(page, navigation), theme), pageToken); }
   rendered[page.Route]=(page,fingerprint,output);
  });
  foreach(var page in pages){var item=rendered[page.Route];cache.Record(item.Page,item.Fingerprint,item.Output);}
  foreach (var asset in assets.Values)
  {
   string output = PathRules.Confined(destination, asset.Route); Directory.CreateDirectory(Path.GetDirectoryName(output)!);
   await File.WriteAllBytesAsync(output, snapshot.ReadBytes(asset.FullPath), token);
  }
  await SiteAssets.WriteAsync(destination, token);
  await SearchIndex.WriteAsync(pages, build, destination, token);
  if (theme is not null) await theme.WriteAsync(destination, token);
  await SiteMap.WriteAsync(build,pages,destination,token);
  await PublicationMetadata.WriteAsync(build,destination,token);
  await ApiMetadata.WriteAsync(pages,destination,token);
  await RequirementEngine.WriteAuditAsync(reqAudit, destination, token);
  await AgentOutputs.WriteAsync(build, pages, reqAudit, destination, token);
  await NativeInventory.WriteAsync(symbols, build, destination, token);
  await GeneralIndex.WriteAsync(pages, build, destination, token);
  await BuildSemantics.WriteAsync(destination, pages, assets, navigation, diagnostics.Items, snapshot, token);
  await BookBuilder.WriteAsync(build,chapters,destination,token);
  await BuildReceipt.WriteAsync(build,snapshot,destination,token);
  await ArtifactManifest.WriteAsync(destination, token);
  await cache.SaveAsync(token);
  snapshot.Verify(build,token);
  publication.Publish(token);
  var ok = new BuildResult(true, diagnostics.Items, pages.Count, cacheHits);
  LastAuditReport = AgentOutputs.CreateAuditReport(build, pages, reqAudit, ok);
  return ok;
 }
 public DocForgeAuditReport? LastAuditReport { get; private set; }
}
