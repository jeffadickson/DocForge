"""Distill existing test/coverage artifacts. Never executes tests or invents coverage."""
import argparse,hashlib,json,platform,shutil,subprocess,xml.etree.ElementTree as E
from pathlib import Path
def main():
 p=argparse.ArgumentParser();p.add_argument("root",type=Path);p.add_argument("number",type=int);p.add_argument("artifacts",type=Path);p.add_argument("revision");p.add_argument("test_exit",type=int);a=p.parse_args()
 trx=list(a.artifacts.rglob("*.trx"));cov=list(a.artifacts.rglob("coverage.cobertura.xml"))
 if len(trx)!=1 or not cov:raise SystemExit("Expected one real TRX and Coverlet report")
 if len({hashlib.sha256(c.read_bytes()).hexdigest() for c in cov})!=1:raise SystemExit("Conflicting Coverlet reports in one checkpoint attempt")
 cov=[cov[0]]
 document=E.parse(trx[0]);ns={"t":"http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
 results=[{"name":r.attrib["testName"],"outcome":r.attrib["outcome"],"duration":r.attrib.get("duration")} for r in document.findall(".//t:UnitTestResult",ns)]
 counts={k:sum(r["outcome"]==k for r in results) for k in ("Passed","Failed","NotExecuted")}
 coverage=E.parse(cov[0]).getroot()
 out=a.root/f"iterations/runs/evolution-20261019/checkpoints/{a.number:03}"
 if out.exists() and (out.parent/f"{a.number:03}.json").exists():
  attempt=1
  while (out.parent/f"{a.number:03}-attempt{attempt:03}.json").exists():attempt+=1
  shutil.copytree(out,out.parent/f"{a.number:03}-attempt{attempt:03}",dirs_exist_ok=True)
 out.mkdir(parents=True,exist_ok=True)
 shutil.copy2(trx[0],out/"results.trx");shutil.copy2(cov[0],out/"coverage.cobertura.xml")
 normalized=json.loads((a.artifacts/"html/Summary.json").read_text(encoding="utf-8-sig"))
 shutil.copy2(a.artifacts/"html/Summary.json",out/"reportgenerator-summary.json")
 summary={"schemaVersion":1,"checkpoint":a.number,"sourceParent":a.revision,"sourceSnapshot":f"{a.number:03}-inputs.json","sourceDigest":json.loads((a.root/f"iterations/runs/evolution-20261019/checkpoints/{a.number:03}-inputs.json").read_text())["digest"],"buildSucceeded":True,"outcome":"passed" if a.test_exit==0 and results and counts["Passed"]>0 and counts["Failed"]==0 else "failed","tests":counts,"total":len(results),"platform":platform.platform(),"coverage":{"lineRate":float(coverage.attrib["line-rate"]),"branchRate":float(coverage.attrib["branch-rate"]),"linesCovered":int(coverage.attrib["lines-covered"]),"linesValid":int(coverage.attrib["lines-valid"]),"branchesCovered":int(coverage.attrib["branches-covered"]),"branchesValid":int(coverage.attrib["branches-valid"])},"artifacts":{x.name:hashlib.sha256(x.read_bytes()).hexdigest() for x in (out/"results.trx",out/"coverage.cobertura.xml")},"reportGenerator":str(a.artifacts/"html/index.html"),"reportGeneratorSummary":normalized["summary"],"reportGeneratorSummarySha256":hashlib.sha256((out/"reportgenerator-summary.json").read_bytes()).hexdigest(),"scope":"Coverlet in-process managed application assemblies; subprocess CLI/Python and OS behavior require their separate assertions. No blanket requirement acceptance inferred.","cases":results}
 target=out.parent/f"{a.number:03}.json"
 if target.exists():
  attempt=1
  while (out.parent/f"{a.number:03}-attempt{attempt:03}.json").exists():attempt+=1
  shutil.copy2(target,out.parent/f"{a.number:03}-attempt{attempt:03}.json")
 target.write_text(json.dumps(summary,indent=2)+"\n",encoding="utf-8")
 print(json.dumps({k:summary[k] for k in ("checkpoint","outcome","tests","coverage")}))
if __name__=="__main__":main()
