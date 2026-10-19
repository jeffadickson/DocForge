using System.Text.RegularExpressions;
namespace DocForge;
public static class TagExpression
{
 public static bool Evaluate(string expression, IEnumerable<string> declared)
 {
  if(expression.Length>16384)throw new DocForgeException("DOC_ONLY_SYNTAX","Conditional expression exceeds 16 KiB.");
  var tags = declared.Concat(["html", "builder_html", "format_html"]).ToHashSet(StringComparer.Ordinal);
  var tokens = Regex.Matches(expression, @"\G\s*([A-Za-z_][\w.-]*|[()])").Select(m => m.Groups[1].Value).ToArray();
  string compact = Regex.Replace(expression, @"\s+", "");
  if (string.Concat(tokens) != compact || tokens.Length == 0) throw new DocForgeException("DOC_ONLY_SYNTAX", "Invalid only expression.");
  int position = 0, depth = 0;
  bool Unary() {
   if (++depth > 32) throw new DocForgeException("DOC_ONLY_SYNTAX", "Condition nesting exceeds 32 levels.");
   bool result;
   if (position < tokens.Length && tokens[position] == "not") { position++; result = !Unary(); }
   else if (position < tokens.Length && tokens[position] == "(") { position++; result = Or(); if (position >= tokens.Length || tokens[position++] != ")") throw new DocForgeException("DOC_ONLY_SYNTAX", "Missing closing condition parenthesis."); }
   else { if (position >= tokens.Length || tokens[position] is ")" or "and" or "or") throw new DocForgeException("DOC_ONLY_SYNTAX", "Expected a tag name."); result = tags.Contains(tokens[position++]); }
   depth--; return result;
  }
  bool And() { bool value = Unary(); while (position < tokens.Length && tokens[position] == "and") { position++; bool right = Unary(); value = value && right; } return value; }
  bool Or() { bool value = And(); while (position < tokens.Length && tokens[position] == "or") { position++; bool right = And(); value = value || right; } return value; }
  bool answer = Or(); if (position != tokens.Length) throw new DocForgeException("DOC_ONLY_SYNTAX", "Unexpected condition token."); return answer;
 }
}
