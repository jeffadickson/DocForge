namespace DocForge.Tests;
public static class RstCases
{
 public static void Register()
 {
  Suite.AddAsync("reST nested includes preserve missing target provenance",["DOC-079","DOC-080"],async()=>{
   var p = new TestProject(); p.Write("docs/index.rst",".. _home:\n\nHome\n====\n\n.. include:: parts/one.rst"); p.Write("docs/parts/one.rst",".. include:: two.rst"); p.Write("docs/parts/two.rst",":ref:`missing`");
   p.Configure(c=>{c["entry"]="index.rst";c.Remove("navigation");}); File.Delete(Path.Combine(p.Root,"docs/index.md"));
   var result=await p.Build(); Expect.True(!result.Success); Expect.True(result.Diagnostics.Any(d=>d.Code=="DOC_REF_MISSING" && d.Source?.Path=="parts/two.rst"));
  });
  Suite.AddAsync("excluded conditional labels never satisfy visible references",["DOC-081","DOC-053"],async()=>{
   var p = new TestProject(); p.Write("docs/index.rst",".. _home:\n\nHome\n====\n\n.. only:: hidden_tag\n\n   .. _invisible:\n\n   Secret\n   ------\n\n:ref:`invisible`");
   p.Configure(c=>{c["entry"]="index.rst";c.Remove("navigation");}); File.Delete(Path.Combine(p.Root,"docs/index.md"));
   var result=await p.Build(); Expect.True(!result.Success); Expect.True(result.Diagnostics.Any(d=>d.Code=="DOC_REF_MISSING"));
  });
  Suite.AddAsync("literal code does not expand an include directive",["DOC-013","DOC-050"],async()=>{
   var p=new TestProject(); p.Write("docs/index.rst",".. _home:\n\nHome\n====\n\n.. code-block:: rst\n\n   .. include:: absent.rst");
   p.Configure(c=>{c["entry"]="index.rst";c.Remove("navigation");}); File.Delete(Path.Combine(p.Root,"docs/index.md")); Expect.True((await p.Build()).Success);
  });
 }
}
