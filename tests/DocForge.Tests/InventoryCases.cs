namespace DocForge.Tests;
public static class InventoryCases
{
 public static void Register()
 {
  Suite.Add("inventory v2 roundtrip keeps colons and Unicode",["DOC-009","DOC-028"],()=>{
   var data = new InventoryData("sample","1",[new("M:Api.Run(System.Int32)","dotnet","member","api.html#run","Run Ω")]);
   var decoded = SphinxInventory.Read(SphinxInventory.Write(data)); Expect.Equal(data.Project,decoded.Project); Expect.Equal(data.Objects[0],decoded.Objects[0]);
  });
  Suite.Add("inventory expanded limit rejects compressed expansion",["DOC-009","DOC-076"],()=>{
   byte[] bytes = SphinxInventory.Write(new("p","v",[new("a","std","label","index.html",new string('x',10000))]));
   Expect.Error("DOC_INVENTORY_FORMAT",()=>SphinxInventory.Read(bytes,32));
  });
  Suite.AddAsync("offline pinned inventory resolves and detects tampering",["DOC-073","DOC-075"],async()=>{
   var p = new TestProject(); byte[] bytes = SphinxInventory.Write(new("other","1",[new("label","std","label","guide.html#label","Guide")]));
   File.WriteAllBytes(Path.Combine(p.Root,"objects.inv"),bytes);
   p.Configure(c=>c["inventories"]=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new[]{new InventoryInput("remote","objects.inv",RenderCache.Hash(bytes),"https://example.test/manual/","other","1","en")},ConfigurationJson.Options)));
   p.Write("docs/index.md","# Home {#home}\n\n[remote](xref:std:label:@remote/label)");
   Expect.True((await p.Build()).Success); Expect.Contains("https://example.test/manual/guide.html#label",p.ReadOutput("index.html"));
   File.AppendAllText(Path.Combine(p.Root,"objects.inv"),"changed"); await Expect.ErrorAsync("DOC_INPUT_HASH",()=>p.Build());
  });
 }
}
