using System.Text.Json;
namespace DocForge;
public sealed record PublicationIntent(int SchemaVersion,string Output,string Stage,string Backup,bool HadOutput);
public static class PublicationRecovery
{
 public static string Journal(string output)=>Path.GetFullPath(output)+".docforge-publication.json";
 public static void Prepare(PublicationIntent intent)
 {
  string path=Journal(intent.Output),temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try {
   using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
    JsonSerializer.Serialize(file,intent,ConfigurationJson.Options);file.Flush(true);
   }
   File.Move(temp,path,false);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 public static void Recover(string output)
 {
  output=Path.GetFullPath(output);string path=Journal(output);if(!File.Exists(path))return;
  if(!string.Equals(PathRules.Canonical(output),output,PathRules.Comparison))throw new DocForgeException("DOC_PUBLICATION_RECOVERY","Output was replaced by a filesystem link; recovery left all paths unchanged.",operational:true);
  PublicationIntent intent;
  try {
   if(new FileInfo(path).Length>16384 || PathRules.Canonical(path)!=path)throw new JsonException("Unsafe publication journal.");
   intent=JsonSerializer.Deserialize<PublicationIntent>(File.ReadAllText(path),ConfigurationJson.Options)??throw new JsonException("Empty publication journal.");
   if(intent.SchemaVersion!=1 || !string.Equals(intent.Output,output,PathRules.Comparison))throw new JsonException("Publication identity mismatch.");
   Validate(output,intent.Stage,".docforge-stage-");Validate(output,intent.Backup,".docforge-backup-");
  }catch(Exception error)when(error is JsonException or ArgumentException){throw new DocForgeException("DOC_PUBLICATION_RECOVERY",error.Message,operational:true);}
  if(!Directory.Exists(output) && intent.HadOutput){
   if(!OutputTransaction.IsOwned(intent.Backup))throw new DocForgeException("DOC_PUBLICATION_RECOVERY","The interrupted publication backup is unavailable or unowned.",operational:true);
   Directory.Move(intent.Backup,output);
  }
  if(Directory.Exists(output) && !OutputTransaction.IsOwned(output))throw new DocForgeException("DOC_PUBLICATION_RECOVERY","Existing output is not owned; recovery left it unchanged.",operational:true);
  DeleteOwned(intent.Stage);DeleteOwned(intent.Backup);File.Delete(path);
 }
 private static void Validate(string output,string candidate,string suffix)
 {
  string prefix=output+suffix;
  if(string.IsNullOrEmpty(candidate)||!candidate.StartsWith(prefix,PathRules.Comparison)||!Guid.TryParseExact(candidate[prefix.Length..],"N",out _)||!string.Equals(PathRules.Canonical(candidate),Path.GetFullPath(candidate),PathRules.Comparison))throw new JsonException("Invalid publication sibling identity.");
 }
 private static void DeleteOwned(string path)
 {
  if(!Directory.Exists(path))return;
  if(!OutputTransaction.IsOwned(path))throw new DocForgeException("DOC_PUBLICATION_RECOVERY","Recovery refuses an unowned staging or backup directory.",operational:true);
  _=PathRules.SourceFiles(path).ToArray();Directory.Delete(path,true);
 }
}
