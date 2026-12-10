import hashlib, importlib.util, tempfile, types, unittest
from pathlib import Path
path=Path(__file__).resolve().parents[1]/'resources/relate-preview/bridge/operational_reference.py'
spec=importlib.util.spec_from_file_location('reference',path)
module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)
class ReferenceTests(unittest.TestCase):
 def test_bytes_and_aliasing(self):
  with tempfile.TemporaryDirectory() as folder:
   reference=Path(folder)/'reference.rl';working=Path(folder)/'working.rl'
   reference.write_bytes(b'approved');working.write_bytes(b'approved')
   expected=hashlib.sha256(b'approved').hexdigest();reader=types.SimpleNamespace(DB=working)
   module.bind_reference(reader,reference,expected)
   self.assertEqual(reader.ORIGINAL_DB,reference)
   with self.assertRaisesRegex(ValueError,'REFERENCE_EQUALS'):module.bind_reference(reader,working,expected)
   reference.write_bytes(b'tampered')
   with self.assertRaisesRegex(ValueError,'REFERENCE_HASH'):module.bind_reference(reader,reference,expected)
   reference.write_bytes(b'approved');working.write_bytes(b'tampered')
   with self.assertRaisesRegex(ValueError,'WORKING_DATABASE_HASH'):module.bind_reference(reader,reference,expected)
if __name__=='__main__':unittest.main()
