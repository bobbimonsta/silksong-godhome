# [es] compilar.ps1 - Compila Godhome.dll desde este repositorio y lo instala donde tengas el mod.
#
# Pensado para quien modifica el código o la traducción. Para jugar sin más, descarga la versión publicada.
#
# Busca solo:
#   - el juego, en tus bibliotecas de Steam (o la variable SILKSONG_DIR);
#   - el mod ya instalado (cualquier carpeta con Godhome.dll dentro de BepInEx\plugins):
#     en la carpeta del juego, en los perfiles de Cogfly, r2modman o Gale.
# Si hay varios sitios, te pregunta cuál usar y lo recuerda en scripts\compilar.local.json (no va en git).
#
# Uso:  compilar.bat            compila e instala
#       compilar.bat -Elegir    vuelve a preguntar el juego y dónde instalar
#       compilar.bat -Refs      regenera las referencias del juego aunque no haga falta
param(
    [switch]$Elegir,
    [switch]$Refs
)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'

$Root = Split-Path -Parent $PSScriptRoot
$ExeName = 'Hollow Knight Silksong.exe'
$ConfigPath = Join-Path $PSScriptRoot 'compilar.local.json'
$RefDir = Join-Path $Root '.reflibs'
$Proj = Join-Path $Root 'src\Godhome\Godhome.csproj'
$Out = Join-Path $Root 'src\Godhome\bin\Release\netstandard2.1'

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

function Find-Game {
    if ($env:SILKSONG_DIR -and (Test-GameDir $env:SILKSONG_DIR)) { return $env:SILKSONG_DIR }
    $found = @()
    foreach ($lib in Get-SteamLibraries) {
        $g = [IO.Path]::Combine($lib, 'steamapps\common\Hollow Knight Silksong')
        if (Test-GameDir $g) { $found += $g }
    }
    $found = @($found | Select-Object -Unique)
    if ($found.Count -eq 1) { return $found[0] }
    if ($found.Count -gt 1) { return (Choose 'He encontrado el juego en varias carpetas. ¿Cuál uso?' $found $found) }
    while ($true) {
        $p = (Read-Host 'No encuentro el juego. Pega la ruta de la carpeta de Hollow Knight Silksong').Trim('"', ' ')
        if (Test-GameDir $p) { return $p }
        Write-Host "   En esa carpeta no está $ExeName." -ForegroundColor Yellow
    }
}

function Choose([string]$question, [string[]]$labels, [object[]]$values) {
    Write-Host $question
    for ($i = 0; $i -lt $labels.Count; $i++) { Write-Host ("   {0}) {1}" -f ($i + 1), $labels[$i]) }
    while ($true) {
        $a = Read-Host 'Número'
        $n = 0
        if ([int]::TryParse($a, [ref]$n) -and $n -ge 1 -and $n -le $labels.Count) { return $values[$n - 1] }
    }
}

# Carpetas donde ya está instalado el mod (con Godhome.dll) dentro de un BepInEx\plugins.
function Find-Targets([string]$game) {
    $places = @(
        @{ Name = 'Carpeta del juego'; Root = [IO.Path]::Combine($game, 'BepInEx\plugins'); Kind = 'game' },
        @{ Name = 'Cogfly'; Root = Join-Path $env:APPDATA 'Cogfly'; Kind = 'manager' },
        @{ Name = 'r2modman'; Root = Join-Path $env:APPDATA 'r2modmanPlus-local'; Kind = 'manager' },
        @{ Name = 'Gale'; Root = Join-Path $env:APPDATA 'com.kesomannen.gale'; Kind = 'manager' }
    )
    $res = @()
    foreach ($pl in $places) {
        if (-not (Test-Path -LiteralPath $pl.Root)) { continue }
        $dlls = Get-ChildItem -LiteralPath $pl.Root -Filter 'Godhome.dll' -File -Recurse -Depth 7 -ErrorAction SilentlyContinue
        foreach ($d in $dlls) {
            $dir = $d.DirectoryName
            if ($dir -notmatch '\\BepInEx\\plugins\\') { continue }
            $label = $pl.Name
            if ($pl.Kind -eq 'manager' -and $dir -match '\\profiles\\([^\\]+)\\') { $label += " (perfil $($Matches[1]))" }
            $res += [pscustomobject]@{ Label = "$label  ->  $dir"; Dir = $dir }
        }
    }
    return $res
}

# BepInEx (carpeta que contiene core\) del sitio donde se instala, para sacar Mono.Cecil.dll.
function Find-Cecil([string]$target, [string]$game) {
    $i = $target.ToLowerInvariant().LastIndexOf('\bepinex\plugins\')
    $candidates = @()
    if ($i -ge 0) { $candidates += [IO.Path]::Combine($target.Substring(0, $i), 'BepInEx\core\Mono.Cecil.dll') }
    $candidates += [IO.Path]::Combine($game, 'BepInEx\core\Mono.Cecil.dll')
    foreach ($c in $candidates) { if ([IO.File]::Exists($c)) { return $c } }
    return $null
}

try {
    Step 'Comprobaciones'
    if (Get-Process -Name 'Hollow Knight Silksong' -ErrorAction SilentlyContinue) { Fail 'El juego está abierto. Ciérralo y vuelve a ejecutar compilar.bat.' }
    $sdks = & dotnet --list-sdks 2>$null
    if (-not $sdks) { Fail "No está instalado el SDK de .NET.`n   Instálalo con:  winget install Microsoft.DotNet.SDK.10`n   y después abre una ventana nueva y vuelve a ejecutar compilar.bat." }
    Ok 'SDK de .NET'

    $cfg = $null
    if (-not $Elegir -and (Test-Path -LiteralPath $ConfigPath)) {
        try { $cfg = Get-Content -LiteralPath $ConfigPath -Raw -Encoding UTF8 | ConvertFrom-Json } catch { $cfg = $null }
        if ($cfg -and -not ((Test-GameDir $cfg.Game) -and (Test-Path -LiteralPath (Join-Path $cfg.Target 'Godhome.dll')))) {
            Write-Host '   La configuración guardada ya no es válida; vuelvo a buscar.' -ForegroundColor Yellow
            $cfg = $null
        }
    }
    if (-not $cfg) {
        $game = Find-Game
        $targets = @(Find-Targets $game)
        if ($targets.Count -eq 0) {
            Fail "No encuentro el mod instalado en ningún sitio (carpeta del juego, Cogfly, r2modman ni Gale).`n   Instálalo primero (versión publicada o gestor de mods) y vuelve a ejecutar compilar.bat:`n   este script actualiza una instalación existente, no crea una nueva."
        }
        $target = if ($targets.Count -eq 1) { $targets[0].Dir } else {
            Choose 'He encontrado el mod en varios sitios. ¿Dónde instalo lo que compile?' ($targets | ForEach-Object Label) ($targets | ForEach-Object Dir)
        }
        $cfg = [pscustomobject]@{ Game = $game; Target = $target }
        $cfg | ConvertTo-Json | Set-Content -LiteralPath $ConfigPath -Encoding UTF8
    }
    Ok "Juego: $($cfg.Game)"
    Ok "Destino: $($cfg.Target)"

    Step 'Referencias del juego'
    $gameAsm = [IO.Path]::Combine($cfg.Game, 'Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll')
    $refAsm = Join-Path $RefDir 'Assembly-CSharp.dll'
    $need = $Refs -or -not (Test-Path -LiteralPath $refAsm)
    if (-not $need -and (Get-Item -LiteralPath $gameAsm).LastWriteTime -gt (Get-Item -LiteralPath $refAsm).LastWriteTime) {
        Write-Host '   El juego se ha actualizado desde la última vez.'
        $need = $true
    }
    if ($need) {
        $cecil = Find-Cecil $cfg.Target $cfg.Game
        if (-not $cecil) { Fail 'No encuentro Mono.Cecil.dll de BepInEx (ni junto al mod ni en la carpeta del juego).' }
        Write-Host '   Generando referencias (puede tardar un poco)...'
        & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'make-reflibs.ps1') -Game $cfg.Game -Out $RefDir -Cecil $cecil
        if ($LASTEXITCODE -ne 0) { Fail 'No se pudieron generar las referencias del juego (mira el mensaje de arriba).' }
    }
    Ok 'Referencias listas'

    Step 'Compilando'
    & dotnet build $Proj -c Release -nologo -v minimal "-p:SilksongRefDir=$RefDir"
    if ($LASTEXITCODE -ne 0) { Fail 'La compilación ha fallado (mira los errores de arriba).' }
    $dll = Join-Path $Out 'Godhome.dll'
    if (-not (Test-Path -LiteralPath $dll)) { Fail "No encuentro el resultado: $dll" }
    Ok 'Godhome.dll compilado'

    Step 'Instalando'
    $t = $cfg.Target
    Copy-Item -LiteralPath $dll -Destination $t -Force
    $pdb = Join-Path $Out 'Godhome.pdb'
    if (Test-Path -LiteralPath $pdb) { Copy-Item -LiteralPath $pdb -Destination $t -Force }
    foreach ($c in @(
            @{ From = 'src\Godhome\languages'; To = 'languages'; Filter = '*.json' },
            @{ From = 'data'; To = 'data'; Filter = '*.json' },
            @{ From = 'src\Godhome\music'; To = 'music'; Filter = '*.mp3' })) {
        $dst = Join-Path $t $c.To
        New-Item -ItemType Directory -Force -Path $dst | Out-Null
        Get-ChildItem -LiteralPath (Join-Path $Root $c.From) -Filter $c.Filter -File | Copy-Item -Destination $dst -Force
    }
    Ok "Copiado en $t"
    Write-Host ''
    Write-Host 'Listo. Abre el juego (desde tu gestor de mods si usas uno) para probarlo.' -ForegroundColor Green
    exit 0
} catch {
    Write-Host ''
    Write-Host "ERROR: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
