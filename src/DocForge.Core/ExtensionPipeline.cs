using System.Runtime.CompilerServices;
[assembly: InternalsVisibleTo("DocForge.Tests")]
namespace DocForge;
internal interface IBuildExtension
{
 string Name { get; }
 int Order { get; }
 int ContractVersion { get; }
 bool DeclaresDependencies { get; }
 void Transform(DocPage page, BuildConfig config);
}
internal sealed class ExtensionPipeline
{
 private readonly List<IBuildExtension> registered = [];
 public bool RequiresFullRebuild => registered.Any(e => !e.DeclaresDependencies);
 public void Register(IBuildExtension extension)
 {
  if (extension.ContractVersion != 1) throw new DocForgeException("DOC_EXTENSION_VERSION", $"Incompatible extension contract: {extension.Name}");
  if (registered.Any(e => e.Name == extension.Name)) throw new DocForgeException("DOC_EXTENSION_DUPLICATE", $"Duplicate extension: {extension.Name}");
  registered.Add(extension);
 }
 public void Apply(DocPage page, BuildConfig config)
 {
  foreach (var extension in registered.OrderBy(e => e.Order).ThenBy(e => e.Name, StringComparer.Ordinal)) extension.Transform(page, config);
 }
}
