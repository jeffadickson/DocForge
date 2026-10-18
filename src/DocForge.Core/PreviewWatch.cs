using System.Threading.Channels;
namespace DocForge;
public sealed class PreviewWatch : IDisposable
{
 private readonly List<FileSystemWatcher> watchers = [];
 private readonly Channel<bool> pending = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });
 public PreviewWatch(ResolvedBuild build) { Add(build.SourceRoot, "*", true); Add(Path.GetDirectoryName(build.Document.FilePath)!, Path.GetFileName(build.Document.FilePath), false); }
 private void Add(string path, string filter, bool recursive)
 {
  var watcher = new FileSystemWatcher(path, filter) { IncludeSubdirectories = recursive, NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size };
  watcher.Changed += (_, _) => pending.Writer.TryWrite(true); watcher.Created += (_, _) => pending.Writer.TryWrite(true); watcher.Deleted += (_, _) => pending.Writer.TryWrite(true);
  watcher.Renamed += (_, _) => pending.Writer.TryWrite(true); watcher.Error += (_, _) => pending.Writer.TryWrite(true);
  watchers.Add(watcher); watcher.EnableRaisingEvents = true;
 }
 public async Task RunAsync(ResolvedBuild original, PreviewCallbacks callbacks, Action<BuildResult> update, CancellationToken token)
 {
  long generation = 0;
  await foreach (bool _ in pending.Reader.ReadAllAsync(token))
  {
   try
   {
    var options = new Dictionary<string, string> { ["config"] = original.Document.FilePath };
    if (original.Config.Strict) options["strict"] = "true";
    var current = ResolvedBuild.Load(original.Directory, new("build", options));
    if (current.OutputRoot != original.OutputRoot || current.Config.BasePath != original.Config.BasePath) throw new DocForgeException("DOC_PREVIEW_RESTART", "Restart preview after changing output or basePath.");
    var result = await new BuildEngine().BuildAsync(current, token);
    update(result); callbacks.Build(result, ++generation);
   }
   catch (DocForgeException error) { var result = new BuildResult(false, [error.Diagnostic], 0); update(result); callbacks.Build(result, ++generation); }
   catch (Exception error) when (error is IOException or UnauthorizedAccessException) { var result = new BuildResult(false, [new("DOC_IO", error.Message)], 0); update(result); callbacks.Build(result, ++generation); }
  }
 }
 public void Dispose() { foreach (var watcher in watchers) watcher.Dispose(); watchers.Clear(); pending.Writer.TryComplete(); }
}
