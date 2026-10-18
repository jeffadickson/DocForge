"""Apply authored implementation passes and create local commits. Never runs tests or pushes."""
import argparse
import json
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[2]
JOURNAL = ROOT / "iterations/journal.jsonl"

def git(*args):
    result = subprocess.run(["git", *args], cwd=ROOT, text=True, capture_output=True)
    if result.returncode:
        raise RuntimeError(result.stdout + result.stderr)
    return result.stdout.strip()

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("batch")
    args = parser.parse_args()
    batch = json.loads(Path(args.batch).read_text(encoding="utf-8-sig"))
    known = {r["id"] for r in json.loads((ROOT / "requirements/requirements.json").read_text(encoding="utf-8-sig"))["requirements"]}
    for item in batch:
        history = [json.loads(x) for x in JOURNAL.read_text().splitlines()] if JOURNAL.exists() else []
        last = history[-1]["pass"] if history else 0
        number = item["pass"]
        if number <= last:
            continue
        if number != last + 1 or number > 150:
            raise ValueError(f"Out of sequence: {number} after {last}")
        if last in (50, 100):
            checkpoint = ROOT / f"iterations/checkpoints/{last:03}.json"
            if not checkpoint.exists() or json.loads(checkpoint.read_text())["outcome"] != "passed":
                raise ValueError(f"Checkpoint {last} must pass before continuing")
        requirements = item["requirements"]
        if len(set(requirements)) != 2 or not set(requirements) <= known:
            raise ValueError("Every pass must name two distinct existing requirements")
        changed = []
        pending = {}
        for op in item["operations"]:
            relative = Path(op["path"])
            if relative.is_absolute() or ".." in relative.parts or ".git" in relative.parts:
                raise ValueError("Unsafe pass path")
            path = ROOT / relative
            before = pending.get(relative.as_posix(), path.read_text(encoding="utf-8-sig") if path.exists() else None)
            if "content" in op:
                after = op["content"]
            else:
                if before is None or op["old"] not in before:
                    raise ValueError(f"Edit context missing: {relative}")
                if before.count(op["old"]) != 1:
                    raise ValueError(f"Edit context ambiguous: {relative}")
                after = before.replace(op["old"], op["new"], 1)
            after = after.replace("\r\n", "\n").rstrip() + "\n"
            if before == after:
                continue
            pending[relative.as_posix()] = after
            changed.append(relative.as_posix())
        if not changed or not any(p.startswith(("src/", "tests/", "examples/", "tools/")) for p in changed):
            raise ValueError("A pass needs actual implementation, tooling, fixture or test changes")
        for relative, content in pending.items():
            path = ROOT / relative
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(content, encoding="utf-8", newline="\n")
        for path in item.get("include", []):
            if Path(path).is_absolute() or ".." in Path(path).parts:
                raise ValueError("Unsafe additional path")
            changed.append(path)
        JOURNAL.parent.mkdir(parents=True, exist_ok=True)
        record = {"pass": number, "requirements": requirements, "summary": item["summary"],
                  "files": sorted(set(changed)), "verification": "pending scheduled checkpoint"}
        with JOURNAL.open("a", encoding="utf-8", newline="\n") as stream:
            stream.write(json.dumps(record) + "\n")
        progress = ROOT / "iterations/progress.json"
        progress.write_text(json.dumps({"target": 150, "completed": number, "next": number + 1,
                                       "testCheckpoints": [50, 100, 150], "pushAfter": 150}, indent=2) + "\n")
        git("add", "--", *sorted(set(changed)), "iterations/journal.jsonl", "iterations/progress.json")
        if not git("diff", "--cached", "--name-only"):
            raise ValueError("Refusing empty pass commit")
        message = f"Pass {number:03}: {item['summary']} [{', '.join(requirements)}]"
        git("commit", "-m", message)
        print(f"{number:03} {git('rev-parse', '--short', 'HEAD')} {item['summary']}", flush=True)

if __name__ == "__main__":
    main()

