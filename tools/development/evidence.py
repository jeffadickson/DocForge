"""Distill scoped requirement evidence from existing checkpoint reports; no test execution."""
import json
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]

def generate():
    requirements = json.loads((ROOT / "requirements/requirements.json").read_text(encoding="utf-8-sig"))["requirements"]
    by_id = {r["id"]: {"status": "Proposed", "passes": [], "checkpointCases": []} for r in requirements}
    for line in (ROOT / "iterations/journal.jsonl").read_text().splitlines():
        item = json.loads(line)
        for uid in item["requirements"]:
            by_id[uid]["passes"].append(item["pass"])
    for report in sorted((ROOT / "iterations/checkpoints").glob("[0-9][0-9][0-9].json")):
        data = json.loads(report.read_text())
        for case in data["cases"]:
            for uid in case["requirements"]:
                by_id[uid]["checkpointCases"].append({"checkpoint": data["checkpoint"], "case": case["name"], "outcome": case["outcome"], "platform": data["platform"], "commit": data["sourceCommit"]})
    output = {"schemaVersion": 1, "scope": "Implementation assignments and fixture associations only. Proposed status is retained; full requirement verification needs its stated acceptance gate.", "requirements": by_id}
    path = ROOT / "iterations/evidence.json"
    path.write_text(json.dumps(output, indent=2) + "\n", encoding="utf-8")
if __name__ == "__main__":
    generate()
