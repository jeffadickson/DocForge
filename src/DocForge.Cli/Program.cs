using DocForge;
namespace DocForge.Cli;
public static class App
{
 public static int Main(string[] args)
 {
  bool json = Array.IndexOf(args, "--diagnostics") is int i && i >= 0 && i + 1 < args.Length && args[i + 1] == "json";
  int Finish(string outcome, int exit, IReadOnlyList<Diagnostic>? diagnostics = null, int pages = 0, int hits = 0, string? message = null)
  { Reporting.Write(new(outcome, diagnostics ?? [], pages, hits, message), json, Console.Out, Console.Error); return exit; }
  try
  {
   var command = CommandLine.Parse(args);
   if (command.Get("version") is not null) return Finish("success", ExitCodes.Success, message: EngineVersion.Value);
   if (command.Command == "help" || command.Get("help") is not null) return Finish("success", ExitCodes.Success, message: "DocForge: init | build | serve\nOptions: --config FILE --strict --diagnostics json --host ADDRESS --port NUMBER");
   if (command.Command == "init") { ProjectInitializer.Create(Environment.CurrentDirectory); return Finish("success", ExitCodes.Success, message: "Created docforge.json and two source pages."); }
   var build = ResolvedBuild.Load(Environment.CurrentDirectory, command);
   if (command.Command == "serve") throw new DocForgeException("DOC_PREVIEW_UNAVAILABLE", "Preview is not installed in this development revision.");
   var result = new BuildEngine().BuildAsync(build).GetAwaiter().GetResult();
   return Finish(result.Success ? "success" : "content-failure", result.Success ? ExitCodes.Success : ExitCodes.Content, result.Diagnostics, result.Pages, result.CacheHits, result.Success ? $"Built {result.Pages} pages." : null);
  }
  catch (DocForgeException error) { return Finish(error.Operational ? "operational-failure" : "content-failure", error.Operational ? ExitCodes.Operational : ExitCodes.Content, [error.Diagnostic]); }
  catch (OperationCanceledException) { return Finish("cancelled", ExitCodes.Cancelled); }
  catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return Finish("operational-failure", ExitCodes.Operational, [new("DOC_IO", error.Message)]); }
 }
}
