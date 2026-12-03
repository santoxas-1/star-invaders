# SETUP.md — факты о машине и команды проверки

Всё проверено на машине автора `2026-11-26`. Пути взяты с его компьютера — на другой машине сверяйся с реальностью и правь этот файл.

---

## 1. Visual Studio

| Факт | Значение |
|------|----------|
| Продукт | Visual Studio **Community 2022** |
| Версия | **17.14.45** (установочная `17.14.37906.3`) |
| Путь | `C:\Program Files\Microsoft Visual Studio\2022\Community` |
| Канал | `VisualStudio.17.Release` |

**Почему именно 17.14:** Xamarin закрыт 1 мая 2024 и удалён из установщиков после 17.14. В 17.14 он ещё доступен как необязательный компонент `Component.Xamarin` («Xamarin (не поддерживается)») внутри нагрузки «Разработка с помощью .NET Multi-Platform App UI». Обновлять VS нельзя (`AGENTS/AGENTS.md` R1).

Нужные компоненты: `Microsoft.VisualStudio.Workload.NetCrossPlat` (MAUI + `.NET MAUI` + `Component.Xamarin`) и «Настройка пакета SDK для Android».

---

## 2. Xamarin

| Факт | Значение |
|------|----------|
| Xamarin.Android | **13.2.2** (`...\MSBuild\Xamarin\Android\Version`) |
| Целевой фреймворк | `MonoAndroid,Version=v13.0` → API 33 |
| Шаблоны | лежат расширением (`Extensions\Xamarin\Templates\...`), а не в `Common7\IDE\ProjectTemplates` |

Актуальные пакеты проекта (`SpaceInvaders.csproj`, не обновлять `Xamarin.Forms` и `Xamarin.Essentials`):

<!-- AUTO-DOCS:START agents-setup-packages -->
| Пакет | Версия |
|---|---|
| `Xamarin.Forms` | `5.0.0.2196` |
| `Xamarin.Essentials` | `1.7.0` |
| `SkiaSharp.Views.Forms` | `2.88.8` |
| `CommunityToolkit.Mvvm` | `8.2.2` |
| `Microsoft.Extensions.DependencyInjection` | `8.0.0` |
| `sqlite-net-pcl` | `1.9.172` |
| `SQLitePCLRaw.bundle_green` | `2.1.8` |
<!-- AUTO-DOCS:END -->

---

## 3. Android SDK — их два, не путать

### 3.1 Тот, которым собирает Xamarin

```
C:\Program Files (x86)\Android\android-sdk
├── platforms\      android-33, android-34, android-35
├── build-tools\    32.0.0            единственная версия
├── platform-tools\ adb.exe
└── cmdline-tools\  12.0, 7.0         avdmanager, sdkmanager
```

### 3.2 Тот, где живёт эмулятор

```
C:\Users\20051\AppData\Local\Android\Sdk
├── emulator\       emulator.exe      единственный эмулятор на машине
├── platform-tools\ adb.exe
└── system-images\  android-28\google_apis\x86_64
```

Вывод: **бинарник эмулятора только во втором SDK**, а `adb` из любого достучится до устройства.

---

## 4. JDK

| JDK | Путь | Годится? |
|-----|------|----------|
| Microsoft OpenJDK 17.0.14 | `C:\Program Files (x86)\Android\openjdk\jdk-17.0.14` | **да, единственный** |
| Oracle JDK 22.0.2 | `C:\Program Files\Java\jdk-22` | нет, `XA0030` |
| JRE 1.8.0_51 | `C:\Program Files\Java\jre1.8.0_51` | нет, это JRE |
| JDK 8u302 | `C:\Program Files\Android\jdk\jdk-8.0.302.8-hotspot` | нет, слишком старый |

`PATH` содержит оракуловские `javapath`, поэтому VS находит не тот Java. Это нормально, `PATH` не правим.

JDK пинится в двух местах (оба обязательны):

1. В `SpaceInvaders.Android.csproj`:
   ```xml
   <JavaSdkDirectory>C:\Program Files (x86)\Android\openjdk\jdk-17.0.14</JavaSdkDirectory>
   ```
2. В VS: «Средства» → «Параметры» → «Xamarin» → «Параметры Android» → «Расположение JDK».

---

## 5. Эмуляторы

| AVD | Что это | Правило |
|-----|---------|---------|
| `pixel_5_-_api_28` | Pixel 5, x86_64, Google APIs, Android 9 / API 28, 1 ГБ, 1080×2340, `emulator-5554` | **работаем на нём** |
| `New_Device_2` | создан Android Studio, 1920×720, 2 ГБ | **не трогать** (R2), VS показывает его с «Ошибкой» |

---

## 6. Карта решения

```
SpaceInvaders.sln
├── SpaceInvaders\                 общий проект netstandard2.0
│   ├── App.xaml / App.xaml.cs
│   ├── Models\ ViewModels\ Views\ Services\ Rendering\ Controls\
│   └── Resources\ Balance, Images, Strings
├── SpaceInvaders.Android\         Android-хед v13.0
│   ├── JavaSdkDirectory — путь к JDK 17
│   ├── MainActivity.cs            клавиатура и жизненный цикл
│   └── Properties\AndroidManifest.xml
└── SpaceInvaders.Tests\           модульные тесты MSTest (net8.0)
```

Пакет приложения: `com.companyname.spaceinvaders`.

---

## 7. Сборка, тесты, очистка и релизы из командной строки

```powershell
$msb = "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
$root = "C:\Users\20051\Desktop\РМП\Project"

# прогон модульных тестов
dotnet test "$root\SpaceInvaders.Tests\SpaceInvaders.Tests.csproj"

# проверка компиляции решения (обязательно .sln с -restore -nr:false по R11)
& $msb "$root\SpaceInvaders.sln" -restore -nr:false `
  -t:Build -p:Configuration=Debug `
  -p:JavaSdkDirectory="C:\Program Files (x86)\Android\openjdk\jdk-17.0.14" -v:m
```

### 7.1 Автосинхронизация документации и Git-хуки (`R12`)

```powershell
# обновить авто-секции (версия, классы, пакеты, тесты, wiki) в docs/ и AGENTS/
powershell -ExecutionPolicy Bypass -File "$root\scripts\sync-docs.ps1"

# проверить актуальность документации, версий, balance/*.md и всех ссылок
powershell -ExecutionPolicy Bypass -File "$root\scripts\sync-docs.ps1 -Check"

# подключить локальный git pre-commit хук (.githooks/pre-commit)
powershell -ExecutionPolicy Bypass -File "$root\scripts\install-git-hooks.ps1"
```

Очистка пересобираемого кэша (`out/`, `bin/`, `obj/`):

```powershell
powershell -ExecutionPolicy Bypass -File "$root\scripts\clean-build.ps1"
```

В `SpaceInvaders.Android.csproj` для `Release` отключены `DebugSymbols` и `AndroidManagedSymbols`, а перед сборкой запускается target `CleanStaleMsym`, чтобы папки `.mSYM` не копились.

Инкремент версии, обновление `CHANGELOG.md`, сборка подписанного Release APK и публикация подрелиза в GitHub Releases (обязательно после каждой правки кода/UI/ресурсов в `master`; для подрелиза — 1–2 строки через `-Notes`, для крупной вехи — шаблон через `-NotesFile`):

```powershell
powershell -ExecutionPolicy Bypass -File "$root\scripts\bump-version.ps1" -Next
git add -A; git commit -m "chore(release): выпуск сборки 0.<chat>0<build>"; git push origin master
powershell -ExecutionPolicy Bypass -File "$root\scripts\publish-release.ps1" -Build -Notes "Краткое описание сборки по-русски"
# синхронизировать последнюю версию на эмулятор pixel_5_-_api_28 (x86_64):
powershell -ExecutionPolicy Bypass -File "$root\scripts\install-emulator.ps1"
```

> **Почему для эмулятора нужен отдельный скрипт:** релизный APK в GitHub Releases собирается под `arm64-v8a` (телефоны вроде Huawei Pura 70), а эмулятор `pixel_5_-_api_28` работает на `x86_64`. Скрипт `install-emulator.ps1` собирает подписанный `x86_64` APK в `bin\EmulatorRelease\` (не затирая `arm64-v8a` в `APK/`) и обновляет установленную версию через `adb install -r`.

Проверить, какой JDK реально подхватился:

```powershell
& $msb "C:\Users\20051\Desktop\РМП\Project\SpaceInvaders.Android\SpaceInvaders.Android.csproj" -getProperty:JavaSdkDirectory -nologo
```

Установку на эмулятор делает Visual Studio (подпись debug-ключом). Неподписанный apk из CLI ставить нельзя (`TROUBLESHOOTING.md` §D3).

---

## 8. Запуск из GUI (путь пользователя)

1. Открыть `C:\Users\20051\Desktop\РМП\Project\SpaceInvaders.sln`.
2. Панель: проект **`SpaceInvaders.Android`**, **`Any CPU`**, устройство **`pixel_5_-_api_28`**.
3. «Сборка» → «Пересобрать решение» (Ctrl+Alt+F7), ждать 0 ошибок.
4. **F5**, ждать `Deploying` в «Выводе».

Если эмулятор не запущен: «Средства» → «Android» → «Диспетчер устройств Android» → `pixel_5_-_api_28` → «Запуск».

---

## 9. Проверка приложения агентом (adb + uiautomator)

Агент проверяет сам, не по словам пользователя. Всё ниже проверено на `pixel_5_-_api_28`.

```powershell
$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
$emu = "$env:LOCALAPPDATA\Android\Sdk\emulator\emulator.exe"
```

### 9.1 Запуск эмулятора

```powershell
Start-Process $emu -ArgumentList '-avd','pixel_5_-_api_28','-no-snapshot-load'
& $adb wait-for-device
while ((& $adb shell getprop sys.boot_completed).Trim() -ne '1') { Start-Sleep -Seconds 3 }
& $adb devices
```

Если `adb devices` уже показывает `emulator-5554` — второй эмулятор не запускать.

### 9.2 Запуск приложения

```powershell
& $adb shell pm list packages | Select-String 'spaceinvaders'
& $adb shell monkey -p com.companyname.spaceinvaders -c android.intent.category.LAUNCHER 1
& $adb shell am force-stop com.companyname.spaceinvaders
```

Точный launcher-activity спрашивать у устройства:

```powershell
& $adb shell cmd package resolve-activity --brief com.companyname.spaceinvaders
```

### 9.3 Скриншот

```powershell
& $adb shell screencap -p /sdcard/s1.png
& $adb pull /sdcard/s1.png "C:\Users\20051\Desktop\РМП\Project\_probe\s1.png"
```

`adb pull` пишет прогресс в stderr — PowerShell показывает это как ошибку, но файл копируется.

### 9.4 Дерево UI

```powershell
& $adb shell uiautomator dump /sdcard/ui1.xml
& $adb pull /sdcard/ui1.xml "C:\Users\20051\Desktop\РМП\Project\_probe\ui1.xml"

[xml]$ui = Get-Content "...\ui1.xml" -Encoding UTF8
$ui.SelectNodes('//node') | ForEach-Object {
    if ($_.text -or $_.'content-desc') {
        [pscustomobject]@{ text = if($_.text){$_.text}else{$_.'content-desc'}; bounds = $_.bounds; enabled = $_.enabled }
    }
} | Format-Table -AutoSize
```

Холст SkiaSharp в дереве UI не даёт текста — для игрового поля единственный надёжный способ проверки **скриншоты** и логика в коде.

### 9.5 Тапы, свайпы, клавиши

```powershell
& $adb shell input tap 540 2000
& $adb shell input swipe 540 1600 540 400 300
& $adb shell input keyevent 4        # BACK
& $adb shell input keyevent 3        # HOME
& $adb shell input keyevent 66       # ENTER/огонь
```

Координаты брать из свежего `uiautomator dump`, не хардкодить.

### 9.6 Проверка сна/пробуждения (нужно для черновика)

```powershell
& $adb shell input keyevent 3                       # HOME → OnSleep
& $adb shell am start -n <pkg>/<activity> -f 0x20000000   # та же задача на передний план → OnResume
& $adb shell dumpsys activity activities | Select-String 'mResumedActivity'
```

`monkey` для возврата не годится: может создать новый Activity и обнулить состояние.

---

## 10. Проверка того, что видит пользователь

Приложение установлено, но закрыто — запуск без VS:

```powershell
& $adb shell monkey -p com.companyname.spaceinvaders -c android.intent.category.LAUNCHER 1
```

Затем скриншот (§9.3) и смотреть картинку через `read_image`.

---

## 11. Git-команды для агентов и командной работы

Корень Git-репозитория — `C:\Users\20051\Desktop\РМП\Project`.

### 11.1 Синхронизация перед началом работы
```powershell
$repo = "C:\Users\20051\Desktop\РМП\Project"
git -C $repo fetch origin
git -C $repo checkout master
git -C $repo pull origin master
```

### 11.2 Создание ветки задачи
```powershell
git -C $repo checkout -b feature/<имя-ветки>
```

### 11.3 Непрерывная фиксация (после каждого шага / действия)
```powershell
git -C $repo add -A
git -C $repo commit -m "<действие по-русски или Conventional Commit>"
git -C $repo push -u origin feature/<имя-ветки>
```

### 11.4 Проверка сборки перед слиянием
```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\amd64\MSBuild.exe" "$repo\SpaceInvaders.sln" -restore -nr:false /t:Build /p:Configuration=Debug /v:m
```

### 11.5 Слияние в master после завершения и проверки задачи
```powershell
git -C $repo checkout master
git -C $repo pull origin master
git -C $repo merge feature/<имя-ветки>
git -C $repo push origin master
```
