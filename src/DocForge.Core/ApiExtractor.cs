using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
namespace DocForge;
public sealed record ApiMember(string Id,string Name,string Signature,string Xml,SourcePosition Source);
public static class ApiExtractor
{
 public static IReadOnlyList<ApiMember> Extract(ResolvedBuild build,InputSnapshot snapshot,DiagnosticBag diagnostics,CancellationToken token)
 {
  if (build.Config.Api is not { } options) return [];
  var trees = options.Sources.Select(p=>PathRules.Canonical(Path.GetFullPath(p,build.Directory))).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)
   .Select(p=>CSharpSyntaxTree.ParseText(snapshot.ReadText(p),new CSharpParseOptions(documentationMode:DocumentationMode.Diagnose,preprocessorSymbols:options.DefineConstants),p,cancellationToken:token)).ToArray();
  var references=new List<MetadataReference>();
  foreach(string input in options.References){
   string path=PathRules.Canonical(Path.GetFullPath(input,build.Directory));
   try{var reference=MetadataReference.CreateFromImage(snapshot.ReadBytes(path));_=reference.GetMetadata();references.Add(reference);}
   catch(BadImageFormatException e){diagnostics.Add(new("DOC_API_REFERENCE",e.Message,Source:new(PathRules.Portable(Path.GetRelativePath(build.Directory,path)),1,1)));}
  }
  var compilation = CSharpCompilation.Create("DocForge.Api",trees,references,new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
  foreach (var error in compilation.GetDiagnostics(token).Where(d=>d.Severity==DiagnosticSeverity.Error)) {
   SourcePosition? source = null;
   if (error.Location.IsInSource) { var line=error.Location.GetLineSpan(); source=SourceCoordinates.At(Path.GetRelativePath(build.Directory,line.Path),error.Location.SourceTree!.GetText(token).ToString(),line.StartLinePosition.Line,line.StartLinePosition.Character); }
   diagnostics.Add(new("DOC_API_COMPILATION",error.GetMessage(System.Globalization.CultureInfo.InvariantCulture),Source:source));
  }
  var result=new Dictionary<string,ApiMember>(StringComparer.Ordinal);
  void Visit(INamespaceOrTypeSymbol parent) {
   foreach (var symbol in parent.GetMembers().OrderBy(s=>s.MetadataName,StringComparer.Ordinal)) {
    token.ThrowIfCancellationRequested();
    if (symbol is INamespaceSymbol ns) { Visit(ns); continue; }
    string namespaceName=symbol.ContainingNamespace?.ToDisplayString()??"";
    if(options.Namespaces.Count>0 && !options.Namespaces.Any(n=>namespaceName==n || namespaceName.StartsWith(n+".",StringComparison.Ordinal)))continue;
    if (symbol.IsImplicitlyDeclared || symbol.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal)) continue;
    string? id=symbol.GetDocumentationCommentId(); var location=symbol.Locations.FirstOrDefault(l=>l.IsInSource);
    if (id is not null && location is not null) {
     var line=location.GetLineSpan(); var source=SourceCoordinates.At(Path.GetRelativePath(build.Directory,line.Path),location.SourceTree!.GetText(token).ToString(),line.StartLinePosition.Line,line.StartLinePosition.Character);
     result[id]=new(id,symbol.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat),symbol.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),options.ExpandInheritdoc?ApiInheritance.Expand(symbol,compilation,diagnostics,source,token):symbol.GetDocumentationCommentXml(cancellationToken:token) ?? "",source);
    }
    if (symbol is INamedTypeSymbol type) Visit(type);
   }
  }
  Visit(compilation.Assembly.GlobalNamespace); return result.Values.OrderBy(m=>m.Id,StringComparer.Ordinal).ToArray();
 }
}
