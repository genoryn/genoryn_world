param([string]$Version="0.4.10",[string]$RoomCertificate="")
$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
$py="work/release-env/Scripts/python.exe"
$base=(& $py -c "import sys;print(sys.base_prefix)")
$env:TCL_LIBRARY="$base/tcl/tcl8.6"
$env:TK_LIBRARY="$base/tcl/tk8.6"
$compiler=Join-Path $env:LOCALAPPDATA 'Programs/Inno Setup 6/ISCC.exe'
function Check-BuildStep { if($LASTEXITCODE -ne 0){throw "Build step failed with $LASTEXITCODE"} }
if(!(Test-Path "Build/$Version/GenorynWorld.exe")){throw 'Build Unity first'}
New-Item work/bundle -ItemType Directory -Force|Out-Null
if(Get-ChildItem -LiteralPath work/bundle -Force){throw 'Archive the previous work/bundle, then start a clean package'}
Copy-Item -LiteralPath "Build/$Version" -Destination work/bundle/Game -Recurse
if($RoomCertificate){ & $py Tools/manifest.py certificate $RoomCertificate; Check-BuildStep }
& $py Release/art.py
Check-BuildStep
& $py -m PyInstaller --clean --noconfirm --log-level WARN --onefile --name 'Genoryn World' --distpath work/bundle --workpath work/freeze --specpath work --paths "$PWD" --icon "$PWD/work/wizard/app.ico" --add-data "$PWD/Release/window.jpg;." --add-data "$PWD/work/wizard/app.ico;." --exclude-module signin --windowed Release/app.py
Check-BuildStep
if(Select-String -LiteralPath 'work/freeze/Genoryn World/warn-Genoryn World.txt' -SimpleMatch 'missing module named tkinter -' -Quiet){throw 'Tcl could not be packaged'}
$notes='work/bundle/Notices'
New-Item $notes -ItemType Directory -Force | Out-Null
Copy-Item -LiteralPath "$base/LICENSE.txt" -Destination "$notes/Python.txt"
foreach($p in 'tk8.6','tcl8.6'){if(Test-Path "$base/tcl/$p/license.terms"){Copy-Item -LiteralPath "$base/tcl/$p/license.terms" -Destination "$notes/$p.txt"}}
foreach($d in Get-ChildItem work/release-env/Lib/site-packages -Directory -Filter *.dist-info){
 foreach($f in Get-ChildItem -LiteralPath $d.FullName -File -Recurse |Where-Object {$_.Name -match '^LICENSE|^COPYING|^NOTICE'}){
  Copy-Item -LiteralPath $f.FullName -Destination "$notes/$($d.Name)-$($f.Name).txt"
 }
}
Copy-Item -Path Game/Assets/Resources/*-OFL.txt -Destination $notes
& $py Tools/manifest.py inventory
Check-BuildStep
$check=Start-Process -FilePath "$PWD/work/bundle/Genoryn World.exe" -ArgumentList '--verify' -WindowStyle Hidden -PassThru -Wait
if($check.ExitCode -ne 0){throw 'Packaged verifier failed'}
& $compiler /Q "/DVersion=$Version" Release/Genoryn.iss
Check-BuildStep
if($RoomCertificate){& $py Tools/manifest.py channel $RoomCertificate}else{& $py Tools/manifest.py channel}
Check-BuildStep
