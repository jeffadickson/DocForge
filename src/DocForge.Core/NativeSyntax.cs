namespace DocForge;
public static class NativeSyntax
{
 public static IReadOnlySet<string> Directives { get; } = new HashSet<string>(["include","literalinclude","note","warning","tip","caution","attention","danger","error","hint","important","admonition","image","figure","math","toctree","glossary","index","only","code","code-block","sourcecode","tab-set","tab-item","mermaid","graphviz","code-annotations"], StringComparer.Ordinal);
 public static bool Directive(string name) => Directives.Contains(name) || name.Split(':',2) is [var domain,var kind] && domain is "py" or "cpp" or "c" or "js" && kind is "function" or "class" or "struct" or "method" or "module" or "attribute" or "type";
 public static bool Role(string name) => name is "ref" or "doc" or "term" or "numref" || RstDomains.Roles.ContainsKey(name);
}
