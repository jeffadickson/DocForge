"""Apply real iteration changes. No builds, test runs, commits or pushes."""
import argparse,hashlib,json,subprocess
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];RUN=ROOT/"iterations/runs/evolution-20261019"
def main():
 p=argparse.ArgumentParser();p.add_argument("batch",type=Path);a=p.parse_args();batch=json.loads(a.batch.read_text(encoding="utf-8-sig"))
 known={r["id"] for r in json.loads((ROOT/"requirements/requirements.json").read_text(encoding="utf-8-sig"))["requirements"]}
 RUN.mkdir(parents=True,exist_ok=True);journal=RUN/"journal.jsonl"
 for item in batch:
  history=[json.loads(x) for x in journal.read_text().splitlines()] if journal.exists() else [];last=history[-1]["iteration"] if history else 0;n=item["iteration"]
  if n<=last:continue
  if n!=last+1 or n>300:raise ValueError("Invalid iteration sequence")
  if last and last%25==0:
   report=RUN/f"checkpoints/{last:03}.json"
   if not report.exists() or json.loads(report.read_text())["outcome"]!="passed":raise ValueError("Current checkpoint must pass and commit before continuing")
  if last and last%25==0:
   prefix=f"Evolution {last-24:03}-{last:03}:"
   subjects=subprocess.check_output(["git","log","--format=%s"],cwd=ROOT,text=True).splitlines()
   if not any(s.startswith(prefix) for s in subjects):raise ValueError("The passing checkpoint must be committed before advancing")
  if not item["requirements"] or not set(item["requirements"])<=known:raise ValueError("Unknown requirement")
  pending={}
  for op in item["operations"]:
   relative=Path(op["path"])
   if relative.is_absolute() or ".." in relative.parts or ".git" in relative.parts:raise ValueError("Unsafe path")
   path=ROOT/relative;before=path.read_text(encoding="utf-8-sig") if path.exists() else "";after=op["content"].replace("\r\n","\n").rstrip()+"\n"
   if before!=after:pending[relative.as_posix()]=after
  if not pending or not any(x.startswith(("src/","tests/","tools/","examples/",".github/")) for x in pending):raise ValueError("A substantive authored artifact is required")
  for relative,content in pending.items():
   path=ROOT/relative;path.parent.mkdir(parents=True,exist_ok=True);path.write_text(content,encoding="utf-8",newline="\n")
  record={"iteration":n,"requirements":item["requirements"],"summary":item["summary"],"files":list(pending),"sha256":{x:hashlib.sha256((ROOT/x).read_bytes()).hexdigest() for x in pending},"verification":"pending scheduled checkpoint"}
  with journal.open("a",encoding="utf-8") as stream:stream.write(json.dumps(record)+"\n")
  (RUN/"progress.json").write_text(json.dumps({"run":"evolution-20261019","completed":n,"target":300,"buildEvery":25,"commitEvery":25,"testEvery":50,"pushAfter":300},indent=2)+"\n")
  print(f"{n:03} {item['summary']}",flush=True)
if __name__=="__main__":main()
