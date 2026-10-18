namespace DocForge.Tests;
public static class FinalCases
{
 public static void Register()
 {
  Suite.AddAsync("advanced authored example builds with print EPUB and no executable integration",["DOC-023","DOC-024"],async()=>{
   var p=new TestProject();string source=Path.Combine(Suite.Root,"examples/advanced");
   foreach(string file in Directory.EnumerateFiles(source,"*",SearchOption.AllDirectories))p.Write(PathRules.Portable(Path.GetRelativePath(source,file)),File.ReadAllText(file));
   File.Delete(Path.Combine(p.Root,"docs/index.md"));var result=await p.Build();Expect.True(result.Success,string.Join("\n",result.Diagnostics));Expect.True(File.Exists(Path.Combine(p.Output,"_docforge/book/manual.epub")));Expect.Contains("Build flow",p.ReadOutput("index.html"));
  });
  Suite.AddAsync("build receipt records pinned semantic generation without machine paths",["DOC-109","DOC-010"],async()=>{
   var p=new TestProject();Expect.True((await p.Build()).Success);string receipt=p.ReadOutput("_docforge/receipt.json");Expect.Contains("inputDigest",receipt);Expect.Contains("Markdig",receipt);Expect.True(!receipt.Contains(Suite.Root,StringComparison.OrdinalIgnoreCase));
  });
 }
}
