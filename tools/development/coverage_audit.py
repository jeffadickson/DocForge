"""Read-only final run audit. Never executes tests or modifies Git history."""
import hashlib,json,re,subprocess
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];RUN=ROOT/"iterations/runs/coverage-20261018";BASE="8dc088dcabbd1b34dc6c0ef3d7952f56d5d18954"
def git(*args):return subprocess.check_output(["git",*args],cwd=ROOT,text=True).strip()
def audit():
 history=[json.loads(x) for x in (RUN/"journal.jsonl").read_text().splitlines()]
 assert [x["iteration"] for x in history]==list(range(1,151)),"Expected exactly 150 new iterations"
 known={r["id"] for r in json.loads((ROOT/"requirements/requirements.json").read_text(encoding="utf-8-sig"))["requirements"]}
 for item in history:
  assert item["requirements"] and set(item["requirements"])<=known
  assert item["files"] and item["sha256"]
 subjects=git("log","--format=%s",BASE+"..HEAD").splitlines()
 groups=[tuple(map(int,m.groups())) for s in subjects if (m:=re.match(r"Coverage run (\d{3})-(\d{3}):",s))]
 assert sorted(groups)==[(i-9,i) for i in range(10,151,10)],"Commit groups must be exactly 001-010 through 141-150"
 for number in (50,100,150):
  report=json.loads((RUN/f"checkpoints/{number:03}.json").read_text())
  assert report["outcome"]=="passed" and report["tests"]["Failed"]==0 and report["tests"]["Passed"]>0
  subprocess.run(["git","merge-base","--is-ancestor",report["sourceCommit"],"HEAD"],cwd=ROOT,check=True)
  for name,digest in report["artifacts"].items():assert hashlib.sha256((RUN/f"checkpoints/{number:03}"/name).read_bytes()).hexdigest()==digest,(number,name,"hash mismatch")
  assert 0<=report["coverage"]["lineRate"]<=1 and 0<=report["coverage"]["branchRate"]<=1
 assert git("rev-parse",BASE+":iterations/journal.jsonl")==git("rev-parse","HEAD:iterations/journal.jsonl"),"Earlier run journal changed"
 print("PASS: 150 new iterations, 15 ten-iteration commits, 3 passing checkpoints, raw evidence hashes, previous run preserved.")
if __name__=="__main__":audit()
