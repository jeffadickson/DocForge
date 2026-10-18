using System.Text.Json;
namespace DocForge;
public static class ConfigurationLoader
{
 public static ConfigurationDocument Read(string path)
 {
  string text = "";
  try
  {
   text = File.ReadAllText(path);
   using var json = JsonDocument.Parse(text);
   if (json.RootElement.ValueKind != JsonValueKind.Object) throw new DocForgeException("DOC_CONFIG_OBJECT", "Configuration must be a JSON object.");
   var keys = new HashSet<string>(StringComparer.Ordinal);
   foreach (var property in json.RootElement.EnumerateObject())
    if (!keys.Add(property.Name)) throw new DocForgeException("DOC_CONFIG_DUPLICATE", $"Duplicate configuration key: {property.Name}");
   var config = JsonSerializer.Deserialize<BuildConfig>(text, ConfigurationJson.Options) ?? throw new DocForgeException("DOC_CONFIG_EMPTY", "Configuration is empty.");
   if (config.SchemaVersion != 1) throw new DocForgeException("DOC_CONFIG_VERSION", "schemaVersion must be 1.");
   foreach (string value in new[] { config.Source, config.Output, config.Cache, config.Entry, config.Mode, config.Project, config.Version, config.Locale })
    if (string.IsNullOrWhiteSpace(value)) throw new DocForgeException("DOC_CONFIG_VALUE", "Configuration names and paths must not be empty.");
   if (config.Python is null) throw new DocForgeException("DOC_CONFIG_PYTHON", "python must be an object.");
   return new(config, Path.GetFullPath(path), keys, RenderCache.HashText(text));
  }
  catch (JsonException error) { throw new DocForgeException("DOC_CONFIG_JSON", error.Message, SourceCoordinates.AtUtf8(Path.GetFileName(path), text, error.LineNumber ?? 0, error.BytePositionInLine ?? 0)); }
  catch (FileNotFoundException) { throw new DocForgeException("DOC_CONFIG_MISSING", $"Configuration not found: {path}"); }
 }
}
