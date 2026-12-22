$ErrorActionPreference = 'Stop'
$projectDirectory = Split-Path -Parent $PSScriptRoot
$destination = Join-Path (Split-Path -Parent $projectDirectory) 'Ximi-VR-Boxing-Project.zip'
$names = @('Assets','Packages','ProjectSettings','Tools','Database','README.md','.gitignore')
$paths = @($names | ForEach-Object { Join-Path $projectDirectory $_ })
Compress-Archive -LiteralPath $paths -DestinationPath $destination -Force
Write-Output $destination
