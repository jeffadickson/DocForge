namespace DocForge;
public sealed record StagingCleanupEntry(string Path,string Status);
public sealed record StagingCleanupReport(bool Applied,int MinimumAgeHours,IReadOnlyList<StagingCleanupEntry> Entries);
public static class StagingCleanup
{
 public static StagingCleanupReport Run(ResolvedBuild build,bool apply=false)
 {
  PathRules.ValidateRoots(build);
  using var lease=BuildLease.Acquire(build);
  string output=Path.GetFullPath(build.OutputRoot),parent=Path.GetDirectoryName(output)!;
  string journal=PublicationRecovery.Journal(output);
  if(File.Exists(journal)||Directory.Exists(journal))throw new DocForgeException("DOC_CLEAN_RECOVERY","A publication journal exists. Run a build to recover it before cleaning abandoned stages.",operational:true);
  string prefix=Path.GetFileName(output)+".docforge-stage-";
  var entries=new List<StagingCleanupEntry>();
  foreach(string candidate in Directory.EnumerateDirectories(parent).Order(StringComparer.Ordinal)){
   if(!Path.GetFileName(candidate).StartsWith(prefix,PathRules.Comparison))continue;
   string status=Inspect(candidate);
   if(status=="eligible" && apply){
    // Recheck the absolute sibling identity, ownership, age and entire link-free tree under the writer lease.
    status=Inspect(candidate);
    if(status=="eligible"){Directory.Delete(candidate,true);status="deleted";}
   }
   entries.Add(new(candidate,status));
  }
  return new(apply,24,entries);
  string Inspect(string path){
   try{
    string full=Path.GetFullPath(path);
    if(!string.Equals(Path.GetDirectoryName(full),parent,PathRules.Comparison)||!Guid.TryParseExact(Path.GetFileName(full)[prefix.Length..],"N",out _))return "kept-invalid-identity";
    if(!string.Equals(PathRules.Canonical(full),full,PathRules.Comparison))return "kept-link";
    DateTime newest=LatestWriteWithoutLinks(full);
    if(!OutputTransaction.IsOwned(full))return "kept-unowned";
    return DateTime.UtcNow-newest>=TimeSpan.FromHours(24)?"eligible":"kept-young";
   }catch(DocForgeException error)when(error.Diagnostic.Code=="DOC_CLEAN_LINK"){return "kept-link";}
   catch(Exception error)when(error is IOException or UnauthorizedAccessException){return "kept-unavailable";}
  }
 }
 private static DateTime LatestWriteWithoutLinks(string root)
 {
  DateTime newest=DateTime.MinValue;var pending=new Stack<string>();pending.Push(root);
  while(pending.TryPop(out string? path)){
   var attributes=File.GetAttributes(path);
   if((attributes&FileAttributes.ReparsePoint)!=0)throw new DocForgeException("DOC_CLEAN_LINK","Cleanup does not follow filesystem links.");
   DateTime written=File.GetLastWriteTimeUtc(path);if(written>newest)newest=written;
   if((attributes&FileAttributes.Directory)!=0)foreach(string child in Directory.EnumerateFileSystemEntries(path))pending.Push(child);
  }
  return newest;
 }
}
