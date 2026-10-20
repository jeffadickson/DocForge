"""Independent verification evidence. Never edits historical checkpoints or executes tests."""
import argparse, hashlib, json, platform, subprocess, xml.etree.ElementTree as ET
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]

def inputs():
    files = {}
    for directory in ('src', 'tests', 'tools', 'examples', '.config', '.github', 'requirements', 'docs'):
        for path in (ROOT / directory).rglob('*'):
            if path.is_file() and '__pycache__' not in path.parts:
                files[path.relative_to(ROOT).as_posix()] = hashlib.sha256(path.read_bytes()).hexdigest()
    for name in ('DocForge.slnx', 'Directory.Build.props', 'global.json', 'README.md', 'THIRD-PARTY-NOTICES.txt'):
        files[name] = hashlib.sha256((ROOT / name).read_bytes()).hexdigest()
    return dict(sorted(files.items()))

def main():
    p = argparse.ArgumentParser()
    p.add_argument('command', choices=['capture', 'check', 'report'])
    p.add_argument('directory', type=Path)
    p.add_argument('--exit-code', type=int, default=0)
    a = p.parse_args()
    a.directory.mkdir(parents=True, exist_ok=True)
    capture = a.directory / 'inputs.json'
    if a.command == 'capture':
        capture.write_text(json.dumps({'sourceParent': subprocess.check_output(['git','rev-parse','HEAD'], cwd=ROOT, text=True).strip(), 'files': inputs()}, indent=2)+'\n')
    elif a.command == 'check':
        if json.loads(capture.read_text())['files'] != inputs():
            raise SystemExit('Source changed during independent verification.')
    else:
        paths = list(a.directory.rglob('results.trx'))
        if len(paths) != 1:
            raise SystemExit('Expected exactly one NUnit results file.')
        ns = {'t':'http://microsoft.com/schemas/VisualStudio/TeamTest/2010'}
        results = ET.parse(paths[0]).findall('.//t:UnitTestResult', ns)
        counts = {k:sum(r.attrib['outcome']==k for r in results) for k in ('Passed','Failed','NotExecuted')}
        unexpected = sorted({r.attrib['outcome'] for r in results} - {'Passed','NotExecuted'})
        summary = ET.parse(paths[0]).find('.//t:ResultSummary',ns)
        complete = summary is not None and summary.attrib.get('outcome') in ('Completed','Passed')
        report = {'schemaVersion':1, 'sourceParent':json.loads(capture.read_text())['sourceParent'], 'sourceDigest':hashlib.sha256(capture.read_bytes()).hexdigest(), 'platform':platform.platform(), 'tests':counts, 'unexpectedOutcomes':unexpected, 'resultSummaryOutcome':summary.attrib.get('outcome') if summary is not None else None, 'outcome':'passed' if a.exit_code==0 and counts['Passed']>0 and not unexpected and complete else 'failed', 'scope':'Independent current-worktree verification; historical evidence is unchanged.', 'artifacts':{str(f.relative_to(a.directory)):hashlib.sha256(f.read_bytes()).hexdigest() for f in a.directory.rglob('*') if f.is_file() and f.name!='verification.json'}}
        (a.directory/'verification.json').write_text(json.dumps(report,indent=2)+'\n')
        print(json.dumps({k:report[k] for k in ('outcome','tests','platform')}))
        if report['outcome']!='passed':
            raise SystemExit(1)
if __name__ == '__main__':
    main()
