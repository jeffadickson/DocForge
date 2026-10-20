using Microsoft.CodeAnalysis;
using System.Xml;
using System.Xml.Linq;
namespace DocForge;
public static class ApiInheritance
{
 public static string Expand(ISymbol symbol,Compilation compilation,DiagnosticBag diagnostics,SourcePosition source,CancellationToken token)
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
     if(inherit.Attribute("path") is not null){diagnostics.Add(new("DOC_API_INHERITDOC_PATH","inheritdoc path selection is not supported.",Severity.Warning,source));inherit.Remove();continue;}
     string? cref=(string?)inherit.Attribute("cref");
     ISymbol? parent=cref is {Length:>0}?DocumentationCommentId.GetFirstSymbolForDeclarationId(cref,compilation):current switch{IMethodSymbol m=>m.OverriddenMethod,IPropertySymbol p=>p.OverriddenProperty,IEventSymbol e=>e.OverriddenEvent,INamedTypeSymbol t=>t.BaseType,_=>null};
     if(parent is null && string.IsNullOrEmpty(cref) && current.ContainingType is { } owner){
      var candidates=owner.AllInterfaces.SelectMany(i=>i.GetMembers()).Where(m=>SymbolEqualityComparer.Default.Equals(owner.FindImplementationForInterfaceMember(m),current)).Distinct(SymbolEqualityComparer.Default).ToArray();
      if(candidates.Length==1)parent=candidates[0];
      else if(candidates.Length>1)diagnostics.Add(new("DOC_API_INHERITDOC_AMBIGUOUS","Qualify inheritdoc with a cref when multiple interfaces supply documentation.",Severity.Warning,source));
     }
     string inherited=parent is null?"":Resolve(parent,depth+1);
     if(string.IsNullOrWhiteSpace(inherited)){diagnostics.Add(new("DOC_API_INHERITDOC_MISSING",$"Inherited documentation unavailable for {current.GetDocumentationCommentId()}",Severity.Warning,source));inherit.Remove();continue;}
     var parentRoot=XElement.Parse(inherited);
     if(parent is IMethodSymbol baseMethod && current is IMethodSymbol derivedMethod){
      var names=baseMethod.Parameters.Zip(derivedMethod.Parameters).Where(p=>p.First.Name!=p.Second.Name).ToDictionary(p=>p.First.Name,p=>p.Second.Name,StringComparer.Ordinal);
      foreach(var attribute in parentRoot.Descendants().Where(e=>e.Name.LocalName is "param" or "paramref").Attributes("name"))if(names.TryGetValue(attribute.Value,out string? replacement))attribute.Value=replacement;
     }
     if(parent is IMethodSymbol baseGeneric && current is IMethodSymbol derivedGeneric){
      var typeNames=baseGeneric.TypeParameters.Zip(derivedGeneric.TypeParameters).Where(p=>p.First.Name!=p.Second.Name).ToDictionary(p=>p.First.Name,p=>p.Second.Name,StringComparer.Ordinal);
      foreach(var attribute in parentRoot.Descendants().Where(e=>e.Name.LocalName is "typeparam" or "typeparamref").Attributes("name"))if(typeNames.TryGetValue(attribute.Value,out string? replacement))attribute.Value=replacement;
     }
     if(parent is INamedTypeSymbol baseType && current is INamedTypeSymbol derivedType){
      var typeNames=baseType.TypeParameters.Zip(derivedType.TypeParameters).Where(p=>p.First.Name!=p.Second.Name).ToDictionary(p=>p.First.Name,p=>p.Second.Name,StringComparer.Ordinal);
      foreach(var attribute in parentRoot.Descendants().Where(e=>e.Name.LocalName is "typeparam" or "typeparamref").Attributes("name"))if(typeNames.TryGetValue(attribute.Value,out string? replacement))attribute.Value=replacement;
     }
     if(parent is IPropertySymbol baseProperty && current is IPropertySymbol derivedProperty){
      var names=baseProperty.Parameters.Zip(derivedProperty.Parameters).Where(p=>p.First.Name!=p.Second.Name).ToDictionary(p=>p.First.Name,p=>p.Second.Name,StringComparer.Ordinal);
      foreach(var attribute in parentRoot.Descendants().Where(e=>e.Name.LocalName is "param" or "paramref").Attributes("name"))if(names.TryGetValue(attribute.Value,out string? replacement))attribute.Value=replacement;
     }
     if(inherit.Parent==root){
      inherit.ReplaceWith(parentRoot.Elements().Where(e=>e.Name.LocalName!="inheritdoc" && !root.Elements().Any(own=>own!=inherit && own.Name==e.Name && (string?)own.Attribute("name")==(string?)e.Attribute("name"))).Select(e=>new XElement(e)));
     }else{
      var section=parentRoot.Elements(inherit.Parent!.Name).FirstOrDefault(e=>(string?)e.Attribute("name")==(string?)inherit.Parent.Attribute("name"));inherit.ReplaceWith(section?.Nodes().Select(n=>n is XElement element?(XNode)new XElement(element):new XText(n is XText text?text.Value:n.ToString()))??[]);
     }
    }
    return root.ToString(SaveOptions.DisableFormatting);
   }catch(XmlException e){diagnostics.Add(new("DOC_API_XML",e.Message,Source:source));return "";}finally{visiting.Remove(current);}
  }
  return Resolve(symbol,0);
 }
}
