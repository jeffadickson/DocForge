using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
namespace DocForge.Build;
public static class Documentation
{
 static IEnumerable<Block> Blocks(ContainerBlock parent){foreach(var block in parent){yield return block;if(block is ContainerBlock nested)foreach(var child in Blocks(nested))yield return child;}}
 static IEnumerable<Inline> Inlines(ContainerInline? parent){if(parent is null)yield break;for(var child=parent.FirstChild;child is not null;child=child.NextSibling){yield return child;if(child is ContainerInline nested)foreach(var item in Inlines(nested))yield return item;}}
 public static void Check(string root){
  root=Path.GetFullPath(root);var failures=new List<string>();int count=0;
  foreach(string path in Data.Files(Path.Combine(root,"docs")).Append(Path.Combine(root,"README.md")).Where(p=>p.EndsWith(".md",StringComparison.OrdinalIgnoreCase))){
   string text=File.ReadAllText(path);var ast=Markdown.Parse(text);
   foreach(var link in Blocks(ast).OfType<LeafBlock>().SelectMany(b=>Inlines(b.Inline)).OfType<LinkInline>()){
    int line=1+text.Take(Math.Clamp(link.Span.Start,0,text.Length)).Count(c=>c=='\n');string location=Data.Relative(root,path)+":"+line;string url=link.Url??"";if(url.StartsWith('#')||url.StartsWith("//",StringComparison.Ordinal))continue;
    if(Uri.TryCreate(url,UriKind.Absolute,out var uri)){if(uri.IsFile)failures.Add(location+": absolute file target: "+url);continue;}
    string relative=Uri.UnescapeDataString(url.Split('#','?')[0]);if(relative.Length==0)continue;count++;
    string target=Path.GetFullPath(relative,Path.GetDirectoryName(path)!);string fromRoot=Data.Relative(root,target);if(fromRoot==".."||fromRoot.StartsWith("../",StringComparison.Ordinal)){failures.Add(location+": outside repository: "+url);continue;}string component=root;bool linked=false;foreach(string segment in fromRoot.Split('/',StringSplitOptions.RemoveEmptyEntries)){component=Path.Combine(component,segment);if(Path.Exists(component)&&(File.GetAttributes(component)&FileAttributes.ReparsePoint)!=0){linked=true;break;}}if(linked){failures.Add(location+": linked local target: "+url);continue;}if(!File.Exists(target)&&!Directory.Exists(target))failures.Add(location+": "+url);
   }
  }
  Data.Require(failures.Count==0,"Broken local documentation links:\n"+string.Join('\n',failures.Order(StringComparer.Ordinal)));Console.WriteLine($"{count} local documentation links checked (no network or interpreter).");
 }
}