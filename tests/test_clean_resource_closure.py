import json,os,shutil,sys,tempfile,unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
RESOURCES=Path(os.environ.get('WPS_TEST_RESOURCES',str(ROOT/'resources')))
sys.path.insert(0,str(RESOURCES/'relate-preview/bridge'))
import product_resources,runtime_workspace

class ClosureTests(unittest.TestCase):
 def test_both_datasets_and_canonical_reference(self):
  with tempfile.TemporaryDirectory() as temporary:
   os.environ['WPS_PRODUCT_RESOURCES']=str(RESOURCES)
   os.environ['WPS_PRODUCT_STATE']=temporary
   try:
    for folder in ('g02-rev55','g02-var-01-rev1'):
     source=RESOURCES/'datasets'/folder
     engine=Path(temporary)/folder
     shutil.copytree(source,engine)
     active=json.loads((source/'active.json').read_bytes())
     active['engine']=str(engine)
     product_resources.validate_files(active)
     _,context=runtime_workspace.context_of(active)
     self.assertEqual(context[3].verify_files(),active['snapshot']['snapshot_sha256'])
     if folder=='g02-rev55':
      self.assertEqual(context[3].ORIGINAL_DB,source/'database.rl')
      self.assertEqual(len(context[4]),11)
     database=engine/'database.rl'
     database.write_bytes(b'tampered')
     with self.assertRaisesRegex(ValueError,'CORPUS_ARTIFACT_CHANGED'):
      product_resources.validate_files(active)
   finally:
    os.environ.pop('WPS_PRODUCT_RESOURCES',None)
    os.environ.pop('WPS_PRODUCT_STATE',None)

if __name__=='__main__':unittest.main()
