# ORCHESTRATION.md — оркестрирование скиллов и экспертов Agency (Star Invaders)

Этот документ задаёт единый протокол совместной работы **15 установленных скиллов**, **экспертов Agency** и правил репозитория `AGENTS/`. Главная цель — **максимальное качество без раздувания контекста и без конфликтов со стеком Xamarin.Forms 5**.

---

## 1. Иерархия приоритетов (разрешение конфликтов)

Если внешний скилл или эксперт противоречит правилам проекта, всегда побеждает более высокий уровень:

1. **Текущее указание пользователя**
2. **`AGENTS/AGENTS.md` (`R1–R12`)** и **`AGENTS/GIT_WORKFLOW.md`**
3. **`AGENTS/TROUBLESHOOTING.md` (`A–G`)** и **`AGENTS/SETUP.md`**
4. **Спецификации вех (`AGENTS/specs/*.md`)** и **`balance/*.md`**
5. **Установленные скиллы** *(процедуры «КАК делать шаг»)*
6. **Эксперты Agency** *(ролевые линзы «КТО проектирует / проверяет»)*

---

## 2. Бюджет и принципы загрузки (Progressive Disclosure)

- **Скилл vs Эксперт vs Lead:**
  - **Скилл** — короткий чек-лист/методика, загружаемая `lead` или исполнителем на конкретном шаге.
  - **Эксперт Agency** — отдельный взгляд (архитектура, геймдизайн, ревью diff, git-схема).
  - **Lead** — координирует, следит за бюджетом контекста, прогоняет `dotnet test` / `MSBuild` и закрывает релиз (`R10`).
- **Максимум `2–3` скилла одновременно на один этап.** Никогда не загружать весь список скиллов в одном ходе.
- **Максимум `2–4` эксперта Agency на задачу**, с узкими заданиями (**< 2 мин** каждое — синхронный `summon_experts` имеет клиентский таймаут 3 мин).
- **1 задача / подрелиз = 1 чистый чат** (не раздувать сессию свыше ~15–20 реплик; аудит показал, что после ~250 КБ падает соблюдение `R10` и `ask_user_question`).

---

## 3. Обязательные фильтры безопасности (Guardrails) для внешних скиллов

| Скилл(ы) | Что адаптировать / запретить в Star Invaders |
|---|---|
| `dotnet-best-practices`, `csharp-refactoring`, `writing-mstest-tests` | `SpaceInvaders` собран под **`netstandard2.0` + Xamarin.Forms `5.0.0.2196`** (`R11`): **запрещены** `.NET MAUI` API (`Border`, `StrokeShape`, `MaximumHeightRequest`, `GraphicsView`, `IDispatcher`) и синтаксис C# 11/12, ломающий `netstandard2.0` (в `SpaceInvaders.Tests` допустим `net8.0`). |
| `msbuild` | CLI-сборка только по `SpaceInvaders.sln -restore -nr:false`; в `Release` строго `<AndroidLinkMode>None</AndroidLinkMode>` (`G5`); пароли подписи хранятся только в gitignored `SpaceInvaders.Android/Signing.local.props`. |
| `android-cli` | Строго запрещено трогать AVD `New_Device_2` (`R2`), сносить приложение во время демо (`R6`) и ставить `arm64-v8a` APK на `x86_64` эмулятор (`G3`); для эмулятора использовать `scripts/install-emulator.ps1`. |
| `game-feel`, `procedural-gen`, `audio-design`, `save-systems` | Игнорировать движковый синтаксис Unity/Godot/Unreal — переносить только паттерны в `BattleWorld`, `EnemyBase`, `EnemyRendererRegistry`, `SKCanvasView` (60 FPS, без per-frame `SKPaint`/`SKPath`), `BalanceService`, `sqlite-net-pcl` и версионированный `GameDraft.CurrentSchemaVersion`. |
| `systematic-debugging` | **Шаг 0** — сначала проверить `AGENTS/TROUBLESHOOTING.md` (A–G) и `git status`. Не запускать сторонние shell-скрипты из каталога скилла на недоверенных шаблонах (использовать методику 4 фаз). |
| `code-review` | Всегда проверять пункты проекта: отсутствие утечек MAUI, 0 per-frame аллокаций SkiaSharp, обратная совместимость SQLite/`GameDraft`, отсутствие секретов в diff. |

---

## 4. Матрица маршрутизации: «Триггер → Скилл → Эксперт Agency»

| Ситуация / этап | Обязательный скилл(ы) (макс. 2–3) | Рекомендуемый эксперт Agency (по ситуации) | Ожидаемый выход (Gate) |
|---|---|---|---|
| **Новая крупная задача / неясные требования** | `grill-me` / `grilling` | `Product Manager` / `Game Designer` (для фич игры) | Пустой фронт дерева решений + подтверждённый план |
| **Реализация C#-кода и рефакторинг** | `dotnet-best-practices` (+ `csharp-refactoring` при рефакторинге) | `Mobile App Builder` / `Software Architect` | Чистый код под `netstandard2.0` / XF5, 0 предупреждений |
| **Написание и расширение юнит-тестов** | `writing-mstest-tests` | — *(или `Mobile App Builder`)* | Все тесты в `SpaceInvaders.Tests` зелёные |
| **Ошибка сборки, MSBuild, XAML, `testhost`** | `systematic-debugging` + `msbuild` | — *(после сверки с `TROUBLESHOOTING.md` G1–G7)* | Найденная первопричина + фикс + запись в `TROUBLESHOOTING.md` |
| **Проблема эмулятора, `adb`, UI-дампа, Huawei** | `systematic-debugging` + `android-cli` | `Mobile App Builder` | Проверенное поведение на `pixel_5_-_api_28` |
| **Веха `v0.7` (Ангар, экономика, «Стриж»)** | `save-systems` + `game-feel` (+ `writing-mstest-tests`) | `Economy Designer` + `Mobile App Builder` + `UI Designer` | `HangarPage`, `PlayerProfile`/`HangarUpgrade`, инкремент `SchemaVersion`, обвес «Стрижа» |
| **Веха `v0.8` (Арсенал, Конструктор 625+, Звук + Haptics)** | `procedural-gen` + `audio-design` + `game-feel` | `Game Designer` + `Game Audio Engineer` + `Technical Artist` | 5 пушек, `EnemyAssembly` (`5×5×5×5`), `IAudioService` + Haptic Feedback |
| **Веха `v0.9` (Карта секторов, 16 модулей, 4 босса)** | `procedural-gen` + `save-systems` | `Level Designer` + `Game Designer` | Карта дистанции, передышка, 16 модулей, 4 босса |
| **Веха `v1.0` (Нарратив Ареса-2, Достижения, Кодекс)** | `save-systems` + `game-feel` | `Narrative Designer` + `UI Finish-Gate Reviewer` | Реплики, 2 слайда победы, 15 достижений, Кодекс |
| **Ревью перед мержем в `master`** | `code-review` *(для малых/средних правок)* | `Code Reviewer` *(для вех и рефакторинга)* + `Git Workflow Master` *(если менялись ветки/секреты/скрипты)* | Вердикт `PASS` / исправленные замечания |
| **Финал любой задачи (обязательно!)** | **`verification-before-completion`** | — | Свежий лог `dotnet test` + `MSBuild` + `sync-docs.ps1 -Check` + 4-файловый DoD + `R10` (APK + эмулятор) |
| **Поиск новых инструментов / скиллов** | `find-skills` | — | Проверенные скиллы (`≥1K` уст., `≥100 ★` на GitHub) |

---

## 5. Стандартный 5-шаговый конвейер выполнения задачи

```text
[1. Уточнение]       grill-me (если есть развилки) + чтение AGENTS/specs/<веха>.md
       │  Gate 1: пользователь подтвердил план через ask_user_question
       ▼
[2. Реализация]      Ветка по GIT_WORKFLOW.md + 1–2 профильных скилла (с Guardrails §3)
       │  Gate 2: код компилируется в SpaceInvaders.sln -restore
       ▼
[3. Тесты/Отладка]   writing-mstest-tests (+ systematic-debugging / msbuild / android-cli при сбоях)
       │  Gate 3: dotnet test SpaceInvaders.Tests — 100% зелёные
       ▼
[4. Ревью]           code-review (или Agency Code Reviewer на git diff)
       │  Gate 4: вердикт PASS, нет MAUI-утечек, секретов и per-frame аллокаций
       ▼
[5. Верификация/R10] verification-before-completion → sync-docs -Check → merge --no-ff → bump-version → 4 дока + CHANGELOG → publish-release -Build → install-emulator
          Gate 5: свежие доказательства каждого шага в финальном ответе
```
