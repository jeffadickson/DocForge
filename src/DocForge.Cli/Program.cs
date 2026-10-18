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
   PathRules.ValidateRoots(build);
   throw new DocForgeException("DOC_COMMAND_UNAVAILABLE", "Build and preview orchestration are not installed in this development revision.");
  }
  catch (DocForgeException error) { Console.Error.WriteLine($"{error.Diagnostic.Code}: {error.Message}"); return ExitCodes.Content; }
  catch (OperationCanceledException) { return ExitCodes.Cancelled; }
  catch (IOException error) { Console.Error.WriteLine($"DOC_IO: {error.Message}"); return ExitCodes.Operational; }
 }
}
