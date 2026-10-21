var full=System.IO.Path.GetFullPath(Directory);
System.IO.Directory.CreateDirectory(full);
if(System.IO.File.Exists(System.IO.Path.Combine(full,"inputs.json"))){Log.LogError("Verification directory already contains a source capture; choose a new directory.");return false;}
if(System.IO.File.Exists(System.IO.Path.Combine(full,"compile.binlog"))){Log.LogError("Verification directory already contains compiler evidence; choose a new directory.");return false;}
try {
 var lease=new System.IO.FileStream(System.IO.Path.Combine(full,".docforge-run.lock"),System.IO.FileMode.OpenOrCreate,System.IO.FileAccess.ReadWrite,System.IO.FileShare.None);
 if(System.IO.File.Exists(System.IO.Path.Combine(full,"inputs.json")) || System.IO.File.Exists(System.IO.Path.Combine(full,"compile.binlog"))){lease.Dispose();Log.LogError("Verification directory already contains evidence; choose a new directory.");return false;}
 var engine=BuildEngine as Microsoft.Build.Framework.IBuildEngine4;
 if(engine==null){lease.Dispose();Log.LogError("Build engine does not support build-lifetime leases.");return false;}
 string key="DocForgeRunLease:"+full;
 if(engine.GetRegisteredTaskObject(key,Microsoft.Build.Framework.RegisteredTaskObjectLifetime.Build)!=null){lease.Dispose();Log.LogError("Verification directory is already reserved in this build.");return false;}
 engine.RegisterTaskObject(key,lease,Microsoft.Build.Framework.RegisteredTaskObjectLifetime.Build,false);
 return true;
} catch(System.IO.IOException error){Log.LogError("Verification directory is unavailable or already leased: "+error.Message);return false;}