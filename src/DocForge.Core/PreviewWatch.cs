using System.Threading.Channels;
namespace DocForge;
public sealed class PreviewWatch : IDisposable
{
 private List<FileSystemWatcher> watchers = [];
 private readonly Channel<bool> pending = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });
 private ResolvedBuild watched;
 private volatile bool watchingAncestors;
 public PreviewWatch(ResolvedBuild build) { watched = build; Configure(build); }
 private void Configure(ResolvedBuild build)
 {
  var replacement=new List<FileSystemWatcher>();
  bool previousAncestors=watchingAncestors;watchingAncestors=false;
  try {
   Add(replacement,build.SourceRoot,"*",true);Add(replacement,Path.GetDirectoryName(build.Document.FilePath)!,Path.GetFileName(build.Document.FilePath),false);
   if(build.Config.Theme is { } theme)Add(replacement,Path.GetFullPath(theme.Path,build.Directory),"*",true);
   foreach(string root in build.Config.IncludeRoots.Concat(build.Config.Components.Select(c=>c.Root)))Add(replacement,Path.GetFullPath(root,build.Directory),"*",true);
   var files=build.Config.Inventories.Select(i=>i.Path).Concat(build.Config.Api?.Sources??[]).Concat(build.Config.Api?.References??[]).Concat(build.Config.Plugins.SelectMany(p=>p.Inputs.Prepend(p.Assembly)));
   foreach(string file in files.Select(p=>Path.GetFullPath(p,build.Directory)).Distinct(StringComparer.Ordinal))Add(replacement,Path.GetDirectoryName(file)!,Path.GetFileName(file),false);
   var previous=watchers;watchers=replacement;watched=build;foreach(var watcher in previous)watcher.Dispose();
  } catch {watchingAncestors=previousAncestors;foreach(var watcher in replacement)watcher.Dispose();throw;}
 }
 private void Add(List<FileSystemWatcher> target,string path, string filter, bool recursive)
 {
  // Watch the nearest existing ancestor so creating a missing input can recover preview.
  string requested=Path.GetFullPath(path);
  while(!Directory.Exists(path)) {watchingAncestors=true;path=Path.GetDirectoryName(path)??throw new DocForgeException("DOC_WATCH_ROOT",$"No existing watch ancestor for {requested}.");filter="*";recursive=true;}
  var watcher = new FileSystemWatcher(path, filter) { IncludeSubdirectories = recursive, NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size };
  bool ContainsLexically(string root,string full){string relative=Path.GetRelativePath(root,full);return !Path.IsPathRooted(relative)&&relative!=".."&&!relative.StartsWith(".."+Path.DirectorySeparatorChar,StringComparison.Ordinal);}
  bool Relevant(string full)=>ContainsLexically(requested,full)||ContainsLexically(full,requested);
  void Changed(object sender,FileSystemEventArgs e){if(Relevant(e.FullPath)){if(string.Equals(e.FullPath,requested,PathRules.Comparison))watchingAncestors=true;pending.Writer.TryWrite(true);}}
  watcher.Changed += Changed; watcher.Created += Changed; watcher.Deleted += Changed;
  watcher.Renamed += (_, e) => {if(Relevant(e.FullPath)||Relevant(e.OldFullPath)){watchingAncestors=true;pending.Writer.TryWrite(true);}}; watcher.Error += (_, _) => {watchingAncestors=true;pending.Writer.TryWrite(true);};
  target.Add(watcher); watcher.EnableRaisingEvents = true;
  // Root lifecycle changes are reported by its parent, not reliably by the root watcher.
  if(recursive && requested==path && Path.GetDirectoryName(requested) is { } parent) {
   var lifecycle=new FileSystemWatcher(parent,Path.GetFileName(requested)){NotifyFilter=NotifyFilters.DirectoryName};
   lifecycle.Created+=Changed;lifecycle.Deleted+=Changed;lifecycle.Renamed+=(_,e)=>{if(Relevant(e.FullPath)||Relevant(e.OldFullPath)){watchingAncestors=true;pending.Writer.TryWrite(true);}};lifecycle.Error+=(_,_)=>{watchingAncestors=true;pending.Writer.TryWrite(true);};
   target.Add(lifecycle);lifecycle.EnableRaisingEvents=true;
  }
 }
 public async Task RunAsync(ResolvedBuild original, PreviewCallbacks callbacks, Action<BuildResult> update, CancellationToken token)
 {
  long generation = 0;
  await foreach (bool signal in pending.Reader.ReadAllAsync(token))
  {
   await Task.Delay(120, token);
   while (pending.Reader.TryRead(out _)) { }
   try
   {
    var options = new Dictionary<string, string> { ["config"] = original.Document.FilePath };
    if (original.StrictOverride) options["strict"] = "true";
    var current = ResolvedBuild.Load(original.Directory, new("build", options));
    if (current.OutputRoot != original.OutputRoot || current.Config.BasePath != original.Config.BasePath) throw new DocForgeException("DOC_PREVIEW_RESTART", "Restart preview after changing output or basePath.");
    if (current.Document.ContentHash != watched.Document.ContentHash || watchingAncestors || !Directory.Exists(current.SourceRoot)) Configure(current);
    var result = await new BuildEngine().BuildAsync(current, token);
    update(result); callbacks.Build(result, ++generation);
   }
   catch (DocForgeException error) { var result = new BuildResult(false, [error.Diagnostic], 0); update(result); callbacks.Build(result, ++generation); }
   catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException) { var result = new BuildResult(false, [new("DOC_WATCH_INPUT", error.Message)], 0); update(result); callbacks.Build(result, ++generation); }
  }
 }
 public void Dispose() { foreach (var watcher in watchers) watcher.Dispose(); watchers.Clear(); pending.Writer.TryComplete(); }
}
