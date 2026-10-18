using System.Text.RegularExpressions;
namespace DocForge;
public static class PythonConfigurationScan
{
 public static IReadOnlyList<AssessmentFinding> Scan(string text, string path)
 {
  var findings = new List<AssessmentFinding>();
  var extensions = Regex.Match(text, @"(?ms)^extensions\s*=\s*\[(.*?)\]([^\n]*)");
  if (extensions.Success)
  {
   string body = extensions.Groups[1].Value;
   var literals = Regex.Matches(body, "['\"]([^'\"]+)['\"]").Select(m => m.Groups[1].Value).ToArray();
   string remainder = Regex.Replace(Regex.Replace(body, "['\"][^'\"]+['\"]", ""), @"(?m)#[^\n]*", "");
   bool dynamic = remainder.Any(c => !char.IsWhiteSpace(c) && c != ',') || extensions.Groups[2].Value.TrimStart().Length > 0 && !extensions.Groups[2].Value.TrimStart().StartsWith('#');
   foreach (string name in literals) findings.Add(new("unknown","extension",name,"Configured Python extension was not imported; native parity is not implied.",path));
   if (dynamic) findings.Add(new("unknown","configuration","extensions","Extension configuration contains computed values.",path));
  }
  else if (Regex.IsMatch(text, @"(?m)^\s*extensions\s*=")) findings.Add(new("unknown","configuration","extensions","Extension list is not a supported static literal.",path));
  if (Regex.IsMatch(text, @"(?m)^\s*extensions\s*(\+=|\.append|\.extend)")) findings.Add(new("unknown","configuration","extensions-update","Runtime extension updates cannot be resolved by this static scan.",path));
  var theme = Regex.Match(text, "html_theme\\s*=\\s*['\"]([^'\"]+)['\"]");
  if (theme.Success) findings.Add(new("unsupported","theme",theme.Groups[1].Value,"Sphinx themes are not native DocForge theme packages; bridge mode preserves Sphinx behavior.",path));
  return findings;
 }
}
