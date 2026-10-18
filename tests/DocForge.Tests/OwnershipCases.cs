namespace DocForge.Tests;
public static class OwnershipCases
{
 public static void Register()
 {
  Suite.AddAsync("fake ownership marker never authorizes site replacement",["DOC-124","DOC-125"],async()=>{
   var p=new TestProject();Directory.CreateDirectory(p.Output);p.Write("_site/sentinel.txt","keep");p.Write("_site/"+OutputTransaction.Marker,"{\"schemaVersion\":1,\"engine\":\"Other\"}");await Expect.ErrorAsync("DOC_OUTPUT_UNMANAGED",()=>p.Build());Expect.Equal("keep",p.ReadOutput("sentinel.txt"));
  });
  Suite.Add("changed staging marker rejects publication",["DOC-027","DOC-125"],()=>{
   var p=new TestProject();var transaction=new OutputTransaction(p.Output);
   string marker=Path.Combine(transaction.StageRoot,OutputTransaction.Marker);File.WriteAllText(marker,"{}");Expect.Error("DOC_STAGE_OWNERSHIP",()=>transaction.Publish(CancellationToken.None));File.WriteAllText(marker,"{\"schemaVersion\":1,\"engine\":\"DocForge\"}");transaction.Dispose();Expect.True(!Directory.Exists(transaction.StageRoot));
  });
 }
}
