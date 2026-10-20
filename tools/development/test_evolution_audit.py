import importlib.util, subprocess, tempfile, unittest
from pathlib import Path
spec=importlib.util.spec_from_file_location('frozen',Path(__file__).with_name('evolution_audit.py'));audit=importlib.util.module_from_spec(spec);spec.loader.exec_module(audit)
class FrozenAuditTests(unittest.TestCase):
 def setUp(self):
  self.temp=tempfile.TemporaryDirectory();self.addCleanup(self.temp.cleanup);self.root=Path(self.temp.name)
  self.git('init');self.git('config','user.email','fixture@example.test');self.git('config','user.name','Fixture')
  (self.root/'report.json').write_text('{"outcome":"passed"}\n');self.git('add','report.json');self.git('commit','-m','Frozen report');self.frozen=self.git('rev-parse','HEAD')
 def git(self,*args):return subprocess.check_output(['git',*args],cwd=self.root,text=True,stderr=subprocess.PIPE).strip()
 def test_corrupted_historical_fixture_is_rejected(self):
  audit.verify_frozen_file(self.root,self.frozen,'report.json');(self.root/'report.json').write_text('{"outcome":"failed"}\n')
  with self.assertRaisesRegex(AssertionError,'historical evidence changed'):audit.verify_frozen_file(self.root,self.frozen,'report.json')
 def test_audit_uses_frozen_revision_not_current_head(self):
  (self.root/'report.json').write_text('{"newer":"report"}\n');self.git('add','report.json');self.git('commit','-m','Later development');(self.root/'report.json').write_text('{"outcome":"passed"}\n')
  audit.verify_frozen_file(self.root,self.frozen,'report.json')
  with self.assertRaises(AssertionError):audit.verify_frozen_file(self.root,'HEAD','report.json')
if __name__=='__main__':unittest.main()
