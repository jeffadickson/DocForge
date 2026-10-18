namespace DocForge.Tests;
public static class AssessmentCases
{
 public static void Register()
 {
  Suite.Add("static assessment never executes executable configuration",["DOC-094","DOC-095"],()=>{
   var p=new TestProject(); p.Write("docs/conf.py","from pathlib import Path\nPath('side-effect').write_text('bad')\nextensions=get_extensions()\n"); var assessment=MigrationAssessor.Assess(Path.Combine(p.Root,"docs")); string json=System.Text.Json.JsonSerializer.Serialize(assessment,ConfigurationJson.Options);
   Expect.True(!File.Exists(Path.Combine(p.Root,"docs/side-effect"))); Expect.True(!File.Exists(Path.Combine(p.Root,"side-effect"))); Expect.Contains("unknown",json.ToLowerInvariant());
  });
  Suite.Add("bridge output cannot satisfy native expected manifest",["DOC-078","DOC-097"],()=>{
   var expected=new ExpectedManual {SchemaVersion=1,Builder="native"}; var actual=new PublishedSemantics("sphinx","",[],[],[],[],[],[]); Expect.True(!BuildSemantics.Compare(expected,actual).Passed);
  });
 }
}
