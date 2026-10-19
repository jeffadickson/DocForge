"""Generate scoped requirement assignments from the actual coverage-run journal."""
import json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];RUN=ROOT/"iterations/runs/coverage-20261018"
def generate():
 ids=[r["id"] for r in json.loads((ROOT/"requirements/requirements.json").read_text(encoding="utf-8-sig"))["requirements"]]
 by_id={uid:[] for uid in ids}
 for line in (RUN/"journal.jsonl").read_text().splitlines():
  item=json.loads(line)
  for uid in item["requirements"]:by_id[uid].append({"iteration":item["iteration"],"summary":item["summary"],"files":item["files"]})
 evidence={"schemaVersion":1,"scope":"Scoped implementation and acceptance-fixture assignments only; canonical requirement statuses remain unchanged. Overall coverage is not requirement verification.","requirements":by_id,"checkpoints":[f"checkpoints/{n:03}.json" for n in (50,100,150)]}
 (RUN/"evidence.json").write_text(json.dumps(evidence,indent=2)+"\n",encoding="utf-8")
if __name__=="__main__":generate()
