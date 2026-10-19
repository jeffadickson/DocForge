"""Render actual checkpoint numbers into Markdown, with no test execution."""
import json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];RUN=ROOT/"iterations/runs/coverage-20261018"
def generate():
 lines=["# NUnit coverage run","","150 new iterations; local implementation commits every 10 iterations. Tests only at 50, 100 and 150, including same-checkpoint repair reruns.","","| Checkpoint | Passed | Failed | Skipped | Coverlet lines | Coverlet branches | Source |","| --- | ---: | ---: | ---: | ---: | ---: | --- |"]
 for n in (50,100,150):
  r=json.loads((RUN/f"checkpoints/{n:03}.json").read_text());t=r["tests"];c=r["coverage"]
  lines.append(f"| {n} | {t['Passed']} | {t['Failed']} | {t['NotExecuted']} | {c['lineRate']:.2%} | {c['branchRate']:.2%} | {r['sourceCommit'][:12]} |")
 lines+=["","NUnit results, raw Coverlet XML and ReportGenerator summaries accompany the checkpoint reports. HTML reports remain under the recorded build/coverage-run attempt directories. Raw Coverlet and ReportGenerator may normalize branch totals differently; both measurements are retained.","","Scope: local managed DocForge.Core and DocForge.Cli assemblies. The Python subprocess, native OS operations and separately launched CLI binaries are tested behaviorally, not credited as instrumented managed coverage. A skipped Windows symlink privilege case remains a platform gap. Linux awaits its own CI evidence. Synthetic corpus tests do not satisfy the real-manual gate."]
 (RUN/"SUMMARY.md").write_text("\n".join(lines)+"\n",encoding="utf-8")
if __name__=="__main__":generate()
