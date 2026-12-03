# Установка локальных Git-хуков из каталога .githooks/
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$hookFile = Join-Path $root '.githooks\pre-commit'

if (-not (Test-Path $hookFile)) {
    throw "Файл хука не найден: $hookFile"
}

$rawBytes = [System.IO.File]::ReadAllBytes($hookFile)
for ($i = 0; $i -lt $rawBytes.Length - 1; $i++) {
    if ($rawBytes[$i] -eq 13 -and $rawBytes[$i + 1] -eq 10) {
        throw "Файл .githooks/pre-commit содержит CRLF. Пересохраните его с LF."
    }
}

git -C $root config core.hooksPath .githooks
if ($LASTEXITCODE -ne 0) {
    throw "Не удалось настроить core.hooksPath"
}

$configured = (git -C $root config --get core.hooksPath).Trim()
Write-Host "Git-хуки активированы: core.hooksPath = $configured"
