"""Additive multi-run evidence index; never promotes requirements or edits historical evidence."""
import argparse, hashlib, json
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]

def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))

def generate(root):
    catalogue = read(root / 'requirements/requirements.json')['requirements']
    requirements = {r['id']: {'status': r['status'], 'assignments': [], 'cases': []} for r in catalogue}
    reports, reviews = [], []
    def reference(path):
        return {'path': path.relative_to(root).as_posix(), 'sha256': hashlib.sha256(path.read_bytes()).hexdigest()}
    runs = [('original-150', root / 'iterations')]
    runs += [(p.name, p) for p in sorted((root / 'iterations/runs').glob('*')) if p.is_dir()]
    for run, directory in runs:
        journal = directory / 'journal.jsonl'
        if journal.exists():
            for line in journal.read_text(encoding='utf-8-sig').splitlines():
                if not line.strip(): continue
                item = json.loads(line)
                number = item.get('iteration', item.get('pass'))
                if not isinstance(number, int): raise ValueError('Missing iteration in ' + str(journal))
                for uid in item['requirements']:
                    if uid not in requirements: raise ValueError('Unknown requirement: ' + uid)
                    requirements[uid]['assignments'].append({'run': run, 'iteration': number, 'summary': item.get('summary', ''), 'journal': journal.relative_to(root).as_posix()})
        for path in sorted((directory / 'checkpoints').glob('[0-9][0-9][0-9].json')):
            report = read(path)
            record = {'run': run, 'checkpoint': report['checkpoint'], 'outcome': report['outcome'], 'platform': report.get('platform'), 'source': report.get('sourceCommit', report.get('sourceParent')), 'tests': report.get('tests', {k:report.get(k) for k in ('passed','failed','skipped')}), **reference(path)}
            reports.append(record)
            # Only explicit case associations are requirement evidence. Aggregate NUnit totals are not.
            for case in report.get('cases', []):
                for uid in case.get('requirements', []):
                    if uid not in requirements: raise ValueError('Unknown requirement: ' + uid)
                    requirements[uid]['cases'].append({'run':run, 'checkpoint':report['checkpoint'], 'name':case['name'], 'outcome':case['outcome'], 'report':path.relative_to(root).as_posix()})
        for path in sorted(directory.glob('[0-9][0-9][0-9].json')):
            item = read(path)
            if 'reviewer' in item:
                reviews.append({'run':run, 'iteration':item['iteration'], 'decision':item['decision'], 'score':item['score'], **reference(path)})
    return {'schemaVersion':1, 'scope':'Assignments and explicit case associations only. Aggregate suite outcomes and reviewer scores are separate run evidence. Canonical statuses are retained; no full acceptance or cross-platform inference.', 'requirements':requirements, 'runReports':reports, 'productReviews':reviews}

if __name__ == '__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--root',type=Path,default=ROOT);parser.add_argument('--output',type=Path)
    args=parser.parse_args();output=args.output or args.root/'iterations/evidence-index.json'
    output.write_text(json.dumps(generate(args.root),indent=2)+'\n',encoding='utf-8')
    print(output)
