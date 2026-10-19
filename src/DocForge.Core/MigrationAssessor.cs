using System.Text.RegularExpressions;
namespace DocForge;
public sealed record AssessmentFinding(string Classification, string Kind, string Name, string Message, string Path, int? Line = null);
public sealed record MigrationAssessment(int SchemaVersion, IReadOnlyList<string> InspectedFiles, IReadOnlyList<AssessmentFinding> Findings, bool RuntimeCodeExecuted = false, bool GuaranteesBuild = false);
public static class MigrationAssessor
{
 public static MigrationAssessment Assess(string directory)
 {
  string root = PathRules.Canonical(directory); var inspected = new List<string>(); var findings = new List<AssessmentFinding>(); var files = new List<string>();
  try { files.AddRange(PathRules.SourceFiles(root)); }
  catch (DocForgeException error) { findings.Add(new("unknown", "filesystem", "scope", error.Message, "<project>")); }
  foreach (string file in files.Order(StringComparer.Ordinal))
  {
   string relative = PathRules.Portable(Path.GetRelativePath(root, file));
   if (Path.GetExtension(file).ToLowerInvariant() is not (".rst" or ".md" or ".py")) continue;
   if (new FileInfo(file).Length > 4 * 1024 * 1024) { findings.Add(new("unknown","file","size","File exceeds static assessment budget.",relative)); continue; }
   string text;
   try{text=File.ReadAllText(file,new System.Text.UTF8Encoding(false,true));}
   catch(System.Text.DecoderFallbackException){findings.Add(new("unknown","file","encoding","Invalid UTF-8; source constructs were not inspected.",relative));continue;}
   inspected.Add(relative);
   if (Path.GetExtension(file).Equals(".py", StringComparison.OrdinalIgnoreCase)) { findings.Add(new("unknown","executable","python","Python source was read as text and not imported.",relative));
    if (Path.GetFileName(file) == "conf.py") findings.AddRange(PythonConfigurationScan.Scan(text, relative)); continue; }
   var source = SourceText.From(relative, file, text);
   char fenceMarker='\0';int fenceLength=0;
   for (int i = 0; i < source.Lines.Count; i++)
   {
    string line = source.Lines[i].Text;
    string trimmed=line.TrimStart();int run=trimmed.Length==0?0:trimmed.TakeWhile(c=>c==trimmed[0]).Count();
    if(run>=3 && trimmed[0] is '`' or '~'){
     if(fenceLength==0){fenceMarker=trimmed[0];fenceLength=run;if(trimmed[run..].StartsWith('{'))findings.Add(new("unknown","syntax","myst","MyST directive behavior depends on an external parser/extension.",relative,i+1));}
     else if(trimmed[0]==fenceMarker && run>=fenceLength)fenceLength=0;
     continue;
    }
    if(fenceLength>0)continue;
    if (RstDirectiveEngine.Read(source, i, out var directive))
    {
     string classification = NativeSyntax.Directive(directive.Name) ? "supported" : "unknown";
     findings.Add(new(classification,"directive",directive.Name,classification == "supported" ? "Native directive subset exists; options and project behavior still require a build." : "Unknown or extension-dependent directive.",relative,i+1));
     if (directive.Name is "automodule" or "autoclass" or "autofunction" or "autosummary") findings.Add(new("unknown","generated-content",directive.Name,"Runtime-generated API content cannot be established by static assessment.",relative,i+1));
     if (directive.Name is "include" or "literalinclude") {
      string target = Path.GetFullPath(directive.Argument, Path.GetDirectoryName(file)!);
      if (!PathRules.Contains(root, target) || !File.Exists(target)) findings.Add(new("unknown","include",directive.Argument,"Include target is missing or outside inspected file coverage.",relative,i+1));
     }
     if (directive.Name is "code" or "code-block" or "sourcecode" or "literalinclude") { i = directive.Next - 1; continue; }
    }
    foreach (Match role in Regex.Matches(line, @":([\w:+-]+):\x60"))
     findings.Add(new(NativeSyntax.Role(role.Groups[1].Value) ? "supported" : "unknown", "role", role.Groups[1].Value, "Static role inventory; no extension was executed.",relative,i+1));
    if (Regex.IsMatch(line.Trim(), @"^\+[-=+]+\+$")) findings.Add(new("unsupported","table","grid","Grid tables are not in the current native subset.",relative,i+1));
    if (Regex.IsMatch(line.Trim(), "^" + new string((char)96,3) + @"\{")) findings.Add(new("unknown","syntax","myst","MyST directive behavior depends on an external parser/extension.",relative,i+1));
   }
  }
  return new(1, inspected, findings);
 }
}
