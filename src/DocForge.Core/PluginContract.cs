namespace DocForge;
public interface IDocForgePlugin
{
 int ContractVersion { get; }
 string Name { get; }
 int Order { get; }
 bool CompleteDependencies { get; }
 void Transform(PluginContext context);
}
public sealed class PluginContext(DocPage page,BuildConfig config,InputSnapshot snapshot,string directory)
{
 public DocPage Page { get; } = page;
 public BuildConfig Config { get; } = config;
 public string ReadDependency(string path)
 {
  string absolute=PathRules.Canonical(Path.GetFullPath(path,directory)); string text=snapshot.ReadText(absolute); Page.Dependencies.Add(absolute); return text;
 }
}
public sealed record PluginOptions(string Assembly,string Type,IReadOnlyList<string> Inputs);
