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
  _=LanguageVersionFacts.TryParse(options.LanguageVersion,out var languageVersion);
  var trees = options.Sources.Select(p=>PathRules.Canonical(Path.GetFullPath(p,build.Directory))).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)
   .Where(p=>{if(snapshot.ReadBytes(p).Length<=options.MaxSourceBytes)return true;diagnostics.Add(new("DOC_API_SOURCE_LIMIT","CSharp source exceeds api.maxSourceBytes.",Source:new(PathRules.Portable(Path.GetRelativePath(build.Directory,p)),1,1)));return false;})
   .Select(p=>CSharpSyntaxTree.ParseText(snapshot.ReadText(p),new CSharpParseOptions(languageVersion:languageVersion,documentationMode:DocumentationMode.Diagnose,preprocessorSymbols:options.DefineConstants),p,cancellationToken:token)).ToArray();
  var references=new List<MetadataReference>();
  foreach(string input in options.References){
   string path=PathRules.Canonical(Path.GetFullPath(input,build.Directory));
   try{var bytes=snapshot.ReadBytes(path);using var stream=new MemoryStream(bytes);using var pe=new System.Reflection.PortableExecutable.PEReader(stream);if(!pe.HasMetadata)throw new BadImageFormatException("Reference does not contain managed metadata.");_=System.Reflection.Metadata.PEReaderExtensions.GetMetadataReader(pe);var reference=MetadataReference.CreateFromImage(bytes);references.Add(reference);}
   catch(BadImageFormatException e){diagnostics.Add(new("DOC_API_REFERENCE",e.Message,Source:new(PathRules.Portable(Path.GetRelativePath(build.Directory,path)),1,1)));}
  }
  var compilation = CSharpCompilation.Create("DocForge.Api",trees,references,new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
  foreach (var error in compilation.GetDiagnostics(token).Where(d=>d.Severity==DiagnosticSeverity.Error || d.Severity==DiagnosticSeverity.Warning && d.Id is "CS1570" or "CS1572" or "CS1573" or "CS1580" or "CS1581" or "CS1584" or "CS1658" or "CS1712")) {
   SourcePosition? source = null;
   if (error.Location.IsInSource) { var line=error.Location.GetLineSpan(); source=SourceCoordinates.At(Path.GetRelativePath(build.Directory,line.Path),error.Location.SourceTree!.GetText(token).ToString(),line.StartLinePosition.Line,line.StartLinePosition.Character); }
   diagnostics.Add(new(error.Severity==DiagnosticSeverity.Error?"DOC_API_COMPILATION":"DOC_API_XML_DIAGNOSTIC",error.Id+": "+error.GetMessage(System.Globalization.CultureInfo.InvariantCulture),error.Severity==DiagnosticSeverity.Error?Severity.Error:Severity.Warning,Source:source));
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
     var line=location.GetLineSpan(); var source=SourceCoordinates.At(Path.GetRelativePath(build.Directory,line.Path),location.SourceTree!.GetText(token).ToString(),line.StartLinePosition.Line,line.StartLinePosition.Character);
     var obsolete=symbol.GetAttributes().FirstOrDefault(a=>a.AttributeClass?.ToDisplayString()=="System.ObsoleteAttribute");
     var deprecation=obsolete is null?null:new ApiDeprecation(obsolete.ConstructorArguments.Length>0?obsolete.ConstructorArguments[0].Value as string??"Obsolete API":"Obsolete API",obsolete.ConstructorArguments.Length>1&&obsolete.ConstructorArguments[1].Value is true);
     result[id]=new(id,symbol.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat),ApiSignatures.Render(symbol),options.ExpandInheritdoc?ApiInheritance.Expand(symbol,compilation,diagnostics,source,token):symbol.GetDocumentationCommentXml(cancellationToken:token) ?? "",source){Deprecation=deprecation};
    }
    if (symbol is INamedTypeSymbol type) Visit(type);
   }
  }
  Visit(compilation.Assembly.GlobalNamespace); return result.Values.OrderBy(m=>m.Id,StringComparer.Ordinal).ToArray();
 }
}
