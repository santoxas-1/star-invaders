# Синхронизация баланса Star Invaders:
#   По умолчанию (Excel-first): balance/csv/*.csv -> SpaceInvaders/Resources/Balance/*.json -> balance/*.md
#   С флагом -FromJson:         SpaceInvaders/Resources/Balance/*.json -> balance/csv/*.csv + balance/*.md

param(
    [switch]$FromJson
)

$ErrorActionPreference = 'Stop'
$pyScript = Join-Path $PSScriptRoot 'sync_balance.py'

if ($FromJson) {
    python $pyScript --from-json
} else {
    python $pyScript
}
