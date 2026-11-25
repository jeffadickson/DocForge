using Microsoft.CodeAnalysis;
using System.Xml;
using System.Xml.Linq;
namespace DocForge;
public static class ApiInheritance
{
 private static string SectionKey(XElement element)
 {
  string? identity=element.Name.LocalName switch {
   "param" or "typeparam" => (string?)element.Attribute("name"),
   "exception" or "permission" or "seealso" => (string?)element.Attribute("cref")??(string?)element.Attribute("href"),
   _ => null
  };
  return element.Name+"|"+identity;
 }
 public static string Expand(ISymbol symbol,Compilation compilation,DiagnosticBag diagnostics,SourcePosition source,CancellationToken token,bool expandPaths=false)
 {
  var visiting=new HashSet<ISymbol>(SymbolEqualityComparer.Default);
  string Resolve(ISymbol current,int depth){
   token.ThrowIfCancellationRequested();
   if(depth>32 || !visiting.Add(current)){diagnostics.Add(new("DOC_API_INHERITDOC_CYCLE",$"Cyclic inherited documentation: {current.GetDocumentationCommentId()}",Severity.Warning,source));return "";}
   try{
    string xml=current.GetDocumentationCommentXml(cancellationToken:token)??"";if(string.IsNullOrWhiteSpace(xml))return xml;
    using var reader=XmlReader.Create(new StringReader(xml),new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=1024*1024});
    var root=XElement.Load(reader);
    foreach(var inherit in root.DescendantsAndSelf("inheritdoc").ToArray()){
     string? xpath=(string?)inherit.Attribute("path");
     if(xpath is not null && !expandPaths){diagnostics.Add(new("DOC_API_INHERITDOC_PATH","inheritdoc path selection is not supported.",Severity.Warning,source));inherit.Remove();continue;}
     string? cref=(string?)inherit.Attribute("cref");
     ISymbol? parent=cref is {Length:>0}?DocumentationCommentId.GetFirstSymbolForDeclarationId(cref,compilation):current switch{IMethodSymbol m=>m.OverriddenMethod,IPropertySymbol p=>p.OverriddenProperty,IEventSymbol e=>e.OverriddenEvent,INamedTypeSymbol t=>t.BaseType,_=>null};
     if(parent is null && string.IsNullOrEmpty(cref) && current.ContainingType is { } owner){
      var candidates=owner.AllInterfaces.SelectMany(i=>i.GetMembers()).Where(m=>SymbolEqualityComparer.Default.Equals(owner.FindImplementationForInterfaceMember(m),current)).Distinct(SymbolEqualityComparer.Default).ToArray();
      if(candidates.Length==1)parent=candidates[0];
      else if(candidates.Length>1)diagnostics.Add(new("DOC_API_INHERITDOC_AMBIGUOUS","Qualify inheritdoc with a cref when multiple interfaces supply documentation.",Severity.Warning,source));
     }
     // Expand each declaration in its own generic context, then substitute this constructed edge.
     string inherited=parent is null?"":Resolve(parent.OriginalDefinition,depth+1);
     if(string.IsNullOrWhiteSpace(inherited)){diagnostics.Add(new("DOC_API_INHERITDOC_MISSING",$"Inherited documentation unavailable for {current.GetDocumentationCommentId()}",Severity.Warning,source));inherit.Remove();continue;}
     var parentRoot=XElement.Parse(inherited);
     if(parent is IMethodSymbol baseMethod && current is IMethodSymbol derivedMethod){
      var names=baseMethod.Parameters.Zip(derivedMethod.Parameters).Where(p=>p.First.Name!=p.Second.Name).ToDictionary(p=>p.First.Name,p=>p.Second.Name,StringComparer.Ordinal);
      foreach(var attribute in parentRoot.Descendants().Where(e=>e.Name.LocalName is "param" or "paramref").Attributes("name"))if(names.TryGetValue(attribute.Value,out string? replacement))attribute.Value=replacement;
     }
     var methodTypeNames=parent is IMethodSymbol baseGeneric && current is IMethodSymbol derivedGeneric?baseGeneric.TypeParameters.Zip(derivedGeneric.TypeParameters).Where(p=>p.First.Name!=p.Second.Name).ToDictionary(p=>p.First.Name,p=>p.Second.Name,StringComparer.Ordinal):new Dictionary<string,string>(StringComparer.Ordinal);
     // Preserve lexical ownership before containing-type substitutions can introduce the same names.
     var methodAttributes=parentRoot.Descendants().Where(e=>e.Name.LocalName is "typeparam" or "typeparamref").Attributes("name").Where(a=>methodTypeNames.ContainsKey(a.Value)).ToArray();
     var parentType=parent as INamedTypeSymbol??parent?.ContainingType;
     var currentType=current as INamedTypeSymbol??current.ContainingType;
     if(parentType is not null && currentType is not null){
       var arguments=new Dictionary<string,ITypeSymbol>(StringComparer.Ordinal);
       for(var type=parentType;type is not null;type=type.ContainingType)foreach(var pair in type.TypeParameters.Zip(type.TypeArguments))arguments.TryAdd(pair.First.Name,pair.Second);
       var inScope=new HashSet<ITypeParameterSymbol>(SymbolEqualityComparer.Default);
       for(var type=currentType;type is not null;type=type.ContainingType)foreach(var parameter in type.TypeParameters)inScope.Add(parameter);
       var methodParameters=parent is IMethodSymbol parentMethod?parentMethod.TypeParameters.Select(p=>p.Name).ToHashSet(StringComparer.Ordinal):new HashSet<string>(StringComparer.Ordinal);
       foreach(var element in parentRoot.Descendants().Where(e=>e.Name.LocalName is "typeparam" or "typeparamref").ToArray()){
        if(element.Attribute("name") is not { } name || methodParameters.Contains(name.Value) || !arguments.TryGetValue(name.Value,out var argument))continue;
        if(element.Name.LocalName=="typeparam" && current is not INamedTypeSymbol)continue;
        if(argument is ITypeParameterSymbol parameter && inScope.Contains(parameter))name.Value=parameter.Name;
        else if(element.Name.LocalName=="typeparam")element.Remove();
        else element.ReplaceWith(new XElement("c",argument.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
       }
     }
     foreach(var attribute in methodAttributes)attribute.Value=methodTypeNames[attribute.Value];
     if(parent is IPropertySymbol baseProperty && current is IPropertySymbol derivedProperty){
      var names=baseProperty.Parameters.Zip(derivedProperty.Parameters).Where(p=>p.First.Name!=p.Second.Name).ToDictionary(p=>p.First.Name,p=>p.Second.Name,StringComparer.Ordinal);
      foreach(var attribute in parentRoot.Descendants().Where(e=>e.Name.LocalName is "param" or "paramref").Attributes("name"))if(names.TryGetValue(attribute.Value,out string? replacement))attribute.Value=replacement;
     }
     if(xpath is { Length: > 0 }){
      try {
       var selected=System.Xml.XPath.Extensions.XPathSelectElements(parentRoot,xpath).Select(e=>new XElement(e)).ToArray();
       inherit.ReplaceWith(selected);
      } catch(System.Xml.XPath.XPathException e) {
       diagnostics.Add(new("DOC_API_INHERITDOC_PATH",$"Invalid inheritdoc XPath '{xpath}': {e.Message}",Severity.Warning,source));
       inherit.Remove();
      }
     } else if(inherit.Parent==root){
      inherit.ReplaceWith(parentRoot.Elements().Where(e=>e.Name.LocalName!="inheritdoc" && !root.Elements().Any(own=>own!=inherit && SectionKey(own)==SectionKey(e))).Select(e=>new XElement(e)));
     }else{
      var section=parentRoot.Elements(inherit.Parent!.Name).FirstOrDefault(e=>SectionKey(e)==SectionKey(inherit.Parent));inherit.ReplaceWith(section?.Nodes().Select(n=>n is XElement element?(XNode)new XElement(element):new XText(n is XText text?text.Value:n.ToString()))??[]);
     }
    }
    return root.ToString(SaveOptions.DisableFormatting);
   }catch(XmlException e){diagnostics.Add(new("DOC_API_XML",e.Message,Source:source));return "";}finally{visiting.Remove(current);}
  }
  return Resolve(symbol,0);
 }
}
