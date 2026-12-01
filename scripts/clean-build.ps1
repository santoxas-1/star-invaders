# Очистка пересобираемых артефактов сборки (bin, obj, out, .mSYM).
# Исходный код, ресурсы и APK/ не затрагиваются.

param(
    [switch]$IncludeProbe
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

$targets = @(
    (Join-Path $root 'out'),
    (Join-Path $root 'SpaceInvaders\bin'),
    (Join-Path $root 'SpaceInvaders\obj'),
    (Join-Path $root 'SpaceInvaders.Android\bin'),
    (Join-Path $root 'SpaceInvaders.Android\obj')
)

if ($IncludeProbe) {
    $targets += (Join-Path $root '_probe')
}

$freedBytes = 0
foreach ($dir in $targets) {
    if (Test-Path $dir) {
        $size = (Get-ChildItem $dir -Recurse -Force -File -ErrorAction SilentlyContinue | Measure-Object -Property Length -Sum).Sum
        $freedBytes += [int64]$size
        Remove-Item $dir -Recurse -Force
        Write-Host ("Удалено: {0} ({1:N1} МБ)" -f $dir.Replace($root + '\', ''), ($size / 1MB))
    }
}

Write-Host ("Готово. Освобождено: {0:N1} МБ" -f ($freedBytes / 1MB))
