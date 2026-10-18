namespace DocForge;
public static class ConfigurationValidator
{
 public static void Validate(ConfigurationDocument document)
 {
  var c = document.Config;
  if (c.Mode is not ("native" or "sphinx")) throw new DocForgeException("DOC_CONFIG_MODE", "mode must be native or sphinx.");
  if (c.Mode == "native")
  {
   if (c.Python.Enabled) throw new DocForgeException("DOC_CONFIG_MODE", "Native mode requires Python to be disabled.");
   if (document.DeclaredPythonKeys?.Any(k => k != "enabled") == true) throw new DocForgeException("DOC_CONFIG_APPLICABILITY", "Bridge-only Python settings are invalid in native mode.");
  }
  else
  {
   if (!c.Python.Enabled || string.IsNullOrWhiteSpace(c.Python.Executable) || string.IsNullOrWhiteSpace(c.Python.EnvironmentLock) || c.Python.TimeoutSeconds <= 0) throw new DocForgeException("DOC_CONFIG_BRIDGE", "Sphinx mode requires enabled Python, executable, environmentLock and a positive timeoutSeconds.");
   string[] native = ["entry", "navigation", "basePath", "theme", "project", "version", "locale", "includeRoots"];
   string? supplied = native.FirstOrDefault(document.DeclaredKeys.Contains);
   if (supplied is not null) throw new DocForgeException("DOC_CONFIG_APPLICABILITY", $"{supplied} is owned by Sphinx configuration in bridge mode.");
  }
 }
}
