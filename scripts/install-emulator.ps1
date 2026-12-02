# Сборка подписанного x86_64 APK и установка актуальной версии на эмулятор pixel_5_-_api_28.
# Не перезаписывает arm64-v8a сборку в bin/Release и APK/.

param(
    [switch]$StartEmulator,
    [switch]$Launch
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$versionPath = Join-Path $root 'version.json'
$msbuildPath = 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe'
$javaSdkDir = 'C:\Program Files (x86)\Android\openjdk\jdk-17.0.14'
$adb = Join-Path $env:LOCALAPPDATA 'Android\Sdk\platform-tools\adb.exe'
$emulatorExe = Join-Path $env:LOCALAPPDATA 'Android\Sdk\emulator\emulator.exe'
$packageName = 'com.companyname.spaceinvaders'

$state = Get-Content $versionPath -Raw -Encoding UTF8 | ConvertFrom-Json
$ver = "0.$($state.chat)0$($state.build)"
$expectedCode = ([int]$state.chat * 10000) + [int]$state.build

if (-not (Test-Path $adb)) {
    throw "adb не найден: $adb"
}

function Get-RunningEmulatorId {
    $lines = & $adb devices | Select-String '^(emulator-\d+)\s+device$'
    foreach ($line in $lines) {
        return $line.Matches[0].Groups[1].Value
    }
    return $null
}

$emuId = Get-RunningEmulatorId
if (-not $emuId -and $StartEmulator) {
    if (-not (Test-Path $emulatorExe)) {
        throw "emulator.exe не найден: $emulatorExe"
    }
    Write-Host "Запускаем AVD pixel_5_-_api_28..."
    Start-Process $emulatorExe -ArgumentList '-avd', 'pixel_5_-_api_28', '-no-snapshot-load'
    & $adb wait-for-device
    while ((& $adb shell getprop sys.boot_completed).Trim() -ne '1') {
        Start-Sleep -Seconds 3
    }
    $emuId = Get-RunningEmulatorId
}

if (-not $emuId) {
    Write-Host "Запущенный эмулятор не обнаружен (используйте -StartEmulator для запуска pixel_5_-_api_28)."
    exit 0
}

if (-not (Test-Path $msbuildPath)) {
    throw "MSBuild не найден: $msbuildPath"
}

$androidProj = Join-Path $root 'SpaceInvaders.Android\SpaceInvaders.Android.csproj'
$emuOutDir = Join-Path $root 'SpaceInvaders.Android\bin\EmulatorRelease\'
Write-Host "Собираем подписанный x86_64 APK для эмулятора ($emuId), версия $ver (code $expectedCode)..."

& $msbuildPath $androidProj `
    /t:Restore,SignAndroidPackage `
    /p:Configuration=Release `
    /p:AndroidSupportedAbis=x86_64 `
    "/p:OutputPath=$emuOutDir" `
    "/p:JavaSdkDirectory=$javaSdkDir" `
    /v:m

if ($LASTEXITCODE -ne 0) {
    throw "Сборка x86_64 APK завершилась с кодом $LASTEXITCODE"
}

$signedApk = Join-Path $emuOutDir "$packageName-Signed.apk"
if (-not (Test-Path $signedApk)) {
    throw "Подписанный x86_64 APK не найден: $signedApk"
}

Write-Host "Устанавливаем на $emuId (с сохранением данных)..."
$installOut = & $adb -s $emuId install -r $signedApk 2>&1
if ($LASTEXITCODE -ne 0 -or ($installOut -join "`n") -match 'INSTALL_FAILED_UPDATE_INCOMPATIBLE') {
    Write-Host "Предыдущая сборка подписана другим ключом — переустанавливаем с заменой ключа..."
    & $adb -s $emuId uninstall $packageName | Out-Null
    & $adb -s $emuId install $signedApk
    if ($LASTEXITCODE -ne 0) {
        throw "Не удалось установить APK на эмулятор $emuId"
    }
}

$pkgInfo = (& $adb -s $emuId shell dumpsys package $packageName | Select-String 'versionName|versionCode') -join '; '
Write-Host "Готово. На ${emuId}: $pkgInfo"

if ($Launch) {
    & $adb -s $emuId shell am force-stop $packageName
    & $adb -s $emuId shell monkey -p $packageName -c android.intent.category.LAUNCHER 1 | Out-Null
}
