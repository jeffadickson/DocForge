using DocForge;
namespace DocForge.Cli;
public static class App
{
 public static int Main(string[] args)
 {
  if (args.Length == 0 || args.Contains("--help")) { Console.WriteLine("DocForge: init | build | serve\nOptions: --config FILE --strict --diagnostics json --host ADDRESS --port NUMBER"); return 0; }
  if (args.SequenceEqual(["--version"])) { Console.WriteLine(EngineVersion.Value); return 0; }
  Console.Error.WriteLine("Unknown command. Use docforge --help."); return 2;
 }
}
