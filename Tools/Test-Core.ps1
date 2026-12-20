$ErrorActionPreference = 'Stop'
$projectDirectory = Split-Path -Parent $PSScriptRoot
$coreFiles = @(Get-ChildItem -LiteralPath (Join-Path $projectDirectory 'Assets\VRBoxing\Khoa\Core') -Filter '*.cs' | ForEach-Object { $_.FullName })
$testFile = Join-Path $PSScriptRoot 'CoreChecks.cs'
Add-Type -Path ($coreFiles + @($testFile))
[VRBoxing.Khoa.Checks.CoreChecks]::Run()
