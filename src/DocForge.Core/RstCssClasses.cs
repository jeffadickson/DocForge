using System.Text.RegularExpressions;
namespace DocForge;
public static class RstCssClasses
{
 public static string Read(string? value){if(value is null)return "";if(!Regex.IsMatch(value,@"^[a-zA-Z_][\w-]*(?:\s+[a-zA-Z_][\w-]*)*$"))throw new DocForgeException("DOC_RST_CLASS","CSS classes require safe identifier tokens.");return " "+value;}
}
