using System.Net;
using System.Text;
using System.Text.RegularExpressions;
namespace DocForge;

public static class SyntaxHighlighter
{
 private static readonly Regex CodeBlockRegex = new(@"<pre><code class=""language-(?<lang>[a-zA-Z0-9_+#-]+)"">(?<code>[\s\S]*?)</code></pre>", RegexOptions.Compiled);
 private static readonly Regex DisplayMathRegex = new(@"<p>\s*\$\$(?<tex>[\s\S]+?)\$\$\s*</p>", RegexOptions.Compiled);

 private static readonly Dictionary<string, HashSet<string>> Keywords = new(StringComparer.OrdinalIgnoreCase)
 {
  ["csharp"] = ["abstract","as","async","await","base","bool","break","byte","case","catch","char","checked","class","const","continue","decimal","default","delegate","do","double","else","enum","event","explicit","extern","false","finally","fixed","float","for","foreach","goto","if","implicit","in","init","int","interface","internal","is","lock","long","namespace","new","null","object","operator","out","override","params","partial","private","protected","public","readonly","record","ref","required","return","sbyte","sealed","short","sizeof","stackalloc","static","string","struct","switch","this","throw","true","try","typeof","uint","ulong","unchecked","unsafe","ushort","using","var","virtual","void","volatile","when","where","while","yield"],
  ["rust"] = ["as","async","await","break","const","continue","crate","dyn","else","enum","extern","false","fn","for","if","impl","in","let","loop","match","mod","move","mut","pub","ref","return","self","Self","static","struct","super","trait","true","type","unsafe","use","where","while"],
  ["cpp"] = ["alignas","alignof","auto","bool","break","case","catch","char","class","concept","const","consteval","constexpr","constinit","continue","co_await","co_return","co_yield","decltype","default","delete","do","double","else","enum","explicit","export","extern","false","float","for","friend","goto","if","inline","int","long","mutable","namespace","new","noexcept","nullptr","operator","private","protected","public","register","requires","return","short","signed","sizeof","static","static_assert","static_cast","struct","switch","template","this","throw","true","try","typedef","typename","union","unsigned","using","virtual","void","volatile","while"],
  ["python"] = ["and","as","assert","async","await","break","class","continue","def","del","elif","else","except","False","finally","for","from","global","if","import","in","is","lambda","None","nonlocal","not","or","pass","raise","return","True","try","while","with","yield"],
  ["systemverilog"] = ["always","always_comb","always_ff","always_latch","assert","assign","assume","begin","bit","case","cover","default","disable","else","end","endcase","endfunction","endmodule","endpackage","endproperty","endtask","enum","for","function","generate","if","iff","import","input","int","interface","localparam","logic","module","negedge","output","package","parameter","posedge","property","reg","return","struct","task","typedef","wire"],
  ["bash"] = ["case","do","done","elif","else","esac","export","fi","for","function","if","in","local","return","set","then","until","while"],
  ["powershell"] = ["begin","break","catch","class","continue","else","elseif","end","exit","filter","finally","for","foreach","function","if","in","param","process","return","switch","throw","trap","try","until","while"]
 };

 private static readonly Dictionary<string, string> LatexSymbols = new(StringComparer.Ordinal)
 {
  ["alpha"] = "α", ["beta"] = "β", ["gamma"] = "γ", ["delta"] = "δ", ["epsilon"] = "ε", ["zeta"] = "ζ",
  ["eta"] = "η", ["theta"] = "θ", ["iota"] = "ι", ["kappa"] = "κ", ["lambda"] = "λ", ["mu"] = "μ",
  ["nu"] = "ν", ["xi"] = "ξ", ["pi"] = "π", ["rho"] = "ρ", ["sigma"] = "σ", ["tau"] = "τ",
  ["phi"] = "φ", ["chi"] = "χ", ["psi"] = "ψ", ["omega"] = "ω", ["Gamma"] = "Γ", ["Delta"] = "Δ",
  ["Theta"] = "Θ", ["Lambda"] = "Λ", ["Pi"] = "Π", ["Sigma"] = "Σ", ["Phi"] = "Φ", ["Omega"] = "Ω",
  ["sum"] = "∑", ["prod"] = "∏", ["int"] = "∫", ["infty"] = "∞", ["pm"] = "±", ["times"] = "×",
  ["cdot"] = "·", ["div"] = "÷", ["le"] = "≤", ["leq"] = "≤", ["ge"] = "≥", ["geq"] = "≥",
  ["ne"] = "≠", ["neq"] = "≠", ["approx"] = "≈", ["equiv"] = "≡", ["to"] = "→", ["rightarrow"] = "→",
  ["Rightarrow"] = "⇒", ["leftarrow"] = "←", ["leftrightarrow"] = "↔", ["in"] = "∈", ["notin"] = "∉",
  ["subset"] = "⊂", ["subseteq"] = "⊆", ["cup"] = "∪", ["cap"] = "∩", ["forall"] = "∀", ["exists"] = "∃",
  ["land"] = "∧", ["lor"] = "∨", ["neg"] = "¬", ["partial"] = "∂", ["nabla"] = "∇"
 };

 /// <summary>Applies zero-JS build-time syntax highlighting, Mermaid diagram containers, and native HTML5 MathML rendering to HTML content.</summary>
 /// <satisfies id="DF-UI-001@v1" />
 public static string EnhanceHtml(string html)
 {
  string withCode = CodeBlockRegex.Replace(html, m =>
  {
   string rawLang = m.Groups["lang"].Value;
   string lang = CanonicalLang(rawLang);
   string decoded = WebUtility.HtmlDecode(m.Groups["code"].Value);
   if (lang == "mermaid")
   {
    return $"<figure class=\"docforge-diagram\" data-diagram=\"mermaid\"><figcaption>Mermaid Diagram</figcaption><pre class=\"mermaid\"><code class=\"language-mermaid\">{HtmlRenderer.Escape(decoded)}</code></pre></figure>";
   }
   if (lang == "math")
   {
    return $"<div class=\"docforge-math\" data-latex=\"{HtmlRenderer.Escape(decoded.Trim())}\">{RenderMathMl(decoded.Trim(), displayBlock: true)}</div>";
   }
   string highlighted = Highlight(decoded, lang);
   return $"<div class=\"docforge-code\" data-lang=\"{HtmlRenderer.Escape(lang)}\"><div class=\"docforge-code-bar\"><span class=\"docforge-lang\">{HtmlRenderer.Escape(rawLang)}</span><button type=\"button\" class=\"docforge-copy\" aria-label=\"Copy code\">Copy</button></div><pre><code class=\"language-{HtmlRenderer.Escape(rawLang)}\">{highlighted}</code></pre></div>";
  });

  return DisplayMathRegex.Replace(withCode, m =>
  {
   string tex = WebUtility.HtmlDecode(m.Groups["tex"].Value).Trim();
   return $"<div class=\"docforge-math\" data-latex=\"{HtmlRenderer.Escape(tex)}\">{RenderMathMl(tex, displayBlock: true)}</div>";
  });
 }

 public static string Highlight(string code, string language)
 {
  string lang = CanonicalLang(language);
  if (lang is "json") return HighlightJson(code);
  if (lang is "toml" or "yaml") return HighlightConfig(code);
  if (lang is "xml" or "html") return HighlightXml(code);

  Keywords.TryGetValue(lang, out var kwSet);
  bool hashComments = lang is "python" or "bash" or "powershell" or "toml" or "yaml";
  bool slashComments = lang is "csharp" or "rust" or "cpp" or "systemverilog";

  var sb = new StringBuilder(code.Length + 64);
  int i = 0;
  int n = code.Length;
  while (i < n)
  {
   char c = code[i];
   if (slashComments && c == '/' && i + 1 < n && code[i + 1] == '/')
   {
    int start = i;
    while (i < n && code[i] != '\n') i++;
    AppendSpan(sb, "tok-cmt", code[start..i]);
    continue;
   }
   if (slashComments && c == '/' && i + 1 < n && code[i + 1] == '*')
   {
    int start = i; i += 2;
    while (i + 1 < n && !(code[i] == '*' && code[i + 1] == '/')) i++;
    i = Math.Min(n, i + 2);
    AppendSpan(sb, "tok-cmt", code[start..i]);
    continue;
   }
   if (hashComments && c == '#')
   {
    int start = i;
    while (i < n && code[i] != '\n') i++;
    AppendSpan(sb, "tok-cmt", code[start..i]);
    continue;
   }
   if (c is '"' or '\'')
   {
    if (lang == "rust" && c == '\'' && i + 1 < n && char.IsLetter(code[i + 1]) && (i + 2 >= n || code[i + 2] != '\''))
    {
     int start = i++;
     while (i < n && (char.IsLetterOrDigit(code[i]) || code[i] == '_')) i++;
     AppendSpan(sb, "tok-attr", code[start..i]);
     continue;
    }
    char quote = c;
    int s = i++;
    while (i < n && code[i] != quote)
    {
     if (code[i] == '\\' && i + 1 < n) i += 2;
     else i++;
    }
    if (i < n) i++;
    AppendSpan(sb, "tok-str", code[s..i]);
    continue;
   }
   if (char.IsDigit(c))
   {
    int start = i;
    while (i < n && (char.IsLetterOrDigit(code[i]) || code[i] is '.' or '_')) i++;
    AppendSpan(sb, "tok-num", code[start..i]);
    continue;
   }
   if (char.IsLetter(c) || c == '_')
   {
    int start = i;
    while (i < n && (char.IsLetterOrDigit(code[i]) || code[i] == '_')) i++;
    string ident = code[start..i];
    if (kwSet is not null && kwSet.Contains(ident))
     AppendSpan(sb, "tok-kw", ident);
    else if (ident.Length > 1 && char.IsUpper(ident[0]) && ident.Any(char.IsLower))
     AppendSpan(sb, "tok-ty", ident);
    else if (i < n && code[i] == '(')
     AppendSpan(sb, "tok-fn", ident);
    else
     sb.Append(HtmlRenderer.Escape(ident));
    continue;
   }
   sb.Append(HtmlRenderer.Escape(c.ToString()));
   i++;
  }
  return sb.ToString();
 }

 public static string RenderMathMl(string latex, bool displayBlock = false)
 {
  string inner = ConvertLatexGroup(latex, 0, out _);
  string displayAttr = displayBlock ? " display=\"block\"" : "";
  return $"<math{displayAttr} xmlns=\"http://www.w3.org/1998/Math/MathML\"><mrow>{inner}</mrow></math>";
 }

 private static string ConvertLatexGroup(string tex, int start, out int end)
 {
  var sb = new StringBuilder();
  int i = start;
  int n = tex.Length;
  while (i < n)
  {
   char c = tex[i];
   if (c == '}') { end = i + 1; return sb.ToString(); }
   if (char.IsWhiteSpace(c)) { i++; continue; }
   string atom;
   if (c == '{')
   {
    atom = "<mrow>" + ConvertLatexGroup(tex, i + 1, out i) + "</mrow>";
   }
   else if (c == '\\')
   {
    i++;
    int cmdStart = i;
    while (i < n && char.IsLetter(tex[i])) i++;
    string cmd = tex[cmdStart..i];
    if (cmd == "frac")
    {
     string num = ReadLatexArg(tex, ref i);
     string den = ReadLatexArg(tex, ref i);
     atom = $"<mfrac><mrow>{num}</mrow><mrow>{den}</mrow></mfrac>";
    }
    else if (cmd == "sqrt")
    {
     string rad = ReadLatexArg(tex, ref i);
     atom = $"<msqrt><mrow>{rad}</mrow></msqrt>";
    }
    else if (cmd is "text" or "mathrm")
    {
     string txt = ReadRawArg(tex, ref i);
     atom = $"<mtext>{HtmlRenderer.Escape(txt)}</mtext>";
    }
    else if (LatexSymbols.TryGetValue(cmd, out var sym))
    {
     bool isOp = sym is "∑" or "∏" or "∫" or "±" or "×" or "·" or "÷" or "≤" or "≥" or "≠" or "≈" or "≡" or "→" or "⇒" or "←" or "↔" or "∈" or "∉" or "⊂" or "⊆" or "∪" or "∩" or "∀" or "∃" or "∧" or "∨" or "¬";
     atom = isOp ? $"<mo>{sym}</mo>" : $"<mi>{sym}</mi>";
    }
    else atom = $"<mi>{HtmlRenderer.Escape(cmd.Length == 0 && i < n ? tex[i++].ToString() : cmd)}</mi>";
   }
   else if (char.IsDigit(c))
   {
    int s = i;
    while (i < n && (char.IsDigit(tex[i]) || tex[i] == '.')) i++;
    atom = $"<mn>{HtmlRenderer.Escape(tex[s..i])}</mn>";
   }
   else if (char.IsLetter(c))
   {
    atom = $"<mi>{HtmlRenderer.Escape(c.ToString())}</mi>";
    i++;
   }
   else
   {
    atom = $"<mo>{HtmlRenderer.Escape(c.ToString())}</mo>";
    i++;
   }

   // Attach optional subscript / superscript
   string? sub = null, sup = null;
   while (i < n)
   {
    while (i < n && char.IsWhiteSpace(tex[i])) i++;
    if (i < n && tex[i] == '_' && sub is null) { i++; sub = ReadLatexArg(tex, ref i); }
    else if (i < n && tex[i] == '^' && sup is null) { i++; sup = ReadLatexArg(tex, ref i); }
    else break;
   }
   if (sub is not null && sup is not null) sb.Append($"<msubsup>{atom}<mrow>{sub}</mrow><mrow>{sup}</mrow></msubsup>");
   else if (sub is not null) sb.Append($"<msub>{atom}<mrow>{sub}</mrow></msub>");
   else if (sup is not null) sb.Append($"<msup>{atom}<mrow>{sup}</mrow></msup>");
   else sb.Append(atom);
  }
  end = n;
  return sb.ToString();
 }

 private static string ReadLatexArg(string tex, ref int i)
 {
  while (i < tex.Length && char.IsWhiteSpace(tex[i])) i++;
  if (i >= tex.Length) return "";
  if (tex[i] == '{') return ConvertLatexGroup(tex, i + 1, out i);
  char ch = tex[i++];
  return char.IsDigit(ch) ? $"<mn>{ch}</mn>" : $"<mi>{HtmlRenderer.Escape(ch.ToString())}</mi>";
 }

 private static string ReadRawArg(string tex, ref int i)
 {
  while (i < tex.Length && char.IsWhiteSpace(tex[i])) i++;
  if (i >= tex.Length || tex[i] != '{') return "";
  int start = ++i;
  int depth = 1;
  while (i < tex.Length && depth > 0)
  {
   if (tex[i] == '{') depth++;
   else if (tex[i] == '}') depth--;
   if (depth > 0) i++;
  }
  string res = tex[start..i];
  if (i < tex.Length && tex[i] == '}') i++;
  return res;
 }

 private static string HighlightJson(string code)
 {
  var sb = new StringBuilder(code.Length + 64);
  int i = 0, n = code.Length;
  while (i < n)
  {
   if (code[i] == '"')
   {
    int s = i++;
    while (i < n && code[i] != '"') { if (code[i] == '\\' && i + 1 < n) i += 2; else i++; }
    if (i < n) i++;
    int j = i;
    while (j < n && char.IsWhiteSpace(code[j])) j++;
    AppendSpan(sb, j < n && code[j] == ':' ? "tok-attr" : "tok-str", code[s..i]);
   }
   else if (char.IsDigit(code[i]) || (code[i] == '-' && i + 1 < n && char.IsDigit(code[i + 1])))
   {
    int s = i++;
    while (i < n && (char.IsLetterOrDigit(code[i]) || code[i] is '.' or '+' or '-')) i++;
    AppendSpan(sb, "tok-num", code[s..i]);
   }
   else if (char.IsLetter(code[i]))
   {
    int s = i;
    while (i < n && char.IsLetter(code[i])) i++;
    string w = code[s..i];
    if (w is "true" or "false" or "null") AppendSpan(sb, "tok-kw", w);
    else sb.Append(HtmlRenderer.Escape(w));
   }
   else { sb.Append(HtmlRenderer.Escape(code[i].ToString())); i++; }
  }
  return sb.ToString();
 }

 private static string HighlightConfig(string code)
 {
  var sb = new StringBuilder();
  foreach (string line in code.Split('\n'))
  {
   string trimmed = line.TrimStart();
   if (trimmed.StartsWith('#')) AppendSpan(sb, "tok-cmt", line);
   else if (trimmed.StartsWith('[')) AppendSpan(sb, "tok-ty", line);
   else
   {
    int eq = line.IndexOfAny(['=', ':']);
    if (eq > 0)
    {
     AppendSpan(sb, "tok-attr", line[..(eq + 1)]);
     string rhs = line[(eq + 1)..];
     if (rhs.TrimStart().StartsWith('"') || rhs.TrimStart().StartsWith('\'')) AppendSpan(sb, "tok-str", rhs);
     else sb.Append(HtmlRenderer.Escape(rhs));
    }
    else sb.Append(HtmlRenderer.Escape(line));
   }
   sb.Append('\n');
  }
  return sb.ToString().TrimEnd('\n');
 }

 private static string HighlightXml(string code) =>
  Regex.Replace(HtmlRenderer.Escape(code), @"(&lt;/?[a-zA-Z0-9_:-]+|/?&gt;)", m => $"<span class=\"tok-kw\">{m.Value}</span>");

 private static string CanonicalLang(string raw) => raw.Trim().ToLowerInvariant() switch
 {
  "cs" or "c#" or "csharp" => "csharp",
  "rs" or "rust" => "rust",
  "c" or "h" or "cpp" or "c++" or "cxx" or "hpp" => "cpp",
  "py" or "python" => "python",
  "sv" or "verilog" or "systemverilog" => "systemverilog",
  "sh" or "shell" or "bash" or "zsh" => "bash",
  "ps1" or "pwsh" or "powershell" => "powershell",
  "json" or "jsonc" => "json",
  "toml" => "toml",
  "yml" or "yaml" => "yaml",
  "xml" or "html" or "xhtml" => "xml",
  "mermaid" => "mermaid",
  "math" or "latex" or "tex" => "math",
  _ => raw.Trim().ToLowerInvariant()
 };

 private static void AppendSpan(StringBuilder sb, string cls, string text) =>
  sb.Append("<span class=\"").Append(cls).Append("\">").Append(HtmlRenderer.Escape(text)).Append("</span>");
}
