using System.Text.RegularExpressions;
namespace DocForge.Build;
public static class Documentation
{
 public static void Check(string root)
 {
  var failures=new List<string>();int count=0;
  foreach(string path in Data.Files(Path.Combine(root,"docs")).Append(Path.Combine(root,"README.md")).Where(p=>p.EndsWith(".md",StringComparison.OrdinalIgnoreCase))){
   string text=Regex.Replace(File.ReadAllText(path),@"(?ms)^~~~[^\n]*\n.*?^~~~[^\n]*$","");
   foreach(Match m in Regex.Matches(text,@"(?<!!)\[[^\]\r\n]+\]\((?<url>[^\s)]+)\)")){
    string url=m.Groups["url"].Value.Trim('<','>');if(url.StartsWith('#')||url.StartsWith("//",StringComparison.Ordinal)||Uri.TryCreate(url,UriKind.Absolute,out _))continue;
    string relative=Uri.UnescapeDataString(url.Split('#','?')[0]);if(relative.Length==0)continue;count++;
    string target=Path.GetFullPath(relative,Path.GetDirectoryName(path)!);if(!File.Exists(target)&&!Directory.Exists(target))failures.Add(Data.Relative(root,path)+": "+url);
   }
  }
  Data.Require(failures.Count==0,"Broken local documentation links:\n"+string.Join('\n',failures));Console.WriteLine($"{count} local documentation links checked (no network or interpreter).");
 }
}
