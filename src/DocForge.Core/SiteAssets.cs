namespace DocForge;
public static class SiteAssets
{
 public const string Style = """
:root{color-scheme:light dark;--bg:#ffffff;--surface:#f6f8fa;--surface-2:#eef2f7;--border:#d0d7de;--text:#1b2430;--muted:#57606a;--accent:#0969da;--accent-soft:#ddf4ff;--code-bg:#f3f6fa;--tok-kw:#cf222e;--tok-str:#0a3069;--tok-cmt:#6e7781;--tok-num:#0550ae;--tok-ty:#953800;--tok-fn:#8250df;--tok-attr:#116329;font:16px/1.65 system-ui,-apple-system,Segoe UI,Roboto,sans-serif;color:var(--text);background:var(--bg)}
[data-theme="dark"]{--bg:#0d1117;--surface:#161b22;--surface-2:#1f2631;--border:#30363d;--text:#e6edf3;--muted:#8b949e;--accent:#58a6ff;--accent-soft:#162b44;--code-bg:#161b22;--tok-kw:#ff7b72;--tok-str:#a5d6ff;--tok-cmt:#8b949e;--tok-num:#79c0ff;--tok-ty:#ffa657;--tok-fn:#d2a8ff;--tok-attr:#7ee787}
@media(prefers-color-scheme:dark){:root:not([data-theme="light"]){--bg:#0d1117;--surface:#161b22;--surface-2:#1f2631;--border:#30363d;--text:#e6edf3;--muted:#8b949e;--accent:#58a6ff;--accent-soft:#162b44;--code-bg:#161b22;--tok-kw:#ff7b72;--tok-str:#a5d6ff;--tok-cmt:#8b949e;--tok-num:#79c0ff;--tok-ty:#ffa657;--tok-fn:#d2a8ff;--tok-attr:#7ee787}}
*{box-sizing:border-box}body{margin:0;color:var(--text);background:var(--bg)}
a{color:var(--accent);text-decoration:none}a:hover{text-decoration:underline}
a:focus-visible,button:focus-visible,input:focus-visible{outline:3px solid #c46500;outline-offset:2px}
.skip{position:absolute;top:-10rem;left:1rem;z-index:100}.skip:focus{top:1rem;background:var(--bg);color:var(--text);padding:.6rem 1rem;border:2px solid var(--accent);border-radius:.4rem}
.df-header{position:sticky;top:0;z-index:40;display:flex;flex-wrap:wrap;align-items:center;justify-content:space-between;gap:1rem;padding:.75rem 1.5rem;background:var(--surface);border-bottom:1px solid var(--border);backdrop-filter:blur(8px)}
.df-brand{display:flex;align-items:center;gap:.6rem;font-weight:700;font-size:1.1rem}.df-brand a{color:var(--text)}
.df-version{font-size:.75rem;font-weight:600;padding:.15rem .5rem;border-radius:999px;background:var(--accent-soft);color:var(--accent);border:1px solid var(--border)}
.df-header-tools{display:flex;flex-wrap:wrap;align-items:center;gap:.75rem}
.df-header-tools form[role=search]{position:relative;display:flex;align-items:center;gap:.4rem;margin:0}
.df-header-tools form[role=search] label{position:absolute;width:1px;height:1px;overflow:hidden;clip:rect(0 0 0 0)}
.df-header-tools input[type=search]{padding:.4rem .7rem;border:1px solid var(--border);border-radius:.4rem;background:var(--bg);color:var(--text);min-width:14rem}
.df-header-tools button,.df-theme-toggle,.docforge-copy{padding:.38rem .7rem;border:1px solid var(--border);border-radius:.4rem;background:var(--surface-2);color:var(--text);cursor:pointer;font-size:.82rem;font-weight:600}
.df-header-tools button:hover,.df-theme-toggle:hover,.docforge-copy:hover{border-color:var(--accent)}
[data-docforge-results]{position:absolute;top:calc(100% + .35rem);right:0;min-width:20rem;max-width:28rem;max-height:22rem;overflow:auto;margin:0;padding:.4rem;list-style:none;background:var(--surface);border:1px solid var(--border);border-radius:.5rem;box-shadow:0 12px 28px rgba(0,0,0,.18);z-index:60}
[data-docforge-results]:empty{display:none}[data-docforge-results] li{padding:.35rem .55rem;border-radius:.35rem}[data-docforge-results] li:hover{background:var(--surface-2)}
.df-shell{display:grid;grid-template-columns:16rem minmax(0,1fr) 14rem;gap:2rem;max-width:92rem;margin:0 auto;padding:1.5rem}
.df-shell.df-no-toc{grid-template-columns:16rem minmax(0,1fr)}
.df-sidebar{position:sticky;top:4.5rem;align-self:start;max-height:calc(100vh - 5.5rem);overflow:auto;padding-right:.75rem;border-right:1px solid var(--border)}
.df-sidebar nav ul{list-style:none;padding:0;margin:0}.df-sidebar nav li{margin:.2rem 0}.df-sidebar nav ul ul{padding-left:.9rem;margin-top:.15rem}
.df-sidebar nav a{display:block;padding:.3rem .55rem;border-radius:.35rem;color:var(--muted);font-size:.92rem}.df-sidebar nav a:hover{background:var(--surface);color:var(--text);text-decoration:none}
.df-sidebar nav a[aria-current=page]{background:var(--accent-soft);color:var(--accent);font-weight:700}
.df-main{min-width:0;max-width:52rem;margin:0 auto;width:100%}
.df-main h1{font-size:2rem;line-height:1.25;margin-top:0;border-bottom:1px solid var(--border);padding-bottom:.5rem}
.df-main h2{font-size:1.4rem;margin-top:2.1rem;border-bottom:1px solid var(--border);padding-bottom:.3rem}
.df-main h3{font-size:1.15rem;margin-top:1.6rem}
.df-toc{position:sticky;top:4.5rem;align-self:start;max-height:calc(100vh - 5.5rem);overflow:auto;padding-left:.75rem;border-left:1px solid var(--border);font-size:.84rem}
.df-toc-title{font-weight:700;text-transform:uppercase;letter-spacing:.04em;font-size:.72rem;color:var(--muted);margin-bottom:.5rem}
.df-toc ul{list-style:none;padding:0;margin:0}.df-toc li{margin:.28rem 0}.df-toc-l3{padding-left:.85rem}.df-toc a{color:var(--muted)}.df-toc a:hover{color:var(--accent)}
.df-footer{max-width:92rem;margin:2rem auto 0;padding:1.25rem 1.5rem;border-top:1px solid var(--border);color:var(--muted);font-size:.88rem}
pre{overflow:auto;background:var(--code-bg);padding:1rem;border-radius:.45rem;border:1px solid var(--border);margin:0}
code{font-family:ui-monospace,SFMono-Regular,Menlo,Consolas,monospace;font-size:.88em}
:not(pre)>code{background:var(--surface-2);padding:.12rem .35rem;border-radius:.25rem}
.docforge-code{margin:1.1rem 0;border-radius:.5rem;overflow:hidden;border:1px solid var(--border);background:var(--code-bg)}
.docforge-code pre{border:none;border-radius:0}
.docforge-code-bar{display:flex;justify-content:space-between;align-items:center;padding:.32rem .75rem;background:var(--surface);border-bottom:1px solid var(--border);font-size:.76rem;color:var(--muted)}
.docforge-lang{font-family:ui-monospace,monospace;font-weight:700;text-transform:uppercase;letter-spacing:.04em}
.tok-kw{color:var(--tok-kw);font-weight:600}.tok-str{color:var(--tok-str)}.tok-cmt{color:var(--tok-cmt);font-style:italic}.tok-num{color:var(--tok-num)}.tok-ty{color:var(--tok-ty)}.tok-fn{color:var(--tok-fn)}.tok-attr{color:var(--tok-attr)}
.docforge-diagram{margin:1.25rem 0;padding:1rem;background:var(--surface);border:1px solid var(--border);border-radius:.5rem}.docforge-diagram figcaption{font-size:.78rem;font-weight:700;color:var(--muted);margin-bottom:.5rem;text-transform:uppercase}
.docforge-math{margin:1.2rem 0;padding:.85rem 1rem;background:var(--surface);border-radius:.45rem;overflow-x:auto;text-align:center;font-size:1.1rem}
img{max-width:100%;height:auto}
table{border-collapse:collapse;width:100%;display:block;overflow:auto;margin:1.1rem 0}th,td{padding:.5rem .7rem;border:1px solid var(--border);text-align:left}thead th{background:var(--surface);font-weight:700}
.admonition{border-left:4px solid var(--accent);padding:.75rem 1rem;margin:1.3rem 0;background:var(--accent-soft);border-radius:0 .4rem .4rem 0}.admonition-title{font-weight:700;margin-bottom:.25rem}.admonition.warning,.admonition.caution{border-color:#9a6700;background:#fff8c5;color:#1b2430}
.req-audit-strip{display:flex;flex-wrap:wrap;gap:.5rem;padding:.85rem 1rem;margin:1rem 0 1.5rem;background:var(--surface);border:1px solid var(--border);border-radius:.5rem;align-items:center}
.req-stat{font-size:.85rem;padding:.2rem .55rem;background:var(--surface-2);border-radius:.35rem}
.req-tier,.req-badge{display:inline-block;font-size:.75rem;font-weight:700;padding:.15rem .5rem;border-radius:999px;font-family:ui-monospace,monospace;letter-spacing:.02em}
.req-tier-t4{background:#1a7f37;color:#fff}.req-tier-t3{background:#0969da;color:#fff}.req-tier-t2{background:#8250df;color:#fff}.req-tier-t1{background:#9a6700;color:#fff}.req-tier-t0{background:#cf222e;color:#fff}.req-tier-waived{background:#57606a;color:#fff}.req-tier-stale{background:#bc4c00;color:#fff}
.req-impl{background:#0969da;color:#fff}.req-verify{background:#1a7f37;color:#fff}.req-formal{background:#8250df;color:#fff}.req-refines{background:#57606a;color:#fff}
.api-requirement,.req-meta{margin:.45rem 0;font-size:.9rem}
.align-center{display:block;margin-inline:auto}.align-left{float:left;margin-right:1rem}.align-right{float:right;margin-left:1rem}.tab-set{border:1px solid var(--border);border-radius:.45rem;padding:1rem;margin:1rem 0}.tab-item summary{cursor:pointer;font-weight:700}.code-annotations{border-left:3px solid var(--muted);padding:.5rem .8rem}.diagram-source pre{white-space:pre-wrap}
.reading-order{display:flex;justify-content:space-between;gap:1rem;margin-top:2.5rem;padding-top:1.2rem;border-top:1px solid var(--border)}
.reading-order a{padding:.55rem .9rem;border:1px solid var(--border);border-radius:.45rem;background:var(--surface);font-weight:600}
@media(max-width:1100px){.df-shell{grid-template-columns:14rem minmax(0,1fr)}.df-toc{display:none}}
@media(max-width:780px){.df-shell,.df-shell.df-no-toc{grid-template-columns:1fr}.df-sidebar{position:static;max-height:none;border-right:none;border-bottom:1px solid var(--border);padding-bottom:1rem}}
@media print{details>*{display:block!important}summary{display:block}form,script,.reading-order,.df-header-tools,.df-sidebar,.df-toc,.docforge-copy{display:none}.df-shell{display:block;padding:0}body{max-width:none;color:#000;background:#fff}a{color:#000}pre{white-space:pre-wrap}img{break-inside:avoid}}
""";
 public static async Task WriteAsync(string output, CancellationToken token)
 {
  string directory = Path.Combine(output, "_docforge"); Directory.CreateDirectory(directory);
  await File.WriteAllTextAsync(Path.Combine(directory, "style.css"), Style, token);
 }
}
