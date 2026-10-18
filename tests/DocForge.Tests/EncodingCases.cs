namespace DocForge.Tests;
public static class EncodingCases
{
 public static void Register()
 {
  Suite.Add("configuration rejects invalid UTF8",["DOC-033","DOC-069"],()=>{
   var p=new TestProject();File.WriteAllBytes(p.ConfigPath,[123,34,255,34,58,49,125]);Expect.Error("DOC_CONFIG_ENCODING",()=>p.Load());
  });
  Suite.AddAsync("source rejects invalid UTF8 before publication",["DOC-069","DOC-111"],async()=>{
   var p=new TestProject();Expect.True((await p.Build()).Success);string before=p.OutputHashes();File.WriteAllBytes(Path.Combine(p.Root,"docs/index.md"),[35,32,255]);await Expect.ErrorAsync("DOC_INPUT_ENCODING",()=>p.Build());Expect.Equal(before,p.OutputHashes());
  });
 }
}
