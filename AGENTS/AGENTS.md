# AGENTS.md — точка входа для ИИ-агентов (проект Star Invaders)

Этот репозиторий — курсовой проект по РМП: игра «Космические захватчики» на **Xamarin.Forms 5.0.0.2196**
(общий проект `netstandard2.0` + Android-хед `v13.0`). Всё, что здесь написано, проверено на реальной машине;
если факт противоречит наблюдаемому — верь машине и обнови файл.

Пользователь — студент, пишет по-русски, файлы в `AGENTS/` не читает. Они написаны для следующего ИИ-агента.

---

## 1. Порядок чтения

1. `README.md` — описание проекта для людей.
2. `docs/00-status.md` — текущий срез и следующая задача.
3. `AGENTS/AGENTS.md` (этот файл) — правила, статус, стиль кода.
4. `AGENTS/SETUP.md` — окружение, команды сборки и проверки.
5. `AGENTS/STAGES.md` — этапы, реальный прогресс и техдолг.
6. `AGENTS/TROUBLESHOOTING.md` — читать до того, как что-то отлаживать.
7. `AGENTS/GIT_WORKFLOW.md` — ветки, коммиты, схема версий и релизы.
8. `AGENTS/ORCHESTRATION.md` — маршрутизация скиллов и экспертов Agency (или локальный скилл `/star-invaders-orchestrator`).

---

## 2. Жёсткие правила

| # | Правило | Почему |
|---|---------|--------|
| R1 | **Не обновлять, не «лечить» и не изменять установку Visual Studio 2022.** Никаких `setup.exe modify` без явной просьбы пользователя. | После 17.14 Xamarin удалён из установщиков (EOS 1 мая 2024). Текущая установка работает ровно так, как есть. |
| R2 | **Не трогать AVD `New_Device_2`.** Не менять, не переименовывать, не чистить, не удалять. | Это старый тестовый эмулятор пользователя. Работать на `pixel_5_-_api_28`; для экспериментов создавать новый AVD (например, `StarInvaders_XF`). |
| R3 | **Не менять пути JDK и Android SDK** (`JavaSdkDirectory`, опция VS «Расположение JDK», `AndroidSdkDirectory`). | С Xamarin.Android 13.2 работает только JDK 17. Oracle JDK 22 и JRE 1.8 в `PATH` ломают сборку. |
| R4 | **Только Android-хед.** Не создавать UWP и iOS-проекты. | UWP в Xamarin.Forms 5 не запускается, iOS на Windows не собирается. |
| R5 | **Требования не выдумывать.** Источник — `docs/assignment.md` и `docs/assignment-checklist.md`. | Раньше требования угадывались и работу приходилось переделывать. |
| R6 | Не делать `adb uninstall` / `pm clear`, пока пользователь демонстрирует приложение. | Теряется установленное приложение посреди показа. |
| R7 | **Корень репозитория — корень игры (`Project/`).** Лабораторные (`LR_01`…`LR_06`, `ПР11`, `ПР12`, `docx`) лежат уровнем выше (`..\`) и в этот репозиторий не входят. | Репозиторий `star-invaders` полностью отделён от лабораторных. |
| R8 | Не добавлять сторонние спрайты, музыку и шрифты. Вся графика рисуется/генерируется локально. | Курсовая должна быть без чужой интеллектуальной собственности. |
| R9 | **Git-протокол и непрерывный push.** Работать в ветках `feature/...` (см. `AGENTS/GIT_WORKFLOW.md`), вливание в `master` — только при 0 ошибок сборки. Никогда не пушить в `master` сломанный код. | Проект могут параллельно разрабатывать два человека через ИИ. |
| R10 | **Обязательная авто-публикация нового APK без раздувания Git.** После **любого** завершённого изменения кода/UI/ресурсов приложения и слияния в `master` агент **обязан самостоятельно** (не дожидаясь отдельной просьбы) поднять версию (`scripts/bump-version.ps1 -Next`), закоммитить/запушить версию, собрать подписанный `Release` APK и опубликовать подрелиз на GitHub Releases через `scripts/publish-release.ps1 -Build` (исключение: правки только в `.md`/тестах/скриптах), а также обновить сборку на запущенном эмуляторе `pixel_5_-_api_28` через `scripts/install-emulator.ps1` (`x86_64`). `*.apk` остаются в `.gitignore`. Хранятся все основные релизы `0.<chat>` и максимум 5 последних подрелизов `0.<chat>0<build>`. | Пользователь всегда сразу проверяет свежую сборку на Huawei Pura 70 из GitHub Releases/`APK/` и на эмуляторе `pixel_5_-_api_28`. |
| R11 | **Строго стек Xamarin.Forms 5 + сборка через `.sln -restore` + `AndroidLinkMode=None`.** 1) Писать только на API **Xamarin.Forms `5.0.0.2196`** (`Xamarin.Forms`, `Frame`, `BoxView`, `Device.BeginInvokeOnMainThread`, `Device.StartTimer`). Запрещены API `.NET MAUI` (`Microsoft.Maui.*`, `Border`, `StrokeShape`, `Shadow`, `MaximumHeightRequest`, `Element.ParentProperty`, `GraphicsView`, `IDispatcher`). 2) CLI-сборку всегда запускать на решении `SpaceInvaders.sln` с `-restore` (не собирать одиночный `.csproj` без restore). 3) В `Release` оставлять `<AndroidLinkMode>None</AndroidLinkMode>` — не включать `SdkOnly`/`Full`. | Смешение MAUI-API ломает XAML/C#; сборка одного `.csproj` без `-restore` даёт `APT2260`/`CS0012` (`TROUBLESHOOTING.md` G1–G2); линкер `SdkOnly` роняет Release-сборку в рантайме (`TROUBLESHOOTING.md` G5). |

---

## 3. Текущий статус (срез 2026-12-02)

| Пункт | Состояние |
|-------|-----------|
| Текущая версия | **v0.6020** (`version.json`: `chat=6, build=20`) |
| Решение | `SpaceInvaders.sln` (`SpaceInvaders` `netstandard2.0` + `SpaceInvaders.Android` `v13.0` + `SpaceInvaders.Tests` `net8.0`) |
| Что работает | Веха `v0.65` закрыта (`AppShell` со скрытыми панелями + 7 модальных экранов) + глубокая полировка `v0.6x`; меню без блокировки обучением, 6 слайдов с микроанимациями, 3-шаговое обучение + босс (3 стадии), бесконечный режим с 5 корабельными формациями, тактическим ИИ и баннером волны, визуальным `game-feel` (trauma-shake, hit-stop, искры, отдача, hit-kick, всплывающие очки), счётчиком HUD (`ScoreBadge`), потокобезопасным SQLite, мягкой миграцией `GameDraft` (`v1 → v2`), `IDisposable` в SkiaSharp, меню разработчика (17 чекпоинтов + тестер волн/формаций/seed), автообновление APK, онлайн-лидерборд LootLocker, темы, RU/EN, 75 модульных тестов MSTest |
| Следующий этап | **Этап 11 — Ангар, экономика и модульный «Стриж» (`v0.7`)** → далее Арсенал/Конструктор врагов/Звук (`v0.8`), Карта секторов (`v0.9`), Нарратив и Кодекс (`v1.0`, см. `docs/roadmap.md` и `AGENTS/STAGES.md`) |
| Эмулятор / Устройство | `pixel_5_-_api_28` (1080×2340, API 28, `x86_64`); реальный телефон — Huawei Pura 70 (`arm64-v8a`) |
| Стек | Xamarin.Forms `5.0.0.2196`, SkiaSharp `2.88.8`, Visual Studio 2022 Community `17.14.45` |

Подробный журнал — `AGENTS/STAGES.md`, статус для людей — `docs/00-status.md`.

---

## 4. Карта репозитория

```
. (корень git-репозитория star-invaders)
├── README.md                    вход для человека: описание, запуск, ссылки на релизы
├── CHANGELOG.md                 история версий и подрелизов (для человека)
├── AGENTS.md                    вход для ИИ
├── .gitignore                   bin/, obj/, .vs/, out/, *.mSYM/, *.apk, *.keystore, Signing.local.props
├── version.json                 источник правды для версии (chat / build)
├── SpaceInvaders.sln            решение Visual Studio
├── SpaceInvaders\               общий проект netstandard2.0
│   ├── Controls\                переиспользуемые XAML-контролы (`GlassButton`, `BackArrowButton`)
│   ├── Models\                  игровые модели, конфиг, таблицы БД, Enemies\ (EnemyBase и подклассы)
│   ├── ViewModels\              MVVM ViewModel-и экранов
│   ├── Views\                   XAML-страницы
│   ├── Rendering\               SpriteCache, GameRenderer (слои Game\), IntroSceneRenderer (сцены Intro\), PixelFontRenderer, SpaceBackgroundRenderer
│   ├── Services\                BalanceService, BattleWorld, TutorialDirector, ArcadeWaveDirector, NavigationService, PlayerFlightController, DialogController, FrameLoop, DatabaseService, ThemeService, Localization, DebugSettings, GitHubUpdateService, LootLockerLeaderboardService
│   └── Resources\               Balance\ (*.json конфиги баланса), Images\ (хайрез-спрайты NanoBanana и слайды), Strings\ (RESX ru/en)
├── SpaceInvaders.Android\       Android-хед v13.0 (API 33)
│   ├── MainActivity.cs
│   ├── Signing.local.props.example  шаблон локальных паролей подписи (Signing.local.props в .gitignore)
│   ├── Properties\              AndroidManifest.xml
│   └── Resources\               иконки, стили, цвета
├── SpaceInvaders.Tests\         модульные тесты MSTest (net8.0) ядра, баланса и сервисов
├── APK\                         локальный релизный APK (в .gitignore, кроме README.md)
│   └── README.md                инструкция по установке APK на телефон
├── balance\                     таблицы баланса для человека (.md) и Excel (csv/*.csv), синхронизируются с Resources/Balance/*.json
├── scripts\                     bump-version.ps1, clean-build.ps1, publish-release.ps1, install-emulator.ps1, sync-balance.ps1, generate_assets.py (legacy 24×24, под расширение в v0.7–v0.8)
├── scenario\                    сюжет и реплики обучения (`intro-and-tutorial.md`)
├── docs\                        документация для человека
│   ├── 00-status.md             актуальный срез проекта
│   ├── architecture.md          архитектура и реальная структура кода
│   ├── assignment.md            дословный текст задания
│   ├── assignment-checklist.md  честный чек-лист требований
│   ├── changelog-v0.1.md        итоги полировки v0.1
│   ├── decisions.md             принятые архитектурные решения (ADR)
│   ├── future-design.md         дизайн-документ (Ангар, карта секторов)
│   ├── plan.md                  план работ по этапам
│   └── setup.md                 сборка и запуск для человека
└── AGENTS\                      служебная документация для ИИ
    ├── AGENTS.md                этот файл
    ├── GIT_WORKFLOW.md          регламент веток, версий и релизов
    ├── ORCHESTRATION.md         оркестрирование скиллов и экспертов Agency (guardrails и маршрутизация)
    ├── SETUP.md                 машина, SDK, JDK, команды MSBuild/adb
    ├── STAGES.md                журнал этапов и техдолг
    ├── TROUBLESHOOTING.md       симптом → причина → лечение
    └── specs\                   технические спецификации фич (dev-menu.md и др.)
```

---

## 5. Стиль кода и архитектурные принципы

Пользователь выбрал **чистый, модульный, оптимизированный ООП-код** (аналог 3НФ в БД: одна ответственность — один класс/модуль, без дублей и сцеплений).

**Правила:**
- **Единая ответственность и полиморфизм:** новые типы врагов наследуются от `EnemyBase` и регистрируются в `EnemyRendererRegistry` (без длинных `switch` по типу).
- **Общее ядро боя:** `BattleWorld` отвечает за врагов, пули, коллизии, взрывы и очки; режимы (`TutorialDirector`, `ArcadeWaveDirector`, будущая кампания) работают поверх `BattleWorld`.
- **Производительность 60 FPS:** переиспользовать `SKPaint`, `SKPath`, `SKColorFilter` через палитры и `SpriteCache`, избегать лишних аллокаций на каждый кадр.
- **DI и навигация:** зависимости регистрируются в `App.xaml.cs`, переходы идут через `INavigationService` поверх `AppShell` (маршруты `intro`/`game` + модальные вторичные экраны).
- **Комментарии и читаемость:** короткие осмысленные методы; шапки классов и короткие русские комментарии объясняют *зачем* (без комментариев к очевидным строкам, без `#region` и закомментированного мусора).

---

## 6. Как ведётся работа

1. **Перед стартом:** `git status` и `git pull origin master`. Перед отладкой любой ошибки сборки/эмулятора/рантайма — сначала проверить `AGENTS/TROUBLESHOOTING.md` (A–G).
2. **Ветка задачи:** для кода создать ветку по префиксу (`feature/...`, `fix/...`, `refactor/...`, `docs/...`, см. `AGENTS/GIT_WORKFLOW.md`). Изолированные правки только документации можно делать сразу в `master`.
3. **Реализация:** сделать код этапа в рамках задачи, соблюдая `R1`–`R11` (без MAUI-API и без изменения `AndroidLinkMode`).
4. **Сборка и тесты (0 ошибок):**
   - `dotnet test SpaceInvaders.Tests` (при `AccessDenied` на `testhost` в песочнице `workspace-write` — см. `AGENTS/TROUBLESHOOTING.md` G6);
   - CLI-сборка только через `MSBuild.exe SpaceInvaders.sln -restore -nr:false ...` (см. `AGENTS/SETUP.md` §7, `R11`).
5. **Проверка на эмуляторе `pixel_5_-_api_28`:** для задач с изменениями UI/игры поставить свежую `x86_64`-сборку (`scripts/install-emulator.ps1`) и проверить вручную (скриншот, `uiautomator dump`, тапы/свайпы).
6. **Синхронизация 4 проектных документов + `CHANGELOG.md`:** до финального коммита/релиза проверить и обновить (если менялись статус, этап, версия или нашлась новая ошибка):
   - `AGENTS/AGENTS.md` (§3: текущая версия, что работает, следующий этап);
   - `AGENTS/STAGES.md` (прогресс этапа, закрытые пункты, техдолг);
   - `AGENTS/TROUBLESHOOTING.md` (добавить новую запись «Симптом / Причина / Лечение», если в ходе задачи решалась нетиповая ошибка сборки, эмулятора, подписи или рантайма);
   - `docs/00-status.md` (актуальный срез для человека, включая точное число `[TestMethod]`);
   - `CHANGELOG.md` (запись о релизе/подрелизе).
7. **Коммит и push:** формат `<type>(<scope>): <по-русски>` (см. `AGENTS/GIT_WORKFLOW.md`), без `*.apk`, `*.keystore`, `Signing.local.props`, `out/`, `bin/`, `obj/`.
8. **Слияние и обязательная публикация (R10):** влить ветку в `master` (в merge-коммите кратко описать суть по-русски) и удалить ветку. Для **любого** изменения кода/UI/ресурсов приложения (кроме правок только в `.md`/тестах/скриптах) **обязательно выполнить все 4 действия подряд**:
   - поднять версию (`scripts/bump-version.ps1 -Next`), обновить `CHANGELOG.md` и 4 документа из п. 6, закоммитить и запушить `master`;
   - собрать и опубликовать подписанный `Release` APK (`arm64-v8a`) на GitHub Releases через `scripts/publish-release.ps1 -Build` (`-Notes` 1–2 строки для подрелиза или `-NotesFile` для вехи);
   - обновить `x86_64`-сборку на запущенном эмуляторе `pixel_5_-_api_28` через `scripts/install-emulator.ps1` (если эмулятор не запущен — явно сообщить об этом в ответе, а не пропускать молча);
   - указать в финальном ответе новую версию, ссылку на релиз и статус обновления эмулятора.

### Definition of Done (контрольный чек-лист перед финальным ответом)
- [ ] `dotnet test SpaceInvaders.Tests` — все тесты зелёные (или зафиксирован блокер G6).
- [ ] `MSBuild.exe SpaceInvaders.sln -restore` — 0 ошибок; `AndroidLinkMode=None` не изменён.
- [ ] Если менялись код/UI/ресурсы: версия поднята, `master` запушен, `publish-release.ps1 -Build` опубликован, `install-emulator.ps1` выполнен на `pixel_5_-_api_28` (R10).
- [ ] Синхронизированы все 4 документа (`AGENTS/AGENTS.md` §3, `AGENTS/STAGES.md`, `AGENTS/TROUBLESHOOTING.md`, `docs/00-status.md`) + `CHANGELOG.md`.
- [ ] Все новые ошибки, встреченные в задаче, занесены в `AGENTS/TROUBLESHOOTING.md`.

---

## 7. Общение с пользователем

- Русский, короткие предложения, нумерованные шаги, точные названия пунктов меню в «кавычках».
- Код — готовым блоком, который можно вставить целиком.
- Любое решение с несколькими разумными вариантами — интерактивным вопросом с вариантами (через `ask_question`) после содержательного объяснения.
- Если что-то сломалось — просить текст ошибки, а не гадать.

---

## 8. Оркестрирование скиллов и экспертов Agency

- В начале любой нетривиальной задачи подключай локальный скилл **`star-invaders-orchestrator`** или сверяйся с [`AGENTS/ORCHESTRATION.md`](ORCHESTRATION.md).
- **Иерархия конфликтов:** `Запрос пользователя` > `AGENTS.md (R1–R11)` > `TROUBLESHOOTING.md` > `AGENTS/specs/` > `Внешние скиллы` > `Эксперты Agency`.
- **Бюджет:** загружать **не более 2–3 скиллов** на этап (Progressive Disclosure) и **2–4 экспертов Agency** узкими заданиями (< 2 мин); в конце каждой задачи обязательно применять `verification-before-completion`.
