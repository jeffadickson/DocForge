"""Audit completed evolution evidence. Never compiles, runs tests, commits or pushes."""
import argparse,hashlib,json,re,subprocess
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];RUN=ROOT/"iterations/runs/evolution-20261019";BASE="b866c617350890fc084666583e1d090f3bc22379"
def git(*args):return subprocess.check_output(["git",*args],cwd=ROOT,text=True).strip()
def digest(data):
 try:return hashlib.sha256(data.decode("utf-8-sig").replace("\r\n","\n").encode()).hexdigest()
 except UnicodeDecodeError:return hashlib.sha256(data).hexdigest()
FROZEN_END="c69ad6d532defccb58d4486ceb955e002897a57d"

def verify_frozen_file(root,reference,relative):
 expected=subprocess.check_output(["git","show",reference+":"+relative],cwd=root)
 assert digest((root/relative).read_bytes())==digest(expected),(relative,"historical evidence changed")

def audit(reference=FROZEN_END):
 reference=git("rev-parse","--verify","--end-of-options",reference+"^{commit}")
 frozen=[RUN/"journal.jsonl",RUN/"checkpoints/300-inputs.json",ROOT/"iterations/journal.jsonl",ROOT/"iterations/runs/coverage-20261018/journal.jsonl",*sorted((RUN/"checkpoints").glob("[0-9][0-9][0-9].json"))]
 for path in frozen:verify_frozen_file(ROOT,reference,path.relative_to(ROOT).as_posix())
 history=[json.loads(x) for x in (RUN/"journal.jsonl").read_text().splitlines()]
 assert [x["iteration"] for x in history]==list(range(1,301)),"Expected exactly 300 new iterations"
 known={r["id"] for r in json.loads((ROOT/"requirements/requirements.json").read_text(encoding="utf-8-sig"))["requirements"]}
 for item in history:assert item["requirements"] and set(item["requirements"])<=known and item["files"] and item["sha256"]
 subjects=git("log","--format=%s",BASE+".."+reference).splitlines()
 groups=[tuple(map(int,m.groups())) for s in subjects if (m:=re.match(r"Evolution (\d{3})-(\d{3}):",s))]
 assert sorted(groups)==[(n-24,n) for n in range(25,301,25)],"Expected twelve checkpoint batch commits"
 for number in range(25,301,25):
  report=json.loads((RUN/f"checkpoints/{number:03}.json").read_text())
  assert report["outcome"]=="passed" and report["buildSucceeded"]
  subprocess.run(["git","merge-base","--is-ancestor",report["sourceParent"],reference],cwd=ROOT,check=True)
  if number%50==0:
   assert report["tests"]["Failed"]==0 and report["tests"]["Passed"]>0
   for name,sha in report["artifacts"].items():
    path=RUN/f"checkpoints/{number:03}"/name
    assert hashlib.sha256(path.read_bytes()).hexdigest()==sha,(number,name,"working byte hash")
    assert hashlib.sha256(subprocess.check_output(["git","show",reference+":"+path.relative_to(ROOT).as_posix()],cwd=ROOT)).hexdigest()==sha,(number,name,"committed byte hash")
   summary=RUN/f"checkpoints/{number:03}/reportgenerator-summary.json"
   assert hashlib.sha256(summary.read_bytes()).hexdigest()==report["reportGeneratorSummarySha256"]
   assert json.loads(summary.read_text(encoding="utf-8-sig"))["summary"]==report["reportGeneratorSummary"]
   assert hashlib.sha256(subprocess.check_output(["git","show",reference+":"+summary.relative_to(ROOT).as_posix()],cwd=ROOT)).hexdigest()==report["reportGeneratorSummarySha256"]
   assert 0<=report["coverage"]["lineRate"]<=1 and 0<=report["coverage"]["branchRate"]<=1
 snapshot=json.loads((RUN/"checkpoints/300-inputs.json").read_text())
 for path,sha in snapshot["files"].items():
  data=subprocess.check_output(["git","show",reference+":"+path],cwd=ROOT)
  assert digest(data)==sha,(path,"final committed source differs from tested capture")
 for path in ("iterations/journal.jsonl","iterations/runs/coverage-20261018/journal.jsonl"):
  assert git("rev-parse",BASE+":"+path)==git("rev-parse",reference+":"+path),"Earlier journal changed"
 print("PASS: 300 substantive records, 12 checkpoint commits, 12 passing builds, 6 passing NUnit/Coverlet checkpoints, exact committed evidence and final source, earlier journals preserved.")
if __name__=="__main__":
 parser=argparse.ArgumentParser();parser.add_argument("--ref",default=FROZEN_END);args=parser.parse_args();audit(args.ref)
