import importlib.util, tempfile, unittest, zipfile
from pathlib import Path
spec=importlib.util.spec_from_file_location('pair',Path(__file__).with_name('release_pair.py'));pair=importlib.util.module_from_spec(spec);spec.loader.exec_module(pair)
class ReleasePairTests(unittest.TestCase):
 def setUp(self):
  self.temp=tempfile.TemporaryDirectory();self.addCleanup(self.temp.cleanup);self.root=Path(self.temp.name);self.package=self.root/'candidate.nupkg';self.source='a'*40
  with zipfile.ZipFile(self.package,'w') as z:z.writestr('DocForge.Cli.nuspec','<package><metadata><id>DocForge.Cli</id><version>0.1.0-a</version><repository commit="'+self.source+'"/></metadata></package>')
 def test_package_hash_version_and_source_are_verified(self):
  digest=pair.sha(self.package);pair.inspect_package(self.package,digest,'0.1.0-a',self.source)
  for args in [(self.package,'0'*64,'0.1.0-a',self.source),(self.package,digest,'0.1.0-b',self.source),(self.package,digest,'0.1.0-a','b'*40)]:
   with self.assertRaises(ValueError):pair.inspect_package(*args)
 def test_same_version_reinstall_cannot_count_as_a_pair(self):
  a={'version':'a','sha256':'a','sourceRevision':'a'}
  for key in a:
   b={'version':'b','sha256':'b','sourceRevision':'b'};b[key]=a[key]
   with self.assertRaisesRegex(ValueError,'distinct'):pair.validate_pair(a,b)
 def test_authored_snapshot_detects_new_authored_files_but_ignores_generated_state(self):
  (self.root/'docforge.json').write_text('source');first=pair.authored_snapshot(self.root);(self.root/'_site').mkdir();(self.root/'_site/index.html').write_text('generated');self.assertEqual(first,pair.authored_snapshot(self.root));(self.root/'new-authored.md').write_text('new');self.assertNotEqual(first,pair.authored_snapshot(self.root))
 def test_installed_payload_must_match_the_immutable_package(self):
  with zipfile.ZipFile(self.package,'a') as z:z.writestr('tools/net10.0/any/DocForge.Cli.dll',b'candidate-bytes')
  installed=self.root/'.store/docforge.cli/0.1.0-a/tool/tools/net10.0/any';installed.mkdir(parents=True);(installed/'DocForge.Cli.dll').write_bytes(b'candidate-bytes')
  package={'version':'0.1.0-a','path':str(self.package)};pair.verify_installed_payload(self.root,package);(installed/'DocForge.Cli.dll').write_bytes(b'wrong-cache-bytes')
  with self.assertRaisesRegex(ValueError,'payload differs'):pair.verify_installed_payload(self.root,package)
 def test_long_installed_payload_paths_are_verified(self):
  relative='assets/'+('x'*180)+'.bin'
  with zipfile.ZipFile(self.package,'a') as z:
   z.writestr('tools/net10.0/any/DocForge.Cli.dll',b'cli');z.writestr('tools/net10.0/any/'+relative,b'long-payload')
  installed=self.root/'.store/docforge.cli/0.1.0-a/tool/tools/net10.0/any';installed.mkdir(parents=True);(installed/'DocForge.Cli.dll').write_bytes(b'cli');pair.filesystem_path(installed/'assets').mkdir();pair.filesystem_path(installed/relative).write_bytes(b'long-payload')
  try:pair.verify_installed_payload(self.root,{'version':'0.1.0-a','path':str(self.package)})
  finally:pair.filesystem_path(installed/relative).unlink(missing_ok=True)
if __name__=='__main__':unittest.main()
