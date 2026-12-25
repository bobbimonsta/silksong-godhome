# [Godhome] 每个 Boss 版本都要有一张画好的石像（src/Godhome/statues/*.png，表在 data/statues.json）。
# 少了的话，那一尊会退回在游戏里现雕，样子和别的不一样。加新 Boss 或改 bosses.json 的 statueArt / journal 之后跑一次。
# 用法：powershell -File scripts\check-statues.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$utf8 = [Text.Encoding]::UTF8
$table = [IO.File]::ReadAllText((Join-Path $root 'data/statues.json'), $utf8) | ConvertFrom-Json
$bosses = [IO.File]::ReadAllText((Join-Path $root 'data/bosses.json'), $utf8) | ConvertFrom-Json
$list = if ($bosses -is [array]) { $bosses } else { $bosses.bosses }
$keys = @{}
foreach ($p in $table.PSObject.Properties) { $keys[$p.Name] = $p.Value.file }
$bad = @()
foreach ($b in $list) {
    # 和 Sanctum.ArtCandidates 一样的键
    $want = @(@($b.statueArt) + @($b.journal) | Where-Object { $_ } | ForEach-Object { if ($_ -match '^(tk2d|pair):') { $_ } else { "journal:$_" } }) + "display:$($b.name.zh)/$($b.name.en)"
    if (-not ($want | Where-Object { $keys.ContainsKey($_) })) { $bad += "$($b.id) 没有画好的石像 / has no statue picture: $($want -join ', ')" }
    elseif (-not $keys.ContainsKey($want[0])) { $bad += "$($b.id) 首选的画没有图 / the preferred art has no picture: $($want[0])" }
}
$files = @(Get-ChildItem (Join-Path $root 'src/Godhome/statues') -Filter *.png -File | ForEach-Object Name)
foreach ($k in $keys.Keys) { if ($files -notcontains $keys[$k]) { $bad += "$k 的文件不在 / file missing: $($keys[$k])" } }
foreach ($f in $files) { if (@($keys.Values) -notcontains $f) { $bad += "$f 不在 statues.json 里 / not in statues.json" } }
if ($bad.Count) { $bad; throw "[Godhome] 石像的图对不上 / statue pictures do not match: $($bad.Count)" }
"[Godhome] 石像的图齐了 / statue pictures complete: $($files.Count) 张，$(@($list).Count) 个版本 / variants"