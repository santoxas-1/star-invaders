# Скрипт версий Star Invaders.
#
# Схема (зафиксирована в AGENTS/GIT_WORKFLOW.md, раздел 7):
#   * версия чата      — 0.<chat>            (0.6, 0.7, ... — новый чат = +1)
#   * разделитель     — 0
#   * номер сборки    — <build>              (меняется после каждой правки APK)
#   * полная версия   — 0.<chat>0<build>     (0.601, 0.6012 ...)
#   * versionCode     — <chat>*10000 + <build>
#
# Примеры:
#   powershell -File scripts\bump-version.ps1                 # перечитать version.json и проставить в код
#   powershell -File scripts\bump-version.ps1 -Next           # сборка +1 (после правки APK)
#   powershell -File scripts\bump-version.ps1 -NextChat -Build 1   # новый чат (chat +1, сборка 1)

param(
    [switch]$Next,
    [switch]$NextChat,
    [int]$Build = 0
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$statePath = Join-Path $root 'version.json'
$configPath = Join-Path $root 'SpaceInvaders\Models\GameConfig.cs'
$manifestPath = Join-Path $root 'SpaceInvaders.Android\Properties\AndroidManifest.xml'

$state = Get-Content $statePath -Raw -Encoding UTF8 | ConvertFrom-Json
$chat = [int]$state.chat
$buildNo = [int]$state.build

if ($NextChat) {
    $chat = $chat + 1
    $buildNo = if ($Build -gt 0) { $Build } else { 1 }
} elseif ($Next) {
    $buildNo = $buildNo + 1
} elseif ($Build -gt 0) {
    $buildNo = $Build
}

# Полная версия: 0.<chat>0<build>
$versionName = "0.$chat" + "0$buildNo"
$versionCode = $chat * 10000 + $buildNo

$state.chat = $chat
$state.build = $buildNo
$state | ConvertTo-Json | Set-Content $statePath -Encoding UTF8

# GameConfig.AppVersion
$config = Get-Content $configPath -Raw -Encoding UTF8
$config = [regex]::Replace($config, 'AppVersion = "[^"]*"', "AppVersion = `"$versionName`"")
Set-Content $configPath -Value $config -Encoding UTF8 -NoNewline

# AndroidManifest: versionCode + versionName
$manifest = Get-Content $manifestPath -Raw -Encoding UTF8
$manifest = [regex]::Replace($manifest, 'android:versionCode="\d+"', "android:versionCode=`"$versionCode`"")
$manifest = [regex]::Replace($manifest, 'android:versionName="[^"]*"', "android:versionName=`"$versionName`"")
Set-Content $manifestPath -Value $manifest -Encoding UTF8 -NoNewline

Write-Host "Версия чата: 0.$chat"
Write-Host "Сборка:      $buildNo"
Write-Host "versionName: $versionName"
Write-Host "versionCode: $versionCode"

$syncDocsScript = Join-Path $PSScriptRoot 'sync-docs.ps1'
if ((Test-Path $syncDocsScript) -and ((Get-Command python -ErrorAction SilentlyContinue) -or (Get-Command python3 -ErrorAction SilentlyContinue))) {
    Write-Host "Синхронизируем документацию с новой версией..."
    & powershell -ExecutionPolicy Bypass -File $syncDocsScript
    if ($LASTEXITCODE -ne 0) {
        throw "Ошибка синхронизации документации (sync-docs.ps1, код $LASTEXITCODE)"
    }
}
