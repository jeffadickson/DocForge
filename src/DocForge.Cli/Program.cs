using DocForge;
namespace DocForge.Cli;
public static class App
{
 public static int Main(string[] args)
 {
  bool json = Array.IndexOf(args, "--diagnostics") is int i && i >= 0 && i + 1 < args.Length && args[i + 1] == "json";
  int Finish(string outcome, int exit, IReadOnlyList<Diagnostic>? diagnostics = null, int pages = 0, int hits = 0, string? message = null, object? details = null, int? rawExitCode = null)
  { Reporting.Write(new(outcome, diagnostics ?? [], pages, hits, message, RawExitCode: rawExitCode, Details: details), json, Console.Out, Console.Error); return exit; }
  using var cancellation = new CancellationTokenSource();
  ConsoleCancelEventHandler handler = (_, e) => { e.Cancel = true; cancellation.Cancel(); };
  Console.CancelKeyPress += handler;
  try
  {
   var command = CommandLine.Parse(args);
   if (command.Get("version") is not null) return Finish("success", ExitCodes.Success, message: EngineVersion.Value);
   if (command.Command == "help" || command.Get("help") is not null) return Finish("success", ExitCodes.Success, message: CliHelp.Text);
   if (command.Command == "init") { ProjectInitializer.Create(Environment.CurrentDirectory); return Finish("success", ExitCodes.Success, message: "Created docforge.json and two source pages."); }
   if (command.Command == "capabilities") {
    if (command.Get("output") is { } path) File.WriteAllText(path, Capabilities.Markdown());
    return Finish("success", ExitCodes.Success, message: Capabilities.Markdown(), details: new { syntax = Capabilities.Current, features = FeatureCoverage.Current });
   }
   if (command.Command == "assess") {
    var assessment = MigrationAssessor.Assess(Path.GetFullPath(command.Get("source") ?? "."));
    if (command.Get("output") is { } target) File.WriteAllText(target, System.Text.Json.JsonSerializer.Serialize(assessment, ConfigurationJson.Options));
    return Finish("success", ExitCodes.Success, message: $"Inspected {assessment.InspectedFiles.Count} files; static findings do not guarantee a build.", details: assessment);
   }
   if (command.Command == "refresh-input") {
    if (!Uri.TryCreate(command.Get("url"),UriKind.Absolute,out var url) || command.Get("output") is not { } output) throw new DocForgeException("DOC_REFRESH_ARGUMENT","refresh-input requires --url and --output.");
    if (!int.TryParse(command.Get("timeout") ?? "30",out int timeout) || !int.TryParse(command.Get("max-bytes") ?? "16777216",out int limit)) throw new DocForgeException("DOC_REFRESH_ARGUMENT","Refresh limits must be integers.");
    var receipt = InputRefresh.RefreshAsync(url,output,timeout,limit,cancellation.Token).GetAwaiter().GetResult();
    return Finish("success",ExitCodes.Success,message:"External input refreshed. Review and copy the receipt hash into configuration.",details:receipt);
   }
   var build = ResolvedBuild.Load(Environment.CurrentDirectory, command);
   if(command.Command=="clean-staging"){
    var cleanup=StagingCleanup.Run(build,command.Get("apply") is not null);
    return Finish("success",ExitCodes.Success,message:cleanup.Applied?"Abandoned staging cleanup completed.":"Staging report only; use --apply to delete eligible stages older than 24 hours.",details:cleanup);
   }
   if (command.Command == "lock-python") {
    PathRules.ValidateRoots(build);
    string wheelhouse = command.Get("wheelhouse") ?? throw new DocForgeException("DOC_WHEELHOUSE_MISSING", "lock-python requires --wheelhouse with matching package artifacts.");
    var locked = PythonEnvironment.CreateAsync(build, Path.GetFullPath(wheelhouse), cancellation.Token).GetAwaiter().GetResult();
    return Finish("success", ExitCodes.Success, message: "Created the explicit Python environment lock.", details: new { locked.PythonVersion, packages = locked.Distributions.Count });
   }
   if (command.Command == "verify-manual") {
    string manifest = command.Get("manifest") ?? throw new DocForgeException("DOC_CLI_MANIFEST", "verify-manual requires --manifest.");
    if (command.Get("corpus") is { } corpus) CorpusProvenance.VerifyAsync(build,Path.GetFullPath(corpus),true,cancellation.Token).GetAwaiter().GetResult();
    var comparison = BuildSemantics.BuildAndCompareAsync(build, Path.GetFullPath(manifest), cancellation.Token).GetAwaiter().GetResult();
    return Finish(comparison.Passed ? "success" : "content-failure", comparison.Passed ? ExitCodes.Success : ExitCodes.Content, message: comparison.Passed ? "Expected manual manifest matched." : string.Join("\n", comparison.Differences), details: comparison);
   }
   if (command.Command == "serve") {
    var events = new PreviewEvents(json, Console.Out, Console.Error);
    var callbacks = new PreviewCallbacks(events.Ready, events.Build, Console.Error.WriteLine);
    try {
     var initial = new PreviewServer().RunAsync(build, command.Get("host") ?? "127.0.0.1", int.Parse(command.Get("port") ?? "8080", System.Globalization.CultureInfo.InvariantCulture), callbacks, cancellation.Token).GetAwaiter().GetResult();
     if (!events.IsReady) events.Build(initial, 0);
     events.Shutdown(initial.Success ? "success" : "content-failure");
     return initial.Success ? ExitCodes.Success : ExitCodes.Content;
    }
    catch (OperationCanceledException) { events.Shutdown("cancelled"); return ExitCodes.Cancelled; }
   }
   if (command.Command == "query") {
    int maxTokens = 4000;
    if (command.Get("max-tokens") is { } mt && !int.TryParse(mt, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out maxTokens))
     throw new DocForgeException("DOC_QUERY_BUDGET", "--max-tokens must be a positive integer.");
    var qResult = AgentQuery.Execute(build, command.Get("term"), command.Get("req"), command.Get("symbol"), maxTokens);
    if (command.Get("output") is { } qOut)
     File.WriteAllText(Path.GetFullPath(qOut), System.Text.Json.JsonSerializer.Serialize(qResult, ConfigurationJson.Options));
    string summary = $"Query matched {qResult.TotalMatches} chunks (returned {qResult.Matches.Count}, ~{qResult.UsedTokens}/{qResult.MaxTokens} tokens, graph: {qResult.RelatedNodes.Count} nodes / {qResult.RelatedEdges.Count} edges).";
    return Finish("success", ExitCodes.Success, message: summary, details: qResult);
   }
   if (command.Command == "audit") {
    var engine = new BuildEngine { Log = text => Console.Error.Write(text) };
    var auditBuild = engine.BuildAsync(build, cancellation.Token).GetAwaiter().GetResult();
    var report = engine.LastAuditReport;
    if (report is not null && command.Get("output") is { } auditPath)
     File.WriteAllText(Path.GetFullPath(auditPath), System.Text.Json.JsonSerializer.Serialize(report, ConfigurationJson.Options));
    string summary = report is null
     ? (auditBuild.Success ? $"Audited {auditBuild.Pages} pages." : "Audit failed.")
     : $"Audit {(report.Passed ? "PASS" : "FAIL")}: pages={report.Pages}, apiCoverage={report.ApiDocCoveragePercent:0.#}%, symbols={report.Symbols}, chunks={report.Chunks}, graph={report.GraphNodes}n/{report.GraphEdges}e, agentTokens={report.EstimatedAgentTokens}" + (report.Requirements is { } rs ? $", reqs={rs.Total} (T4={rs.T4Proven} T3={rs.T3Witnessed} T2={rs.T2Executed} T1={rs.T1Claimed} T0={rs.T0Untraced} stale={rs.Stale})" : "");
    bool ok = auditBuild.Success && (report is null || report.Passed);
    return Finish(ok ? "success" : "content-failure", ok ? ExitCodes.Success : ExitCodes.Content, auditBuild.Diagnostics, auditBuild.Pages, auditBuild.CacheHits, summary, details: report);
   }
   var result = new BuildEngine { Log = text => Console.Error.Write(text) }.BuildAsync(build, cancellation.Token).GetAwaiter().GetResult();
   return Finish(result.Outcome ?? (result.Success ? "success" : "content-failure"), result.Success ? ExitCodes.Success : result.Outcome == "operational-failure" ? ExitCodes.Operational : ExitCodes.Content, result.Diagnostics, result.Pages, result.CacheHits, result.Success ? $"Built {result.Pages} pages." : null, rawExitCode: result.RawExitCode);
  }
  catch (DocForgeException error) { return Finish(error.Operational ? "operational-failure" : "content-failure", error.Operational ? ExitCodes.Operational : ExitCodes.Content, [error.Diagnostic]); }
  catch (OperationCanceledException) { return Finish("cancelled", ExitCodes.Cancelled); }
  catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return Finish("operational-failure", ExitCodes.Operational, [new("DOC_IO", error.Message)]); }
  finally { Console.CancelKeyPress -= handler; }
 }
}
