namespace DocForge.Tests;
public static class ProcessCases
{
 public static void Register()
 {
  Suite.Add("stream redaction masks secrets across all split boundaries",["DOC-016","DOC-093"],()=>{
   string value="before secret-value after"; for(int split=0;split<=value.Length;split++){ var filter=new StreamingRedactor(["secret-value"]); string output=filter.Transform(value[..split])+filter.Transform(value[split..],true); Expect.Equal("before [REDACTED] after",output); Expect.True(filter.Redacted); }
  });
  Suite.AddAsync("subprocess cancellation and output limits are bounded",["DOC-091","DOC-092"],async()=>{
   string fixture=typeof(Suite).Assembly.Location;
   var result=await ExternalProcess.RunAsync(new(ProcessRunner.Host,[fixture,"--process-fixture","flood"],Suite.Artifacts,TimeSpan.FromSeconds(30),CaptureCharacters:64),CancellationToken.None);
   Expect.Equal(0,result.ExitCode!.Value); Expect.True(result.Truncated); Expect.True(result.Output.Length<=64); Expect.Contains("err",result.Error);
   var timeout=await ExternalProcess.RunAsync(new(ProcessRunner.Host,[fixture,"--process-fixture","sleep"],Suite.Artifacts,TimeSpan.FromSeconds(2)),CancellationToken.None);
   Expect.True(timeout.TimedOut);
  });
 }
}
