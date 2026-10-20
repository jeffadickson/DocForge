import importlib.util, json, tempfile, unittest
from pathlib import Path
spec=importlib.util.spec_from_file_location('index',Path(__file__).with_name('evidence_index.py'));index=importlib.util.module_from_spec(spec);spec.loader.exec_module(index)
class EvidenceIndexTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory();self.addCleanup(self.temp.cleanup);self.root=Path(self.temp.name)
        self.write('requirements/requirements.json',{'requirements':[{'id':'DOC-001','status':'Proposed','acceptance':'Full gate remains pending'}]})
    def write(self,path,value):
        target=self.root/path;target.parent.mkdir(parents=True,exist_ok=True);target.write_text(json.dumps(value))
    def journal(self,path,value):
        self.write(path,value)
    def test_runs_are_scoped_and_totals_are_not_case_associations(self):
        self.journal('iterations/journal.jsonl',{'pass':1,'requirements':['DOC-001']})
        self.journal('iterations/runs/later/journal.jsonl',{'iteration':1,'requirements':['DOC-001']})
        self.write('iterations/checkpoints/050.json',{'checkpoint':50,'outcome':'passed','sourceCommit':'1'*40,'platform':'fixture-os','cases':[{'requirements':['DOC-001'],'name':'explicit','outcome':'passed'}]})
        self.write('iterations/runs/later/checkpoints/050.json',{'checkpoint':50,'outcome':'passed','sourceParent':'2'*40,'platform':'fixture-os','tests':{'Passed':200},'cases':[{'name':'NUnit aggregate case without associations','outcome':'Passed'}]})
        self.write('iterations/runs/review/001.json',{'iteration':1,'reviewer':'AI','decision':'accept','score':7})
        result=index.generate(self.root);requirement=result['requirements']['DOC-001']
        self.assertEqual(['original-150','later'],[r['run'] for r in requirement['assignments']]);self.assertEqual(1,len(requirement['cases']));self.assertEqual('Proposed',requirement['status']);self.assertEqual(2,len(result['runReports']));self.assertEqual(1,len(result['productReviews']))
        self.assertEqual(1,len(result['unmappedCases']));self.assertEqual('full-acceptance-pending',requirement['verification']);self.assertEqual('Full gate remains pending',requirement['acceptance']);self.assertEqual(result,index.generate(self.root))
    def test_unknown_requirements_fail_closed(self):
        self.journal('iterations/journal.jsonl',{'pass':1,'requirements':['DOC-999']})
        with self.assertRaisesRegex(ValueError,'Unknown requirement'):index.generate(self.root)
    def test_missing_or_invalid_provenance_is_diagnosed(self):
        for source in (None,'wrong','a'*6,'g'*40):
            self.write('iterations/checkpoints/050.json',{'checkpoint':50,'outcome':'passed','sourceCommit':source,'platform':'fixture-os'})
            with self.assertRaisesRegex(ValueError,'provenance'):index.generate(self.root)
    def test_report_filename_cannot_claim_another_checkpoint(self):
        self.write('iterations/checkpoints/050.json',{'checkpoint':100,'outcome':'passed','sourceCommit':'a'*40,'platform':'fixture-os'})
        with self.assertRaisesRegex(ValueError,'checkpoint identity'):index.generate(self.root)
    def test_legacy_abbreviated_source_is_explicitly_flagged(self):
        self.write('iterations/checkpoints/050.json',{'checkpoint':50,'outcome':'passed','sourceCommit':'abcdef1','platform':'fixture-os'})
        result=index.generate(self.root);self.assertEqual('abbreviated-sha-unresolved',result['runReports'][0]['sourceIdentityKind']);self.assertEqual(1,len(result['provenanceWarnings']))
    def test_build_only_report_retains_unknown_platform(self):
        self.write('iterations/checkpoints/025.json',{'checkpoint':25,'outcome':'passed','sourceParent':'a'*40,'buildSucceeded':True,'tests':None})
        result=index.generate(self.root);self.assertEqual('build-only',result['runReports'][0]['kind']);self.assertIsNone(result['runReports'][0]['platform']);self.assertEqual(1,len(result['provenanceWarnings']))
if __name__=='__main__':unittest.main()
