using DocForge;
namespace DocForge.Cli;
public static class App
{
 public static int Main(string[] args)
 {
  try
  {
   var command = CommandLine.Parse(args);
   if (command.Get("version") is not null) { Console.WriteLine(EngineVersion.Value); return ExitCodes.Success; }
   if (command.Command == "help" || command.Get("help") is not null) { Console.WriteLine("DocForge: init | build | serve\nOptions: --config FILE --strict --diagnostics json --host ADDRESS --port NUMBER"); return ExitCodes.Success; }
   if (command.Command == "init") { ProjectInitializer.Create(Environment.CurrentDirectory); Console.WriteLine("Created docforge.json and two source pages."); return ExitCodes.Success; }
   var build = ResolvedBuild.Load(Environment.CurrentDirectory, command);
   if (command.Command == "serve") throw new DocForgeException("DOC_PREVIEW_UNAVAILABLE", "Preview is not installed in this development revision.");
   var result = new BuildEngine().BuildAsync(build).GetAwaiter().GetResult();
   foreach (var diagnostic in result.Diagnostics) Console.Error.WriteLine($"{diagnostic.Code}: {diagnostic.Message}");
   if (result.Success) Console.WriteLine($"Built {result.Pages} pages.");
   return result.Success ? ExitCodes.Success : ExitCodes.Content;
  }
  catch (DocForgeException error) { Console.Error.WriteLine($"{error.Diagnostic.Code}: {error.Message}"); return ExitCodes.Content; }
  catch (OperationCanceledException) { return ExitCodes.Cancelled; }
  catch (IOException error) { Console.Error.WriteLine($"DOC_IO: {error.Message}"); return ExitCodes.Operational; }
 }
}
