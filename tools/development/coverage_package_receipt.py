"""Hash the actual latest checkpoint package; never builds, tests, installs or publishes."""
import hashlib,json,subprocess
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];RUN=ROOT/"iterations/runs/coverage-20261018"
def generate():
 packages=list((ROOT/"build/checkpoint-data/150").rglob("*.nupkg"))
 if not packages:raise SystemExit("No checkpoint package exists")
 package=max(packages,key=lambda p:p.stat().st_mtime_ns)
 checkpoint=json.loads((RUN/"checkpoints/150.json").read_text())
 receipt={"schemaVersion":1,"sourceCommit":checkpoint["sourceCommit"],"sourceTree":checkpoint.get("sourceTree"),"package":package.name,"path":package.relative_to(ROOT).as_posix(),"sha256":hashlib.sha256(package.read_bytes()).hexdigest(),"bytes":package.stat().st_size,"scope":"Actual local candidate package and its checkpoint source; no multi-release rollback or cross-platform acceptance claim."}
 (RUN/"package-receipt.json").write_text(json.dumps(receipt,indent=2)+"\n",encoding="utf-8")
if __name__=="__main__":generate()
