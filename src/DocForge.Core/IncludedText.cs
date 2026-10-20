using System.Globalization;
namespace DocForge;
public static class IncludedText
{
 public static IReadOnlyList<MappedLine> Lines(IReadOnlyList<MappedLine> lines,IReadOnlyDictionary<string,string> options)
 {
  if(!options.ContainsKey("start-line")&&!options.ContainsKey("end-line"))return lines;
  int count=lines.Count;if(count>0&&lines[^1].Text.Length==0)count--;
  int Bound(string key,int fallback){if(!options.TryGetValue(key,out string? value))return fallback;if(!int.TryParse(value,NumberStyles.Integer,CultureInfo.InvariantCulture,out int result))throw new DocForgeException("DOC_INCLUDE_LINES","Include line bounds must be integers.");return Math.Clamp(result<0?(int)Math.Max(0,(long)count+result):result,0,count);}
  int start=Bound("start-line",0),end=Bound("end-line",count);
  if(end<start)throw new DocForgeException("DOC_INCLUDE_LINES","Include end-line precedes start-line.");
  return lines.Skip(start).Take(end-start).ToArray();
 }
 public static IReadOnlyList<MappedLine> Markers(IReadOnlyList<MappedLine> input,IReadOnlyDictionary<string,string> options,bool wholeLines=false)
 {
  var lines=input.ToList();
  foreach(var pair in new[]{("start-at","start-after"),("end-at","end-before")})if(options.ContainsKey(pair.Item1)&&options.ContainsKey(pair.Item2))throw new DocForgeException("DOC_INCLUDE_MARKER","Inclusive and exclusive markers cannot be combined.");
  if(options.TryGetValue("start-at",out string? first)){int row=lines.FindIndex(l=>l.Text.Contains(first,StringComparison.Ordinal));if(row<0)throw new DocForgeException("DOC_INCLUDE_MARKER","Include start-at marker was not found.");lines=lines.Skip(row).ToList();}
  if(options.TryGetValue("start-after",out string? start)){
   int row=lines.FindIndex(l=>l.Text.Contains(start,StringComparison.Ordinal));if(row<0)throw new DocForgeException("DOC_INCLUDE_MARKER","Include start-after marker was not found.");
   int offset=lines[row].Text.IndexOf(start,StringComparison.Ordinal)+start.Length;
   lines=wholeLines?lines.Skip(row+1).ToList():lines.Skip(row).ToList();
   if(!wholeLines)lines[0]=lines[0] with{Text=lines[0].Text[offset..],ColumnOffset=lines[0].ColumnOffset+offset};
  }
  if(options.TryGetValue("end-before",out string? end)){
   int row=lines.FindIndex(l=>l.Text.Contains(end,StringComparison.Ordinal));if(row<0)throw new DocForgeException("DOC_INCLUDE_MARKER","Include end-before marker was not found.");
   int offset=lines[row].Text.IndexOf(end,StringComparison.Ordinal);
   lines=lines.Take(row+(wholeLines?0:1)).ToList();
   if(!wholeLines)lines[^1]=lines[^1] with{Text=lines[^1].Text[..offset]};
  }
  if(options.TryGetValue("end-at",out string? last)){int row=lines.FindIndex(l=>l.Text.Contains(last,StringComparison.Ordinal));if(row<0)throw new DocForgeException("DOC_INCLUDE_MARKER","Include end-at marker was not found.");lines=lines.Take(row+1).ToList();}
  return lines;
 }
 public static IReadOnlyList<MappedLine> Dedent(IReadOnlyList<MappedLine> lines,IReadOnlyDictionary<string,string> options)
 {
  if(!options.TryGetValue("dedent",out string? value))return lines;
  int width;
  if(value.Length==0)width=lines.Where(l=>!string.IsNullOrWhiteSpace(l.Text)).Select(l=>l.Text.TakeWhile(c=>c==' ').Count()).DefaultIfEmpty(0).Min();
  else if(!int.TryParse(value,NumberStyles.None,CultureInfo.InvariantCulture,out width))throw new DocForgeException("DOC_LITERAL_DEDENT","dedent requires a nonnegative integer or an empty option.");
  return lines.Select(l=>{int remove=Math.Min(width,l.Text.TakeWhile(c=>c==' ').Count());return l with{Text=l.Text[remove..],ColumnOffset=l.ColumnOffset+remove};}).ToArray();
 }
 public static IReadOnlyList<MappedLine> Affix(IReadOnlyList<MappedLine> lines,IReadOnlyDictionary<string,string> options,MappedLine directive)
 {
  var result=lines.ToList();
  if(options.TryGetValue("prepend",out string? prefix))result.Insert(0,directive with{Text=prefix});
  if(options.TryGetValue("append",out string? suffix))result.Add(directive with{Text=suffix});
  return result;
 }
 public static void Encoding(IReadOnlyDictionary<string,string> options)
 {
  if(options.TryGetValue("encoding",out string? encoding)&&!new[]{"utf-8","utf8","utf-8-sig"}.Contains(encoding,StringComparer.OrdinalIgnoreCase))throw new DocForgeException("DOC_INCLUDE_ENCODING","Native includes accept UTF-8 input only.");
 }
}
