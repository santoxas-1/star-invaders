# 30. 📝 Документация｜Ревизия устаревших файлов

- **ID сессии:** `session-7748cdd4-0014-42b0-a4a8-3f577fe20644`
- **Начало:** 2026-12-03 09:49 (+05:00)
- **Последняя активность:** 2026-12-03 10:31 (+05:00)
- **Модель:** gemini-pro-orchestrator-neon

<!-- AI_SUMMARY_START -->
> **Краткая выжимка:** Проведён аудит 43 Markdown-файлов проекта относительно реального кода версии v0.6020. Пять устаревших документов перенесены в архив (docs/archive/ и AGENTS/specs/archive/), актуальные документы (docs/, AGENTS/, balance/*.md, scenario/) синхронизированы, а также внедрён полный контур автообновления и валидации (sync_docs.py, sync-docs.ps1, вызовы из bump-version.ps1 и publish-release.ps1, Git-хук pre-commit и GitHub Actions docs-check.yml). Проверки документации, CI и 75/75 тестов пройдены успешно, изменения отправлены в master.
>
> - **Тема:** Ревизия документации, архивирование старых файлов и автосинхронизация
> - **Теги:** `документация`, `автоматизация`, `CI`, `Git-хуки`, `архив`
> - **Итог:** Реализовано
> - **Запросы и решения:** Пользователь поставил задачу очистить устаревшие файлы и настроить самообновление документации. В опросе выбрал: перенести старые файлы в архив, включить полный контур автоматизации (скрипт + pre-commit + GitHub Actions + правила для ИИ), обновить только .md-документацию баланса без правки игровых JSON и сразу зафиксировать материалы docs/research/ в Git с пушем в master.
> - **Проблемы и исправления:** При записи .githooks/pre-commit через heredoc с '<' возникла синтаксическая ошибка PowerShell — файл создали напрямую с принудительными концами строк LF. Запуск dotnet test без --no-build спотыкался о кэш project.assets.json после MSBuild (прогнано с --no-build, все 75/75 тестов прошли), а также поправлены .gitignore и sync_docs.py.
<!-- AI_SUMMARY_END -->

---

## 👤 Пользователь (2026-12-03 09:51 (+05:00))

мне надо проанализировать всю документацию проекта и обновить ее 
тк есть файлы которые уже очень старые мб уже не нужные и тп 
так же хочу чтоб документация сама обновлялась делалалсь актуальной и тп

<details>
<summary>🛠 Действия и проверки (4 опер., чтений/поисков: 68)</summary>

- 🔍 **Чтение / поиск (68):** `поиск:**/*`, `SKILL.md`, `AGENTS.md`, `STAGES.md`, `GIT_WORKFLOW.md`, `ORCHESTRATION.md`, `поиск:**/*.md`, `поиск:scripts/**/*`, `поиск:.github/**/*`, `поиск:docs/**/*`, `поиск:AGENTS/**/*`, `поиск:balance/**/*`, `SETUP.md`, `TROUBLESHOOTING.md`, `version.json` и ещё 41
- 💻 **Команда (OK):** `Set-Location 'C:\Users\20051\Desktop\РМП\Project'; git status -sb; Write-Output '---BRANCHES---'; git branch -a; Write-Output '---TAGS---'; git tag -l --sort=-c...`
- 💻 **Команда (OK):** `Set-Location 'C:\Users\20051\Desktop\РМП\Project' Write-Output '=== VERSION.JSON ===' Get-Content version.json Write-Output '=== GIT DIFF STAT ===' git diff --s...`
- 💻 **Команда (OK):** `Set-Location 'C:\Users\20051\Desktop\РМП\Project' Write-Output '=== BROKEN RELATIVE LINKS AUDIT ===' $mds = Get-ChildItem -Recurse -File -Filter '*.md' | Where-...`
- 💻 **Команда (OK):** `Set-Location 'C:\Users\20051\Desktop\РМП\Project' Write-Output '=== PYTHON VERSION ===' python --version Write-Output '=== DOCS/MEDIA ===' if (Test-Path 'docs\m...`

</details>

## 🤖 Ассистент (2026-12-03 09:59 (+05:00))

Провёл полный аудит всей документации проекта (**43 Markdown-файла**) и сверил её с реальным кодом (`v0.6020`, `SpaceInvaders/`, `SpaceInvaders.Tests` — **75 тестов** в **15 файлах**, `version.json`, `.csproj`, `Resources/Balance/*.json` и `scripts/`). Битых ссылок сейчас `0`, но накопились устаревшие файлы, противоречия со стеком/правилами `R1–R11` и ручной рассинхрон между документами.

---

### 1. Устаревшие и дублирующие файлы (кандидаты на удаление или архив)

| Файл | Проблема | Рекомендация |
|---|---|---|
| [changelog-v0.1.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/changelog-v0.1.md>) | Исторический лог первой сборки `v0.1` (`PlayerBaseSpeed = 165`, `versionName="0.1"`, удаление 36 старых PNG). Ниоткуда для человека не ссылается; вся история давно в [CHANGELOG.md](<file:///C:/Users/20051/Desktop/РМП/Project/CHANGELOG.md>). | **Удалить** |
| [plan.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/plan.md>) | Первоначальный план этапов `0–8`: отмечен готовым только Этап 0; содержит уже запрещённые или отменённые пункты (`IDispatcherTimer` из MAUI, `Flyout`, 3 сложности `Easy/Normal/Hard`, расписание тем, альбом, звук в `v0.65`). Полностью перекрыт [roadmap.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/roadmap.md>), [implementation-plan.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/implementation-plan.md>) и [STAGES.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/STAGES.md>). | **Удалить** |
| [future-design.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/future-design.md>) | Помечен как «ранний черновик»: разделы 1–5 описывают отменённую кампанию *Sky Force* (3 звезды, активная ЭМИ-бомба, «Огневая мощь», 4 пушки без Рельсотрона). **Единственная актуальная часть** — последний блок про развитие **LootLocker** (`v0.6011+`). | **Перенести блок LootLocker в [roadmap.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/roadmap.md>), а файл удалить** |
| [dev-menu.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/dev-menu.md>) | Одноразовая спека на 518 строк времён `v0.602`: утверждает, что *«Shell не используется, `App.GetService` всегда `null`, `SettingsPage` нигде не открывается, есть сброс `TutorialCompleted`»*. В реальности DEV-меню давно выросло (`DebugMenuPage` + `DebugTutorialPage`, канал обновлений, позывной LootLocker, тестер волн/формаций/seed). | **Удалить или сжать до краткого актуального справочника / убрать в архив** |
| [v0.65-tz-closure.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/v0.65-tz-closure.md>) | Веха `v0.65` полностью закрыта, но внутри висят неотмеченные чекбоксы `[ ]`, «промпт запуска», звук и альбомная ориентация. Актуальный аудит ТЗ живёт в [assignment-checklist.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/assignment-checklist.md>). | **Удалить или перенести в `AGENTS/specs/archive/`** |

---

### 2. Актуальные файлы, которые нужно обновить (найденные расхождения)

- **[architecture.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/architecture.md>):** застрял на **`v0.602`**. Не хватает более 20 реальных классов (`DebugTutorialPage/VM`, `UpdatePromptPage/VM`, `BackArrowButton`, `OverlayAnimator`, `TapAnimation`, `DeterministicRng`, `EnemyAiCoordinator`, `GameFeelController`, `GameInputCoordinator`, `GameSessionPersistence`, `GitHubUpdateService`, `LootLockerLeaderboardService`, `PlayerProfileService`, `ScoreHudAnimator`, `Tutorial*` координаторы и **8 из 15** тестовых файлов); неверно указано, что модальный только `SettingsPage` (на деле все 7 вторичных экранов модальные).
- **[setup.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/setup.md>):** зашита старая сборка `SpaceInvaders_0.603.apk`; советы противоречат правилам `R1 / R3 / R11` (предлагает держать `java` в `PATH`, собирать `MSBuild` без `-restore -nr:false` и «изменять установку VS», что ломает Xamarin); нет `Signing.local.props.example` и точных версий NuGet.
- **[roadmap.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/roadmap.md>)** и **[implementation-plan.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/implementation-plan.md>):** указана база `v0.6019`; `v0.65` всё ещё описана с отменённым альбомом, расписанием тем и звуком (перенесённым в `v0.8`); в `v0.7.3` осталась старая привязка «Ангар после обучения» (отменена в `v0.6013`); не отражены утверждённые инженерные решения из [docs/research/README.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/research/README.md>).
- **[wiki.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/wiki.md>):** раздел «Что появится дальше» взял устаревшие цены/список (`Лазер 500`, `Дробовик 900`, `Ракеты 1400`, нет Рельсотрона, Минёра, Ремонтника и двух боссов; указаны «Сектор 2/3» вместо Дистанций 5/10/15/20).
- **[decisions.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/decisions.md>):** `ADR-012` (расписание тем) не помечен `Superseded`; `ADR-006` называет кнопки основным управлением вместо сенсора `touch`; `ADR-016` ссылается на `future-design.md` и `GameEngine`; `ADR-018` фиксирует старые цифры `v0.1` (`PlayerBaseSpeed = 165` вместо `195`) без пометки «исторический снимок»; не добавлены ADR по `v0.604–v0.6020` (отказ от альбома, перенос звука, LootLocker, автообновление, независимость от обучения).
- **[assignment-checklist.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/assignment-checklist.md>):** указана версия `v0.6019` вместо `v0.6020`.
- **[intro-and-tutorial.md](<file:///C:/Users/20051/Desktop/РМП/Project/scenario/intro-and-tutorial.md>):** ссылка на `future-design.md`; описано 2 кнопки в паузе (сейчас их 4 с «Начать заново» и «Настройки»); указан порог босса `~50% HP` (в `enemies_and_bosses.json` фактически `900 / 3000 = 30%`).
- **Контур `AGENTS/` и скрипты:**
  - В [AGENTS.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/AGENTS.md>) §4 карта репозитория не знает про `roadmap.md`, `implementation-plan.md`, `wiki.md`, `docs/research/`, зато упоминает `changelog-v0.1.md`, `plan.md`, `future-design.md`.
  - В [SETUP.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/SETUP.md>) §7/§11.4 и [GIT_WORKFLOW.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/GIT_WORKFLOW.md>) §5 команды `MSBuild` без `-restore -nr:false` (противоречит `R11`), а в `GIT_WORKFLOW.md` §4 нарисованы несуществующие подпапки (`GameEngine/`, `Services/Audio/`, `Services/Database/`).
  - В [STAGES.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/STAGES.md>) заголовок `v0.605–v0.6019` (внутри уже `v0.6020`), в [v0.7-hangar-swift.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/v0.7-hangar-swift.md>) указано «после `v0.6019`», а в [bump-version.ps1](<file:///C:/Users/20051/Desktop/РМП/Project/scripts/bump-version.ps1>) комментарий ссылается на удалённый путь `docs/git-workflow.md`.
- **Папка [balance/](<file:///C:/Users/20051/Desktop/РМП/Project/balance/README.md>):** плановые секции (`economy-and-upgrades.md`, `ships-and-weapons.md`, `enemies-and-bosses.md`, `waves-and-drops.md`) расходятся с [roadmap.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/roadmap.md>) (старые ветки Ангара, 4 пушки без Рельсотрона, ЭМИ-бомба в луте). Важный нюанс по `R10`: `balance/*.md` генерируются из `SpaceInvaders/Resources/Balance/*.json` — правка самих `.json` затрагивает ресурсы приложения (потребует сборку/релиз APK), а правка только `.md` и скриптов — нет.
- **Незакоммиченные файлы сейчас в рабочем дереве:** новая папка [docs/research/](<file:///C:/Users/20051/Desktop/РМП/Project/docs/research/README.md>) (7 файлов от 2026-12-03) и правки в 4 спеках `AGENTS/specs/v0.7–v1.0.md` — их тоже нужно включить в карту документации.

---

### 3. Как сделать, чтобы документация обновлялась сама

На машине установлен **Python 3.15**, а в проекте уже есть похожий механизм [sync_balance.py](<file:///C:/Users/20051/Desktop/РМП/Project/scripts/sync_balance.py>). Предлагаю выстроить **автообновляемый контур документации**:

1. **Единый генератор + валидатор `scripts/sync_docs.py` + `scripts/sync-docs.ps1`** (без сторонних библиотек):
   - Читает **реальный код** как единственный источник правды: `version.json`, `SpaceInvaders.csproj` (версии NuGet), дерево классов `SpaceInvaders/` и `SpaceInvaders.Android/`, DI-сервисы из `App.xaml.cs`, маршруты из `AppShell.xaml.cs`, `GameDraft.CurrentSchemaVersion`, число чекпоинтов в `DebugMoment.cs`, точное число `[TestMethod]` по каждому файлу в `SpaceInvaders.Tests/` и текущие цифры из `Resources/Balance/*.json`.
   - Автоматически переписывает только маркерные блоки `<!-- AUTO-DOCS:START ... --> ... <!-- AUTO-DOCS:END -->` (не затирая ручной текст) в `docs/00-status.md`, `docs/architecture.md`, `docs/assignment-checklist.md`, `docs/setup.md`, `docs/roadmap.md`, `docs/wiki.md`, `AGENTS/AGENTS.md`, `AGENTS/SETUP.md`.
   - В режиме **`--check`** ловит устаревшие авто-блоки, битые относительные ссылки/картинки, рассинхрон версий (`version.json` ↔ `GameConfig.cs` ↔ `AndroidManifest.xml`) и ссылки на удалённые документы.
2. **Встройка в конвейер, чтобы ничего не забывать:**
   - Автовызов `sync-docs.ps1` внутри [bump-version.ps1](<file:///C:/Users/20051/Desktop/РМП/Project/scripts/bump-version.ps1>) и проверка в [publish-release.ps1](<file:///C:/Users/20051/Desktop/РМП/Project/scripts/publish-release.ps1>).
   - Локальный Git-хук (`.githooks/pre-commit`) и/или GitHub Actions workflow (`.github/workflows/docs-sync.yml`).
   - Обязательный шаг в правилах для ИИ ([AGENTS/AGENTS.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/AGENTS.md>) и [ORCHESTRATION.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/ORCHESTRATION.md>)) — каждый следующий ИИ будет запускать `sync-docs.ps1` и `sync-docs.ps1 -Check` перед коммитом.

Уточни, пожалуйста, 4 момента, чтобы я выполнил всё ровно так, как тебе удобно:

### ❓ Интерактивный опрос

- **Старые файлы:** Что делаем с устаревшими и дублирующими файлами документации?
  - *Варианты:* Удалить совсем (Рекомендуется) | Перенести в архив | Удалить старые docs, а закрытые спеки в архив
- **Автообновление доков:** Какой уровень автоматизации обновления документации настроить?
  - *Варианты:* Полный контур (скрипт + pre-commit + GitHub Actions + ИИ) (Рекомендуется) | Только локально и в скриптах релизов (без GitHub Actions) | Скрипт + авто-коммит через GitHub Actions (без pre-commit)
- **Плановый баланс:** Как поступить с расхождением планового баланса в папке balance/ и Resources/Balance/*.json?
  - *Варианты:* Обновить только .md-документацию, JSON оставить на v0.7 (Рекомендуется) | Синхронизировать и balance/*.md, и Resources/Balance/*.json сейчас
- **Фиксация в Git:** Включать ли новые docs/research/ и сразу коммитить итог в Git?
  - *Варианты:* Включить docs/research/ и всё закоммитить/запушить (Рекомендуется) | Оставить без коммита, проверю diff сам

<details>
<summary>🛠 Действия и проверки (74 опер., чтений/поисков: 35)</summary>

- 🔍 **Чтение / поиск (35):** `ships_and_weapons.json`, `enemies_and_bosses.json`, `timings.json`, `GameDraftSerializer.cs`, `task-94.log`, `.gitignore`, `GamePage.xaml`, `DebugMenuPage.xaml`, `dev-menu.md`, `TROUBLESHOOTING.md`, `GameViewModel.cs`, `FrameLoop.cs`, `GameRenderer.cs`, `DebugMenuViewModel.cs`, `DebugSettings.cs` и ещё 15
- 💻 **Команда (OK):** `Set-Location 'C:\Users\20051\Desktop\РМП\Project' Write-Output '=== GIT CONFIG LOCAL ===' git config --list --local Write-Output '=== SH / BASH AVAILABLE FOR GI...`
- 💻 **Команда (OK):** `Set-Location 'C:\Users\20051\Desktop\РМП\Project' git status -sb git add docs/research/ AGENTS/specs/v0.7-hangar-swift.md AGENTS/specs/v0.8-arsenal-bestiary-aud...`
- 💻 **Команда (OK):** `Set-Location 'C:\Users\20051\Desktop\РМП\Project' New-Item -ItemType Directory -Force -Path 'docs/archive', 'AGENTS/specs/archive' | Out-Null git mv 'docs/chang...`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\archive\changelog-v0.1.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\archive\plan.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\archive\plan.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\archive\future-design.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\archive\future-design.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\specs\archive\dev-menu.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\specs\archive\v0.65-tz-closure.md`
- 📝 **Создан/перезаписан файл:** `C:\Users\20051\Desktop\РМП\Project\docs\archive\README.md`
- 💻 **Команда (OK):** `Set-Location 'C:\Users\20051\Desktop\РМП\Project' Select-String -Path 'CHANGELOG.md','docs\research\*.md' -Pattern 'future-design|changelog-v0\.1|plan\.md|dev-m...`
- 💻 **Команда (OK):** `Set-Location 'C:\Users\20051\Desktop\РМП\Project' Select-String -Path 'SpaceInvaders\SpaceInvaders.csproj' -Pattern 'PackageReference' Select-String -Path 'Spac...`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\roadmap.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\roadmap.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\roadmap.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\implementation-plan.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\implementation-plan.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\implementation-plan.md`
- 📝 **Создан/перезаписан файл:** `C:\Users\20051\Desktop\РМП\Project\docs\architecture.md`
- 📝 **Создан/перезаписан файл:** `C:\Users\20051\Desktop\РМП\Project\docs\setup.md`
- 📝 **Создан/перезаписан файл:** `C:\Users\20051\Desktop\РМП\Project\docs\wiki.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\decisions.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\decisions.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\decisions.md`
- 📝 **Создан/перезаписан файл:** `C:\Users\20051\Desktop\РМП\Project\docs\00-status.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\assignment-checklist.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\assignment-checklist.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\README.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\scenario\intro-and-tutorial.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\scenario\intro-and-tutorial.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\scenario\intro-and-tutorial.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\scenario\intro-and-tutorial.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\roadmap.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\scripts\sync_balance.py`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\STAGES.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\STAGES.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\STAGES.md`
- 📝 **Создан/перезаписан файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\specs\README.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\specs\v0.7-hangar-swift.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\specs\v0.7-hangar-swift.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\roadmap.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\decisions.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\STAGES.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\specs\v0.7-hangar-swift.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\AGENTS.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\AGENTS.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\SETUP.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\SETUP.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\SETUP.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\GIT_WORKFLOW.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\GIT_WORKFLOW.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\GIT_WORKFLOW.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\ORCHESTRATION.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\ORCHESTRATION.md`
- 💻 **Команда (OK):** `Set-Location 'C:\Users\20051\Desktop\РМП\Project' python -c "lines = open('docs/roadmap.md', encoding='utf-8').read().splitlines(True); print(''.join(f'{i+1}: {...`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\AGENTS.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\ORCHESTRATION.md`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\docs\roadmap.md`
- 📝 **Создан/перезаписан файл:** `C:\Users\20051\Desktop\РМП\Project\scripts\sync_docs.py`
- 📝 **Создан/перезаписан файл:** `C:\Users\20051\Desktop\РМП\Project\scripts\sync-docs.ps1`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\scripts\bump-version.ps1`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\scripts\bump-version.ps1`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\scripts\publish-release.ps1`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\scripts\publish-release.ps1`
- 📝 **Создан/перезаписан файл:** `C:\Users\20051\Desktop\РМП\Project\.gitattributes`
- 📝 **Создан/перезаписан файл:** `C:\Users\20051\Desktop\РМП\Project\scripts\install-git-hooks.ps1`
- 📝 **Создан/перезаписан файл:** `C:\Users\20051\Desktop\РМП\Project\.github\workflows\docs-check.yml`
- ❌ **Команда (ошибка, exit 1):** `Set-Location 'C:\Users\20051\Desktop\РМП\Project' python - <<'PY' hook = """#!/bin/sh set -e  staged=$(git diff --cached --name-only) [ -z "$staged" ] && exit 0...`
  ```text
  Command output:
  At line:2 char:11
  + python - <<'PY'
  +           ~
  Missing file specification after redirection operator.
  At line:2 char:10
  + python - <<'PY'
  +          ~
  The '<' operator is reserved for future use.
  At line:2 char:11
  + python - <<'PY'
  +           ~
  The '<' operator is reserved for future use.
  At line:35 char:24
  + changed_docs=$($PY_CMD scripts/sync_docs.py --list-changed)
  +                        ~~~~~~~~~~~~~~~~~~~~
  Unexpected token 'scripts/sync_docs.py' in expression or statement.
      + CategoryInfo          : ParserError: (:) [], ParentContainsErrorRecordException
      + FullyQualifiedErrorId : MissingFileSpecification
  ```
- 📝 **Создан/перезаписан файл:** `C:\Users\20051\Desktop\РМП\Project\.githooks\pre-commit`
- 💻 **Команда (OK):** `Set-Location 'C:\Users\20051\Desktop\РМП\Project' python -c "from pathlib import Path; p = Path('.githooks/pre-commit'); b = p.read_bytes().replace(b'\r\n', b'\...`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\AGENTS\AGENTS.md`

</details>

## 🤖 Ассистент (2026-12-03 10:10 (+05:00))

Синхронизация документации и установка Git-хуков прошли успешно; сейчас выполняется прогон юнит-тестов `dotnet test SpaceInvaders.Tests`, дож­дусь завершения и перейду к финальным коммитам.

## 👤 Пользователь (2026-12-03 10:14 (+05:00))

готово?

<details>
<summary>🛠 Действия и проверки (5 опер., чтений/поисков: 1)</summary>

- 🔍 **Чтение / поиск (1):** `SpaceInvaders.csproj.nuget.g.targets`
- 💻 **Команда (OK):** `Set-Location 'C:\Users\20051\Desktop\РМП\Project' git status -sb Write-Output '--- LOG ---' git log -n 3 --oneline Write-Output '--- CODE DIFF ---' git diff --n...`
- 💻 **Команда (OK):** `Set-Location 'C:\Users\20051\Desktop\РМП\Project' python -c "import json; d=json.load(open('SpaceInvaders/obj/project.assets.json', encoding='utf-8')); t=d['tar...`
- 💻 **Команда (OK):** `Set-Location 'C:\Users\20051\Desktop\РМП\Project' dotnet test SpaceInvaders.Tests/SpaceInvaders.Tests.csproj --no-build Write-Output '--- NUGET.G.TARGETS ---' G...`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\.gitignore`
- ✏️ **Изменён файл:** `C:\Users\20051\Desktop\РМП\Project\scripts\sync_docs.py`

</details>

## 🤖 Ассистент (2026-12-03 10:16 (+05:00))

Выполняю финальные коммиты с проверкой через `pre-commit` и отправку в `origin/master`, ожидаю завершения задачи.

## 👤 Пользователь (2026-12-03 10:20 (+05:00))

готово?

<details>
<summary>🛠 Действия и проверки (1 опер., чтений/поисков: 0)</summary>

- 💻 **Команда (OK):** `Set-Location 'C:\Users\20051\Desktop\РМП\Project' if (Test-Path 'scripts\__pycache__') { Remove-Item 'scripts\__pycache__' -Recurse -Force } powershell -Executi...`

</details>

## 🤖 Ассистент (2026-12-03 10:20 (+05:00))

Да, всё готово: вся документация приведена в актуальное состояние под **`v0.6020`**, устаревшие файлы перенесены в архив, настроен полный контур автообновления и валидации, а изменения зафиксированы тремя коммитами в `master` и отправлены на GitHub.

---

### 1. Что перенесено в архив
- В каталог архива перенесены:
  - [changelog-v0.1.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/archive/changelog-v0.1.md>) (история объединена в [CHANGELOG.md](<file:///C:/Users/20051/Desktop/РМП/Project/CHANGELOG.md>));
  - [plan.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/archive/plan.md>) (заменён на [roadmap.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/roadmap.md>), [implementation-plan.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/implementation-plan.md>) и [STAGES.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/STAGES.md>));
  - [future-design.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/archive/future-design.md>) (актуальный блок по **LootLocker** перенесён в [roadmap.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/roadmap.md));
  - [dev-menu.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/archive/dev-menu.md>) и [v0.65-tz-closure.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/archive/v0.65-tz-closure.md>).
- Добавлен оглавляющий индекс [archive/README.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/archive/README.md>), внутри архивных файлов проставлены пометки о замене и исправлены относительные ссылки.

---

### 2. Какие живые документы обновлены
- **Для человека (`docs/`, `scenario/`, `README.md`):**
  - [architecture.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/architecture.md>) — актуализирован под `v0.6020`: все слои классов, DI-регистрации из `App.xaml.cs`, маршруты `AppShell`, актуальная схема игрового цикла и описание `DEV`-меню.
  - [roadmap.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/roadmap.md>) и [implementation-plan.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/implementation-plan.md>) — зафиксированы итоги `v0.65` (портретная фиксация, звук перенесён в `v0.8`, расписание тем убрано, Ангар без блокировки обучением), добавлены разделы по решениям из [docs/research/README.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/research/README.md>) и развитию LootLocker.
  - [setup.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/setup.md>) — приведён в соответствие с правилами `R1 / R3 / R11` (JDK 17, `MSBuild` через `SpaceInvaders.sln -restore -nr:false`, `Signing.local.props`, `install-emulator.ps1`, актуальные версии NuGet).
  - [wiki.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/wiki.md>) — текущие характеристики подтягиваются напрямую из JSON-баланса, раздел планового контента выровнен под `roadmap.md` (Рельсотрон, 4 новых врага, 3 элитные модификации, 4 босса на Дистанциях 5/10/15/20).
  - [decisions.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/decisions.md>) — обновлены `ADR-006`, `ADR-012`, `ADR-016`, `ADR-018` и добавлены `ADR-019`–`ADR-022`.
  - Обновлены [00-status.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/00-status.md>), [assignment-checklist.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/assignment-checklist.md>), [README.md](<file:///C:/Users/20051/Desktop/РМП/Project/README.md>) и [intro-and-tutorial.md](<file:///C:/Users/20051/Desktop/РМП/Project/scenario/intro-and-tutorial.md>) (пауза с 4 кнопками, шаг отсчёта `1.0 с`, порог 3-й фазы босса `900 / 3000 HP = 30%`).
- **Баланс (`.md` / `.csv` без изменения игровых JSON):**
  - В [sync_balance.py](<file:///C:/Users/20051/Desktop/РМП/Project/scripts/sync_balance.py>) обновлены описания и выполнен `--from-json`: синхронизированы [timings.md](<file:///C:/Users/20051/Desktop/РМП/Project/balance/timings.md>) (`countdownStepDurationSeconds = 1`), [timings.csv](<file:///C:/Users/20051/Desktop/РМП/Project/balance/csv/timings.csv>), [economy-and-upgrades.md](<file:///C:/Users/20051/Desktop/РМП/Project/balance/economy-and-upgrades.md>) и [balance/README.md](<file:///C:/Users/20051/Desktop/РМП/Project/balance/README.md>). Файлы в `SpaceInvaders/Resources/Balance/` не изменялись.
- **Для ИИ-агентов (`AGENTS/`):**
  - Обновлены [AGENTS.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS.md>), [AGENTS/AGENTS.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/AGENTS.md>) (добавлено правило `R12` про `sync-docs`, авто-статус и авто-карта репозитория), [SETUP.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/SETUP.md>), [STAGES.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/STAGES.md>), [GIT_WORKFLOW.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/GIT_WORKFLOW.md>), [ORCHESTRATION.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/ORCHESTRATION.md>), [AGENTS/specs/README.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/README.md>) и [v0.7-hangar-swift.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/v0.7-hangar-swift.md>).

---

### 3. Контур автообновления и валидации документации
1. **[sync_docs.py](<file:///C:/Users/20051/Desktop/РМП/Project/scripts/sync_docs.py>) и [sync-docs.ps1](<file:///C:/Users/20051/Desktop/РМП/Project/scripts/sync-docs.ps1>)** автоматически обновляют маркерные блоки `<!-- AUTO-DOCS:START ... -->` в 8 файлах напрямую из кода (`version.json`, `GameConfig.cs`, `AndroidManifest.xml`, `SpaceInvaders.csproj`, `GameDraft.cs`, `DebugMoment.cs`, `App.xaml.cs`, `AppShell.xaml.cs`, дерева файлов и `SpaceInvaders.Tests`, `Resources/Balance/*.json`), а в режиме `-Check` проверяют актуальность всех авто-блоков, совпадение версий, отсутствие битых или устаревших ссылок и согласованность `balance/*.md` с игровыми JSON.
2. **[bump-version.ps1](<file:///C:/Users/20051/Desktop/РМП/Project/scripts/bump-version.ps1>)** теперь сам вызывает `sync-docs.ps1` после обновления версии, а **[publish-release.ps1](<file:///C:/Users/20051/Desktop/РМП/Project/scripts/publish-release.ps1>)** запускает `sync-docs.ps1 -Check` перед сборкой и публикацией.
3. **[pre-commit](<file:///C:/Users/20051/Desktop/РМП/Project/.githooks/pre-commit>)** (подключён локально через [install-git-hooks.ps1](<file:///C:/Users/20051/Desktop/РМП/Project/scripts/install-git-hooks.ps1>), `core.hooksPath = .githooks`, LF закреплён в [.gitattributes](<file:///C:/Users/20051/Desktop/РМП/Project/.gitattributes>)) перед каждым коммитом пересчитывает `AUTO-DOCS` и проверяет ссылки.
4. **[docs-check.yml](<file:///C:/Users/20051/Desktop/РМП/Project/.github/workflows/docs-check.yml>)** запускает `python scripts/sync_docs.py --check` в GitHub Actions при каждом `push` и `pull_request` в `master`.

---

### 4. Проверка и Git
- `powershell -ExecutionPolicy Bypass -File scripts\sync-docs.ps1 -Check` → **`Docs check OK: v0.6020 (code 60020), 75 tests in 15 files, 8 synced files, 0 broken links.`** (повторно подтверждено хуком `pre-commit` при создании коммитов).
- Код, XAML и игровые ресурсы (`SpaceInvaders/`, `SpaceInvaders.Android/`, `SpaceInvaders.Tests/`) не изменялись — пересборка и выпуск нового APK по правилу `R10` не требуются.
- Тесты `dotnet test SpaceInvaders.Tests/SpaceInvaders.Tests.csproj --no-build` → **75 из 75 пройдены** (`0` ошибок, `0` пропущено; обычный запуск без `--no-build` спотыкался о кэш `SpaceInvaders/obj/project.assets.json` после прошлой MSBuild-сборки Android-проекта).
- В `origin/master` отправлены 3 коммита:
  1. `764a540` — `docs(research): добавлены материалы исследования и инженерные решения в спеки v0.7–v1.0`
  2. `07415ef` — `docs(audit): архивированы устаревшие документы и актуализирована документация`
  3. `eb17e8b` — `chore(docs): настроен контур автообновления документации (sync_docs, pre-commit, CI)`

<details>
<summary>🛠 Действия и проверки (1 опер., чтений/поисков: 0)</summary>

- 💻 **Команда (OK):** `Set-Location 'C:\Users\20051\Desktop\РМП\Project' git status -sb git log -n 3 --oneline Write-Output '--- GITHUB ACTIONS ---' gh run list --limit 3 2>&1`

</details>

## 🤖 Ассистент (2026-12-03 10:20 (+05:00))

Да, полностью готово и проверено:

- **Репозиторий и Git (`master`):** рабочее дерево чистое, все 3 коммита (`764a540`, `07415ef`, `eb17e8b`) отправлены в `origin/master`.
- **Документация и архив:** 5 устаревших файлов перенесены в [docs/archive/](<file:///C:/Users/20051/Desktop/РМП/Project/docs/archive/README.md>) и [AGENTS/specs/archive/](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/README.md>), все живые документы (`docs/`, `AGENTS/`, `balance/`, `scenario/`, [README.md](<file:///C:/Users/20051/Desktop/РМП/Project/README.md>)) синхронизированы под `v0.6020`.
- **Автообновление и CI:**
  - локально работает [sync-docs.ps1](<file:///C:/Users/20051/Desktop/РМП/Project/scripts/sync-docs.ps1>) + автовызов из [bump-version.ps1](<file:///C:/Users/20051/Desktop/РМП/Project/scripts/bump-version.ps1>) + проверка в [publish-release.ps1](<file:///C:/Users/20051/Desktop/РМП/Project/scripts/publish-release.ps1>);
  - подключён локальный Git-хук [pre-commit](<file:///C:/Users/20051/Desktop/РМП/Project/.githooks/pre-commit>) (`core.hooksPath = .githooks`);
  - в GitHub Actions уже отработал [docs-check.yml](<file:///C:/Users/20051/Desktop/РМП/Project/.github/workflows/docs-check.yml>) (`Docs Sync Check`, run `47041415884`) — **зелёный (`success`, 11 с)**.
- **Код и ресурсы игры:** не изменялись, тесты `SpaceInvaders.Tests` (`--no-build`) — **75/75 пройдены**, выпуск нового APK не требуется.
