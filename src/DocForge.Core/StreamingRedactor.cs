using System.Text;
using System.Text.RegularExpressions;
namespace DocForge;
public sealed class StreamingRedactor
{
 private readonly string[] secrets;
 private readonly int tail;
 private string pending="";
 private readonly bool suppress;
 private bool notified;
 public bool Redacted { get; private set; }
 public StreamingRedactor(IEnumerable<string> values)
 {
  secrets=values.Where(v=>v.Length>=4).Distinct(StringComparer.Ordinal).OrderByDescending(v=>v.Length).ToArray();
  suppress=secrets.Any(v=>v.Length>65536); tail=secrets.Select(v=>v.Length).DefaultIfEmpty(1).Max()-1;
 }
 public string Transform(string value,bool final=false)
 {
  if(suppress) { Redacted=true; if(notified)return ""; notified=true; return "[DocForge: output suppressed because a secret exceeds the redaction window]\n"; }
  pending+=value; int safe=final?pending.Length:Math.Max(0,pending.Length-tail),position=0; var output=new StringBuilder();
  while(position<safe) {
   string? match=secrets.FirstOrDefault(s=>pending.AsSpan(position).StartsWith(s,StringComparison.Ordinal));
   if(match is not null) { output.Append("[REDACTED]"); position+=match.Length; Redacted=true; }
   else output.Append(pending[position++]);
  }
  pending=pending[position..]; return output.ToString();
 }
 public static IReadOnlyList<string> EnvironmentSecrets() => System.Environment.GetEnvironmentVariables().Cast<System.Collections.DictionaryEntry>()
  .Where(e=>Regex.IsMatch(e.Key.ToString()??"","TOKEN|SECRET|PASSWORD|PASSWD|API_KEY|ACCESS_KEY|CONNECTION_STRING",RegexOptions.IgnoreCase))
  .Select(e=>e.Value?.ToString()??"").Where(v=>v.Length>=4).ToArray();
}
