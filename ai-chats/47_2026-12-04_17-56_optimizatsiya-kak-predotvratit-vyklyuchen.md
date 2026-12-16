# 47. ⚡ Оптимизация｜Как предотвратить выключен

- **ID сессии:** `session-d044fd80-b4f1-4aa8-8b4f-7bfa4c42c940`
- **Начало:** 2026-12-04 17:56 (+05:00)
- **Последняя активность:** 2026-12-04 18:10 (+05:00)
- **Модель:** deepseek-flash

<!-- AI_SUMMARY_START -->
> **Краткая выжимка:** Пользователь спросил, можно ли запретить экрану тухнуть во время игры. Ассистент изучил проект и Xamarin.Forms DLL, проверил поведение на эмуляторе с системным таймером 10 секунд (экран заснул через 6 секунд без касаний) и описал три варианта реализации (только в бою/обучении, во всём приложении, или с переключателем в Настройках) с вопросом о поведении на паузе. Пользователь ответил «пока подумаю», поэтому изменения в код не вносились.
>
> - **Тема:** Исследование предотвращения отключения экрана Android в игре
> - **Теги:** `android`, `оптимизация`, `ux`, `исследование`
> - **Итог:** Исследование
> - **Запросы и решения:** Запрос: «можно ли сделать так чтоб экран во время игра не потухал?». На интерактивный вопрос о режиме работы пользователь выбрал «пока подумаю». Решений о реализации пока не принято.
> - **Проблемы и исправления:** Существенных ошибок не зафиксировано; отмечено лишь ограничение правила R13 — добавление нового переключателя в Настройки потребует предварительного детального разбора и синхронизации с Меню разработчика и ресурсами RU/EN.
<!-- AI_SUMMARY_END -->

---

## 👤 Пользователь (2026-12-04 17:57 (+05:00))

можно ли сделать так чтоб экран во время игра не потухал?

<details>
<summary>🛠 Действия и проверки (32 опер., чтений/поисков: 64)</summary>

- 🔍 **Чтение / поиск (64):** `AGENTS.md`, `поиск:KeepScreenOn|ScreenSleep|IdleT`, `поиск:SpaceInvaders.Android/**/*.cs`, `поиск:SpaceInvaders/Services/*.cs`, `MainActivity.cs`, `IMusicService.cs`, `AndroidMusicService.cs`, `поиск:IMusicService|MusicService\.`, `App.xaml.cs`, `поиск:.`, `поиск:OnActivated|OnDeactivated|AppS`, `NavigationService.cs`, `AppShell.xaml.cs`, `поиск:class (MusicSettings|DebugSett`, `поиск:MusicSettings\.` и ещё 47
- 💻 **Команда (OK):** `$base = "$env:USERPROFILE\.nuget\packages\xamarin.forms\5.0.0.2196\lib"; Get-ChildItem $base | Select-Object -ExpandProperty Name`
- 💻 **Команда (OK):** `$p = "$env:USERPROFILE\.nuget\packages\xamarin.forms\5.0.0.2196\lib\MonoAndroid10.0"; Get-ChildItem $p -Filter *.dll | Select-Object -ExpandProperty Name; $d = ...`
- 💻 **Команда (OK):** `$f = "C:\Users\20051\.nuget\packages\xamarin.forms\5.0.0.2196\lib\MonoAndroid10.0\Xamarin.Forms.Platform.Android.dll" $asm = [System.Reflection.Assembly]::LoadF...`
- 💻 **Команда (OK):** `$f = "C:\Users\20051\.nuget\packages\xamarin.forms\5.0.0.2196\lib\MonoAndroid10.0\Xamarin.Forms.Platform.Android.dll" $asm = [System.Reflection.Assembly]::LoadF...`
- 💻 **Команда (OK):** `$f = "C:\Users\20051\.nuget\packages\xamarin.forms\5.0.0.2196\lib\MonoAndroid10.0\Xamarin.Forms.Platform.Android.dll" $asm = [System.Reflection.Assembly]::LoadF...`
- 💻 **Команда (OK):** `$f = "C:\Users\20051\.nuget\packages\xamarin.forms\5.0.0.2196\lib\MonoAndroid10.0\Xamarin.Forms.Platform.Android.dll" $asm = [System.Reflection.Assembly]::LoadF...`
- 💻 **Команда (OK):** `$f = "C:\Users\20051\.nuget\packages\xamarin.forms\5.0.0.2196\lib\MonoAndroid10.0\Xamarin.Forms.Platform.Android.dll" $asm = [System.Reflection.Assembly]::LoadF...`
- 💻 **Команда (OK):** `$f = "C:\Users\20051\.nuget\packages\xamarin.forms\5.0.0.2196\lib\MonoAndroid10.0\Xamarin.Forms.Platform.Android.dll" $asm = [System.Reflection.Assembly]::LoadF...`
- 💻 **Команда (OK):** `$f = "C:\Users\20051\.nuget\packages\xamarin.forms\5.0.0.2196\lib\MonoAndroid10.0\Xamarin.Forms.Platform.Android.dll" $asm = [System.Reflection.Assembly]::LoadF...`
- 💻 **Команда (OK):** `$f = "C:\Users\20051\.nuget\packages\xamarin.forms\5.0.0.2196\lib\MonoAndroid10.0\Xamarin.Forms.Platform.Android.dll" $asm = [System.Reflection.Assembly]::LoadF...`
- 💻 **Команда (OK):** `$f = "C:\Users\20051\.nuget\packages\xamarin.forms\5.0.0.2196\lib\MonoAndroid10.0\Xamarin.Forms.Platform.Android.dll" $asm = [System.Reflection.Assembly]::LoadF...`
- 💻 **Команда (OK):** `$f = "C:\Users\20051\.nuget\packages\xamarin.forms\5.0.0.2196\lib\MonoAndroid10.0\Xamarin.Forms.Platform.Android.dll" $asm = [System.Reflection.Assembly]::LoadF...`
- 💻 **Команда (OK):** `Get-Command ilspycmd, monodis, ildasm -ErrorAction SilentlyContinue | Select-Object Name, Source $emu = "$env:LOCALAPPDATA\Android\Sdk\emulator\emulator.exe"; "...`
- 💻 **Команда (OK):** `Get-Command dotnet | Select-Object -ExpandProperty Source; dotnet --list-sdks; Get-ChildItem "C:\Program Files (x86)\Microsoft Visual Studio\2022" -Directory -E...`
- 💻 **Команда (OK):** `$sw = [Diagnostics.Stopwatch]::StartNew() $out = & dotnet tool install --global ilspycmd --version 9.1.0.7988 2>&1 $out | Select-Object -Last 20 "elapsed: " + $...`
- 💻 **Команда (OK):** `$ilspy = "$env:USERPROFILE\.dotnet\tools\ilspycmd.exe" $dll = "C:\Users\20051\.nuget\packages\xamarin.forms\5.0.0.2196\lib\MonoAndroid10.0\Xamarin.Forms.Platfor...`
- 💻 **Команда (OK):** `$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" New-Item -ItemType Directory -Force "C:\Users\20051\Desktop\РМП\Project\_probe" | Out-Null & $adb ...`
- 💻 **Команда (OK):** `$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" & $adb shell cmd power set-mode 0 & $adb shell settings put system screen_off_timeout 10000 & $adb...`
- 💻 **Команда (OK):** `$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" & $adb shell input keyevent 224 & $adb shell wm dismiss-keyguard Start-Sleep -Seconds 3 & $adb she...`
- 💻 **Команда (OK):** `$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" $sw = [Diagnostics.Stopwatch]::StartNew() & $adb shell input keyevent 224; & $adb shell wm dismiss...`
- 💻 **Команда (OK):** `$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" & $adb shell settings put system screen_off_timeout 2147483647 & $adb shell input keyevent 224; & ...`
- 💻 **Команда (OK):** `$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" & $adb shell uiautomator dump /sdcard/ui1.xml | Out-Null & $adb pull /sdcard/ui1.xml "C:\Users\200...`
- 💻 **Команда (OK):** `$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" & $adb shell input tap 540 1484 Start-Sleep -Seconds 3 & $adb shell screencap -p /sdcard/s4.png; &...`
- 💻 **Команда (OK):** `$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" & $adb shell am force-stop com.companyname.spaceinvaders & $adb shell monkey -p com.companyname.sp...`
- 💻 **Команда (OK):** `$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" & $adb shell input tap 540 1014 Start-Sleep -Seconds 6 & $adb shell screencap -p /sdcard/s6.png; &...`
- 💻 **Команда (OK):** `$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" & $adb shell input tap 540 1074 Start-Sleep -Seconds 8 & $adb shell dumpsys window 2>&1 | Select-S...`
- 💻 **Команда (OK):** `$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" & $adb logcat -d -b crash 2>&1 | Select-Object -Last 40 "=== ANR ===" & $adb logcat -d 2>&1 | Sele...`
- 💻 **Команда (OK):** `$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" & $adb shell am force-stop com.companyname.spaceinvaders & $adb shell am start -n com.companyname....`
- 💻 **Команда (OK):** `$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" & $adb shell input tap 540 1014 Start-Sleep -Seconds 6 & $adb shell screencap -p /sdcard/s9.png; &...`
- 💻 **Команда (OK):** `$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" & $adb shell input tap 540 1454 Start-Sleep -Seconds 8 & $adb shell screencap -p /sdcard/s10.png; ...`
- 💻 **Команда (OK):** `cd "C:\Users\20051\Desktop\РМП\Project"; git status --short; git log --oneline -3; git branch --show-current`
- 💻 **Команда (OK):** `cd "C:\Users\20051\Desktop\РМП\Project"; git diff -- SpaceInvaders.Android/Services/AndroidMusicService.cs`

</details>

### ❓ Интерактивный опрос

- **Где держать экран:** Как держать экран включённым?
  - *Варианты:* Только в бою и обучении (Рекомендую) | Во всём приложении, пока игра открыта | Оба варианта + переключатель в «Настройках»
  - **Ответ пользователя:** Свой ответ: пока подумаю

## 🤖 Ассистент (2026-12-04 18:10 (+05:00))

Понял — решать пока не надо, вопрос оставляю открытым. Ниже всё, что нужно для спокойного выбора.

## Почему экран гаснет

В игре сейчас никто не просит Android «не гасить экран», поэтому работает системный таймер телефона («Спящий режим» в настройках Huawei). Я проверил на эмуляторе с таймером 10 секунд: приложение запущено — **экран уснул через 6 секунд**. На твоём телефоне выйдет то же самое ровно по системному таймеру. Стоит уточнить: пока трогаешь экран, он не гаснет — гаснет, только когда палец не касается.

## Как это лечится (три варианта из вопроса)

**Вариант 1 — только в бою и обучении.**
- Гасчит экран в меню, «Настройках», «Таблице рекордов», на слайдах интро/эпилога, на экране результатов.
- В бою палец постоянно двигается, а экран и так не гаснет — значит, эффект виден в основном на долгих паузах боя (отсчёт, реплики, карта секторов).
- Минус: если отвернуться от телефона на пару минут во время боя, экран будет гореть и жечь батарею.

**Вариант 2 — во всём приложении, пока игра открыта.**
- Экран не гаснет нигде: в меню, настройках, бою.
- Самый простой и предсказуемый вариант — всегда работает так, как ты ожидаешь.
- Минус: приложения без активности (меню открыто и лежит) расходуют батарею.

**Вариант 3 — оба варианта + переключатель в «Настройках».**
- В «Настройках» появляется пункт вроде «Не гасить экран в бою» с включённым состоянием по умолчанию.
- Гибко, но добавляется новая настройка (и в русскую, и в английскую версию) — а по правилу проекта R13 новые настройки без твоего подробного разбора не добавляются.
- Плюс: в Меню разработчика это тоже придётся отображать, чтобы оно было синхронно с «Настройками».

## Что мне понадобится от тебя, когда решишь

1. **Где держать** — вариант 1, 2 или 3.
2. **Должно ли и после паузы** — если экран в бою будет держаться всегда, то и во время паузы не погаснет. Или лучше, чтобы на паузе экран гаснул по системному таймеру (как в меню)?

Как решишь — я распишу конкретные правки под этот выбор и спрошу подтверждение, после чего сделаю, соберу и опубликую новую сборку.
