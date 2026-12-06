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
| R12 | **Автосинхронизация и валидация документации (`sync-docs`).** После любых изменений в коде, тестах, `version.json`, балансе или `.md` запускать `powershell -ExecutionPolicy Bypass -File scripts\sync-docs.ps1` и проверять `scripts\sync-docs.ps1 -Check` (`0` ошибок). Не редактировать содержимое внутри маркеров `<!-- AUTO-DOCS:START ... -->` вручную. | Исключает рассинхрон версий, счётчиков тестов, списков классов, таблиц `balance/` и битых ссылок (проверяется также в `.githooks/pre-commit` и CI). |
| R13 | **Обязательный подробный разбор и полный опрос перед добавлением любой новой фичи/вещи.** Перед добавлением в код или спецификации **любой** новой фичи, механики, экрана, настройки, врага или изменения поведения агент обязан сначала максимально подробно расписать все детали (как работает, риски, альтернативы, влияние на баланс/UX/архитектуру) и подробно опросить пользователя интерактивно (`ask_user_question` / `/grilling`) по всем развилкам и параметрам. Ничего нового не добавлять без явного подтверждения пользователя. | Пользователь лично утверждает каждую новую механику и все её параметры до реализации и правок спецификаций. |

---

## 3. Текущий статус (срез проекта)

<!-- AUTO-DOCS:START agents-status-meta -->
| Пункт | Состояние |
|---|---|
| Текущая версия | **v0.6056** (`version.json`: `chat=6, build=56`, `versionCode=60056`) |
| Тесты и схема `GameDraft` | **179** MSTest-тестов (`25` файлов, `SpaceInvaders.Tests`), `GameDraft.CurrentSchemaVersion = 8`, DEV-чекпоинтов: **17** |
| Стек | Xamarin.Forms `5.0.0.2196`, SkiaSharp `2.88.8`, Visual Studio 2022 Community `17.14.45` |
<!-- AUTO-DOCS:END -->

| Пункт | Состояние |
|-------|-----------|
| Решение | `SpaceInvaders.sln` (`SpaceInvaders` `netstandard2.0` + `SpaceInvaders.Android` `v13.0` + `SpaceInvaders.Tests` `net8.0`) |
| Что работает | Веха `v0.65` закрыта (`AppShell` со скрытыми системными панелями + 7 модальных экранов) + глубокая полировка `v0.6x` + рабочий каркас **Галактической карты секторов** (`v0.6031`): редактор корабля и читы в Меню разработчика (7 вкладок с горизонтальной прокруткой, пресеты «Стриж-1/Авангард/Макс», живые характеристики и спрайт без потери текстуры после правок, GodMode/ваншот/свободный телепорт, DEV-защита рекордов); мгновенный старт в 1-й сектор (`3` волны), отлёт на форсаже в гиперпрыжок (`PlayerFlightController.StartDeparture`), полноэкранная прокручиваемая 20-слойная карта (`SectorMapGenerator`, `SectorMapController`, `SectorMapRenderer`, 4 цветовые зоны фона, 5 типов секторов с Поясом астероидов, Элитным, Станцией передышки и 2-фазным Боссом на `5/10/15/20`, 3 условия среды, 5 накапливаемых усилений, выбор эвакуации `+25%` / Нового круга `21+`, легенда, список сборки и кнопки быстрого теста в Меню разработчика); плавный ИИ роя Разведчиков и Камикадзе, переходы панелей (`480 мс`) и вкладок (`400 мс`), `game-feel`, потокобезопасный SQLite, миграция `GameDraft` (`v1 → ... → v8`), `IDisposable` в SkiaSharp, автообновление APK, LootLocker, темы, RU/EN, автосинхронизация доков (`sync_docs`) и зацикленная музыка главного меню (`menu_loop.pcm` через `IMusicService`/`AndroidMusicService` на `AudioTrack`, бесшовная петля без разрыва на стыке, пауза в фоне, тишина в бою) с ползунком громкости `0–100` в «Настройках» (музыкальная кривая: `50 %` ≈ `−6 дБ`, ниже падает круто, шаг `5 %` с вибрацией; `0 %` — тишина) и синхронным полем `0–100` на вкладке «Профиль» Меню разработчика, плавный вход музыки `1 с` по S-кривой, подхват после фона `0,2 с` и затухание перед боем `0,4 с` (`MusicFade` + огибающая в `AndroidMusicService`, возврат в меню отменяет затухание и плавно поднимает громкость), а с `v0.6039`–`v0.6040` кнопки меню звучат: короткие ретро-аркадные «блипы» (локальный синтез) для обычных кнопок, вкладок/переключателей и заблокированных кнопок (`ClickSounds`/`AndroidClickSoundService` на `SoundPool`, звук в момент касания, тумблер «Звук нажатий» в «Настройках»; с `v0.6041` стиль звука нажатий выбирается в «Настройках» — встроенный «Классический» или скачанные с GitHub наборы из `sound-packs/` (файл набора кладётся в кэш, без сети остаётся прежний звук), а с `v0.6042` первый тап после запуска не теряется — `SoundPool` прогревается при старте, нажатие во время загрузки доигрывается), а с `v0.6043` вкладки листаются горизонтальным свайпом — новый контрол `Controls/SwipeTabs` (`TabPagerHost` + `PagerGestureLogic`) и Android-рендерер с `OnInterceptTouchEvent`, подключён на «Рекордах» (онлайн-топ ↔ «Мои рекорды», у вкладок отдельное состояние) и в «Меню разработчика» (7 вкладок), а с `v0.6046`–`v0.6047` карусель растянута на всю ширину экрана (боковые поля `20 dp` живут внутри `TabPagerHost` через `PageHorizontalPadding`), доводка после свайпа масштабируется по остатку пути (`220–650 мс`, `Easing.CubicOut`), тап по вкладке `650 мс + 90 мс` за пропущенную (потолок `1000 мс`), а с `v0.6048`–`v0.6050` добавлен и отполирован полноэкранный макет космического магазина (`ShopPanelView` / `ShopViewModel` / `ShopPreviewService`: тёмное стекло с тонкой бирюзовой рамкой `#2DD4BF` на весь экран, независимый орбитальный торговец с живыми репликами, в шапке полоска+число корпуса `65 / 100` и число максимального щита `Щит: 100` без полоски и без платной зарядки щита, прокручиваемая лента компактных горизонтальных таблеток предложений `ShopTileView`, случайная скидка `-30%`, закреплённое окно осмотра с векторной стрелкой уровня `LevelArrow` в `ShopIconView` и покупка, векторная шкала `ShopStatBarView`) и 7-я вкладка «Магазин» в Меню разработчика («Открыть магазин», «+500 жетонов», «Сбросить тест»), а с `v0.6051`–`v0.6052` добавлена бесшовная музыка космического магазина (`shop_loop.pcm`, 25.6 с `48 кГц` стерео, громкость `+40%` до `−12.28 dBFS` без клиппинга + `MusicTrackState` / `IMusicService.PlayShopLoop` / `StopShopLoop`): при открытии из меню тема магазина плавно сменяет музыку меню и возвращает её при выходе, а при открытии из паузы боя играет поверх тишины и плавно гаснет при закрытии |
| Следующий этап | **Этап 11 — Жетоны противника, кошелёк забега и магазин на станциях (`v0.7`)** → далее Арсенал/Конструктор врагов/Звук (`v0.8`), Карта секторов (`v0.9`), Нарратив и Кодекс (`v1.0`, см. `docs/roadmap.md`, `AGENTS/STAGES.md` и `AGENTS/specs/v0.7-hangar-swift.md`) |
| Эмулятор / Устройство | `pixel_5_-_api_28` (1080×2340, API 28, `x86_64`); реальный телефон — Huawei Pura 70 (`arm64-v8a`) |

Подробный журнал — `AGENTS/STAGES.md`, статус для людей — `docs/00-status.md`.

---

## 4. Карта репозитория

<!-- AUTO-DOCS:START repo-map -->
```text
. (корень git-репозитория star-invaders)
├── README.md                    вход для человека: описание, запуск, ссылки на релизы
├── CHANGELOG.md                 история версий и подрелизов (для человека)
├── AGENTS.md                    вход для ИИ
├── .gitignore                   bin/, obj/, .vs/, out/, *.mSYM/, *.apk, *.keystore, Signing.local.props
├── .gitattributes               LF-переносы для .githooks/* и *.sh
├── .githooks/pre-commit         автосинхронизация и проверка доков перед коммитом
├── .github/workflows/docs-check.yml  CI-проверка документации на GitHub Actions
├── version.json                 источник правды для версии (chat / build)
├── SpaceInvaders.sln            решение Visual Studio
├── SpaceInvaders\               общий проект netstandard2.0
│   ├── Controls\                GlassButton, BackArrowButton, OverlayAnimator, TapAnimation
│   ├── Models\                  игровые модели, конфиг, БД, Enemies\ (EnemyBase и подклассы)
│   ├── ViewModels\              MVVM ViewModel-и экранов
│   ├── Views\                   XAML-страницы (игровые + 7 модальных экранов)
│   ├── Rendering\               SpriteCache, GameRenderer, IntroSceneRenderer, Game\, Intro\
│   ├── Services\                BalanceService, BattleWorld, директоры, ИИ, GameFeel, БД, сеть, темы, локализация, навигация
│   └── Resources\               Balance\ (*.json), Images\ (спрайты и слайды), Strings\ (RESX ru/en)
├── SpaceInvaders.Android\       Android-хед v13.0 (API 33), Signing.local.props.example
├── SpaceInvaders.Tests\         модульные тесты MSTest (net8.0): 179 тестов в 25 файлах
├── APK\                         локальный релизный APK (в .gitignore, кроме README.md)
├── balance\                     README.md, economy-and-upgrades.md, enemies-and-bosses.md, ships-and-weapons.md, timings.md, waves-and-drops.md + csv\*.csv (синхронизируются с Resources/Balance/*.json)
├── scripts\                     bump-version.ps1, clean-build.ps1, generate_assets.py, generate_sound_packs.py, generate_sounds.py, install-emulator.ps1, install-git-hooks.ps1, publish-release.ps1, sync-balance.ps1, sync-docs.ps1, sync_balance.py, sync_docs.py
├── scenario\                    intro-and-tutorial.md
├── sound-packs\                manifest.json + WAV финалистов (наборы звука нажатий, качаются с GitHub)
├── docs\                        документация для человека
│   ├── 00-status.md
│   ├── architecture.md
│   ├── assignment-checklist.md
│   ├── assignment.md
│   ├── decisions.md
│   ├── implementation-plan.md
│   ├── roadmap.md
│   ├── setup.md
│   ├── wiki.md
│   ├── research\                (01-xamarin-skiasharp-mobile.md, 02-roguelite-shooters-and-weapons.md, 03-procgen-map-enemies-and-audio.md, 04-bullet-hell-collisions-and-bosses.md, 05-roguelite-math-economy-and-procgen.md, 06-skiasharp-performance-and-mobile-ux.md, README.md)
│   └── archive\                 (README.md, changelog-v0.1.md, future-design.md, plan.md)
└── AGENTS\                      служебная документация для ИИ
    ├── AGENTS.md
    ├── GIT_WORKFLOW.md
    ├── ORCHESTRATION.md
    ├── SETUP.md
    ├── STAGES.md
    ├── TROUBLESHOOTING.md
    └── specs\                   (README.md, dev-ship-editor-and-cheats.md, enemy-ai-v06x.md, scout-swarm-ai.md, swipe-tabs-pager.md, v0.7-hangar-swift.md, v0.8-arsenal-bestiary-audio.md, v0.9-sector-map-modules.md, v1.0-narrative-achievements-codex.md)
        └── archive\             (dev-menu.md, v0.65-tz-closure.md)
```
<!-- AUTO-DOCS:END -->

---

## 5. Стиль кода и архитектурные принципы

Пользователь выбрал **чистый, модульный, оптимизированный ООП-код** (аналог 3НФ в БД: одна ответственность — один класс/модуль, без дублей и сцеплений).

**Правила:**
- **Единая ответственность и полиморфизм:** новые типы врагов наследуются от `EnemyBase` и регистрируются в `EnemyRendererRegistry` (без длинных `switch` по типу).
- **Общее ядро боя:** `BattleWorld` отвечает за врагов, пули, коллизии, взрывы и очки; режимы (`TutorialDirector`, `ArcadeWaveDirector`, будущая Экспедиция) работают поверх `BattleWorld`.
- **Производительность 60 FPS:** переиспользовать `SKPaint`, `SKPath`, `SKColorFilter` через палитры и `SpriteCache`, избегать лишних аллокаций на каждый кадр.
- **DI и навигация:** зависимости регистрируются в `App.xaml.cs`, переходы идут через `INavigationService` поверх `AppShell` (маршруты `intro`/`game` + модальные вторичные экраны).
- **Комментарии и читаемость:** короткие осмысленные методы; шапки классов и короткие русские комментарии объясняют *зачем* (без комментариев к очевидным строкам, без `#region` и закомментированного мусора).

---

## 6. Как ведётся работа

1. **Перед стартом:** `git status` и `git pull origin master`. Перед отладкой любой ошибки сборки/эмулятора/рантайма — сначала проверить `AGENTS/TROUBLESHOOTING.md` (A–G).
2. **Ветка задачи:** для кода создать ветку по префиксу (`feature/...`, `fix/...`, `refactor/...`, `docs/...`, см. `AGENTS/GIT_WORKFLOW.md`). Изолированные правки только документации можно делать сразу в `master`.
3. **Реализация:** сделать код этапа в рамках задачи, соблюдая `R1`–`R13` (без MAUI-API и без изменения `AndroidLinkMode`, а перед добавлением любой новой фичи — обязательный подробный разбор и опрос по `R13`).
4. **Сборка и тесты (0 ошибок):**
   - `dotnet test SpaceInvaders.Tests` (при `AccessDenied` на `testhost` в песочнице `workspace-write` — см. `AGENTS/TROUBLESHOOTING.md` G6);
   - CLI-сборка только через `MSBuild.exe SpaceInvaders.sln -restore -nr:false ...` (см. `AGENTS/SETUP.md` §7, `R11`).
5. **Проверка на эмуляторе `pixel_5_-_api_28`:** для задач с изменениями UI/игры поставить свежую `x86_64`-сборку (`scripts/install-emulator.ps1`) и проверить вручную (скриншот, `uiautomator dump`, тапы/свайпы).
6. **Синхронизация 4 проектных документов + `CHANGELOG.md` + `sync-docs` (`R12`):** до финального коммита/релиза проверить и обновить (если менялись статус, этап, версия или нашлась новая ошибка):
   - `AGENTS/AGENTS.md` (§3: текущая версия, что работает, следующий этап);
   - `AGENTS/STAGES.md` (прогресс этапа, закрытые пункты, техдолг);
   - `AGENTS/TROUBLESHOOTING.md` (добавить новую запись «Симптом / Причина / Лечение», если в ходе задачи решалась нетиповая ошибка сборки, эмулятора, подписи или рантайма);
   - `docs/00-status.md` (актуальный срез для человека, включая точное число `[TestMethod]`);
   - `CHANGELOG.md` (запись о релизе/подрелизе);
   - затем обязательно выполнить `powershell -ExecutionPolicy Bypass -File scripts\sync-docs.ps1` и убедиться, что `scripts\sync-docs.ps1 -Check` проходит с 0 ошибок.
7. **Коммит и push:** формат `<type>(<scope>): <по-русски>` (см. `AGENTS/GIT_WORKFLOW.md`), без `*.apk`, `*.keystore`, `Signing.local.props`, `out/`, `bin/`, `obj/`.
8. **Слияние и обязательная публикация (R10):** влить ветку в `master` (в merge-коммите кратко описать суть по-русски) и удалить ветку. Для **любого** изменения кода/UI/ресурсов приложения (кроме правок только в `.md`/тестах/скриптах) **обязательно выполнить все 4 действия подряд**:
   - поднять версию (`scripts/bump-version.ps1 -Next` — он автоматически вызовет `sync-docs.ps1`), обновить `CHANGELOG.md` и 4 документа из п. 6, закоммитить и запушить `master`;
   - собрать и опубликовать подписанный `Release` APK (`arm64-v8a`) на GitHub Releases через `scripts/publish-release.ps1 -Build` (`-Notes` 1–2 строки для подрелиза или `-NotesFile` для вехи);
   - обновить `x86_64`-сборку на запущенном эмуляторе `pixel_5_-_api_28` через `scripts/install-emulator.ps1` (если эмулятор не запущен — явно сообщить об этом в ответе, а не пропускать молча);
   - указать в финальном ответе новую версию, ссылку на релиз и статус обновления эмулятора.

### Definition of Done (контрольный чек-лист перед финальным ответом)
- [ ] `dotnet test SpaceInvaders.Tests` — все тесты зелёные (или зафиксирован блокер G6).
- [ ] `MSBuild.exe SpaceInvaders.sln -restore` — 0 ошибок; `AndroidLinkMode=None` не изменён.
- [ ] Если менялись код/UI/ресурсы: версия поднята, `master` запушен, `publish-release.ps1 -Build` опубликован, `install-emulator.ps1` выполнен на `pixel_5_-_api_28` (R10).
- [ ] Синхронизированы все 4 документа (`AGENTS/AGENTS.md` §3, `AGENTS/STAGES.md`, `AGENTS/TROUBLESHOOTING.md`, `docs/00-status.md`) + `CHANGELOG.md`.
- [ ] Выполнен `scripts/sync-docs.ps1` и `scripts/sync-docs.ps1 -Check` (0 ошибок, `R12`).
- [ ] Все новые ошибки, встреченные в задаче, занесены в `AGENTS/TROUBLESHOOTING.md`.

---

## 7. Общение с пользователем

- Русский, короткие предложения, нумерованные шаги, точные названия пунктов меню в «кавычках».
- Код — готовым блоком, который можно вставить целиком.
- **Правило `R13`:** перед добавлением любой новой фичи/вещи сначала максимально подробно расписать всё (механика, плюсы/риски, альтернативы, влияние на баланс и UX) и подробно опросить пользователя через `ask_user_question` / `/grilling`.
- Если что-то сломалось — просить текст ошибки, а не гадать.

---

## 8. Оркестрирование скиллов и экспертов Agency

- В начале любой нетривиальной задачи подключай локальный скилл **`star-invaders-orchestrator`** или сверяйся с [`AGENTS/ORCHESTRATION.md`](ORCHESTRATION.md).
- **Иерархия конфликтов:** `Запрос пользователя` > `AGENTS.md (R1–R13)` > `TROUBLESHOOTING.md` > `AGENTS/specs/` > `Внешние скиллы` > `Эксперты Agency`.
- **Бюджет:** загружать **не более 2–3 скиллов** на этап (Progressive Disclosure) и **2–4 экспертов Agency** узкими заданиями (< 2 мин); в конце каждой задачи обязательно применять `verification-before-completion`.
