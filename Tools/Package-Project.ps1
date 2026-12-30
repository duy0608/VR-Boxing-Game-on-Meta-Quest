$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$destination = Join-Path (Split-Path -Parent $root) 'Ximi-VR-Boxing-Project.zip'
$staging = Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString('N'))
try {
    $project = New-Item -ItemType Directory -Path (Join-Path $staging 'Ximi-VR-Boxing') -Force
    foreach ($item in 'Assets','Packages','ProjectSettings','README.md','.gitignore') {
        Copy-Item -LiteralPath (Join-Path $root $item) -Destination $project.FullName -Recurse
    }
    foreach ($folder in 'Database','Tools','Server') {
        $base = Join-Path $root $folder
        Get-ChildItem -LiteralPath $base -File -Recurse | Where-Object {
            $_.FullName -notmatch '[\\/](bin|obj|__pycache__|\.venv)[\\/]' -and
            $_.Name -match '\.(sql|txt|cs|csproj|ps1|py)$|^(Start-LAN|Start-Local|Start-Google|Play-Two|Build-Windows)\.cmd$'
        } | ForEach-Object {
            $target = Join-Path $project.FullName $_.FullName.Substring($root.Length + 1)
            New-Item -ItemType Directory -Path (Split-Path $target) -Force | Out-Null
            Copy-Item -LiteralPath $_.FullName -Destination $target
        }
    }
    Compress-Archive -LiteralPath $project.FullName -DestinationPath $destination -Force
    Write-Output $destination
} finally {
    if (Test-Path $staging) { Remove-Item -LiteralPath $staging -Recurse -Force }
}
