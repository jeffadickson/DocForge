namespace DocForge;
public sealed record ResolvedBuild(ConfigurationDocument Document, string Directory, string SourceRoot, string OutputRoot, string CacheRoot, bool StrictOverride = false)
{
 public BuildConfig Config => Document.Config;
 public static ResolvedBuild Load(string workingDirectory, CommandLine command)
 {
  string configPath = Path.GetFullPath(command.Get("config") ?? "docforge.json", workingDirectory);
  var document = ConfigurationLoader.Read(configPath);
  var config = document.Config;
  if (command.Get("strict") is not null) config = config with { Strict = true };
  if (config.Mode == "native" && config.Navigation is null) config = config with { Navigation = [new(config.Entry)] };
  document = document with { Config = config };
  string directory = Path.GetDirectoryName(configPath)!;
  return new(document, directory, PathRules.Canonical(Path.GetFullPath(config.Source, directory)), PathRules.Canonical(Path.GetFullPath(config.Output, directory)), PathRules.Canonical(Path.GetFullPath(config.Cache, directory)), command.Get("strict") is not null);
 }
}
