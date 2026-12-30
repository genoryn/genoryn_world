$ErrorActionPreference="Stop"
# Inject a slow test device. No audio hardware is opened.
$code=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot "../Game/Assets/Scripts/TalkInput.cs")
$extra=(Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot "../Game/Assets/Scripts/SoundDevices.cs")) -replace "(?m)^using [^;]+;",""
$code="using System.Collections.Generic;" + [Environment]::NewLine + $code + [Environment]::NewLine + $extra
$checks=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot "TalkCheck.cs")
Add-Type -TypeDefinition ($code + [Environment]::NewLine + $checks)
[TestPTT]::Test()
