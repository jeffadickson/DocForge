using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
namespace DocForge;
public sealed record ApiDeprecation(string Message,bool IsError);
public sealed record ApiMember(string Id,string Name,string Signature,string Xml,SourcePosition Source){public ApiDeprecation? Deprecation{get;init;}}
public static class ApiExtractor
{
 public static IReadOnlyList<ApiMember> Extract(ResolvedBuild build,InputSnapshot snapshot,DiagnosticBag diagnostics,CancellationToken token)
 {
  if (build.Config.Api is not { } options) return [];
  var allSourcePaths = new List<string>(options.Sources.Select(p => PathRules.Canonical(Path.GetFullPath(p, build.Directory))));
  var allDefines = new List<string>(options.DefineConstants);
  var assetsPayloads = new List<string>();
  bool implicitUsings = false;
  string langText = options.LanguageVersion;
  foreach (string af in options.AssetsFiles)
   assetsPayloads.Add(snapshot.ReadText(PathRules.Canonical(Path.GetFullPath(af, build.Directory))));
  foreach (string project in options.Projects) {
   var discovered = ApiProjectResolver.Discover(project, build.Directory, build.OutputRoot, build.CacheRoot);
   allSourcePaths.AddRange(discovered.Sources);
   allDefines.AddRange(discovered.DefineConstants);
   if (discovered.ImplicitUsings) implicitUsings = true;
   if (options.AutoReferences && discovered.AssetsFile is { Length: > 0 } ap) assetsPayloads.Add(snapshot.ReadText(ap));
   if (langText == "default" && discovered.LanguageVersion is { Length: > 0 } pv && LanguageVersionFacts.TryParse(pv, out _)) langText = pv;
  }
  _=LanguageVersionFacts.TryParse(langText,out var languageVersion);
  var parseOptions = new CSharpParseOptions(languageVersion:languageVersion,documentationMode:DocumentationMode.Diagnose,preprocessorSymbols:allDefines.Distinct(StringComparer.Ordinal));
  var treeList = allSourcePaths.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)
   .Where(p=>{if(snapshot.ReadBytes(p).Length<=options.MaxSourceBytes)return true;diagnostics.Add(new("DOC_API_SOURCE_LIMIT","CSharp source exceeds api.maxSourceBytes.",Source:new(PathRules.Portable(Path.GetRelativePath(build.Directory,p)),1,1)));return false;})
   .Select(p=>CSharpSyntaxTree.ParseText(snapshot.ReadText(p),parseOptions,p,cancellationToken:token)).ToList();
  if (implicitUsings) {
   treeList.Add(CSharpSyntaxTree.ParseText("global using System;\nglobal using System.Collections.Generic;\nglobal using System.IO;\nglobal using System.Linq;\nglobal using System.Net.Http;\nglobal using System.Threading;\nglobal using System.Threading.Tasks;\n", parseOptions, "", cancellationToken: token));
  }
  var trees = treeList.ToArray();
  var references=new List<MetadataReference>();
  var loadedRefNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(string input in options.References){
   string path=PathRules.Canonical(Path.GetFullPath(input,build.Directory));
   try{var bytes=snapshot.ReadBytes(path);using var stream=new MemoryStream(bytes);using var pe=new System.Reflection.PortableExecutable.PEReader(stream);if(!pe.HasMetadata)throw new BadImageFormatException("Reference does not contain managed metadata.");_=System.Reflection.Metadata.PEReaderExtensions.GetMetadataReader(pe);var reference=MetadataReference.CreateFromImage(bytes);references.Add(reference);loadedRefNames.Add(Path.GetFileName(path));}
   catch(BadImageFormatException e){diagnostics.Add(new("DOC_API_REFERENCE",e.Message,Source:new(PathRules.Portable(Path.GetRelativePath(build.Directory,path)),1,1)));}
  }
  if (options.AutoReferences) {
   foreach (string autoRef in ApiProjectResolver.ResolveRuntimeAndNuGetReferences(assetsPayloads)) {
    if (loadedRefNames.Add(Path.GetFileName(autoRef))) references.Add(MetadataReference.CreateFromFile(autoRef));
   }
  }
  var capturedIncludes = options.XmlIncludes.Select(i => PathRules.Canonical(Path.GetFullPath(i, build.Directory))).ToHashSet(PathRules.Comparison == StringComparison.OrdinalIgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
  var compilation = CSharpCompilation.Create("DocForge.Api",trees,references,new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
  foreach (var error in compilation.GetDiagnostics(token).Where(d=>d.Severity==DiagnosticSeverity.Error || d.Severity==DiagnosticSeverity.Warning && d.Id is "CS1570" or "CS1572" or "CS1573" or "CS1580" or "CS1581" or "CS1584" or "CS1658" or "CS1712")) {
   SourcePosition? source = null;
   if (error.Location.IsInSource) { var line=error.Location.GetLineSpan(); source=SourceCoordinates.At(PathRules.Portable(Path.GetRelativePath(build.Directory,line.Path)),error.Location.SourceTree!.GetText(token).ToString(),line.StartLinePosition.Line,line.StartLinePosition.Character); }
   bool isSourceGenPartial = error.Id == "CS8795";
   string code = isSourceGenPartial ? "DOC_API_SOURCE_GENERATOR" : error.Severity == DiagnosticSeverity.Error ? "DOC_API_COMPILATION" : "DOC_API_XML_DIAGNOSTIC";
   Severity sev = !isSourceGenPartial && error.Severity == DiagnosticSeverity.Error ? Severity.Error : Severity.Warning;
   diagnostics.Add(new(code, error.Id + ": " + error.GetMessage(System.Globalization.CultureInfo.InvariantCulture), sev, Source: source));
  }
  var result=new Dictionary<string,ApiMember>(StringComparer.Ordinal);
  void Visit(INamespaceOrTypeSymbol parent) {
   foreach (var symbol in parent.GetMembers().OrderBy(s=>s.MetadataName,StringComparer.Ordinal)) {
    token.ThrowIfCancellationRequested();
    if (symbol is INamespaceSymbol ns) { Visit(ns); continue; }
    if(symbol is IMethodSymbol accessor && accessor.MethodKind is MethodKind.PropertyGet or MethodKind.PropertySet or MethodKind.EventAdd or MethodKind.EventRemove or MethodKind.EventRaise)continue;
    if(symbol.GetAttributes().Any(a=>options.ExcludeAttributes.Contains(a.AttributeClass?.ToDisplayString()??"",StringComparer.Ordinal)))continue;
    string namespaceName=symbol.ContainingNamespace?.ToDisplayString()??"";
    if(options.Namespaces.Count>0 && !options.Namespaces.Any(n=>namespaceName==n || namespaceName.StartsWith(n+".",StringComparison.Ordinal)))continue;
    bool explicitContract=symbol switch{IMethodSymbol m=>m.ExplicitInterfaceImplementations.Length>0,IPropertySymbol p=>p.ExplicitInterfaceImplementations.Length>0,IEventSymbol e=>e.ExplicitInterfaceImplementations.Length>0,_=>false};
    if (symbol.IsImplicitlyDeclared || !explicitContract && symbol.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal)) continue;
    string? id=symbol.GetDocumentationCommentId(); var location=symbol.Locations.FirstOrDefault(l=>l.IsInSource);
    if (id is not null && location is not null) {
     var line=location.GetLineSpan(); var source=SourceCoordinates.At(PathGetRelative(build.Directory,line.Path),location.SourceTree!.GetText(token).ToString(),line.StartLinePosition.Line,line.StartLinePosition.Character);
     var obsolete=symbol.GetAttributes().FirstOrDefault(a=>a.AttributeClass?.ToDisplayString()=="System.ObsoleteAttribute");
     var deprecation=obsolete is null?null:new ApiDeprecation(obsolete.ConstructorArguments.Length>0?obsolete.ConstructorArguments[0].Value as string??"Obsolete API":"Obsolete API",obsolete.ConstructorArguments.Length>1&&obsolete.ConstructorArguments[1].Value is true);
     string xml = options.ExpandInheritdoc ? ApiInheritance.Expand(symbol,compilation,diagnostics,source,token,options.ExpandInheritdocPaths) : symbol.GetDocumentationCommentXml(cancellationToken:token) ?? "";
     if (capturedIncludes.Count > 0 && xml.Contains("<include", StringComparison.Ordinal))
      xml = ExpandCapturedIncludes(xml, Path.GetDirectoryName(line.Path) ?? build.Directory, build.Directory, capturedIncludes, snapshot, diagnostics, source);
     result[id]=new(id,symbol.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat),ApiSignatures.Render(symbol),xml,source){Deprecation=deprecation};
    }
    if (symbol is INamedTypeSymbol type) Visit(type);
   }
  }
  Visit(compilation.Assembly.GlobalNamespace); return result.Values.OrderBy(m=>m.Id,StringComparer.Ordinal).ToArray();
 }

 private static string PathGetRelative(string root, string file) => Path.GetRelativePath(root, file);

 private static string ExpandCapturedIncludes(string xml, string sourceDir, string buildDir, HashSet<string> capturedIncludes, InputSnapshot snapshot, DiagnosticBag diagnostics, SourcePosition source)
 {
  try
  {
   using var reader = System.Xml.XmlReader.Create(new StringReader(xml), new System.Xml.XmlReaderSettings { DtdProcessing = System.Xml.DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 1024 * 1024 });
   var root = System.Xml.Linq.XElement.Load(reader);
   foreach (var inc in root.Descendants("include").ToArray())
   {
    string? fileAttr = (string?)inc.Attribute("file");
    string? pathAttr = (string?)inc.Attribute("path");
    if (string.IsNullOrWhiteSpace(fileAttr) || string.IsNullOrWhiteSpace(pathAttr)) continue;
    string candidate = PathRules.Canonical(Path.GetFullPath(fileAttr, sourceDir));
    if (!capturedIncludes.Contains(candidate)) candidate = PathRules.Canonical(Path.GetFullPath(fileAttr, buildDir));
    if (!capturedIncludes.Contains(candidate)) continue;
    using var incReader = System.Xml.XmlReader.Create(new StringReader(snapshot.ReadText(candidate)), new System.Xml.XmlReaderSettings { DtdProcessing = System.Xml.DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4 * 1024 * 1024 });
    var incDoc = System.Xml.Linq.XDocument.Load(incReader);
    try
    {
     var nodes = System.Xml.XPath.Extensions.XPathSelectElements(incDoc, pathAttr).Select(e => new System.Xml.Linq.XElement(e)).ToArray();
     inc.ReplaceWith(nodes);
    }
    catch (System.Xml.XPath.XPathException e)
    {
     diagnostics.Add(new("DOC_API_INCLUDE_XPATH", $"Invalid XML include XPath '{pathAttr}': {e.Message}", Severity.Warning, source));
    }
   }
   return root.ToString(System.Xml.Linq.SaveOptions.DisableFormatting);
  }
  catch (System.Xml.XmlException e)
  {
   diagnostics.Add(new("DOC_API_XML", e.Message, Source: source));
   return xml;
  }
 }
}
