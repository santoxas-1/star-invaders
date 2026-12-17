# TROUBLESHOOTING.md — симптом → причина → лечение

Все записи ниже реально случались на этой машине и были решены. Тексты ошибок сохранены дословно, чтобы их можно было искать поиском.
Формат: **Симптом** / **Причина** / **Лечение**.

Проект — игра, поэтому UWP-проблемы лабораторных сюда не перенесены: Windows-хеда у нас нет и не будет (`AGENTS.md` R4).

---

## A. JDK / Java

### A1. `Could not find required file 'jar' ... is this a valid JDK?`

**Симптом:**
```
Возникло исключение при проверке установки Java SDK в "C:\Program Files\Java\jre1.8.0_51",
обнаруженном при поиске путей из "$PATH". ... Исключение: Could not find required file `jar`
within `C:\Program Files\Java\jre1.8.0_51`; is this a valid JDK? Имя параметра: homePath
```
**Причина:** VS ищет JDK через `PATH` и натыкается на **JRE** (в нём нет `jar.exe`). В `PATH` светятся шимы `C:\Program Files\Common Files\Oracle\Java\javapath` и `C:\ProgramData\Oracle\Java\javapath`.
**Лечение:** прибить настоящий JDK — см. A2. `PATH` не правим.

### A2. `Building with JDK version '22.0.2' is not supported. Please install JDK version '17.0'.`

**Симптом:** та же ошибка проверки Java SDK плюс
```
Building with JDK version `22.0.2` is not supported. Please install JDK version `17.0`.
See https://aka.ms/xamarin/jdk9-errors
```
**Причина:** Xamarin.Android 13.2 поддерживает только JDK **17**, а первым в `PATH` стоит Oracle JDK 22.
**Лечение (два места, оба обязательны):**
1. В `SpaceInvaders.Android.csproj`, в первом `<PropertyGroup>`:
   ```xml
   <JavaSdkDirectory>C:\Program Files (x86)\Android\openjdk\jdk-17.0.14</JavaSdkDirectory>
   ```
   проверка: `MSBuild ... -getProperty:JavaSdkDirectory` возвращает этот путь;
2. VS: «Средства» → «Параметры» → «Xamarin» → «Параметры Android» → «Расположение пакета Java Development Kit (JDK)» = `C:\Program Files (x86)\Android\openjdk\jdk-17.0.14`.

Затем «Сборка» → «Пересобрать решение». Если VS всё ещё пишет старую версию — перезапустить VS.

### A3. Сборка из CLI падает с `XA0030` про JDK 22

**Причина:** свойство `JavaSdkDirectory` не применяется, если его нет в csproj.
**Лечение:** передать явно: `-p:JavaSdkDirectory="C:\Program Files (x86)\Android\openjdk\jdk-17.0.14"`.

---

## B. Создание проекта

### B1. В шаблоне нет `MainPage.xaml`, зато есть `AppShell.xaml`, `Views\`, `ViewModels\`

**Причина:** в мастере «Новое кроссплатформенное приложение» в поле «Шаблон приложения» осталось значение **Flyout** вместо **Пустой**.
**Лечение:** для игры это как раз нормально: нам нужен Shell (навигация по заданию). Но при создании проекта нужно **сразу решить**, какой шаблон берём. Если остался Flyout — не удалять, а вычистить демо-страницы и оставить `AppShell` + свои страницы. Если создали «Пустой» — Shell добавляется вручную (`App.xaml.cs`: `MainPage = new AppShell();`).

### B2. `CS0246`/`CS0103` про `MainPage`, хотя код скопирован один в один

**Причина:** имя решения не совпадает с namespace в коде, либо `x:Class` в XAML не совпадает с классом.
**Лечение:** `namespace`, `x:Class="SpaceInvaders.MainPage"` и имя проекта должны быть одинаковыми.

---

## C. Сборка и установка (Android)

### C1. 14 × `CS0103: Имя "Lbl1" не существует в текущем контексте`

**Симптом:** ошибки в `MainPage.xaml.cs` (Lbl1, Lbl2, Lbl3); приложение не собирается, на эмулятор ничего не приезжает.
**Причина:** `MainPage.xaml` **не сохранён** — сгенерированного partial-класса с этими полями нет. В заголовке вкладки XAML стоит звёздочка: `MainPage.xaml*`.
**Лечение:** `Ctrl+Shift+S` («Сохранить всё»). Ошибки исчезают сразу. Всегда проверять звёздочку до отладки кода.

### C2. Нажал ▶, а приложения на устройстве нет

**Симптом:** эмулятор показывает только стандартные приложения; пользователь уверен, что нажимал запуск.
**Причина:** сборка упала до развёртывания (например, C1 + A2), поэтому ничего не установилось. Свежий `bin\Debug\*.apk` ничего не доказывает — смотреть дату файла.
**Лечение:** посмотреть «Список ошибок» / «Вывод» (строки `Deploying`), проверить объективно:
```powershell
$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
& $adb devices
& $adb shell pm list packages | Select-String 'spaceinvaders'
```
Пусто = не установлено. Починить ошибку сборки, пересобрать, F5.

### C3. `INSTALL_PARSE_FAILED_NO_CERTIFICATES: ... Attempt to get length of null array`

**Причина:** apk собран из **CLI**, а CLI-сборка останавливается до подписи (агенту недоступна папка отладочного keystore).
**Лечение:** ставить приложение только через **Visual Studio** (она подписывает отладочным ключом). Не пытаться ставить apk из CLI.

### C4. Развёртывание прошло, но в лончере ничего нового

**Причина:** fast deployment Xamarin (`EmbedAssembliesIntoApk=false` в Debug) держит сборки на устройстве; устаревшее развёртывание выглядит как пустое приложение.
**Лечение:** «Сборка» → «Пересобрать решение», затем снова F5. Смотреть в списке приложений, а не только на домашний экран.

### C5. Приложение закрыто, а надо показать его снова

**Лечение:** запуск без VS:
```powershell
& $adb shell monkey -p com.companyname.spaceinvaders -c android.intent.category.LAUNCHER 1
# или
& $adb shell am start -n com.companyname.spaceinvaders/crc64xxxx.MainActivity
```
Точное имя activity: `& $adb shell cmd package resolve-activity --brief com.companyname.spaceinvaders`.
Затем скриншот (`SETUP.md` §9.3).

---

## D. Эмулятор и AVD

### D1. `New_Device_2` показывает «Ошибка» в диспетчере устройств VS

**Причина:** AVD создан Android Studio (`hw.device.manufacturer=User`); диспетчер VS управляет только своими устройствами.
**Лечение:** ничего не делать — не трогать (`AGENTS.md` R2). Работать на `pixel_5_-_api_28`.

### D2. Два Android SDK — какой из них какой

**Симптом:** `sdkmanager`/`avdmanager` ведут себя непоследовательно; сборка ругается, что платформа «отсутствует».
**Причина:** Xamarin собирает через `C:\Program Files (x86)\Android\android-sdk` (android-33/34/35, build-tools **32.0.0**), а **эмулятор и системные образы** лежат в `C:\Users\20051\AppData\Local\Android\Sdk` (build-tools 36.0.0).
**Лечение:** не «объединять». `adb` из `%LOCALAPPDATA%\Android\Sdk\platform-tools` достаёт до эмулятора независимо от того, каким SDK собран apk.

### D3. Эмулятор запущен, а приложения нет

См. C2 — эмулятор тут ни при чём.

### D4. В диспетчере VS «Новое устройство» зависает на «Скачивание… 16%»

**Причина:** диспетчер VS всегда качает свой пакет системного образа Xamarin (~0,5 ГБ), даже если образ уже есть в Android SDK.
**Лечение:** если процент растёт — ждать; если застрял — отменить и создать AVD из CLI по образу, который уже на диске (`SETUP.md` §5), затем запускать `emulator.exe -avd <имя>`.

---

## E. Ограничения агентской среды (не для пользователя)

### E1. `XAACD7019` / `UnauthorizedAccessException` по пути `%LOCALAPPDATA%\Xamarin\Mono for Android`

**Причина:** в старой песочнице агенту был закрыт доступ к папке keystore.
**Лечение:** пользователю — ничего (его VS собирает нормально). Агент не пытается собирать подписанный apk, проверяет только компиляцию.

### E2. `MSB4216` / `MSB4028` при сборке из CLI

**Причина:** MSBuild не смог поднять task server (`CLR4`/`x64`) в песочнице.
**Лечение:** ограничение среды; решать через VS или перезапуск команды.

### E3. PowerShell: `Не удается найти свойство "-desc"`

**Симптом:** разбор `ui.xml` падает на `$_.content-desc`.
**Причина:** PowerShell 5.1 считает `content-desc` вычитанием.
**Лечение:** брать атрибут в кавычки: `$_.'content-desc'`.

### E4. `adb pull` выглядит как ошибка

**Симптом:** `adb.exe : /sdcard/s1.png: 1 file pulled, 0 skipped…` напечатано красным под `NativeCommandError`, у всего скрипта `[exit code: 1]`.
**Причина:** `adb` пишет прогресс в **stderr**, PowerShell заворачивает любую строку stderr в `NativeCommandError`.
**Лечение:** игнорировать — файл скопирован. Проверять наличие файла через `Get-ChildItem`, а не код возврата.

### E5. `uiautomator dump` пишет `null root node`, а вытащенный xml — старый

**Симптом:** `ERROR: null root node returned by UiTestAutomationBridge` (код возврата при этом 0); `adb pull` проходит, но файл — дамп прошлой сессии, и всё, что из него прочитано, врёт.
**Причина:** мост автоматизации отдаёт null, пока экран в переходе (свежий запуск, смена страницы, экран недавних).
**Лечение:** повторить дамп на стабильном экране. Если не помогает — не доверять xml вообще, снять `screencap` и смотреть PNG через `read_image`; скриншоты работали всегда. Проверка: в дампе обязаны быть тексты текущего экрана.

---

## F. Графика, сенсор и подпись APK (версия 0.1, срез 2026-11-29)

### F1. Фон лагает, отвлекает и видна горизонтальная линия склейки

**Симптом:** при вертикальном скролле `space_bg.png` (`1530×2741`, 3 МБ) проседает плавность, яркие кресты перетягивают внимание, а на стыке двух копий виден разрез.
**Причина:** перерисовка и ресемплинг 3-МБ PNG дважды за кадр на 60 FPS, плюс несовпадающие верхний и нижний края изображения.
**Лечение:** тяжёлый PNG удалён; в `GameRenderer` используется ровный тёмный цвет `RGB(5, 8, 17)`, бесшовная периодическая по вертикали FBM-туманность (`180×360`, `NebulaScrollSpeed = 14`) и `170` звёзд в 3 слоях параллакса.

### F2. Горизонтальные полосы на градиентном фоне (color banding на OLED)

**Симптом:** на высоком OLED-экране (Huawei Pura 70) плавный тёмный градиент `(3, 5, 12) → (7, 11, 24)` распадается на ~12 широких горизонтальных полос.
**Причина:** в 8-битном цвете шаг по синему каналу составляет всего `12` значений на всю высоту `2760` px.
**Лечение:** отказаться от узких 8-битных линейных градиентов в пользу ровного базового фона `SpaceBgColor` и текстур с процедурным зерном/дизерингом.

### F3. Телепортация корабля при касании двумя пальцами

**Симптом:** при удержании первого пальца и касании экрана вторым корабль мгновенно перескакивает через весь экран.
**Причина:** общие поля `_lastTouchX`/`_lastTouchY` без привязки к `e.Id` перезаписывались вторым пальцем, из-за чего дельта первого пальца считалась от координат второго.
**Лечение:** в `GamePage.OnCanvasTouch` ведётся словарь `_activeTouches` (`Dictionary<long, SKPoint>`) до 2 пальцев по `e.Id`, а в `GameViewModel.MovePlayerDelta` добавлено ограничение `maxEventStep = 90`. Цель движения сбрасывается только при `_activeTouches.Count == 0`.

### F4. Заторможенный отклик сенсора при ограничении скорости корабля

**Симптом:** при ограничении `PlayerBaseSpeed = 165` управление ощущается «вязким» на старте свайпа.
**Причина:** ожидание очередного тика `16 мс` таймера `Device.StartTimer` перед сдвигом корабля к цели и низкая чувствительность.
**Лечение:** чувствительность поднята до `1.6`, а в `MovePlayerDelta` сразу вызывается `UpdatePlayerFlight()` с мгновенным расходом накопленного запаса хода `_moveBudget` (до `Player.Speed * 0.032`).

### F5. Обрезка запечённого пламени и потеря отсоединённой пушки при вырезании спрайтов

**Симптом:** при автоматическом выделении главной связной компоненты удалялись пушки (если они отделены от корпуса зазором в 1 px), а под соплами оставались тёмные фрагменты от старого свечения.
**Причина:** у исходников на чёрном фоне вокруг статичного огня был тёмно-синий ореол, а тонкие элементы оружия могут не иметь 8-связности с корпусом.
**Лечение:** удалять только наружный фон и нижний ореол ниже сопел, явно сохраняя области пушек. Для будущей прогрессии оставлены `player_ship.png` (без пушек), `player_ship_1.png` (центральная пушка) и `player_ship_2.png` (две крыльевые пушки).

### F6. `XAGAP7000: Префикс "android" необъявленный` при редактировании манифеста

**Причина:** в `<manifest ...>` случайно затёрли `xmlns:android="http://schemas.android.com/apk/res/android"` (оставив `xmlns=...`).
**Лечение:** вернуть точный префикс `xmlns:android="http://schemas.android.com/apk/res/android"`.

### F7. Большой размер APK (~52 МБ), подпись, разрешения и несовместимость ABI

**Симптом:** Release APK весит ~52 МБ, телефон ругается на отладочную подпись или отказывает в обновлении поверх предыдущей сборки, а Release APK не ставится на эмулятор.
**Причина:** изначально в `Release` были включены 3 ABI (`armeabi-v7a;arm64-v8a;x86_64`) и использовался общий `debug.keystore` (`androiddebugkey`).
**Лечение:**
- для реального телефона (Huawei Pura 70) в `Release` оставлен только `arm64-v8a` (~35–38 МБ при обязательном `AndroidLinkMode=None` — не включать `SdkOnly`, см. **G5**), подпись идёт приватным `starinvaders-release.keystore` с паролями из локального `SpaceInvaders.Android\Signing.local.props` (шаблон — `Signing.local.props.example`) через `scripts/publish-release.ps1 -Build`;
- в `v0.1` сеть не использовалась, но начиная с `v0.608`/`v0.6011` в `AndroidManifest.xml` осознанно включены `INTERNET`, `ACCESS_NETWORK_STATE` и `REQUEST_INSTALL_PACKAGES` (GitHub Updater + онлайн-таблица LootLocker);
- для эмулятора `pixel_5_-_api_28` (`x86_64`) всегда собирать и ставить отдельную сборку через `scripts/install-emulator.ps1` (см. **G3**), при конфликте подписи — см. **G4**.

---

## G. CLI-сборка, Xamarin.Forms 5, ABI/подпись и песочница (срез 2026-12-02)

### G1. `APT2260` / `APT2062` / `CS0012` / `CS0518` при сборке отдельного `.csproj` без `-restore`

**Симптом:**
```
error APT2260: resource style/MainTheme.Base ... not found
error CS0012: The type 'Object' / 'Attribute' is defined in an assembly that is not referenced
error CS0518: Predefined type 'System.String' is not defined or imported
```
или массовые ошибки недостающих сборок/ресурсов при запуске `MSBuild.exe SpaceInvaders.Android\SpaceInvaders.Android.csproj`.
**Причина:** сборка запущена напрямую по одному `.csproj` без восстановления графа NuGet-пакетов всего решения (`obj\project.assets.json` отсутствует/устарел или залип кэш `obj\Debug\130\lp\`).
**Лечение:** всегда собирать решение целиком с `-restore` (`AGENTS.md` R11); при залипании AAPT2 сначала прогнать `.\scripts\clean-build.ps1`:
```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" SpaceInvaders.sln -restore -nr:false -p:Configuration=Release -p:JavaSdkDirectory="C:\Program Files (x86)\Android\openjdk\jdk-17.0.14"
```

### G2. Ошибки XAML/C# из-за использования API `.NET MAUI` в проекте Xamarin.Forms 5

**Симптом:** `XFC0000: Cannot resolve type "Border"`, `XFC0009: No property, BindableProperty, or event found for "MaximumHeightRequest" / "StrokeShape" / "Shadow"`, `CS0117: 'Element' does not contain a definition for 'ParentProperty'`, `CS0246: ... 'Maui' / 'IDispatcher'`.
**Причина:** в код или XAML попали контролы/пространства имён `.NET MAUI`. Проект работает строго на **Xamarin.Forms `5.0.0.2196`** (`netstandard2.0`, `AGENTS.md` R11).
**Лечение:** заменить MAUI-конструкции на эквиваленты XF5:
- `Microsoft.Maui.*` → `Xamarin.Forms`;
- `Border` / `StrokeShape` → `Frame` (`CornerRadius`, `BorderColor`, `HasShadow="False"`) или `SKCanvasView`;
- `Dispatcher.Dispatch(...)` → `Device.BeginInvokeOnMainThread(...)`;
- таймер UI → `Device.StartTimer(...)`.

### G3. `INSTALL_FAILED_NO_MATCHING_ABIS` при установке Release APK на эмулятор

**Симптом:** `adb install` падает с `Failure [INSTALL_FAILED_NO_MATCHING_ABIS: Failed to extract native libraries, res=-113]` (в т.ч. при попытке проверить автообновление из GitHub Releases на эмуляторе).
**Причина:** релизный APK из `scripts/publish-release.ps1` собран только под `arm64-v8a` (Huawei Pura 70), а эмулятор `pixel_5_-_api_28` имеет архитектуру `x86_64` (в проекте есть нативный `libSkiaSharp.so`).
**Лечение:** не ставить релизный `arm64-v8a` APK на эмулятор. Для эмулятора всегда использовать `scripts/install-emulator.ps1` (собирает и устанавливает `x86_64`-сборку).

### G4. `INSTALL_FAILED_UPDATE_INCOMPATIBLE` при установке APK поверх существующего

**Симптом:** `adb install -r` завершается с `Failure [INSTALL_FAILED_UPDATE_INCOMPATIBLE: Package com.companyname.spaceinvaders signatures do not match previously installed version; ignoring!]`.
**Причина:** на устройстве/эмуляторе установлена сборка с другим ключом подписи (`debug.keystore` из VS/Debug vs `starinvaders-release.keystore` из Release).
**Лечение:**
1. Проверить правило `AGENTS.md` R6 (не сносить приложение, пока пользователь демонстрирует его).
2. На тестовом эмуляторе (вне демонстрации) удалить старый пакет и установить заново:
   ```powershell
   & "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" uninstall com.companyname.spaceinvaders
   .\scripts\install-emulator.ps1
   ```
3. На телефоне пользователя — переустанавливать только подписанные Release APK из `scripts/publish-release.ps1` (один и тот же `starinvaders-release.keystore`).

### G5. Падение Release APK на старте после включения `AndroidLinkMode=SdkOnly` (или `Full`)

**Симптом:** Release-сборка компилируется, но сразу вылетает на Huawei Pura 70 с `TypeLoadException`, `MissingMethodException`, `XamlParseException` или сбоем инициализации `SkiaSharp` / `Xamarin.Forms`.
**Причина:** Android-линкер (`SdkOnly`/`Full`) вырезает типы и конструкторы, вызываемые через рефлексию XAML, DI или биндинги `SkiaSharp`.
**Лечение:** в `SpaceInvaders.Android\SpaceInvaders.Android.csproj` в конфигурации `Release` должно оставаться `<AndroidLinkMode>None</AndroidLinkMode>` (`AGENTS.md` R11). Не пытаться уменьшать APK включением линкера.

### G6. `testhost` падает с `AccessDenied` при `dotnet test` в песочнице `workspace-write`

**Симптом:** запуск `dotnet test SpaceInvaders.Tests` в ограниченной песочнице (`workspace-write` / Low Integrity) обрывается с `System.ComponentModel.Win32Exception (5): Access is denied` / `SetParentProcessExitCallback` при старте `testhost.exe`.
**Причина:** Windows Low Integrity-токен песочницы `workspace-write` блокирует доступ `testhost.exe` к родительскому процессу и IPC-каналам VSTest.
**Лечение:** не тратить циклы на переписывание тестов или `.csproj`. Запускать `dotnet test SpaceInvaders.Tests` вне Low Integrity-песочницы (в сессии с `danger-full-access` или из обычного терминала пользователя); если полный доступ недоступен — зафиксировать ограничение в отчёте и проверить компиляцию через `dotnet build SpaceInvaders.Tests --no-restore`.

### G7. `MSB3061` / `MSB3021` — файл в `bin\` или `obj\` занят другим процессом

**Симптом:**
```
error MSB3061: Unable to delete file "...\bin\Release\..." Access to the path is denied.
error MSB3021: Unable to copy file "..." to "...". The process cannot access the file because it is being used by another process.
```
**Причина:** файл удерживается фоновым узлом `MSBuild.exe` (node reuse), `VBCSCompiler.exe`, открытой Visual Studio или прошлым незавершённым процессом сборки.
**Лечение:**
1. Передавать `-nr:false` (отключает залипание узлов MSBuild) в CLI-сборке.
2. Если файл уже заблокирован — завершить зависшие фоновые компиляторы (не трогая VS, если в ней открыта работа пользователя) и повторить сборку:
   ```powershell
   dotnet build-server shutdown
   Get-Process MSBuild, VBCSCompiler -ErrorAction SilentlyContinue | Stop-Process -Force
   ```
   При повторении на открытой VS — попросить пользователя остановить отладку (Shift+F5) или перезапустить сборку из VS.

### G8. Пустой экран при повторном открытии `SlidePanelHost` на Android (`Grid.IsVisible = false -> true`)

**Симптом:** первый вызов `SlidePanelHost.PushAsync(panel)` отрисовывается штатно, а после `PopAsync()` каждый последующий `PushAsync(...)` сдвигает базовое меню вверх, но новая панель остаётся полностью невидимой на фоне звёзд (без исключений в logcat).
**Причина:** в Xamarin.Forms 5 на Android переключение `Grid.IsVisible = false` после `Children.Remove`, а затем синхронное `Children.Add(panel)` + `IsVisible = true` с немедленным запуском `TranslateTo`/`FadeTo` попадает в кэш замеров контейнера, и новая дочерняя панель не получает раскладки до старта анимации.
**Лечение:** держать контейнер `PanelHostGrid` всегда с `IsVisible="True"` и переключать только `InputTransparent` (`true` при пустом стеке, `false` при открытой панели), задавать явные `FillAndExpand` и вызывать `await Task.Yield()` после `Children.Add(panel)` до анимации. (Для скриншотов на Windows через ADB дополнительно использовать `adb shell screencap -p /sdcard/shot.png` + `adb pull`, так как `adb exec-out` в PowerShell 5.1 портит бинарный PNG перекодировкой.)

### G9. `System.ArgumentException: Value is an invalid value for Minimum` при открытии Меню разработчика

**Симптом:** при открытии панели «Меню разработчика» с вкладкой «Корабль» приложение падает в `DebugMenuPanelView..ctor`; в logcat — `System.ArgumentException: Value is an invalid value for Minimum` из `Xamarin.Forms.Slider`.
**Причина:** в `DataTemplate` слайдер получал привязки `Minimum`/`Maximum`/`Value`; Xamarin.Forms 5 на Android применяет `Minimum` раньше `Maximum` (или раньше `Value`), и временное значение по умолчанию (`0`) оказывается вне ещё не установленного диапазона.
**Лечение:** задавать в шаблоне фиксированные `Minimum="0"` и `Maximum="1000"`, а привязывать только `Value`; реальные ограничения строки (`Minimum`/`Maximum`/`Step`) применять в `DebugNumericRow` при вводе, `−/+` и перетаскивании. Не биндить `Minimum`/`Maximum` слайдера в `DataTemplate`.

### G10. После правки в Меню разработчика исчезает текстура корабля

**Симптом:** на вкладке «Корабль» меняется любой ползунок или пресет, после закрытия панели и возобновления боя корпус корабля не рисуется — видны только два языка выхлопа двигателей; на старте игры текстура при этом нормальная.
**Причина:** `GameViewModel.ApplyDevShipSettings` вызывал `Renderer.SetShipSprite("player_ship_1.png")` / `"player_ship_2.png"`, но `SpriteCache` хранит ресурсы под полными именами `SpaceInvaders.Resources.Images.player_ship_1.png` и `..._2.png`. Короткое имя не находилось, `Get` возвращал `null`, и `PlayerShipRenderer` молча рисовал корабль без корпуса.
**Лечение:** не собирать имя спрайта вручную — брать его из профиля `BalanceService.Current.Config.ShipsAndWeapons` (`Vanguard.Sprite` / `Swift1.Sprite`) через `DevShipSettings.GetShipSpriteResource`. В `SpaceInvaders.Tests` держать регрессионный тест `DevShipSettings_ShipSpritesResolveToEmbeddedResources`, который проверяет `Assembly.GetManifestResourceInfo` для обоих имён: так ловится и переименование ресурса, и опечатка в пути.

### G11. `APT2000` / «Не удается найти указанный файл (2): ...\obj\Release\130\assets» после добавления файла в `Assets\`

**Симптом:** сборка `SpaceInvaders.Android` падает в `Xamarin.Android.Aapt2.targets(214,3)` с `Xamarin.Android.Aapt2.targets` / `APT2000` и путём `...\obj\Release\130\assets`, хотя папка intermediates существует; обычные ресурсы из `Resources\` собираются нормально.
**Причина:** контент, добавленный как `<AndroidAsset Include="Assets\...\*.ogg" />` в этом старом (non-SDK) `.csproj`, ломает промежуточный шаг копирования assets в `130\assets` (в нашем случае — новая папка `Assets\Sounds\` с медиафайлом). Надёжного лечения на уровне item-групп не нашлось: чистая пересборка `obj`+`bin` помогала до первой инкрементальной сборки.
**Лечение:** не класть новые медиа/данные в `Assets\` вообще — переименовать файл в латиницу и положить в `Resources\raw\`, добавить `<AndroidResource Include="Resources\raw\имя.ogg" />`, а в коде читать через `Application.Context.Resources.OpenRawResourceFd(Resource.Raw.имя)`. После правки обязательно удалить `SpaceInvaders.Android\obj` и `SpaceInvaders.Android\bin` и собрать решение с `-restore`.

### G12. `fatal: pathspec 'docs/00-status.md?' did not match any files` в pre-commit

**Симптом:** коммит падает из `.githooks/pre-commit` сразу после строки `[pre-commit] Auto-updated AUTO-DOCS blocks:`; в тексте ошибки путь заканчивается символом `?` (`docs/00-status.md?`), хотя файл существует.
**Причина:** хук вызывает `python scripts/sync_docs.py --list-changed` и обходит вывод циклом `for doc in $changed_docs`, но на Windows Python печатает строки с `CRLF`, поэтому в `$doc` попадает хвостовой `\r`; Git выводит его как `?` и не находит файл.
**Лечение:** в `.githooks/pre-commit` срезать `CR` при чтении списка: `changed_docs=$($PY_CMD scripts/sync_docs.py --list-changed | tr -d '\r')`. Проверка: обычный `git commit` после правки `.md` должен сам обновить `docs/00-status.md` и пройти `sync_docs.py --check`.

### G13. Музыка меню «спотыкается» на стыке петли
- **Симптом:** при зацикленной музыке главного меню на стыке слышен короткий провал/пауза, хотя сам файл петли сведён бесшовно.
- **Причина:** `MediaPlayer` с `Looping = true` по завершении трека останавливает и заново запускает декодер `Vorbis`; между этим слышна пауза, к файлу отношения не имеющая.
- **Лечение:** не использовать `MediaPlayer` для петель. Трек один раз декодируется в PCM (`16-бит 48 кГц стерео`: `1 867 776` кадров для меню) и играет через `AudioTrack` (`MODE_STREAM`) с кольцевым чтением в фоновом потоке (`AndroidMusicService`): стык приходится ровно на границу сэмплов, разрыва и щелчка нет. Начиная с `v0.707` сами треки лежат в APK в сжатом `OGG Vorbis` (`Resources/raw/*_loop.ogg`, `192 кбит/с`) и при первом запуске декодируются в `CacheDir/music_pcm_cache` через `MediaExtractor` + `MediaCodec` (`MusicResourceLoader`; подавать входные буферы строго с `DequeueInputBuffer(0)`, чтобы не ждать таймаут на каждом пакете!). Проверка: `adb shell dumpsys audio` показывает `type:android.media.AudioTrack`; в `logcat` — `I SpaceInvadersMusic: Menu loop ready: 1867776 frames`.

### G14. Ползунок громкости музыки двигается, а звук почти не меняется

**Симптом:** пользователь двигает ползунок громкости музыки в «Настройках», но на слух разница между `30 %` и `70 %` почти незаметна; кажется, что настройка не работает.
**Причина:** громкость считалась как линейная амплитуда (`percent / 100`). Слух воспринимает громкость логарифмически, поэтому `50 %` по амплитуде — это всего `−6 дБ`, а `70 %` — `−3 дБ`: заметить такое трудно, а весь нижний диапазон кажется «мёртвым».
**Лечение:** не применять процент напрямую. В `MusicSettings.GainFromPercent` использовать кусочно-степенную кривую с опорой на `50 % = −6 дБ` (`gain = 0.5·(p/50)^2.5` ниже середины, `1 − 0.5·((100−p)/50)^2.5` выше), отдавать её в `AudioTrack.SetVolume` и не забывать про шаг `5 %` с `HapticFeedback` (`android.permission.VIBRATE`), чтобы деления чувствовались. Проверка: `MusicSettingsTests` (`GainFromPercent*`, `SnapToStep*`).

### G15. После перезапуска приложения музыка звучит на `50 %`, хотя ползунок показывает сохранённое значение

**Симптом:** пользователь ставит громкость, например, `80 %`, закрывает и снова открывает приложение — в «Настройках» по-прежнему `80 %`, но музыка играет так же тихо, как на `50 %`.
**Причина:** `AndroidMusicService` держал свою копию громкости (`_volumePercent = MusicSettings.DefaultVolumePercent`) и применял её при создании `AudioTrack`, не читая сохранённую настройку. Ползунок и поле DEV-меню отображают `MusicSettings.VolumePercent`, поэтому значение расходилось со звуком.
**Лечение:** в `BuildAndStartLocked` перед `SetVolume` брать актуальное значение: `_volumePercent = MusicSettings.VolumePercent;` и применять `MusicSettings.GainFromPercent(_volumePercent)`. Не кэшировать громкость в сервисе как независимый источник правды.

### G16. Первое нажатие после запуска приложения не звучит

**Симптом:** при запуске игры кнопки меню молчат на первый тап (или на первый тап после смены стиля звука), а дальше звук работает нормально.
**Причина:** `SoundPool` грузит WAV асинхронно, а `AndroidClickSoundService` вызывал `Play` сразу после регистрации сервиса — файл ещё не был декодирован, и `SoundPool` молча пропускал воспроизведение. Первый тап приходился ровно на окно загрузки; то же было после `Load` нового набора.
**Лечение:** слушать `SoundPool.OnLoadCompleteListener`, хранить флаг готовности каждого файла; нажатие до готовности запоминать и доигрывать после загрузки (окно `2 с`), а сам сервис прогревать при старте: в `MainActivity` сразу после `LoadApplication` вызвать `App.GetService<IClickSoundPlayer>()`. Проверка руками: тапы по меню сразу после запуска.

### G17. Страницы карусели в Xamarin.Forms пустые, если их отдать контейнеру после показа панели

**Симптом:** свайп-карусель (`TabPagerHost`) смонтирована, лента сдвигается, но на месте страниц пустота; если страницы переданы в конструкторе панели — всё рисуется.
**Причина:** в Xamarin.Forms 5 на Android нативные вьюхи детей создаёт `VisualElementPackager`, который подписывается на ленту при создании рендерера. Наш рендерер (`VisualElementRenderer<TabPagerHostRenderer>` + `new VisualElementPackager(this).Load()`) собирает детей один раз; страницы, добавленные уже после показа панели (`OnPanelAppearing`), остаются без нативных вьюх и не видны.
**Лечение:** отдавать страницы в карусель в конструкторе панели (`BuildPages()` сразу после `InitializeComponent()`), а в `OnPanelAppearing` только повторять идемпотентно. Второй обязательный момент: `page.IsVisible = true` перед переносом — в разметке неактивные вкладки помечены `IsVisible="False"`, и в карусель они приходят невидимыми.

### G18. Карусель замирает после первого движения пальца (свайп «не листает» в одну сторону)

**Симптом:** медленный/короткий свайп вправо не перелистывает страницу, а влево — перелистывает; в логах видно одно смещение и скорость `0` на отпускании.
**Причина:** в `PagerGestureLogic` смещение меняет только `DragTo(x)`, а `Decide(x, y)` при первом распознавании лишь фиксирует направление. Если в обработчике `MotionEventActions.Move` при уже начатом перетаскивании не звать `DragTo`/`HandleTouchMove`, лента встаёт на смещении первого кадра, а `Release` видит крошечное смещение и нулевую скорость.
**Лечение:** в рендерере при `_dragging` всегда вызывать `Element.HandleTouchMove(ToDip(e.GetX()), ToDip(e.GetY()))`, а в `TabPagerHost.HandleTouchMove` после `Horizontal` — `_logic.DragTo(x)` и пересчёт `_translation = _selectedIndex * PageWidth + _logic.Offset`. **Уточнение:** делать это надо в `DispatchTouchEvent`, а не в `OnTouchEvent` — см. G20.

### G19. Новый файл в `SpaceInvaders.Android` не компилируется / ломает `Android.*`

**Симптом 1:** добавленный `Renderers\TabPagerHostRenderer.cs` «не существует» в сборке.
**Причина 1:** `SpaceInvaders.Android.csproj` — старый (не SDK-style) формат с явным списком `<Compile Include="...">`; файлы сами не подхватываются.
**Лечение 1:** добавить `<Compile Include="Renderers\TabPagerHostRenderer.cs" />` вручную после `MainActivity.cs`.
**Симптом 2:** после добавления файла проект падает с `CS0234: Тип или имя пространства имен "Content" не существует в пространстве имен "SpaceInvaders.Android"`.
**Причина 2:** namespace `SpaceInvaders.Android.Renderers` перекрывает глобальный `Android.*` во всём Android-проекте.
**Лечение 2:** не использовать `SpaceInvaders.Android.*` в этом проекте — брать `SpaceInvaders.Droid.Renderers` (RootNamespace проекта — `SpaceInvaders.Droid`). Ещё мелочь: `ViewGroup.ClipChildren` в биндингах только для чтения — вызывать `SetClipChildren(true)`.

### G20. Страница свайп-карусели замирает после первого движения пальца

**Симптом:** при свайпе страница сдвигается на первый же кадр и стоит до конца жеста, а на отпускании возвращается (или перелистывает рывком); в логах видно move только один раз.
**Причина:** после перехвата касания Xamarin вешает на вьюху свой OnTouchListener; View.dispatchTouchEvent сначала зовёт слушатель, и если он вернул 	rue, то OnTouchEvent для ACTION_MOVE уже не вызывается — обработчик движения в OnTouchEvent молчит.
**Лечение:** вести жест в DispatchTouchEvent (он вызывается всегда): при _tracking и первом прошедшем ShouldTrackMove ставить _dragging = true, звать Element.HandleTouchMove(...) и возвращать 	rue; на Up/Cancel при _tracking && _dragging вызывать EndGesture. Дополнительно не переопределять RequestDisallowInterceptTouchEvent — отмена жеста по просьбе внутреннего списка ломает начало свайпа.

### G21. Страница свайп-карусели появляется мгновенно вместо плавного доезда

**Симптом:** после отпускания пальца (или тапа по вкладке сверху) новая страница не доезжает плавно, а мгновенно перескакивает в конечную позицию; при этом недотянутый свайп с возвратом на ту же вкладку анимируется нормально.
**Причина:** `TabPagerHost.RaisePageSelected(index)` вызывался перед `RunSettle`/`AnimateTo` и внутри ставил `_translation = index * PageWidth;`. В результате к моменту старта анимации целевая координата уже совпадала с `_translation` (`Math.Abs(to - _translation) < 0.5`), и `RunSettle` сразу вызывал `SnapTo` без анимации.
**Лечение:** не перезаписывать `_translation` в `RaisePageSelected` — обновлять только `_selectedIndex` и `ConfigureLogic()`. Дополнительно при прерывании анимации новым касанием/тапом останавливать её на текущей позиции (`CancelAnimationInPlace` без `SnapTo`) и не вызывать `SnapTo` при отменённой (`cancelled == true`) анимации.

### G22. `Frame` с `MinimumWidthRequest` остаётся квадратным вместо капсулы

**Симптом:** окну очков в бою (`ScoreBadge` в `GamePage.xaml`) выставляется `MinimumWidthRequest = 48 * unit`, но на экране плашка получается шириной с высоту (квадрат со скруглениями), а не капсула как у счётчика жетонов.
**Причина:** `MinimumWidthRequest`, выставленный на `Frame` из кода уже после первой раскладки и внутри `Grid` с `HorizontalOptions="End"`, не учитывается — ширина считается только по содержимому плюс `Padding` (`~29 dp` для одной цифры).
**Лечение:** не полагаться на `MinimumWidthRequest`; задавать ширину явно по формуле капсулы жетонов: `ScoreBadge.WidthRequest = Math.Max(HudCapsuleMetrics.MinWidth, HudCapsuleMetrics.BaseWidth + текст.Length * HudCapsuleMetrics.CharWidth) * unit`, `Padding = 0`, а пересчёт вызывать и при смене размера экрана, и в `OnViewModelPropertyChanged` по `nameof(GameViewModel.ScoreText)`.

---

## H. Новая рабочая машина (срез 2026-12-17)

### H1. `git`/`dotnet restore` падают с TLS `SEC_E_NO_CREDENTIALS` или `NU1301`

**Симптом:** `git clone` по HTTPS заканчивается `schannel: AcquireCredentialsHandle failed: SEC_E_NO_CREDENTIALS`, а `dotnet restore` — `NU1301 ... Authentication failed ... В пакете безопасности отсутствуют учетные данные`. При этом `gh api` работает.
**Причина:** в ограниченной песочнице Windows TLS-клиент `schannel` не получает доступ к хранилищу сертификатов; для Git дополнительно закрыт сетевой путь `git-remote-https` через стандартный backend.
**Лечение:** выполнять сетевые команды в обычной сессии с доступом к хранилищу сертификатов. Для Git этой машины достаточно `git -c http.sslBackend=openssl ...` (в рабочем клоне выполнено `git config http.sslBackend openssl`). `dotnet restore` вне песочницы прошёл; после него тесты запускаются с `--no-restore`, `DOTNET_CLI_HOME` можно направить в `.dotnet_home` внутри workspace, чтобы не писать в `C:\Users\<user>\.dotnet`.

### H2. `publish-release.ps1` не находит MSBuild на этой машине

**Симптом:** скрипт публикации ссылается на `C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe`, а на этой машине MSBuild 17.14 установлен в `D:\visualstudio22\MSBuild\Current\Bin\MSBuild.exe`; файла по старому пути нет.
**Причина:** путь `C:\Program Files\...` зашит в скрипте из прежней машины.
**Лечение:** `scripts/publish-release.ps1` теперь выбирает первый существующий путь из двух кандидатов (`C:\Program Files\...` и `D:\visualstudio22\...`). JDK 17 и Android SDK остались по путям из `AGENTS/SETUP.md` (`C:\Program Files (x86)\Android\openjdk\jdk-17.0.14`), их не меняли.
