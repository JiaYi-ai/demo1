$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$compiler = (Get-Command csc.exe -ErrorAction Stop).Source # Roslyn in a VS developer shell
function Build-Module {
  & $compiler /nologo /optimize+ /codepage:65001 /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /r:System.Net.Http.dll @args
  if ($LASTEXITCODE) {throw 'Compilation failed'}
}
New-Item -Type Directory -Force release,release/NCBear,release/game | Out-Null
Set-Location release/NCBear
Build-Module /target:library /out:UnityEngine.CoreModule.dll ../../Core.cs
Build-Module /target:library /out:UnityEngine.TextRenderingModule.dll ../../Text.cs
Build-Module /target:library /out:UnityEngine.IMGUIModule.dll /r:UnityEngine.CoreModule.dll /r:UnityEngine.TextRenderingModule.dll ../../Gui.cs
Build-Module /target:winexe /nowarn:0649 /r:UnityEngine.CoreModule.dll /r:UnityEngine.TextRenderingModule.dll /r:UnityEngine.IMGUIModule.dll /out:BearPanel.exe ../../Permission.cs ../../BearPanel.cs ../../StatisticsClient.cs
Copy-Item ../../BearPanel.exe.config,../../Readme.txt . -Force
Set-Location ../..
Copy-Item -LiteralPath 'profile.json' -Destination 'release/Bear With Me The Pizza Chronicles (Prequel)_Game adapters.json' -Force
$manifest=@{'game/script.rpy'='5cf0415618b66f839577385917e283b24f22aa4167e6438a092b8fd5b1253522'}
Get-ChildItem release -Recurse -File | Where-Object {$_.Extension -notin '.rpy','.txt'} | ForEach-Object {
 $manifest[$_.FullName.Substring("$PSScriptRoot\release\".Length).Replace('\','/')]=(Get-FileHash $_.FullName).Hash.ToLower()
}
[IO.File]::WriteAllText("$PSScriptRoot/release/game/nc_bear.rpy",[IO.File]::ReadAllText("$PSScriptRoot/Observer.template").Replace('MANIFEST',($manifest | ConvertTo-Json -Compress)))
python package.py
