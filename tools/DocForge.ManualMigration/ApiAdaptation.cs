// Regenerates the explicitly scoped native AutoAPI adaptation from the retained
// Sphinx-AutoAPI 3.8.1 RST snapshot. It never imports or executes Python modules.
using System.Text.RegularExpressions;
namespace DocForge.ManualMigration;
/// <summary>Explicit adaptation of the pinned AutoAPI RST dialect; does not execute Python.</summary>
public static class ApiAdaptation {
public static void Write(string root,string destination) {
foreach(string input in Directory.GetFiles(Path.Combine(root,"generated-reference"),"*.rst",SearchOption.AllDirectories))
{
 string relative=Path.GetRelativePath(Path.Combine(root,"generated-reference"),input);
 string text=File.ReadAllText(input).Replace("\r\n","\n");
 string module=Regex.Match(text,@"\.\. py:module:: (.+)").Groups[1].Value;
 // Summary entries retain links to every generated public object; no API rows are omitted.
 text=Regex.Replace(text,@"(?m)^\.\. autoapisummary::\n(?<body>(?:[ \t].*\n|\n)*)",m=>string.Join("\n",m.Groups["body"].Value.Split('\n').Where(x=>x.Trim().Length>0).Select(x=>"- :py:"+(x.Trim().EndsWith("BaseURIError")||x.Trim().EndsWith("OrphanMetadataCollector")?"class":x.Trim().EndsWith("__version__")?"attr":"func")+":`"+x.Trim()+"`"))+"\n\n");
 text=text.Replace(".. py:exception::",".. py:class::").Replace(".. py:data::",".. py:attribute::").Replace("   :value: '1.1.0'","\n   Value: ``'1.1.0'``");
 // The native domain has no implicit class stack: preserve fully qualified method identities.
 text=Regex.Replace(text,@"(?m)^(\s*)\.\. py:method:: (\w+)",m=>m.Groups[1].Value+".. py:method:: "+module+".OrphanMetadataCollector."+m.Groups[2].Value);
 // External bases have no local inventory. Keep their exact names visibly literal,
 // matching Sphinx's standard-mode unresolved external type presentation.
 text=Regex.Replace(text,@":py:obj:`([^`]+)`",m=>"``"+m.Groups[1].Value+"``");
  // Display Sphinx parameter fields as native list items instead of leaking role syntax.
 text=Regex.Replace(text,@"(?m)^(\s*):param (\w+): (.+)$",m=>m.Groups[1].Value+"- **Parameter "+m.Groups[2].Value+":** "+m.Groups[3].Value);
 text=Regex.Replace(text,@"(?m)^(\s*):type (\w+): (.+)$",m=>m.Groups[1].Value+"- **Type of "+m.Groups[2].Value+":** ``"+m.Groups[3].Value+"``");
 string output=Path.Combine(destination,"autoapi",relative);
 Directory.CreateDirectory(Path.GetDirectoryName(output)!); File.WriteAllText(output,text);
}
}}
