"""Apply real edits, journal each iteration, commit only complete ten-iteration groups."""
import argparse, hashlib, json, subprocess
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
RUN=ROOT/"iterations/runs/coverage-20261018"
def git(*args):
    return subprocess.check_output(["git",*args],cwd=ROOT,text=True).strip()
def main():
    parser=argparse.ArgumentParser(); parser.add_argument("batch",type=Path); args=parser.parse_args()
    batch=json.loads(args.batch.read_text(encoding="utf-8-sig"))
    known={r["id"] for r in json.loads((ROOT/"requirements/requirements.json").read_text(encoding="utf-8-sig"))["requirements"]}
    RUN.mkdir(parents=True,exist_ok=True); journal=RUN/"journal.jsonl"
    for item in batch:
        history=[json.loads(x) for x in journal.read_text().splitlines()] if journal.exists() else []
        last=history[-1]["iteration"] if history else 0
        number=item["iteration"]
        if number<=last: continue
        if number!=last+1 or number>150: raise ValueError("Iteration sequence violation")
        if last in (50,100):
            report=json.loads((RUN/f"checkpoints/{last:03}.json").read_text())
            if report["outcome"]!="passed": raise ValueError("Repair checkpoint before continuing")
        if not item["requirements"] or not set(item["requirements"])<=known: raise ValueError("Unknown requirement")
        changed=[];pending={}
        for op in item["operations"]:
            relative=Path(op["path"])
            if relative.is_absolute() or ".." in relative.parts or ".git" in relative.parts: raise ValueError("Unsafe path")
            path=ROOT/relative; before=path.read_text(encoding="utf-8-sig") if path.exists() else ""
            after=op["content"].replace("\r\n","\n").rstrip()+"\n"
            if before==after: continue
            pending[relative.as_posix()]=after;changed.append(relative.as_posix())
        if not changed or not any(p.startswith(("src/","tests/","tools/","examples/",".github/")) for p in changed):raise ValueError("Meaningful implementation or acceptance change required")
        for relative,content in pending.items():
            path=ROOT/relative;path.parent.mkdir(parents=True,exist_ok=True);path.write_text(content,encoding="utf-8",newline="\n")
        record={"iteration":number,"requirements":item["requirements"],"summary":item["summary"],"files":changed,"sha256":{p:hashlib.sha256((ROOT/p).read_bytes()).hexdigest() for p in changed},"validation":"pending scheduled checkpoint"}
        with journal.open("a",encoding="utf-8") as stream:stream.write(json.dumps(record)+"\n")
        (RUN/"progress.json").write_text(json.dumps({"run":"coverage-20261018","completed":number,"target":150,"commitEvery":10,"testsAt":[50,100,150],"pushAfter":150},indent=2)+"\n")
        print(f"{number:03} {item['summary']}",flush=True)
        if number%10==0:
            paths={p for r in history[-9:]+[record] for p in r["files"]}
            paths.update(item.get("include",[]));paths.add("tools/development/coverage_passes.py");paths.add(str(RUN.relative_to(ROOT)))
            subprocess.run(["git","add","--",*sorted(paths)],cwd=ROOT,check=True)
            subprocess.run(["git","commit","-m",f"Coverage run {number-9:03}-{number:03}: {item['summary']}"],cwd=ROOT,check=True,stdout=subprocess.DEVNULL)
            print("COMMIT "+git("rev-parse","--short","HEAD"),flush=True)
if __name__=="__main__":main()
