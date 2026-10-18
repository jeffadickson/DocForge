namespace DocForge;
public static class ConfigurationValidator
{
 public static void Validate(ConfigurationDocument document)
 {
  var c = document.Config;
  if (c.IncludeRoots is null || c.Tags is null || c.Exclude is null || c.IncludeRoots.Any(string.IsNullOrWhiteSpace) || c.Tags.Any(string.IsNullOrWhiteSpace) || c.Exclude.Any(string.IsNullOrWhiteSpace)) throw new DocForgeException("DOC_CONFIG_COLLECTION", "Include roots, tags, and exclude patterns must be nonnull arrays of nonempty strings.");
  if (c.NavigationDepth is < 1 or > 6) throw new DocForgeException("DOC_NAV_DEPTH", "navigationDepth must be between 1 and 6.");
  if (c.Mode is not ("native" or "sphinx")) throw new DocForgeException("DOC_CONFIG_MODE", "mode must be native or sphinx.");
  if (c.Mode == "native")
  {
   if (c.Python.Enabled) throw new DocForgeException("DOC_CONFIG_MODE", "Native mode requires Python to be disabled.");
   if (document.DeclaredPythonKeys?.Any(k => k != "enabled") == true) throw new DocForgeException("DOC_CONFIG_APPLICABILITY", "Bridge-only Python settings are invalid in native mode.");
  }
  else
  {
   if (!c.Python.Enabled || string.IsNullOrWhiteSpace(c.Python.Executable) || string.IsNullOrWhiteSpace(c.Python.EnvironmentLock) || c.Python.TimeoutSeconds <= 0) throw new DocForgeException("DOC_CONFIG_BRIDGE", "Sphinx mode requires enabled Python, executable, environmentLock and a positive timeoutSeconds.");
   string[] native = ["entry", "navigation", "basePath", "theme", "project", "version", "locale", "navigationDepth", "tags", "exclude", "includeRoots"];
   string? supplied = native.FirstOrDefault(document.DeclaredKeys.Contains);
   if (supplied is not null) throw new DocForgeException("DOC_CONFIG_APPLICABILITY", $"{supplied} is owned by Sphinx configuration in bridge mode.");
  }
 }
}
