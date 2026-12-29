$ErrorActionPreference="Stop"
# Inject a slow test device. No audio hardware is opened.
$code=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot "../Game/Assets/Scripts/TalkInput.cs")
$checks=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot "TalkCheck.cs")
Add-Type -TypeDefinition ($code + [Environment]::NewLine + $checks)
[TestPTT]::Test()
