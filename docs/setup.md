# Как собрать и запустить

## Что нужно установить

1. **Visual Studio 2022 Community `17.14.x`** (не обновлять поверх 17.14: после 17.14 поддержка Xamarin удалена из установщика, см. [`AGENTS/AGENTS.md`](../AGENTS/AGENTS.md) R1).
   Нужные компоненты: нагрузка **«Разработка с помощью .NET Multi-Platform App UI»** с опцией **«Xamarin (не поддерживается)»** и **«Настройка пакета SDK для Android»**.
   Путь на учебной машине: `C:\Program Files\Microsoft Visual Studio\2022\Community`.
2. **JDK — строго Microsoft OpenJDK 17 (`17.0.14`):**
   путь `C:\Program Files (x86)\Android\openjdk\jdk-17.0.14`.
   > ⚠️ **Не используйте JDK 22 или JRE 1.8 через `PATH`:** с Xamarin.Android 13.2 работает только JDK 17; путь прибит в `SpaceInvaders.Android.csproj` (`JavaSdkDirectory`) и в параметрах Xamarin в VS.
3. **Android SDK:** сборка через `C:\Program Files (x86)\Android\android-sdk` (API 33, `build-tools 32.0.0`), эмулятор живёт в `%LOCALAPPDATA%\Android\Sdk`.

## Эмулятор

На учебной машине уже есть готовый AVD (`x86_64`, API 28, `1080×2340`):

```
pixel_5_-_api_28
```

Запуск и проверка подключения:

```powershell
& "$env:LOCALAPPDATA\Android\Sdk\emulator\emulator.exe" -avd pixel_5_-_api_28
& "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" devices
```

> ⚠️ **AVD `New_Device_2` не трогать** — это старый тестовый эмулятор пользователя.

Быстрая сборка и установка актуальной `x86_64`-версии на запущенный эмулятор (без затирания телефонного `arm64-v8a` APK):

```powershell
powershell -ExecutionPolicy Bypass -File scripts\install-emulator.ps1
```

## Сборка и запуск

1. Открыть `SpaceInvaders.sln` в Visual Studio 2022.
2. Выбрать стартовым проектом `SpaceInvaders.Android`, конфигурацию `Debug | Any CPU` и устройство `pixel_5_-_api_28`.
3. Нажать `F5` (или «Сборка» → «Пересобрать решение»).

Из консоли (через `MSBuild.exe` **обязательно по `.sln` с `-restore -nr:false`**, см. `R11`):

```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\amd64\MSBuild.exe" SpaceInvaders.sln -restore -nr:false /t:Build /p:Configuration=Debug /v:m
```

Запуск модульных тестов (`SpaceInvaders.Tests`, `net8.0`):

```powershell
dotnet test SpaceInvaders.Tests/SpaceInvaders.Tests.csproj
```

Для локальной подписи `Release`-сборки скопируйте `SpaceInvaders.Android/Signing.local.props.example` в `SpaceInvaders.Android/Signing.local.props` и впишите пароли локального ключа (`Signing.local.props` и `*.keystore` находятся в `.gitignore`).

Очистка временного кэша сборки (`out/`, `bin/`, `obj/`):

```powershell
powershell -ExecutionPolicy Bypass -File scripts\clean-build.ps1
```

## Установка на реальный Android-телефон (.apk)

Актуальный пакет игры (`arm64-v8a`) для установки на личный телефон:
- в **[GitHub Releases](https://github.com/santoxas-1/star-invaders/releases)**;
<!-- AUTO-DOCS:START setup-apk-version -->
- локально в папке **`APK/SpaceInvaders_<версия>.apk`** (текущая версия — `SpaceInvaders_0.6037.apk`).
<!-- AUTO-DOCS:END -->

Чтобы установить его на телефон:
1. Перекиньте файл `.apk` на телефон (через Telegram «Избранное», облако или кабель) или обновитесь прямо из игры («О программе» → «Проверить обновления»).
2. Откройте файл на телефоне и подтвердите установку (при необходимости включите «Разрешить установку из неизвестных источников»).
3. При предупреждении Google Play Защиты нажмите «Подробнее» → «Всё равно установить».

Подробная инструкция — в [`../APK/README.md`](../APK/README.md).

## Автообновление документации

Чтобы таблица статусов, список классов, счётчики тестов, версии пакетов и ссылки всегда совпадали с кодом:

```powershell
# Обновить авто-секции в docs/ и AGENTS/ из текущего кода:
powershell -ExecutionPolicy Bypass -File scripts\sync-docs.ps1

# Проверить актуальность документации, версий, balance/*.md и всех ссылок (для CI и хуков):
powershell -ExecutionPolicy Bypass -File scripts\sync-docs.ps1 -Check

# Подключить локальный git pre-commit хук (.githooks/pre-commit):
powershell -ExecutionPolicy Bypass -File scripts\install-git-hooks.ps1
```

## Пакеты (`SpaceInvaders.csproj`)

<!-- AUTO-DOCS:START setup-packages -->
| Пакет | Версия | Зачем |
|---|---|---|
| `Xamarin.Forms` | `5.0.0.2196` | UI-фреймворк (стек XF5, не обновлять) |
| `Xamarin.Essentials` | `1.7.0` | Preferences, жизненный цикл, файлы |
| `SkiaSharp.Views.Forms` | `2.88.8` | Игровой холст `SKCanvasView` и 2D-рендер |
| `CommunityToolkit.Mvvm` | `8.2.2` | `ObservableObject`, `[ObservableProperty]`, команды |
| `Microsoft.Extensions.DependencyInjection` | `8.0.0` | DI-контейнер в `App.xaml.cs` |
| `sqlite-net-pcl` | `1.9.172` | Локальная БД SQLite (`ScoreRecord`, `GameDraft`, `GameSetting`) |
| `SQLitePCLRaw.bundle_green` | `2.1.8` | Нативный SQLite-драйвер под Android и `net8.0` |
<!-- AUTO-DOCS:END -->

## Типовые проблемы

| Симптом | Причина | Что делать |
|---|---|---|
| `APT2260` / `CS0012` при сборке в CLI | Сборка запущена на одном `.csproj` без `-restore` | Собирать только `SpaceInvaders.sln -restore -nr:false` (или прогнать `scripts\clean-build.ps1`) |
| `XA0030` (JDK 22 вместо 17) | Подхватился Oracle JDK из `PATH` | Передать `-p:JavaSdkDirectory="C:\Program Files (x86)\Android\openjdk\jdk-17.0.14"` и проверить настройки Xamarin в VS |
| `INSTALL_FAILED_NO_MATCHING_ABIS` на эмуляторе | Попытка поставить `arm64-v8a` APK на `x86_64` эмулятор | Ставить на эмулятор только через `scripts\install-emulator.ps1` |
| Ошибки XAML (`Border`, `StrokeShape`) | Использован API `.NET MAUI` вместо `Xamarin.Forms 5` | Заменять на `Frame` / `BoxView` / `Device.BeginInvokeOnMainThread` |
| Эмулятор не появляется в списке устройств | Не запущен или завис `adb` | Запустить `pixel_5_-_api_28`, затем `adb devices`, при необходимости `adb kill-server` + `adb start-server` |

Подробный справочник ошибок и решений (разделы A–G) — в [`../AGENTS/TROUBLESHOOTING.md`](../AGENTS/TROUBLESHOOTING.md).

## Где смотреть текущее состояние

- [`00-status.md`](00-status.md) — этап, версия и точное число тестов.
- [`assignment-checklist.md`](assignment-checklist.md) — что уже закрыто по заданию.
