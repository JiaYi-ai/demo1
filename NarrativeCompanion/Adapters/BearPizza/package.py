from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
import hashlib
root=Path("release")
name="Bear With Me The Pizza Chronicles (Prequel)_Game adapters"
paths=[name+".json","game/nc_bear.rpy","NCBear/Readme.txt","NCBear/BearPanel.exe","NCBear/BearPanel.exe.config"]+["NCBear/UnityEngine."+x+"Module.dll" for x in ["Core","TextRendering","IMGUI"]]
assert sorted(p.relative_to(root).as_posix() for p in root.rglob("*") if p.is_file())==sorted(paths)
with ZipFile(name+".zip","w",compression=ZIP_DEFLATED) as z:
 for p in paths:z.write(root/p,p)
with ZipFile(name+".zip") as z:
 assert not z.testzip()
 for p in paths:assert z.read(p)==(root/p).read_bytes()
print(hashlib.sha256(Path(name+".zip").read_bytes()).hexdigest())