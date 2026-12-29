import gzip,tarfile,pathlib,os,shutil,tempfile,sys
from pathlib import Path
root=Path(os.environ['APPDATA'])/'Unity/Asset Store-5.x'
out=Path("work/vendor")
out.mkdir(parents=True,exist_ok=True)
packs='Dublin:Sci-fi Chair:Sci-Fi Construction:Sci Fi Doors:Laptops:Low Poly:Human Basic:Cyberpunk Sci-Fi Vol:The Heretic:American Sign:Cyber Box:Free Sci-Fi Office:Shapes Flow:Milky Way'.split(':')
for name in packs:
 for p in root.rglob('*.unitypackage'):
  if not p.name.startswith(name):continue
  idx=out/(name+'.txt')
  if idx.exists() and '\n00\n' not in idx.read_text(encoding='utf8'):continue
  print('Extracting',p.name,flush=True)
  d=out/name
  d.mkdir(exist_ok=True)
  files={}
  with tempfile.TemporaryDirectory(dir=out) as tmp:
   with gzip.open(p,'rb') as g,tarfile.open(fileobj=g,mode='r|',bufsize=1024*1024) as tar:
    for obj in tar:
     if not obj.isfile():continue
     f=Path(obj.name)
     if f.name not in ('asset','asset.meta','pathname'):continue
     key=f.parent.name
     if len(key)!=32 or not all(c in '0123456789abcdef' for c in key.lower()):continue
     if f.name=='pathname':
      v=tar.extractfile(obj).read().decode('utf-8-sig').strip().strip('\0').replace('\\','/')
      v=v.splitlines()[0]
      if not v.startswith('Assets/') or any(x in ('','..','.') for x in v.split('/')) or ':' in v:continue
      if name=='Shapes Flow' and not v.endswith('Example_Shapes.fbx'):continue
      if name=='The Heretic' and not v.endswith(('MorganMeshRig.fbx','Body_Calm_Body_Calm_BaseColor.tif')):continue
      files[key]=v
     else:
      with (Path(tmp)/(key+f.name)).open('wb') as target:shutil.copyfileobj(tar.extractfile(obj),target,1024*512)
   for key,v in files.items():
    if Path(v).suffix.lower() not in '.jpg .dds .jpeg .png .tga .tif .tiff .exr .hdr .psd .wav .mp3 .ogg .flac .aiff .fbx .obj .mat .anim .prefab .asset .unitypackage .txt .pdf .md .ttf'.split():continue
    f=d/v
    f.parent.mkdir(exist_ok=True,parents=True)
    for ext in ('','.meta'):
     src=Path(tmp)/(key+'asset'+ext)
     if src.is_file():src.replace(str(f)+ext)
  idx.write_text('\n'.join(sorted(files.values())),encoding='utf8')
