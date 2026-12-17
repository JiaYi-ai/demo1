from pathlib import Path
import zipfile, hashlib, re
root=Path(__file__).resolve().parent
dll=root/'PanelSource/bin/Release/netstandard2.1/NarrativePanel.dll'
sha=hashlib.sha256(dll.read_bytes()).hexdigest().upper()
host=root/'Plugin/Runtime/NarrativeCompanion.cs'
src,n=re.subn(r'const string PanelDigest = "[A-F0-9]{64}";',f'const string PanelDigest = "{sha}";',host.read_text('utf8'))
assert n==1
host.write_text(src,encoding='utf8')
packages = [('Downloads/NarrativePanel.zip',[(dll,dll.name)]),('Website/Plugin.zip',[(p,p.relative_to(root).as_posix()) for p in sorted((root/'Plugin').rglob('*')) if p.is_file() and p.suffix!='.meta'])]
for adapter in sorted((root/'PlayerFiles').glob('*_Game adapters.json')):
    packages.append(('Downloads/'+adapter.stem+'.zip', [(adapter, adapter.name)]))
for path,files in packages:
    with zipfile.ZipFile(root/path,'w') as z:
        for file,name in files:
            z.writestr(zipfile.ZipInfo(name),file.read_bytes(),compress_type=zipfile.ZIP_DEFLATED)
print('Panel digest',sha)
