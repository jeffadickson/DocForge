"""Read-only audit of the authorized 150-pass run. Invoke after final checkpoint."""
import json
import subprocess
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]
def git(*args):
    return subprocess.check_output(["git", *args], cwd=ROOT, text=True).strip()
def audit():
    history = [json.loads(line) for line in (ROOT / "iterations/journal.jsonl").read_text().splitlines()]
    if [r["pass"] for r in history] != list(range(1,151)):
        raise SystemExit("Expected exactly 150 ordered implementation passes")
    known = {r["id"] for r in json.loads((ROOT / "requirements/requirements.json").read_text(encoding="utf-8-sig"))["requirements"]}
    for item in history:
        if len(item["requirements"]) != 2 or len(set(item["requirements"])) != 2 or not set(item["requirements"]) <= known:
            raise SystemExit(f"Invalid requirement pair at {item['pass']}")
        if not any(p.startswith(("src/","tests/","examples/","tools/")) for p in item["files"]):
            raise SystemExit(f"No implementation artifact at {item['pass']}")
    for number in (50,100,150):
        report = json.loads((ROOT / f"iterations/checkpoints/{number:03}.json").read_text())
        if report["checkpoint"] != number or report["outcome"] != "passed" or report["failed"] != 0:
            raise SystemExit(f"Checkpoint {number} has not passed")
        subprocess.run(["git","merge-base","--is-ancestor",report["sourceCommit"],"HEAD"], cwd=ROOT,check=True)
    print("150 ordered passes; 300 requirement assignments; checkpoints 50/100/150 passed.")
if __name__ == "__main__":
    audit()
