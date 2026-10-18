namespace DocForge;
public static class ProjectInitializer
{
 public static void Create(string directory)
 {
  var files = new Dictionary<string, string> {
   ["docforge.json"] = "{\n  \"schemaVersion\": 1,\n  \"source\": \"docs\",\n  \"output\": \"_site\",\n  \"strict\": true,\n  \"navigation\": [{\"page\":\"index.md\"},{\"page\":\"guide.md\",\"title\":\"Guide\"}]\n}\n",
   ["docs/index.md"] = "# Example manual {#home}\n\n[Read the installation guide](xref:std:label:installation)\n",
   ["docs/guide.md"] = "# Installation {#installation}\n\nFollow the setup steps for your package.\n\n[Return home](xref:std:label:home)\n"
  };
  foreach (var file in files.Keys)
   if (File.Exists(Path.Combine(directory, file)) || Directory.Exists(Path.Combine(directory, file))) throw new DocForgeException("DOC_INIT_EXISTS", $"Initialization would overwrite {file}.");
  var created = new List<string>();
  try
  {
   foreach (var file in files) {
    string path = Path.Combine(directory, file.Key);
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    using var writer = new StreamWriter(output, new System.Text.UTF8Encoding(false));
    writer.Write(file.Value); created.Add(path);
   }
  }
  catch { foreach (string file in created) File.Delete(file); throw; }
 }
}
