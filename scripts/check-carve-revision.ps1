# [Godhome] 打包前的检查：石像的雕法改了，StatueCarver.CarveRevision 有没有跟着加 1（0.25.4）。
# 玩家的石像缓存只按这个编号分，不再按模组版本分。改了雕法却没加，玩家看到的还是旧石像。
# 记录在 scripts\carve-revision.txt：编号 + 雕刻代码的摘要（StatueCarver.cs、StatueStone.cs、Tk2dArt.cs，不算注释、空行、缩进）。
# 用法：powershell -File scripts\check-carve-revision.ps1 [-Update]
#   对不上时：雕出来的样子会变，就先把 CarveRevision 加 1；然后加 -Update 重新记。
param([switch]$Update)
$ErrorActionPreference = 'Stop'
$mode = Join-Path (Split-Path $PSScriptRoot -Parent) 'src/Godhome/Mode'
$record = Join-Path $PSScriptRoot 'carve-revision.txt'

$code = foreach ($f in 'StatueCarver.cs', 'StatueStone.cs', 'Tk2dArt.cs') {
    [IO.File]::ReadAllLines((Join-Path $mode $f), [Text.Encoding]::UTF8) | ForEach-Object { $_.Trim() } |
        Where-Object { $_ -and -not $_.StartsWith('//') -and $_ -notmatch 'const int CarveRevision' }
}
$sha = [Security.Cryptography.SHA256]::Create()
try { $digest = [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes(($code -join "`n")))).Replace('-', '').ToLowerInvariant() } finally { $sha.Dispose() }
$m = [regex]::Match([IO.File]::ReadAllText((Join-Path $mode 'StatueCarver.cs'), [Text.Encoding]::UTF8), 'const int CarveRevision = (\d+);')
if (-not $m.Success) { throw '[Godhome] StatueCarver.cs 里找不到 CarveRevision' }
$now = "$($m.Groups[1].Value) $digest"

if ($Update) {
    [IO.File]::WriteAllText($record, "$now`n", (New-Object Text.UTF8Encoding $false))
    "[Godhome] 雕法编号已记下 / carve revision recorded: $now"
    return
}
$was = if (Test-Path -LiteralPath $record) { [IO.File]::ReadAllText($record).Trim() } else { '-' }
if ($was -ne $now) {
    throw "[Godhome] 雕刻代码和记录对不上（记录 / recorded $was，现在 / now $now）。雕出来的样子会变，就先把 StatueCarver.CarveRevision 加 1；然后运行 scripts\check-carve-revision.ps1 -Update"
}
"[Godhome] 雕法编号 / carve revision $($m.Groups[1].Value)：和记录一致 / matches the record"
