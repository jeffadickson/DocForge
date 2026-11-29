using System.Globalization;
namespace DocForge;
public sealed record CommandLine(string Command, IReadOnlyDictionary<string, string> Options)
{
 private static readonly HashSet<string> Flags = ["strict", "help", "version", "apply"];
 private static readonly HashSet<string> Values = ["config", "diagnostics", "host", "port", "source", "output", "manifest", "wheelhouse", "corpus", "url", "timeout", "max-bytes", "term", "req", "symbol", "max-tokens"];
 public string? Get(string key) => Options.GetValueOrDefault(key);
 public static CommandLine Parse(string[] args)
 {
  string command = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal)) ?? "help";
  int offset = args.Length > 0 && !args[0].StartsWith("--", StringComparison.Ordinal) ? 1 : 0;
  if (offset == 0) command = "help";
  if (command is not ("help" or "init" or "build" or "audit" or "query" or "serve" or "assess" or "capabilities" or "verify-manual" or "lock-python" or "refresh-input" or "clean-staging")) throw new DocForgeException("DOC_CLI_COMMAND", $"Unknown command: {command}");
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
  foreach(string key in options.Keys) {
   bool applicable=key switch {
    "help" or "version" or "diagnostics"=>true,
    "apply"=>command=="clean-staging",
    "config"=>command is "build" or "audit" or "query" or "serve" or "verify-manual" or "lock-python" or "clean-staging",
    "strict"=>command is "build" or "audit" or "serve" or "verify-manual" or "lock-python",
    "host" or "port"=>command=="serve",
    "source"=>command=="assess",
    "output"=>command is "audit" or "query" or "assess" or "capabilities" or "refresh-input",
    "term" or "req" or "symbol" or "max-tokens"=>command=="query",
    "manifest" or "corpus"=>command=="verify-manual",
    "wheelhouse"=>command=="lock-python",
    "url" or "timeout" or "max-bytes"=>command=="refresh-input",
    _=>false
   };
   if(!applicable)throw new DocForgeException("DOC_CLI_APPLICABILITY",$"--{key} does not apply to {command}.");
  }
  return new(command, options);
 }
}
