---
name: star-invaders-orchestrator
description: "Orchestrate Star Invaders skills (15 installed) and Agency experts with progressive disclosure, phase routing, and Xamarin.Forms 5 / R1-R11 guardrails. Use at the start of any feature, bugfix, milestone (v0.7-v1.0), or review in РМП/Project."
---

# Star Invaders — Оркестратор скиллов и экспертов Agency

Единый роутер для проекта `Star Invaders` (`C:\Users\20051\Desktop\РМП\Project`). Используй его в начале любой нетривиальной задачи, чтобы подключать только нужные скиллы и экспертов без раздувания контекста и без конфликтов со стеком Xamarin.Forms 5.

## 1. Приоритет правил (при конфликте побеждает верхний уровень)
1. Текущее указание пользователя
2. `AGENTS/AGENTS.md` (`R1–R11`) и `AGENTS/GIT_WORKFLOW.md`
3. `AGENTS/TROUBLESHOOTING.md` (`A–G`) и `AGENTS/SETUP.md`
4. `AGENTS/specs/*.md` и `AGENTS/ORCHESTRATION.md`
5. Установленные скиллы (процедуры)
6. Эксперты Agency (ролевые линзы)

## 2. Жёсткие бюджеты
- Загружай **не более 2–3 скиллов** на один этап работы.
- Призывай **не более 2–4 экспертов Agency** узкими заданиями (< 2 мин каждое, клиентский таймаут `summon_experts` = 3 мин).
- Разделяй: **Скилл = «КАК делать шаг»**, **Эксперт = «КТО проектирует/проверяет»**, **Lead = сборка, тесты, релиз**.

## 3. Таблица маршрутизации (выбирай только релевантные строки)
- **Неясная / крупная задача:** `grill-me` / `grilling` (+ `Product Manager` / `Game Designer`)
- **Код C# / рефакторинг:** `dotnet-best-practices` / `csharp-refactoring` (+ `Mobile App Builder`)
- **Юнит-тесты:** `writing-mstest-tests` (`SpaceInvaders.Tests`)
- **Ошибка сборки / MSBuild / рантайма:** сначала `AGENTS/TROUBLESHOOTING.md`, затем `systematic-debugging` + `msbuild`
- **Эмулятор / ADB / UI-проверка:** `systematic-debugging` + `android-cli` (никогда не трогать `New_Device_2`, `R2`/`R6`)
- **Веха `v0.7` (Ангар / экономика / «Стриж»):** `save-systems` + `game-feel` (+ `Economy Designer`, `Mobile App Builder`)
- **Веха `v0.8` (Арсенал / Конструктор 625+ / Звук / Haptics):** `procedural-gen` + `audio-design` + `game-feel` (+ `Game Designer`, `Game Audio Engineer`)
- **Веха `v0.9` (Карта секторов / модули / боссы):** `procedural-gen` + `save-systems` (+ `Level Designer`, `Game Designer`)
- **Веха `v1.0` (Нарратив / достижения / Кодекс):** `save-systems` + `game-feel` (+ `Narrative Designer`, `UI Finish-Gate Reviewer`)
- **Приёмка перед мержем:** `code-review` (мелкие/средние правки) или Agency `Code Reviewer` (вехи/рефакторинг)
- **Финал ЛЮБОЙ задачи (обязательно):** `verification-before-completion` → 4-файловый DoD (`CHANGELOG.md`, `docs/00-status.md`, `AGENTS/AGENTS.md` §3, `AGENTS/STAGES.md`) + `R10` (`bump-version`, `publish-release -Build`, `install-emulator`)

## 4. Обязательные Guardrails для внешних скиллов
- **Стек:** `SpaceInvaders` — строго `netstandard2.0` + **Xamarin.Forms `5.0.0.2196`**. Запрещены `.NET MAUI` API (`Border`, `StrokeShape`, `MaximumHeightRequest`, `GraphicsView`, `IDispatcher`) и `AndroidLinkMode=SdkOnly`.
- **Сборка:** только `SpaceInvaders.sln -restore -nr:false`. Пароли подписи — в gitignored `SpaceInvaders.Android/Signing.local.props`.
- **Геймдев-скиллы:** переносить только паттерны (без Unity/Godot API) в `BattleWorld`, `EnemyBase`, `SKCanvasView` 60 FPS без per-frame `SKPaint`/`SKPath`.
- **Эмулятор:** только `pixel_5_-_api_28` (`x86_64`) через `scripts/install-emulator.ps1`.
- **Полная таблица и детали:** читай `AGENTS/ORCHESTRATION.md`.
