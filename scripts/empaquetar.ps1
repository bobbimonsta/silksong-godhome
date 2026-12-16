# [es] empaquetar.ps1 - Compila desde el código y crea el zip de la versión en formato Thunderstore
# (el que importan Cogfly, r2modman y Gale). No hace preguntas: lo usa la compilación oficial de GitHub Actions
# (.github\workflows\release.yml) y también se puede ejecutar a mano.
#
# Uso: powershell -File scripts\empaquetar.ps1 [-Game <carpeta del juego>] [-Cecil <Mono.Cecil.dll>] [-Version x.y.z | -Tag vx.y.z-es] [-OutDir dist-es]
#   -Version: si se indica, tiene que coincidir con la del Godhome.dll.
#   -Tag: etiqueta de la versión (la compilación oficial pasa la de git); la versión es su número: v0.21.2-es -> 0.21.2.
param(
    [string]$Game = '',
    [string]$Cecil = '',
    [string]$Version = '',
    [string]$Tag = '',
    [string]$OutDir = ''
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'comun.ps1')
if (-not $OutDir) { $OutDir = Join-Path $Root 'dist-es' }
if ($Tag -and -not $Version) { $Version = $Tag -replace '^v', '' -replace '-.*$', '' }

try {
    Step 'Comprobaciones'
    Assert-DotnetSdk
    if (-not $Game) {
        $c = @(Get-GameCandidates)
        if ($c.Count -eq 0) { Fail 'No encuentro el juego. Indica la carpeta con -Game o con la variable SILKSONG_DIR.' }
        $Game = $c[0]
    }
    if (-not (Test-GameDir $Game)) { Fail "En '$Game' no está $ExeName." }
    if (-not $Cecil) { $Cecil = Find-Cecil $Game }
    Ok "Juego: $Game"

    Step 'Referencias del juego'
    Update-RefLibs $Game $Cecil $false
    Ok 'Referencias listas'

    Step 'Compilando'
    $dll = Invoke-Build
    $ver = (Get-Item -LiteralPath $dll).VersionInfo.FileVersion -replace '^(\d+\.\d+\.\d+).*$', '$1'
    if ($Version -and $Version -ne $ver) { Fail "La versión pedida ($Version) no coincide con la del Godhome.dll ($ver). Revisa <Version> en src\Godhome\Directory.Build.props." }
    Ok "Godhome.dll $ver"

    # Igual que el empaquetado original: ningún tipo puede depender de UnitySceneRepacker (dependencia opcional).
    Step 'Comprobación de dependencias opcionales'
    $check = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $PSScriptRoot 'check-soft-deps.ps1'), '-Dll', $dll)
    if ($Cecil) { $check += @('-Cecil', $Cecil) }
    & powershell @check
    if ($LASTEXITCODE -ne 0) { Fail 'La comprobación de dependencias opcionales ha fallado.' }

    Step 'Empaquetando'
    $commit = (git -C $Root rev-parse HEAD).Trim()
    $stage = Join-Path ([IO.Path]::GetTempPath()) ('godhome_es_' + [guid]::NewGuid().ToString('N'))
    $plug = Join-Path $stage 'plugins'
    New-Item -ItemType Directory -Force (Join-Path $plug 'data'), (Join-Path $plug 'languages'), (Join-Path $plug 'music') | Out-Null
    Copy-Item -LiteralPath $dll -Destination $plug
    Copy-Item (Join-Path $Root 'data\*.json') (Join-Path $plug 'data')
    Copy-Item (Join-Path $Root 'src\Godhome\languages\*.json') (Join-Path $plug 'languages')
    Copy-Item (Join-Path $Root 'src\Godhome\music\*.mp3') (Join-Path $plug 'music')
    $es = Join-Path $Root 'packaging\es'
    $utf8 = New-Object Text.UTF8Encoding $false
    foreach ($f in 'manifest.json', 'README.md', 'CHANGELOG.md') {
        $txt = [IO.File]::ReadAllText((Join-Path $es $f), [Text.Encoding]::UTF8).Replace('{VERSION}', $ver).Replace('{COMMIT}', $commit)
        [IO.File]::WriteAllText((Join-Path $stage $f), $txt, $utf8)
    }
    Copy-Item (Join-Path $Root 'src\Godhome\thunderstore\icon.png') $stage
    $null = (Get-Content -LiteralPath (Join-Path $stage 'manifest.json') -Raw | ConvertFrom-Json)

    New-Item -ItemType Directory -Force $OutDir | Out-Null
    $zip = Join-Path $OutDir "bobbimonsta-Godhome-$ver.zip"
    if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $z = [IO.Compression.ZipFile]::Open($zip, 'Create')
    try {
        $base = (Resolve-Path $stage).Path.TrimEnd('\')
        Get-ChildItem -LiteralPath $stage -Recurse -File | Sort-Object FullName | ForEach-Object {
            $rel = $_.FullName.Substring($base.Length + 1).Replace('\', '/')
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $_.FullName, $rel, 'Optimal')
        }
    } finally { $z.Dispose() }
    Remove-Item -LiteralPath $stage -Recurse -Force

    $dllHash = (Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash.ToLowerInvariant()
    $zipHash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    $sums = Join-Path $OutDir 'SHA256SUMS.txt'
    [IO.File]::WriteAllText($sums, "$zipHash  $(Split-Path -Leaf $zip)`n$dllHash  Godhome.dll`n", $utf8)
    Ok "Paquete: $zip"
    Write-Host "   commit  $commit"
    Write-Host "   sha256  $zipHash  (zip)"
    Write-Host "   sha256  $dllHash  (Godhome.dll)"
    if ($env:GITHUB_OUTPUT) {
        # Sin BOM: Add-Content -Encoding UTF8 de Windows PowerShell lo añadiría y estropearía la primera clave.
        $o = "zip=$zip`nsums=$sums`ndll=$dll`ndll_sha256=$dllHash`nzip_sha256=$zipHash`ncommit=$commit`nversion=$ver`n"
        [IO.File]::AppendAllText($env:GITHUB_OUTPUT, $o, $utf8)
    }
    exit 0
} catch {
    Write-Host ''
    Write-Host "ERROR: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
