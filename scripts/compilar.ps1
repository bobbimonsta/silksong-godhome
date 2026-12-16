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
. (Join-Path $PSScriptRoot 'comun.ps1')
$ConfigPath = Join-Path $PSScriptRoot 'compilar.local.json'

function Choose([string]$question, [string[]]$labels, [object[]]$values) {
    Write-Host $question
    for ($i = 0; $i -lt $labels.Count; $i++) { Write-Host ("   {0}) {1}" -f ($i + 1), $labels[$i]) }
    while ($true) {
        $a = Read-Host 'Número'
        $n = 0
        if ([int]::TryParse($a, [ref]$n) -and $n -ge 1 -and $n -le $labels.Count) { return $values[$n - 1] }
    }
}

function Find-Game {
    $found = Get-GameCandidates
    if ($found.Count -eq 1) { return $found[0] }
    if ($found.Count -gt 1) { return (Choose 'He encontrado el juego en varias carpetas. ¿Cuál uso?' $found $found) }
    while ($true) {
        $p = (Read-Host 'No encuentro el juego. Pega la ruta de la carpeta de Hollow Knight Silksong').Trim('"', ' ')
        if (Test-GameDir $p) { return $p }
        Write-Host "   En esa carpeta no está $ExeName." -ForegroundColor Yellow
    }
}

# Carpetas donde ya está instalado el mod (con Godhome.dll) dentro de un BepInEx\plugins.
function Find-Targets([string]$game) {
    $places = @(@{ Name = 'Carpeta del juego'; Root = [IO.Path]::Combine($game, 'BepInEx\plugins'); Kind = 'game' })
    foreach ($m in Get-ManagerRoots) { $places += @{ Name = $m.Name; Root = $m.Root; Kind = 'manager' } }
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

try {
    Step 'Comprobaciones'
    if (Get-Process -Name 'Hollow Knight Silksong' -ErrorAction SilentlyContinue) { Fail 'El juego está abierto. Ciérralo y vuelve a ejecutar compilar.bat.' }
    Assert-DotnetSdk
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
    Update-RefLibs $cfg.Game (Find-Cecil $cfg.Game $cfg.Target) $Refs.IsPresent
    Ok 'Referencias listas'

    Step 'Compilando'
    $dll = Invoke-Build
    Ok 'Godhome.dll compilado'

    Step 'Instalando'
    $t = $cfg.Target
    Copy-Item -LiteralPath $dll -Destination $t -Force
    $pdb = Join-Path $BuildOut 'Godhome.pdb'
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
