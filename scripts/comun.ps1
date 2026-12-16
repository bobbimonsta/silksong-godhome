# [es] Funciones compartidas por empaquetar.ps1 (y herramientas locales) (se cargan con: . scripts\comun.ps1).
$ExeName = 'Hollow Knight Silksong.exe'
$Root = Split-Path -Parent $PSScriptRoot
$RefDir = Join-Path $Root '.reflibs'
$Proj = Join-Path $Root 'src\Godhome\Godhome.csproj'
$BuildOut = Join-Path $Root 'src\Godhome\bin\Release\netstandard2.1'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'

function Step([string]$t) { Write-Host ''; Write-Host "== $t" -ForegroundColor Cyan }
function Ok([string]$t) { Write-Host "   [OK] $t" -ForegroundColor Green }
function Fail([string]$t) { throw $t }

function Test-GameDir([string]$dir) {
    if (-not $dir) { return $false }
    try { return [IO.File]::Exists([IO.Path]::Combine($dir, $ExeName)) } catch { return $false }
}

# Bibliotecas de Steam: registro + libraryfolders.vdf + rutas habituales (igual que packaging\install.ps1).
function Get-SteamLibraries {
    $roots = @()
    foreach ($key in 'HKCU:\Software\Valve\Steam', 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam', 'HKLM:\SOFTWARE\Valve\Steam') {
        try {
            $p = Get-ItemProperty -Path $key -ErrorAction Stop
            foreach ($v in $p.SteamPath, $p.InstallPath) { if ($v) { $roots += ($v -replace '/', '\') } }
        } catch { }
    }
    foreach ($d in [IO.DriveInfo]::GetDrives()) {
        if ($d.DriveType -ne 'Fixed' -or -not $d.IsReady) { continue }
        foreach ($sub in 'SteamLibrary', 'Steam', 'Program Files (x86)\Steam', 'Program Files\Steam', 'Games\Steam', 'Games\SteamLibrary') {
            $roots += [IO.Path]::Combine($d.RootDirectory.FullName, $sub)
        }
    }
    $libs = @()
    foreach ($r in $roots | Select-Object -Unique) {
        try {
            if (-not [IO.Directory]::Exists([IO.Path]::Combine($r, 'steamapps'))) { continue }
            $libs += $r
            $vdf = [IO.Path]::Combine($r, 'steamapps\libraryfolders.vdf')
            if ([IO.File]::Exists($vdf)) {
                foreach ($m in [regex]::Matches([IO.File]::ReadAllText($vdf), '"(?:path|\d+)"\s+"([^"]+)"')) {
                    $val = $m.Groups[1].Value.Replace('\\', '\')
                    if ($val -match '^[A-Za-z]:\\' -and [IO.Directory]::Exists([IO.Path]::Combine($val, 'steamapps'))) { $libs += $val }
                }
            }
        } catch { }
    }
    $seen = @{}; $res = @()
    foreach ($l in $libs) {
        try { $k = [IO.Path]::GetFullPath($l).TrimEnd('\').ToLowerInvariant() } catch { continue }
        if (-not $seen.ContainsKey($k)) { $seen[$k] = $true; $res += $l }
    }
    return $res
}

# Carpetas del juego encontradas (SILKSONG_DIR primero).
function Get-GameCandidates {
    $found = @()
    if ($env:SILKSONG_DIR -and (Test-GameDir $env:SILKSONG_DIR)) { $found += $env:SILKSONG_DIR }
    foreach ($lib in Get-SteamLibraries) {
        $g = [IO.Path]::Combine($lib, 'steamapps\common\Hollow Knight Silksong')
        if (Test-GameDir $g) { $found += $g }
    }
    return @($found | Select-Object -Unique)
}

# Raíces donde los gestores de mods guardan sus perfiles.
function Get-ManagerRoots {
    return @(
        @{ Name = 'Cogfly'; Root = Join-Path $env:APPDATA 'Cogfly' },
        @{ Name = 'r2modman'; Root = Join-Path $env:APPDATA 'r2modmanPlus-local' },
        @{ Name = 'Gale'; Root = Join-Path $env:APPDATA 'com.kesomannen.gale' }
    )
}

# Mono.Cecil.dll de algún BepInEx: el indicado, el de la carpeta del juego o el de un perfil de gestor de mods.
function Find-Cecil([string]$game, [string]$near = '') {
    $c = @()
    if ($near) {
        $i = $near.ToLowerInvariant().LastIndexOf('\bepinex\')
        if ($i -ge 0) { $c += [IO.Path]::Combine($near.Substring(0, $i), 'BepInEx\core\Mono.Cecil.dll') }
    }
    if ($game) { $c += [IO.Path]::Combine($game, 'BepInEx\core\Mono.Cecil.dll') }
    foreach ($x in $c) { if ([IO.File]::Exists($x)) { return $x } }
    foreach ($m in Get-ManagerRoots) {
        if (-not (Test-Path -LiteralPath $m.Root)) { continue }
        $f = Get-ChildItem -LiteralPath $m.Root -Filter 'Mono.Cecil.dll' -File -Recurse -Depth 7 -ErrorAction SilentlyContinue |
            Where-Object { $_.DirectoryName -match '\\BepInEx\\core$' } | Select-Object -First 1
        if ($f) { return $f.FullName }
    }
    return $null
}

# Genera las referencias del juego en .reflibs si faltan, si el juego se ha actualizado o si se fuerza.
function Update-RefLibs([string]$game, [string]$cecil, [bool]$force) {
    $gameAsm = [IO.Path]::Combine($game, 'Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll')
    $refAsm = Join-Path $RefDir 'Assembly-CSharp.dll'
    $need = $force -or -not (Test-Path -LiteralPath $refAsm)
    if (-not $need -and (Get-Item -LiteralPath $gameAsm).LastWriteTime -gt (Get-Item -LiteralPath $refAsm).LastWriteTime) {
        Write-Host '   El juego se ha actualizado desde la última vez.'
        $need = $true
    }
    if (-not $need) { return }
    if (-not $cecil) { Fail 'No encuentro Mono.Cecil.dll de BepInEx (ni en la carpeta del juego ni en un perfil de Cogfly, r2modman o Gale).' }
    Write-Host '   Generando referencias (puede tardar un poco)...'
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'make-reflibs.ps1') -Game $game -Out $RefDir -Cecil $cecil | Out-Host
    if ($LASTEXITCODE -ne 0) { Fail 'No se pudieron generar las referencias del juego (mira el mensaje de arriba).' }
}

function Assert-DotnetSdk {
    $sdks = & dotnet --list-sdks 2>$null
    if (-not $sdks) { Fail "No está instalado el SDK de .NET.`n   Instálalo con:  winget install Microsoft.DotNet.SDK.10`n   y después abre una ventana nueva y vuelve a intentarlo." }
}

# Compila en Release. ContinuousIntegrationBuild + Deterministic: el mismo commit da el mismo Godhome.dll.
function Invoke-Build {
    & dotnet build $Proj -c Release -nologo -v minimal "-p:SilksongRefDir=$RefDir" -p:ContinuousIntegrationBuild=true -p:Deterministic=true | Out-Host
    if ($LASTEXITCODE -ne 0) { Fail 'La compilación ha fallado (mira los errores de arriba).' }
    $dll = Join-Path $BuildOut 'Godhome.dll'
    if (-not (Test-Path -LiteralPath $dll)) { Fail "No encuentro el resultado: $dll" }
    return $dll
}
