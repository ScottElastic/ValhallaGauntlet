# Post-build step, called from ValhallaGauntlet.csproj.
#   Debug:   copy the plugin (and its symbols) into BepInEx/plugins/ValhallaGauntlet for testing.
#   Release: build a Thunderstore-ready zip next to the compiled DLL.
param(
    [Parameter(Mandatory)]
    [ValidateSet('Debug', 'Release')]
    [string]$Target,

    [Parameter(Mandatory)]
    [string]$TargetPath,

    [Parameter(Mandatory)]
    [string]$TargetAssembly,

    [Parameter(Mandatory)]
    [string]$ProjectPath,

    [string]$ValheimPath = "",

    [string]$DeployPath = ""
)

$ErrorActionPreference = 'Stop'
$name = [System.IO.Path]::GetFileNameWithoutExtension($TargetAssembly)

if ($Target -eq 'Debug') {
    if ($DeployPath -eq '') {
        if ($ValheimPath -eq '' -or -not (Test-Path $ValheimPath)) {
            Write-Host "Valheim not found; skipping deploy. Set VALHEIM_INSTALL in Environment.props."
            exit 0
        }
        $DeployPath = Join-Path $ValheimPath 'BepInEx\plugins'
    }

    $plugin = New-Item -Type Directory -Path (Join-Path $DeployPath $name) -Force
    Copy-Item -Path (Join-Path $TargetPath "$name.dll") -Destination $plugin -Force
    $pdb = Join-Path $TargetPath "$name.pdb"
    if (Test-Path $pdb) { Copy-Item -Path $pdb -Destination $plugin -Force }
    Write-Host "Deployed $name to $plugin"
}

if ($Target -eq 'Release') {
    $staging = Join-Path $TargetPath 'thunderstore'
    if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
    New-Item -Type Directory -Path (Join-Path $staging 'plugins') -Force | Out-Null

    Copy-Item -Path (Join-Path $ProjectPath 'Package\manifest.json') -Destination $staging
    Copy-Item -Path (Join-Path $ProjectPath 'Package\icon.png') -Destination $staging
    Copy-Item -Path (Join-Path $ProjectPath 'README.md') -Destination $staging
    Copy-Item -Path (Join-Path $ProjectPath 'CHANGELOG.md') -Destination $staging
    Copy-Item -Path (Join-Path $TargetPath $TargetAssembly) -Destination (Join-Path $staging 'plugins')

    # Build the zip by hand: Windows PowerShell's Compress-Archive writes backslash paths,
    # which Thunderstore and mod managers don't handle reliably.
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $zip = Join-Path $TargetPath "$name.zip"
    if (Test-Path $zip) { Remove-Item $zip -Force }
    $archive = [System.IO.Compression.ZipFile]::Open($zip, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        $stagingFull = (Resolve-Path $staging).Path.TrimEnd('\') + '\'
        Get-ChildItem $staging -Recurse -File | ForEach-Object {
            $entry = $_.FullName.Substring($stagingFull.Length).Replace('\', '/')
            [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $_.FullName, $entry)
        }
    }
    finally {
        $archive.Dispose()
    }
    Write-Host "Thunderstore package: $zip"
}
