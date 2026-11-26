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
