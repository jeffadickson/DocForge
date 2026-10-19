using DocForge.Tests;
namespace DocForge.NUnitTests;
public static class EvoApiFixture
{
 public static (IReadOnlyList<ApiMember> Members,DiagnosticBag Diagnostics) Extract(string code,Func<ApiOptions,ApiOptions>? change=null)
 {
  var project=new TestProject();project.Write("api.cs",code);
  var options=new ApiOptions(["api.cs"],[typeof(object).Assembly.Location]);if(change is not null)options=change(options);
  project.Configure(c=>c["api"]=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(options,ConfigurationJson.Options)));
  var build=project.Load();var diagnostics=new DiagnosticBag();return (ApiExtractor.Extract(build,InputSnapshot.Capture(build),diagnostics,CancellationToken.None),diagnostics);
 }
}
