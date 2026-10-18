using System.Text.Json;
using System.Text.Json.Nodes;
namespace DocForge.Tests;
public sealed class TestProject
{
 public string Root { get; }
 public string ConfigPath => Path.Combine(Root, "docforge.json");
 public string Output => Path.Combine(Root, "_site");
 public TestProject()
 {
  Root = Path.Combine(Suite.Artifacts, Guid.NewGuid().ToString("N")); Directory.CreateDirectory(Root); ProjectInitializer.Create(Root);
 }
 public void Write(string relative, string content)
 {
  string path = PathRules.Confined(Root, relative); Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.WriteAllText(path, content);
 }
 public void Configure(Action<JsonObject> change)
 {
  var json = JsonNode.Parse(File.ReadAllText(ConfigPath))!.AsObject(); change(json); File.WriteAllText(ConfigPath, json.ToJsonString(ConfigurationJson.Options));
 }
 public ResolvedBuild Load(params string[] args) => ResolvedBuild.Load(Root, CommandLine.Parse(["build", "--config", ConfigPath, .. args]));
 public Task<BuildResult> Build() => new BuildEngine().BuildAsync(Load());
 public string ReadOutput(string path) => File.ReadAllText(PathRules.Confined(Output, path));
 public string OutputHashes() => JsonSerializer.Serialize(Directory.EnumerateFiles(Output, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToDictionary(p => PathRules.Portable(Path.GetRelativePath(Output, p)), p => RenderCache.Hash(File.ReadAllBytes(p))));
}
