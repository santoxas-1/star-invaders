# Как собрать и запустить

## Что нужно установить

1. **Visual Studio 2022** (Community хватает) с рабочей нагрузкой **«Разработка мобильных приложений на .NET»** (внутри — Xamarin и Android SDK).
   Путь на учебной машине: `C:\Program Files\Microsoft Visual Studio\2022\Community`.
2. **JDK** — ставится вместе с Xamarin-нагрузкой; `java` должен быть в `PATH`.
3. **Android SDK** с платформой API 28+ и эмулятором.

## Эмулятор

На учебной машине уже есть готовый AVD:

```
pixel_5_-_api_28
```

Запуск:

```powershell
& "$env:LOCALAPPDATA\Android\Sdk\emulator\emulator.exe" -avd pixel_5_-_api_28
```

Проверка, что устройство видно:

```powershell
adb devices
```

> ⚠️ AVD `New_Device_2` не трогать — он используется под другие лабораторные. Для экспериментов создавать отдельный AVD.

## Сборка и запуск

1. Открыть `SpaceInvaders.sln` в Visual Studio 2022.
2. Восстановить NuGet-пакеты (сделается автоматически при первой сборке).
3. Выбрать стартовым проектом `SpaceInvaders.Android`.
4. Выбрать устройство `pixel_5_-_api_28`.
5. `F5` (Debug) или `Ctrl+F5`.

Из консоли (через MSBuild):

```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\amd64\MSBuild.exe" SpaceInvaders.sln /t:Build /p:Configuration=Debug /v:m
```

Очистка временного кэша сборки (`out/`, `bin/`, `obj/`):

```powershell
powershell -ExecutionPolicy Bypass -File scripts\clean-build.ps1
```

Запуск на устройстве из консоли — штатный путь Visual Studio; через `adb install` тоже можно, но тогда APK нужно собрать и подписать отдельно.

## Установка на реальный Android-телефон (.apk)

Актуальный пакет игры для установки на личный телефон:
- в **[GitHub Releases](https://github.com/santoxas-1/star-invaders/releases)**;
- локально в папке **`APK/SpaceInvaders_<версия>.apk`** (сейчас `SpaceInvaders_0.603.apk`).

Чтобы установить его на телефон:
1. Перекиньте файл `.apk` на телефон (через Telegram «Избранное», облако или кабель).
2. Откройте файл на телефоне и подтвердите установку (при необходимости включите «Разрешить установку из неизвестных источников»).
3. При предупреждении Google Play Защиты нажмите «Подробнее» → «Всё равно установить».

Подробная инструкция — в [`../APK/README.md`](../APK/README.md).

## Пакеты

| Пакет | Зачем |
|---|---|
| `Xamarin.Forms` 5.0.0.2196 | UI-фреймворк |
| `Xamarin.Essentials` 1.7.0 | Preferences, lifecycle, файлы |
| `SkiaSharp.Views.Forms` | игровой холст `SKCanvasView` |
| `CommunityToolkit.Mvvm` 8.x | наблюдаемые свойства и команды |
| `Microsoft.Extensions.DependencyInjection` | DI-контейнер |
| `sqlite-net-pcl` + `SQLitePCLRaw.bundle_green` | локальная БД |

## Типовые проблемы

| Симптом | Причина | Что делать |
|---|---|---|
| Xamarin-нагрузка не видна в установщике VS | установка VS без мобильной нагрузки | Изменить установку VS → добавить «Разработка мобильных приложений на .NET» |
| `AndroidUseLatestPlatformSdk` и ошибка про версию Android | выставлен последний SDK вместо `v13.0` | `AndroidUseLatestPlatformSdk=false`, `TargetFrameworkVersion=v13.0` (как в лабораторных) |
| Эмулятор не появляется в списке устройств | не запущен или `adb` не видит | Запустить эмулятор, `adb devices`, `adb kill-server` + `adb start-server` |
| SkiaSharp падает при старте | не подтянулась нативная библиотека | Очистить `bin`/`obj`, перестроить решение |
| Тема/язык меняются только после перезапуска | сервис не уведомил привязки | Проверить событие `PropertyChanged` у `LocalizationResourceManager`/темы |
| Черновик не восстанавливается | не вызывается сохранение в `OnDisappearing`/`OnSleep` | Проверить жизненный цикл `MainActivity` и подписку на `Application` |

## Где смотреть текущее состояние

- [`00-status.md`](00-status.md) — этап и ближайшая задача.
- [`assignment-checklist.md`](assignment-checklist.md) — что уже закрыто по заданию.
