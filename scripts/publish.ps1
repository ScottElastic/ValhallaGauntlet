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
    # Write directly from the build inputs. Staging adds enough path depth to break
    # Windows PowerShell's Copy-Item in long checkouts, producing a file named plugins.
    $entries = @{
        'manifest.json' = (Join-Path $ProjectPath 'Package\manifest.json')
        'icon.png' = (Join-Path $ProjectPath 'Package\icon.png')
        'README.md' = (Join-Path $ProjectPath 'README.md')
        'CHANGELOG.md' = (Join-Path $ProjectPath 'CHANGELOG.md')
        'LICENSE' = (Join-Path $ProjectPath '..\LICENSE')
        "plugins/$TargetAssembly" = (Join-Path $TargetPath $TargetAssembly)
    }

    # Build the zip by hand: Windows PowerShell's Compress-Archive writes backslash paths,
    # which Thunderstore and mod managers don't handle reliably.
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $zip = Join-Path $TargetPath "$name.zip"
    if (Test-Path $zip) { Remove-Item $zip -Force }
    $archive = [System.IO.Compression.ZipFile]::Open($zip, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($entry in $entries.GetEnumerator()) {
            [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $entry.Value, $entry.Key)
        }
    }
    finally {
        $archive.Dispose()
    }
    Write-Host "Thunderstore package: $zip"
}
