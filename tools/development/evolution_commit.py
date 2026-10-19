"""Commit only a passing 25-iteration checkpoint; never build or test."""
import json,subprocess,sys
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];RUN=ROOT/"iterations/runs/evolution-20261019"
def main(number):
 progress=json.loads((RUN/"progress.json").read_text());assert number==progress["completed"] and number%25==0
 report=json.loads((RUN/f"checkpoints/{number:03}.json").read_text());assert report["outcome"]=="passed" and report["buildSucceeded"]
 prefix=f"Evolution {number-24:03}-{number:03}:"
 subjects=subprocess.check_output(["git","log","--format=%s"],cwd=ROOT,text=True)
 assert not any(s.startswith(prefix) for s in subjects.splitlines()),"Checkpoint batch already committed"
 records=[json.loads(x) for x in (RUN/"journal.jsonl").read_text().splitlines()]
 paths={path for record in records[-25:] for path in record["files"]}
 paths.update(["tools/development/evolution_passes.py","tools/development/evolution_commit.py","tests/DocForge.Tests/ProcessCases.cs","tests/DocForge.Tests/BridgeCases.cs",RUN.relative_to(ROOT).as_posix()])
 subprocess.run(["git","add","--",*sorted(paths)],cwd=ROOT,check=True)
 subprocess.run(["git","commit","-m",prefix+" "+records[-1]["summary"]],cwd=ROOT,check=True)
if __name__=="__main__":main(int(sys.argv[1]))
