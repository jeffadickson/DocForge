namespace DocForge;
public static class NativeSyntax
{
 public static IReadOnlySet<string> Directives { get; } = new HashSet<string>(["include","literalinclude","note","warning","tip","caution","attention","danger","error","hint","important","admonition","image","figure","math","toctree","glossary","index","only","code","code-block","sourcecode","tab-set","tab-item","mermaid","graphviz","code-annotations","rubric","compound","container","versionadded","versionchanged","deprecated","confval","tabs","tab"], StringComparer.Ordinal);
 public static bool Directive(string name) => Directives.Contains(name) || name.Split(':',2) is [var domain,var kind] && domain is "py" or "cpp" or "c" or "js" && kind is "function" or "class" or "struct" or "method" or "module" or "attribute" or "type";
 public static bool Role(string name) => name is "ref" or "doc" or "term" or "numref" or "confval" or "emphasis" or "strong" or "title-reference" or "literal" or "code" or "abbr" || RstDomains.Roles.ContainsKey(name);
}
