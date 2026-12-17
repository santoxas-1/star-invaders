# Публикация подрелиза в GitHub Releases и ротация последних 5 подрелизов.
# Основные релизы вида v0.1, v0.2, v0.3, v0.6 не удаляются никогда.
# Подрелизы вида 0.<chat>0<build> (например, 0.602, 0.605) хранятся в количестве не более 5
# как локально в APK/, так и в GitHub Releases.

param(
    [int]$KeepCount = 5,
    [string]$Notes = '',
    [string]$NotesFile = '',
    [switch]$Build,
    [switch]$PruneOnly,
    [switch]$DryRun,
    [switch]$SkipDocsCheck
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$apkDir = Join-Path $root 'APK'
$versionPath = Join-Path $root 'version.json'
$msbuildCandidates = @(
    'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe',
    'D:\visualstudio22\MSBuild\Current\Bin\MSBuild.exe'
)
$msbuildPath = $msbuildCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $msbuildPath) { $msbuildPath = $msbuildCandidates[0] }
$javaSdkDir = 'C:\Program Files (x86)\Android\openjdk\jdk-17.0.14'

function Parse-SubReleaseVersion([string]$text) {
    # Матчим только подрелизы формата 0.<chat>0<build> (не матчим 0.1, 0.2, 0.6)
    if ($text -match '^v?0\.([1-9]\d*)0(\d+)$') {
        return [PSCustomObject]@{
            Chat = [int]$Matches[1]
            Build = [int]$Matches[2]
            SortKey = ([int64]$Matches[1] * 1000000L) + [int64]$Matches[2]
        }
    }
    return $null
}

$state = Get-Content $versionPath -Raw -Encoding UTF8 | ConvertFrom-Json
$ver = "0.$($state.chat)0$($state.build)"
$tag = "v$ver"
$apkPath = Join-Path $apkDir "SpaceInvaders_$ver.apk"

Push-Location $root
try {
    if (-not $PruneOnly -and -not $SkipDocsCheck) {
        $syncDocsScript = Join-Path $PSScriptRoot 'sync-docs.ps1'
        if ((Test-Path $syncDocsScript) -and ((Get-Command python -ErrorAction SilentlyContinue) -or (Get-Command python3 -ErrorAction SilentlyContinue))) {
            Write-Host "Проверяем актуальность документации (sync-docs.ps1 -Check)..."
            & powershell -ExecutionPolicy Bypass -File $syncDocsScript -Check
            if ($LASTEXITCODE -ne 0) {
                throw "Проверка документации не пройдена. Запустите scripts\sync-docs.ps1 перед публикацией."
            }
        }
    }

    if ($Build -and -not $PruneOnly) {
        if (-not (Test-Path $msbuildPath)) {
            throw "MSBuild не найден: $msbuildPath"
        }
        $androidProj = Join-Path $root 'SpaceInvaders.Android\SpaceInvaders.Android.csproj'
        Write-Host "Собираем и подписываем Release APK для версии $ver..."
        if (-not $DryRun) {
            & $msbuildPath $androidProj /t:Restore,SignAndroidPackage /p:Configuration=Release "/p:JavaSdkDirectory=$javaSdkDir" /v:m
            if ($LASTEXITCODE -ne 0) {
                throw "Сборка APK завершилась с кодом $LASTEXITCODE"
            }

            $signedApk = Join-Path $root 'SpaceInvaders.Android\bin\Release\com.companyname.spaceinvaders-Signed.apk'
            if (-not (Test-Path $signedApk)) {
                throw "Подписанный APK не найден: $signedApk"
            }

            if (-not (Test-Path $apkDir)) {
                New-Item -ItemType Directory -Path $apkDir | Out-Null
            }
            Copy-Item $signedApk $apkPath -Force
            Write-Host "APK скопирован: $apkPath"
        }
    }

    if (-not $PruneOnly) {
        if (-not (Test-Path $apkPath)) {
            throw "APK не найден: $apkPath"
        }

        $prevPref = $ErrorActionPreference
        $ErrorActionPreference = 'Continue'
        $null = gh release view $tag 2>&1
        $existsCode = $LASTEXITCODE
        $ErrorActionPreference = $prevPref

        if ($existsCode -eq 0) {
            Write-Host "Релиз $tag уже существует на GitHub — обновляем ассет $apkPath"
            if (-not $DryRun) {
                gh release upload $tag $apkPath --clobber
                if ($LASTEXITCODE -ne 0) { throw "Ошибка gh release upload (код $LASTEXITCODE)" }
            }
        } else {
            Write-Host "Создаём подрелиз $tag на GitHub..."
            if (-not $DryRun) {
                $title = "Star Invaders v$ver"
                $releaseNotes = if ($Notes) {
                    "## Что изменилось`n`n$Notes`n`n---`n*Сборка ``$ver`` (``arm64-v8a``)*"
                } else {
                    "## Что изменилось`n`n- Плановая сборка ``$ver`` (``arm64-v8a``)"
                }
                if ($NotesFile -and (Test-Path $NotesFile)) {
                    gh release create $tag $apkPath --title $title --notes-file $NotesFile --target master
                } else {
                    gh release create $tag $apkPath --title $title --notes $releaseNotes --target master
                }
                if ($LASTEXITCODE -ne 0) { throw "Ошибка gh release create (код $LASTEXITCODE)" }
            }
        }
    }

    # 1. Локальная ротация в APK/ (только файлы SpaceInvaders_0.<chat>0<build>.apk)
    if (Test-Path $apkDir) {
        $localSubs = Get-ChildItem $apkDir -Filter 'SpaceInvaders_*.apk' -File | ForEach-Object {
            if ($_.BaseName -match '^SpaceInvaders_(.+)$') {
                $parsed = Parse-SubReleaseVersion $Matches[1]
                if ($parsed) {
                    [PSCustomObject]@{ File = $_; SortKey = $parsed.SortKey }
                }
            }
        } | Sort-Object SortKey -Descending

        $toDeleteLocal = $localSubs | Select-Object -Skip $KeepCount
        foreach ($item in $toDeleteLocal) {
            Write-Host "Удаляем старый локальный подрелиз: $($item.File.Name)"
            if (-not $DryRun) {
                Remove-Item $item.File.FullName -Force
            }
        }
    }

    # 2. Ротация подрелизов на GitHub Releases (основные v0.1, v0.2, v0.6 не трогаем)
    $ghJsonRaw = gh release list --limit 100 --json tagName
    if ($LASTEXITCODE -ne 0) { throw "Ошибка gh release list (код $LASTEXITCODE)" }
    $ghJson = $ghJsonRaw | ConvertFrom-Json
    $remoteSubs = $ghJson | ForEach-Object {
        $parsed = Parse-SubReleaseVersion $_.tagName
        if ($parsed) {
            [PSCustomObject]@{ Tag = $_.tagName; SortKey = $parsed.SortKey }
        }
    } | Sort-Object SortKey -Descending

    $toDeleteRemote = $remoteSubs | Select-Object -Skip $KeepCount
    foreach ($item in $toDeleteRemote) {
        Write-Host "Удаляем старый подрелиз на GitHub: $($item.Tag)"
        if (-not $DryRun) {
            gh release delete $item.Tag --yes --cleanup-tag
            if ($LASTEXITCODE -ne 0) { throw "Ошибка gh release delete (код $LASTEXITCODE)" }
        }
    }

    Write-Host "Готово. Актуально подрелизов (лимит $KeepCount): локально и на GitHub."
}
finally {
    Pop-Location
}
