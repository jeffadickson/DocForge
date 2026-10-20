namespace DocForge;
public static class RstImageAlignment
{
 public static string Attributes(IReadOnlyDictionary<string,string> options)
 {
  if(!options.TryGetValue("align",out string? align))return "";
  if(align is not ("left" or "center" or "right"))throw new DocForgeException("DOC_RST_IMAGE_ALIGN","Native image alignment supports left, center or right.");
  return "{.align-"+align+"}";
 }
}
