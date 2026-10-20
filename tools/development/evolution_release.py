"""Summarize existing final evidence. No builds, tests, commits or pushes."""
import json,subprocess
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];RUN=ROOT/"iterations/runs/evolution-20261019"
def main():
 progress=json.loads((RUN/"progress.json").read_text());assert progress["completed"]==300
 report=json.loads((RUN/"checkpoints/300.json").read_text());assert report["outcome"]=="passed"
 result={"schemaVersion":1,"sourceCommit":subprocess.check_output(["git","rev-parse","HEAD"],cwd=ROOT,text=True).strip(),"iterations":300,"batchCommits":12,"buildCheckpoints":list(range(25,301,25)),"testCheckpoints":list(range(50,301,50)),"finalTests":report["tests"],"coverage":report["coverage"],"observedPlatform":report["platform"],"platformMatrix":"Windows/Linux CI configured; inspect actual CI artifacts for results.","migrationScope":"Pinned licensed upstream corpus and selected native pages with explicit adaptations; full real-manual gate remains open.","historicalEvidenceLimits":"See docs/development-checkpoints.md."}
 out=ROOT/"build/evolution/release-summary.json";out.parent.mkdir(parents=True,exist_ok=True);out.write_text(json.dumps(result,indent=2)+"\n")
 print(json.dumps(result,indent=2))
if __name__=="__main__":main()
