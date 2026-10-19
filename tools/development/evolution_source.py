"""Capture actual checkpoint inputs, never compile or execute tests."""
import argparse,hashlib,json,subprocess
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];RUN=ROOT/"iterations/runs/evolution-20261019"
def digest(data):
 try:return hashlib.sha256(data.decode("utf-8-sig").replace("\r\n","\n").encode("utf-8")).hexdigest()
 except UnicodeDecodeError:return hashlib.sha256(data).hexdigest()
def capture(number):
 files={}
 for directory in ("src","tests","tools","examples","requirements",".config",".github"):
  for path in (ROOT/directory).rglob("*"):
   if path.is_file() and "__pycache__" not in path.parts:files[path.relative_to(ROOT).as_posix()]=digest(path.read_bytes())
 for name in ("DocForge.slnx","Directory.Build.props","global.json","THIRD-PARTY-NOTICES.txt",".gitattributes"):
  if (ROOT/name).exists():files[name]=digest((ROOT/name).read_bytes())
 value={"schemaVersion":1,"checkpoint":number,"encoding":"UTF-8 normalized LF, binary unchanged","sourceParent":subprocess.check_output(["git","rev-parse","HEAD"],cwd=ROOT,text=True).strip(),"files":dict(sorted(files.items()))}
 value["digest"]=hashlib.sha256(json.dumps(value["files"],sort_keys=True).encode()).hexdigest()
 output=RUN/f"checkpoints/{number:03}-inputs.json";output.parent.mkdir(parents=True,exist_ok=True);output.write_text(json.dumps(value,indent=2)+"\n",encoding="utf-8")
 print(value["digest"])
if __name__=="__main__":
 parser=argparse.ArgumentParser();parser.add_argument("number",type=int);capture(parser.parse_args().number)
