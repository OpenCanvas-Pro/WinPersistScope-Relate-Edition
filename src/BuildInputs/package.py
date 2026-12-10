"""Deterministic portable assembly. External runtimes and weights are never copied.

Build app into WORK/app-output first. Run stage, publish the generated
WORK/launcher-source project into WORK/launcher-output, then run finish.
"""
import argparse,hashlib,json,pathlib,re,shutil,zipfile
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('phase',choices=('stage','finish'))
parser.add_argument('--work',type=pathlib.Path,required=True)
args=parser.parse_args()
SOURCE=pathlib.Path(__file__).resolve().parents[2]
WORK=args.work.resolve();STAGE=WORK/'envelope'
if WORK==SOURCE or WORK.is_relative_to(SOURCE):raise SystemExit('Use a work directory outside the source repository')
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def rows(root,excluded=()):return [{'path':p.relative_to(root).as_posix(),'bytes':p.stat().st_size,'sha256':sha(p)} for p in sorted(root.rglob('*')) if p.is_file() and p.relative_to(root).as_posix() not in excluded]
def write(path,value):path.write_bytes((json.dumps(value,sort_keys=True,indent=2)+'\n').encode())
if args.phase=='stage':
 if STAGE.exists():raise SystemExit('Existing staging is refused; use a fresh work directory')
 payload=STAGE/'candidate';payload.mkdir(parents=True)
 for file in (WORK/'app-output').iterdir():
  if file.is_file() and file.suffix!='.pdb':shutil.copyfile(file,payload/file.name)
 for folder in ('contracts','datasets','engine','relate-preview'):
  shutil.copytree(SOURCE/'resources'/folder,payload/'resources'/folder,ignore=shutil.ignore_patterns('__pycache__','test_*','.gitattributes','README.md'))
 (payload/'resources/contracts/synthetic-sample.json').unlink()
 for name in ('compositional_language','language_usability','native_query_safety','nl_host','schema_semantics'):(payload/'resources/relate-preview/bridge'/(name+'.py')).unlink()
 shutil.copytree(SOURCE/'licenses',payload/'licenses')
 runtime=json.loads((payload/'WinPersistScope.RelatePreview.runtimeconfig.json').read_bytes())['runtimeOptions']
 assert runtime['rollForward']=='Disable' and all(f['version']=='10.0.16' for f in runtime['frameworks'])
 assert len(list(payload.rglob('*.rl')))==2
 (STAGE/'docs').mkdir()
 for name in ('SETUP.md','TROUBLESHOOTING.md'):shutil.copyfile(SOURCE/'docs'/name,STAGE/'docs'/name)
 shutil.copyfile(SOURCE/'src/BuildInputs/runtime-paths.example.json',STAGE/'runtime-paths.example.json')
 manifest={'schema':'wps.clean-distribution.payload/1','candidateId':'DQ001-CANDIDATE-015-CLEAN-DISTRIBUTION','referenceContract':'wps.canonical-dataset-reference/1','parentQualifiedZipSha256':'fd8900b3ef52dfc2c87eeacc3058a0ef6c8c67fe5f955241703a16218a849081','files':rows(payload)}
 write(payload/'PACKAGE-MANIFEST.json',manifest)
 launcher=WORK/'launcher-source';shutil.copytree(SOURCE/'src/Launcher',launcher,ignore=shutil.ignore_patterns('bin','obj'))
 file=launcher/'Program.cs';text=file.read_text()
 text=re.sub(r'public const string ManifestPin = "[a-f0-9]+";',f'public const string ManifestPin = "{sha(payload/"PACKAGE-MANIFEST.json")}";',text)
 text=re.sub(r'rows.GetArrayLength\(\) == \d+',f'rows.GetArrayLength() == {len(manifest["files"])}',text)
 file.write_text(text,encoding='utf-8',newline='\n')
 print('Payload staged; publish launcher-source with the approved 10.0.16 apphost pack.')
else:
 for file in (WORK/'launcher-output').iterdir():
  if file.is_file() and file.suffix!='.pdb':shutil.copyfile(file,STAGE/file.name)
 write(STAGE/'ENVELOPE-MANIFEST.json',{'schema':'wps.clean-distribution.envelope/1','candidate':'DQ001-CANDIDATE-015-CLEAN-DISTRIBUTION','candidateManifestSha256':sha(STAGE/'candidate/PACKAGE-MANIFEST.json'),'dependenciesBundled':False,'files':rows(STAGE,('ENVELOPE-MANIFEST.json',))})
 archives=[]
 for suffix in ('a','b'):
  archive=WORK/f'WinPersistScope-015-{suffix}.zip'
  with zipfile.ZipFile(archive,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=9) as z:
   for file in sorted(STAGE.rglob('*')):
    if file.is_file():
     info=zipfile.ZipInfo(file.relative_to(STAGE).as_posix(),date_time=(2026,12,10,0,0,0));info.compress_type=zipfile.ZIP_DEFLATED;z.writestr(info,file.read_bytes())
  archives.append(sha(archive))
 assert archives[0]==archives[1]
 print(json.dumps({'zipSha256':archives[0],'files':len(rows(STAGE)),'databases':len(list(STAGE.rglob('*.rl')))}))
