using System.Text.Json;
using Markdig.Syntax;
namespace DocForge;
public sealed record SearchEntry(string Title, string Url, string Text);
public static class SearchIndex
{
 public static async Task WriteAsync(IReadOnlyList<DocPage> pages, ResolvedBuild build, string output, CancellationToken token)
 {
  var entries = pages.Where(p => !p.ExcludeFromSearch).Select(p => new SearchEntry(p.Title, UrlPaths.Site(build.Config.BasePath, p.Route), string.Join(" ", MarkdownFrontend.Blocks(p.Ast).OfType<LeafBlock>().Select(b => b is CodeBlock code ? code.Lines.ToString() : MarkdownFrontend.Plain(b.Inline))))).OrderBy(e => e.Url, StringComparer.Ordinal).ToArray();
  string directory = Path.Combine(output, "_docforge"); Directory.CreateDirectory(directory);
  await File.WriteAllTextAsync(Path.Combine(directory,"search-scope.json"),JsonSerializer.Serialize(new { schemaVersion=1, project=build.Config.Project,version=build.Config.Version,locale=build.Config.Locale },ConfigurationJson.Options),token);
  await File.WriteAllTextAsync(Path.Combine(directory, "search.json"), JsonSerializer.Serialize(entries, ConfigurationJson.Options), token);
  await File.WriteAllTextAsync(Path.Combine(directory, "search.js"), Script, token);
 }
 public static string Form(ResolvedBuild build,ControlIds? ids=null)
 {
  ids??=HtmlIds.Allocate("");
  return $"""<form role="search" id="{ids.Form}"><label for="{ids.Input}">Search documentation</label> <input id="{ids.Input}" type="search" autocomplete="off" maxlength="256"><button>Search</button><ol id="{ids.Results}" data-docforge-results aria-live="polite"></ol></form><script defer src="{UrlPaths.Site(build.Config.BasePath,"_docforge/search.js")}" data-form="{ids.Form}" data-index="{UrlPaths.Site(build.Config.BasePath,"_docforge/search.json")}"></script>""";
 }
 public const string Script = """
(()=>{'use strict';const script=document.currentScript,form=document.getElementById(script.dataset.form),input=form?.querySelector('input[type="search"]'),list=form?.querySelector('[data-docforge-results]');const root=document.documentElement,saved=localStorage.getItem('docforge-theme');if(saved==='light'||saved==='dark')root.dataset.theme=saved;document.querySelector('.df-theme-toggle')?.addEventListener('click',()=>{const dark=root.dataset.theme==='dark'||(!root.dataset.theme&&matchMedia('(prefers-color-scheme:dark)').matches);root.dataset.theme=dark?'light':'dark';try{localStorage.setItem('docforge-theme',root.dataset.theme)}catch{}});document.querySelectorAll('.docforge-copy').forEach(btn=>btn.addEventListener('click',async()=>{const code=btn.closest('.docforge-code')?.querySelector('code')?.textContent??'';try{await navigator.clipboard.writeText(code);btn.textContent='Copied';setTimeout(()=>btn.textContent='Copy',1400)}catch{}}));if(!form||!input||!list)return;let data;async function runSearch(){list.replaceChildren();const query=input.value.normalize('NFC').trim().toLowerCase().slice(0,256);if(!query)return;try{data??=await fetch(script.dataset.index).then(r=>{if(!r.ok)throw Error(r.status);return r.json()});const terms=query.split(/\s+/).slice(0,16);const results=data.map(e=>({e,title:e.title.normalize('NFC').toLowerCase(),text:e.text.normalize('NFC').toLowerCase()})).filter(x=>terms.every(t=>(x.title+' '+x.text).includes(t))).map(x=>({e:x.e,score:terms.reduce((n,t)=>n+(x.title===t?10:x.title.startsWith(t)?5:x.title.includes(t)?3:1),0)})).sort((a,b)=>b.score-a.score||(a.e.url<b.e.url?-1:a.e.url>b.e.url?1:0)).slice(0,30).map(x=>x.e);for(const item of results){const li=document.createElement('li'),a=document.createElement('a');a.href=item.url;a.textContent=item.title;li.append(a);list.append(li)}if(!results.length){const li=document.createElement('li');li.textContent='No matching pages';list.append(li)}}catch{const li=document.createElement('li');li.textContent='Search data could not be loaded';list.append(li)}}form.addEventListener('submit',async e=>{e.preventDefault();await runSearch()});let timer;input.addEventListener('input',()=>{clearTimeout(timer);timer=setTimeout(runSearch,120)});document.addEventListener('keydown',e=>{if((e.metaKey||e.ctrlKey)&&e.key.toLowerCase()==='k'){e.preventDefault();input.focus();input.select()}else if(e.key==='Escape'&&document.activeElement===input){list.replaceChildren();input.blur()}})})();
""";
}
