param([string]$Editor="C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe")
$ErrorActionPreference="Stop"
$log=Join-Path $PSScriptRoot 'work/build.log'
New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot 'work') -Force | Out-Null
$unity=Start-Process -FilePath $Editor -ArgumentList @('-batchmode','-nographics','-quit','-projectPath',('"{0}/Game"' -f $PSScriptRoot),'-executeMethod','WorldBuild.Export','-logFile',('"{0}"' -f $log)) -WindowStyle Hidden -Wait -PassThru
if($unity.ExitCode -ne 0 -or (Select-String -LiteralPath $log -Pattern 'Shader error|error CS[0-9]+' -Quiet)){
 Select-String -LiteralPath $log -Pattern 'Shader error|error CS[0-9]+|BuildFailed|Exception' | Select-Object -First 15
 throw "See $log"
}
$player=if($env:GNR_DEV_AUDIO_CHECK -eq '1'){'work/sound048/bin/GenorynWorld.exe'}else{'Build/0.4.11/GenorynWorld.exe'}
Get-Item -LiteralPath (Join-Path $PSScriptRoot $player)
