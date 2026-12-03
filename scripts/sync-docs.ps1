# Автосинхронизация и проверка документации Star Invaders из кода.
# Примеры:
#   powershell -ExecutionPolicy Bypass -File scripts\sync-docs.ps1
#   powershell -ExecutionPolicy Bypass -File scripts\sync-docs.ps1 -Check
#   powershell -ExecutionPolicy Bypass -File scripts\sync-docs.ps1 -SyncBalanceFromJson

param(
    [switch]$Check,
    [switch]$SyncBalanceFromJson
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$py = (Get-Command python -ErrorAction SilentlyContinue)
if (-not $py) {
    $py = (Get-Command python3 -ErrorAction SilentlyContinue)
}
if (-not $py) {
    throw 'Python не найден в PATH. Установите Python 3 для запуска sync_docs.py.'
}

Push-Location $root
try {
    if ($SyncBalanceFromJson -and -not $Check) {
        & $py.Source (Join-Path $PSScriptRoot 'sync_balance.py') --from-json
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }

    $scriptArgs = @((Join-Path $PSScriptRoot 'sync_docs.py'))
    if ($Check) {
        $scriptArgs += '--check'
    }

    & $py.Source @scriptArgs
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
