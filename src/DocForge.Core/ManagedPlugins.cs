using System.Reflection;
using System.Runtime.Loader;
namespace DocForge;
public sealed class ManagedPlugins : IDisposable
{
 private readonly List<AssemblyLoadContext> contexts=[];
 private readonly List<IDocForgePlugin> plugins=[];
 private ManagedPlugins() {}
 public bool RequiresFullRebuild => plugins.Any(p=>!p.CompleteDependencies);
 public static ManagedPlugins Load(ResolvedBuild build,InputSnapshot snapshot)
 {
  var result=new ManagedPlugins();
  try {
   foreach(var item in build.Config.Plugins) {
    string path=PathRules.Canonical(Path.GetFullPath(item.Assembly,build.Directory));
    var context=new AssemblyLoadContext("DocForge-"+Guid.NewGuid(),true); result.contexts.Add(context);
    context.Resolving+=(_,name)=>name.Name==typeof(IDocForgePlugin).Assembly.GetName().Name?typeof(IDocForgePlugin).Assembly:null;
    using var stream=new MemoryStream(snapshot.ReadBytes(path)); var assembly=context.LoadFromStream(stream);
    var type=assembly.GetType(item.Type,true)!;
    if(!typeof(IDocForgePlugin).IsAssignableFrom(type) || type.IsAbstract) throw new DocForgeException("DOC_PLUGIN_TYPE","Configured type must implement IDocForgePlugin.");
    var plugin=(IDocForgePlugin)Activator.CreateInstance(type)!;
    if(plugin.ContractVersion!=1)throw new DocForgeException("DOC_EXTENSION_VERSION",$"Unsupported plugin contract: {plugin.Name}");
    if(string.IsNullOrWhiteSpace(plugin.Name) || result.plugins.Any(p=>p.Name==plugin.Name))throw new DocForgeException("DOC_EXTENSION_DUPLICATE","Plugin names must be nonempty and unique.");
    result.plugins.Add(plugin);
   }
   return result;
  } catch(DocForgeException) { result.Dispose(); throw; }
  catch(Exception e) when(e is ReflectionTypeLoadException or TypeLoadException or TargetInvocationException or MissingMethodException or BadImageFormatException or FileLoadException) { result.Dispose(); throw new DocForgeException("DOC_PLUGIN_LOAD",e.GetBaseException().Message); }
 }
 public void Apply(DocPage page,ResolvedBuild build,InputSnapshot snapshot)
 {
  foreach(var plugin in plugins.OrderBy(p=>p.Order).ThenBy(p=>p.Name,StringComparer.Ordinal)) {
   try { plugin.Transform(new(page,build.Config,snapshot,build.Directory)); }
   catch(Exception e) when(e is not OperationCanceledException) { throw new DocForgeException("DOC_PLUGIN_TRANSFORM",$"{plugin.Name}: {e.GetBaseException().Message}"); }
  }
 }
 public void Dispose() { plugins.Clear(); foreach(var c in contexts)c.Unload(); contexts.Clear(); }
}
