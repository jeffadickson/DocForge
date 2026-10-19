using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class PythonLockSchemaPolicy
{
 [TestCase("{}")][TestCase("{\"schemaVersion\":1,\"pythonVersion\":\"3.12\",\"implementation\":\"cpython\",\"distributions\":null}")]
 public void InvalidLocksFailBeforeProbe(string content){var p=new TestProject();p.Write("python.lock.json",content);var b=p.Load();b=b with{Document=b.Document with{Config=b.Config with{Mode="sphinx",Python=new(){Enabled=true,Executable="missing.exe",EnvironmentLock="python.lock.json",TimeoutSeconds=1}}}};Assert.ThrowsAsync<DocForgeException>(async()=>{try{await PythonEnvironment.VerifyAsync(b,TimeSpan.FromSeconds(1),CancellationToken.None);}catch(DocForgeException e){Assert.That(e.Diagnostic.Code,Is.EqualTo("DOC_PYTHON_LOCK"));throw;}});}

}
