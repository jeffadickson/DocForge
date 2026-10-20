using System.Runtime.ExceptionServices;
using System.Reflection;
using System.Runtime.Loader;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
namespace DocForge;
public sealed class ManagedPlugins : IDisposable
{
 private readonly List<AssemblyLoadContext> contexts=[];
 private sealed record LoadedPlugin(IDocForgePlugin Instance,string Name,int Order,bool CompleteDependencies);
 private readonly List<LoadedPlugin> plugins=[];
 private ManagedPlugins() {}
 public bool RequiresFullRebuild => plugins.Any(p=>!p.CompleteDependencies);
 public static ManagedPlugins Load(ResolvedBuild build,InputSnapshot snapshot)
 {
  var result=new ManagedPlugins();
  try {
   foreach(var item in build.Config.Plugins) {
    string path=PathRules.Canonical(Path.GetFullPath(item.Assembly,build.Directory));
    var context=new AssemblyLoadContext("DocForge-"+Guid.NewGuid(),true); result.contexts.Add(context);
    var dependencies=new Dictionary<string,(AssemblyName Identity,byte[] Bytes)>(StringComparer.OrdinalIgnoreCase);
    foreach(string input in item.Inputs.Where(p=>p.EndsWith(".dll",StringComparison.OrdinalIgnoreCase))){
     byte[] bytes=snapshot.ReadBytes(PathRules.Canonical(Path.GetFullPath(input,build.Directory)));
     using var reader=new PEReader(new MemoryStream(bytes));var metadata=reader.GetMetadataReader();var definition=metadata.GetAssemblyDefinition();
     var identity=new AssemblyName{ Name=metadata.GetString(definition.Name),Version=definition.Version,CultureName=definition.Culture.IsNil?null:metadata.GetString(definition.Culture)};
     if(!definition.PublicKey.IsNil)identity.SetPublicKey(metadata.GetBlobBytes(definition.PublicKey));
     if(!dependencies.TryAdd(identity.Name!,(identity,bytes)))throw new DocForgeException("DOC_PLUGIN_DEPENDENCY","Duplicate declared assembly name: "+identity.Name);
    }
    context.Resolving+=(_,name)=>{
     if(name.FullName==typeof(IDocForgePlugin).Assembly.GetName().FullName)return typeof(IDocForgePlugin).Assembly;
     if(!dependencies.TryGetValue(name.Name??"",out var dependency))return null;
     var declared=dependency.Identity;
     if(name.Version!=declared.Version || !string.Equals(name.CultureName??"",declared.CultureName??"",StringComparison.OrdinalIgnoreCase) || !(name.GetPublicKeyToken()??[]).SequenceEqual(declared.GetPublicKeyToken()??[]))throw new DocForgeException("DOC_PLUGIN_DEPENDENCY","Declared assembly identity does not match requested dependency: "+name.FullName);
     using var dependencyStream=new MemoryStream(dependency.Bytes);return context.LoadFromStream(dependencyStream);
    };
    using var stream=new MemoryStream(snapshot.ReadBytes(path)); var assembly=context.LoadFromStream(stream);
    var type=assembly.GetType(item.Type,true)!;
    if(!typeof(IDocForgePlugin).IsAssignableFrom(type) || type.IsAbstract) throw new DocForgeException("DOC_PLUGIN_TYPE","Configured type must implement IDocForgePlugin.");
    var plugin=(IDocForgePlugin)Activator.CreateInstance(type)!;
    int contract=plugin.ContractVersion;string name=plugin.Name;int order=plugin.Order;bool complete=plugin.CompleteDependencies;
    if(contract!=1)throw new DocForgeException("DOC_EXTENSION_VERSION",$"Unsupported plugin contract: {name}");
    if(string.IsNullOrWhiteSpace(name) || result.plugins.Any(p=>p.Name==name))throw new DocForgeException("DOC_EXTENSION_DUPLICATE","Plugin names must be nonempty and unique.");
    result.plugins.Add(new(plugin,name,order,complete));
   }
   return result;
  } catch(DocForgeException) { result.Dispose(); throw; }
  catch(TargetInvocationException error) when(error.InnerException is OperationCanceledException cancelled) { result.Dispose();ExceptionDispatchInfo.Capture(cancelled).Throw();throw; }
  catch(OperationCanceledException) { result.Dispose();throw; }
  catch(Exception e) { result.Dispose(); throw new DocForgeException("DOC_PLUGIN_LOAD",e.GetBaseException().Message); }
 }
 public void Apply(DocPage page,ResolvedBuild build,InputSnapshot snapshot)
 {
  foreach(var plugin in plugins.OrderBy(p=>p.Order).ThenBy(p=>p.Name,StringComparer.Ordinal)) {
   try { plugin.Instance.Transform(new(page,build.Config,snapshot,build.Directory)); }
   catch(Exception e) when(e is not OperationCanceledException) { throw new DocForgeException("DOC_PLUGIN_TRANSFORM",$"{plugin.Name}: {e.GetBaseException().Message}"); }
  }
 }
 public void Dispose() { plugins.Clear(); foreach(var c in contexts)c.Unload(); contexts.Clear(); }
}
