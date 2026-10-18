using System.Globalization;
namespace DocForge;
public sealed record CommandLine(string Command, IReadOnlyDictionary<string, string> Options)
{
 private static readonly HashSet<string> Flags = ["strict", "help", "version"];
 private static readonly HashSet<string> Values = ["config", "diagnostics", "host", "port", "source", "output", "manifest", "wheelhouse", "corpus", "url", "timeout", "max-bytes"];
 public string? Get(string key) => Options.GetValueOrDefault(key);
 public static CommandLine Parse(string[] args)
 {
  string command = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal)) ?? "help";
  int offset = args.Length > 0 && !args[0].StartsWith("--", StringComparison.Ordinal) ? 1 : 0;
  if (offset == 0) command = "help";
  if (command is not ("help" or "init" or "build" or "serve" or "assess" or "capabilities" or "verify-manual" or "lock-python" or "refresh-input")) throw new DocForgeException("DOC_CLI_COMMAND", $"Unknown command: {command}");
  var options = new Dictionary<string, string>(StringComparer.Ordinal);
  for (int i = offset; i < args.Length; i++)
  {
   if (!args[i].StartsWith("--", StringComparison.Ordinal)) throw new DocForgeException("DOC_CLI_ARGUMENT", $"Unexpected argument: {args[i]}");
   string key = args[i][2..];
   string value;
   if (Flags.Contains(key)) value = "true";
   else if (Values.Contains(key) && i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal)) value = args[++i];
   else throw new DocForgeException("DOC_CLI_OPTION", $"Unknown option or missing value: --{key}");
   if (!options.TryAdd(key, value)) throw new DocForgeException("DOC_CLI_DUPLICATE", $"Duplicate option: --{key}");
  }
  if (options.TryGetValue("diagnostics", out var format) && format != "json") throw new DocForgeException("DOC_CLI_FORMAT", "Diagnostics format must be json.");
  if (options.TryGetValue("port", out var port) && (!int.TryParse(port, NumberStyles.None, CultureInfo.InvariantCulture, out int number) || number is < 1 or > 65535)) throw new DocForgeException("DOC_CLI_PORT", "Port must be an integer from 1 to 65535.");
  return new(command, options);
 }
}
