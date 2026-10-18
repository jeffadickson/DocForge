using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
namespace DocForge;
public sealed record InventoryObject(string Name, string Domain, string Kind, string Uri, string DisplayName);
public sealed record InventoryData(string Project, string Version, IReadOnlyList<InventoryObject> Objects);
public static partial class SphinxInventory
{
 public static InventoryData Read(byte[] bytes, int maxExpandedBytes = 16 * 1024 * 1024)
 {
  try {
   using var stream = new MemoryStream(bytes); string Line() { var data = new List<byte>(); int c; while ((c = stream.ReadByte()) >= 0 && c != 10) { if (data.Count >= 4096) throw new InvalidDataException("Inventory header is too long."); data.Add((byte)c); } return Encoding.UTF8.GetString(data.ToArray()).TrimEnd('\r'); }
   if (Line() != "# Sphinx inventory version 2") throw new InvalidDataException("Only inventory version 2 is supported.");
   string project = Line(), version = Line();
   if (!project.StartsWith("# Project: ") || !version.StartsWith("# Version: ") || !Line().Contains("zlib")) throw new InvalidDataException("Invalid inventory header.");
   using var zlib = new ZLibStream(stream, CompressionMode.Decompress); using var payload = new MemoryStream(); byte[] buffer = new byte[8192]; int n;
   while ((n = zlib.Read(buffer)) > 0) { if (payload.Length + n > maxExpandedBytes) throw new InvalidDataException("Expanded inventory exceeds limit."); payload.Write(buffer,0,n); }
   var objects = new List<InventoryObject>();
   foreach (string row in new UTF8Encoding(false,true).GetString(payload.ToArray()).Split('\n',StringSplitOptions.RemoveEmptyEntries)) {
    var m = Row().Match(row.TrimEnd('\r')); if (!m.Success) throw new InvalidDataException("Malformed inventory object.");
    string uri = m.Groups[5].Value, name = m.Groups[1].Value; if (uri.EndsWith('$')) uri = uri[..^1] + name;
    objects.Add(new(name,m.Groups[2].Value,m.Groups[3].Value,uri,m.Groups[6].Value == "-" ? name : m.Groups[6].Value));
   }
   return new(project[11..],version[11..],objects);
  } catch (Exception e) when (e is InvalidDataException or DecoderFallbackException) { throw new DocForgeException("DOC_INVENTORY_FORMAT",e.Message); }
 }
 [GeneratedRegex(@"^(\S+) (\S+):(\S+) (-?\d+) (\S+) (.*)$",RegexOptions.CultureInvariant)] private static partial Regex Row();
}
