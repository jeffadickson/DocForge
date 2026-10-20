namespace DocForge;
public static class SiteAssets
{
 public const string Style = """
.align-center{display:block;margin-inline:auto}.align-left{float:left;margin-right:1rem}.align-right{float:right;margin-left:1rem}.tab-set{border:1px solid #a9b5c4;padding:1rem}.tab-item summary{cursor:pointer;font-weight:bold}.code-annotations{border-left:3px solid #68788b;padding:.5rem}.diagram-source pre{white-space:pre-wrap}@media print{details>*{display:block!important}summary{display:block}form,script,.reading-order{display:none}body{max-width:none;color:#000;background:#fff}a{color:#000}pre{white-space:pre-wrap}img{break-inside:avoid}}
:root{color-scheme:light dark;font:17px/1.65 system-ui,sans-serif;color:#152334;background:#fff}body{margin:0 auto;max-width:80rem;padding:1rem 2rem}a{color:#075bc2}a:focus-visible,button:focus-visible,input:focus-visible{outline:3px solid #c46500;outline-offset:3px}header,footer{padding:1rem 0;border-bottom:1px solid #ccd5df}main{max-width:65ch;margin:2rem auto}pre{overflow:auto;background:#eef2f6;padding:1rem;border-radius:.3rem}code{font-size:.9em}img{max-width:100%}table{border-collapse:collapse;display:block;overflow:auto}th,td{padding:.5rem;border:1px solid #a9b5c4}.skip{position:absolute;top:-10rem}.skip:focus{top:1rem;background:#fff;padding:1rem}.admonition{border-left:4px solid #075bc2;padding:.6rem 1rem;margin:1.5rem 0;background:#eaf2fc}.admonition-title{font-weight:bold}.admonition.warning,.admonition.caution{border-color:#975000;background:#fff2d9}nav ul{list-style:none;padding:0}nav a[aria-current=page]{font-weight:bold}.reading-order{display:flex;justify-content:space-between;gap:1rem}@media(prefers-color-scheme:dark){:root{color:#e6edf5;background:#121b29}a{color:#8dc1ff}pre{background:#202c3c}.admonition{background:#1b3049}.admonition.warning,.admonition.caution{background:#3e3020}.skip:focus{background:#121b29}}
""";
 public static async Task WriteAsync(string output, CancellationToken token)
 {
  string directory = Path.Combine(output, "_docforge"); Directory.CreateDirectory(directory);
  await File.WriteAllTextAsync(Path.Combine(directory, "style.css"), Style, token);
 }
}
