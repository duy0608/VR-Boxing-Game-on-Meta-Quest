$ErrorActionPreference = 'Stop'
$projectDirectory = Split-Path -Parent $PSScriptRoot
$destination = Join-Path (Split-Path -Parent $projectDirectory) 'Ximi-VR-Boxing-Project.zip'
$names = @('Assets','Packages','ProjectSettings','Tools','Database','README.md','HUONG-DAN-GHEP-NHOM.md','KIEM-THU.md','BAO-CAO-PHAN-KHOA.md','BAO-CAO-GHEP-NHOM.md','CAI-DAT-CANH-TICH-HOP.md','.gitignore')
$paths = @($names | ForEach-Object { Join-Path $projectDirectory $_ })
Compress-Archive -LiteralPath $paths -DestinationPath $destination -Force
Write-Output $destination
