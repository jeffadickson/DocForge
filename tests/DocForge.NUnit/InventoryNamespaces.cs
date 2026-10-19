using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class InventoryNamespaces
{
 [Test]public async Task RootInventoryExcludesOtherProjects(){var p=new TestProject();var b=p.Load();var d=new DiagnosticBag();var one=MarkdownFrontend.Parse("index.md","/index.md","# Local {#home}",d);one.Route="index.html";var two=MarkdownFrontend.Parse("other/index.md","/other/index.md","# Remote {#home}",d);two.Route="other/index.html";two.Scope=new("other","1","fr","/other","other");var symbols=new SymbolIndex(b.Config,d);symbols.Register(one);symbols.Register(two);string output=Path.Combine(p.Root,"inventory");Directory.CreateDirectory(Path.Combine(output,"_docforge"));await NativeInventory.WriteAsync(symbols,b,output,CancellationToken.None);var root=SphinxInventory.Read(File.ReadAllBytes(Path.Combine(output,"objects.inv")));Assert.That(root.Objects.All(x=>!x.Uri.Contains("other/",StringComparison.Ordinal)),Is.True);var remote=SphinxInventory.Read(File.ReadAllBytes(Path.Combine(output,NativeInventory.ScopeRoute("other","1","fr"))));Assert.That(remote.Project,Is.EqualTo("other"));}

}
