# STAGES.md — этапы проекта и техдолг (для ИИ)

Документация по этапам для человека — [`docs/roadmap.md`](../docs/roadmap.md), [`docs/implementation-plan.md`](../docs/implementation-plan.md), [`docs/research/README.md`](../docs/research/README.md) и [`docs/00-status.md`](../docs/00-status.md).

---

## 1. Статус этапов

| Этап / версия | Название | Состояние |
|---|---|---|
| 0 | Планирование, архитектура, чек-лист | **✅ завершён** |
| 1–5 | Каркас решения, страницы, ядро, SkiaSharp, управление, экраны | **✅ завершён** |
| 6 | SQLite (`ScoreRecord`, `GameDraft`, `GameSetting`) | **✅ завершён** (`GameDraft` с `SchemaVersion`/`PayloadJson` подключён в `OnDisappearing` и `App.OnSleep()`) |
| 7 | Темы, локализация RU/EN, звук | **✅ темы и локализация завершены** (`AppThemeBinding` + `CultureInfo` на всех UI-экранах; звук перенесён в `v0.8` по решению пользователя) |
| 8–9 (`v0.1`–`v0.603`) | Интро-слайды, 3-шаговое обучение + босс (3 стадии), бесконечный режим, скрытое меню разработчика | **✅ завершён** |
| 9.5 (рефакторинг и тесты) | Модульная ООП-архитектура: DI, `INavigationService`, `EnemyBase`, `BattleWorld`, `FrameLoop`, `Controls/GlassButton`, ввод с клавиатуры и `SpaceInvaders.Tests` (MSTest) | **✅ завершён** |
| **10 (`v0.65` / `v0.604`)** | **Закрытие обязательных требований ТЗ (`AppShell` со скрытыми системными панелями, кнопки на `MenuPage`, локализация + темы на `ResultsPage`/`ScoresPage`/`AboutPage`, `GameDraft` автосейв/восстановление, выбор «Пальцем / Экранные кнопки», портретная фиксация)** — [`specs/archive/v0.65-tz-closure.md`](specs/archive/v0.65-tz-closure.md) | **✅ завершён** |
| **11 (`v0.7`)** | **Ангар, экономика (кредиты/лом + Магнит + автодропы), послойный визуал «Стрижа», слоу-мо `0.18×`, дуга щита/дым и 2.5D-параллакс** — [`specs/v0.7-hangar-swift.md`](specs/v0.7-hangar-swift.md) | **⬜ следующий** |
| **12 (`v0.8`)** | **Арсенал (5 пушек с анлоком чертежами «Чёрных ящиков»), Конструктор врагов (`625+` моделей + Дрон-курьер + выборочные HP-бары), автодропы и полный звук (`IAudioService`)** — [`specs/v0.8-arsenal-bestiary-audio.md`](specs/v0.8-arsenal-bestiary-audio.md) | **⬜ в планах** |
| **13 (`v0.9`)** | **Космическая карта секторов + 16 модулей, спасательные капсулы, 3 мини-медали, S-звенья, отлёт `StartDeparture`, 4 босса с новыми моделями, Новый круг** — [`specs/v0.9-sector-map-modules.md`](specs/v0.9-sector-map-modules.md) | **⬜ в планах** |
| **14 (`v1.0`)** | **Нарратив Ареса-2, 15 достижений (с открытием модулей), Кодекс, калибровка экономики с медалями и финальная полировка** — [`specs/v1.0-narrative-achievements-codex.md`](specs/v1.0-narrative-achievements-codex.md) | **⬜ в планах** |

---

## 2. Инфраструктура и релизы

1. Корень Git в `Project\`, `*.apk`, `*.keystore`, `SpaceInvaders.Android/Signing.local.props` и кэши сборки в `.gitignore`.
2. Подрелизы `0.<chat>0<build>` публикуются через `scripts/publish-release.ps1` (хранятся все основные релизы `v0.1`..`v0.6` и до 5 последних подрелизов); эмулятор `pixel_5_-_api_28` синхронизируется через `scripts/install-emulator.ps1`.
3. Чистка кэшей — `scripts/clean-build.ps1` и MSBuild-цель `CleanStaleMsym`; валидация подписи — цель `ValidateReleaseSigning`.
4. **Сетевые функции, полировка UX и чистка техдолга (`v0.605`–`v0.6024`):**
   - `v0.605`–`v0.607`: удаление настройки сложности и авто-темы, добавление `DebugTutorialPage`, редизайн `AboutPage`.
   - `v0.608`–`v0.6015`: встроенный апдейтер из GitHub Releases (`GitHubUpdateService`, `ETag` + 30с кулдаун), онлайн-таблица `game_highscores` (`LootLockerLeaderboardService` с лимитом 1 смены позывного и сбросом в `DebugMenuPage`), независимость основного режима от обучения, раздельные слоты `GameDraft` (`Id=1` бесконечный / `Id=2` обучение), единые модальные окна со стеклянными диалогами (`OverlayAnimator`, `TapAnimation`, `BackArrowButton`).
   - `v0.6016`–`v0.6018`: подтверждение рестарта в паузе (`RestartConfirmOverlay`), фикс 1px блика `GlassButton`, стеклянный счётчик очков в боевом HUD (`ScoreBadge` + `HudScoreCounterTests`).
   - `v0.6019`: закрыт техдолг по итогам аудита всех 34 чатов — автоудаление несовместимого `GameDraft` при провале `TryDeserialize`, убраны per-frame аллокации в `GameHudRenderer` и `GetPixel`/`SetPixel` в `MenuViewModel.RemoveBannerStars`, константы босса в `TutorialDirector` переведены на `BalanceService`, полностью удалён мёртвый `Difficulty`, пароли подписи вынесены в локальный `SpaceInvaders.Android/Signing.local.props`, синхронизированы `AGENTS/` и `docs/`.
   - `v0.6020`: глубокая полировка `v0.6x` — полный визуальный `game-feel` (`GameFeelController`: trauma-shake, hit-stop с антиспамом, пул искр, микро-отдача, hit-kick, всплывающие очки), `DeterministicRng` и 5 корабельных формаций + баннер волны в `ArcadeWaveDirector`, тактический ИИ (`EnemyAiCoordinator`: слоты пикировщиков, стрейф-уворот разведчиков, прицельный доворот/упреждение с фиксацией за 0.35 с, Last-Stand), потокобезопасный `DatabaseService` (`SemaphoreSlim`), мягкая миграция `GameDraft` `v1 → v2` + `ThreadLocal` сериализатор, `IDisposable` для `GameRenderer`/`RenderPalette`/`SpaceBackgroundRenderer`, кэш пунктира телеграфа в `RenderPalette`, декомпозиция `TutorialDirector` и `GameViewModel`, тестер волн/формаций/seed в `DebugMenuPage`, 75 тестов MSTest.
   - `v0.6021`: редизайн вкладок и UI (`SegmentedTabBar`, `UnderlineTabBar`, `PageHeader`, `VectorIconView`, `SlidePanelHost` и панели `Views/Panels/*`) — бесшовный живой космос `#050811` с импульсом звёзд при переходах, 85% матовое тёмное (`#D8111824`) и морозное светлое (`#D8F4F8FC`) стекло для карточек, удаление всех 1px бликов, встроенная статистика в `GameOverOverlay`, векторная иконка паузы `⏸`, разведённые тапы экранных кнопок (`ButtonGap = 18f`) и расширение `SpaceInvaders.Tests` до 82 тестов (`UiRedesignTests`).
   - `v0.6022`: полировка UX, светлой темы и плавности анимаций — убрана дублирующая стрелка «Назад» в `DebugMenuPanelView`/`DebugTutorialPanelView` и заголовок «О программе» в `AboutPanelView`, статус проверки обновлений перенесён внутрь кнопки на 3.5 с без прыжка макета, светлое стекло карточек стало прозрачнее (`~68%` `#AEF4F8FC`), убран сплошной синий цвет с кнопок светлой темы (~25% стекло с белым текстом на космосе + контекстные кнопки в карточках), «Мировой топ» без сети больше не подгружает локальные рекорды (отдельная офлайн-карточка и защита от гонки вкладок), кнопка позывного сжата до `44×44` с векторной иконкой `Profile`, замедлены свайпы меню (`350/400 мс`), вкладки (`280 мс`) и добавлен ~380 мс кроссфейд смены темы (`84` теста MSTest).
   - `v0.6023`: доработка синхронности и плавности анимаций главного меню и окон — `SlidePanelHost` с ожиданием замера вместо `Task.Yield()`, без отключения `IsVisible` базового меню, с горизонтальным переходом `DebugMenu → DebugTutorial` и перехватом «Назад» во время открытия; в `MenuViewModel` выровнены кривые баннера (`0.36 с` + `EaseOutQuart` возврат), запечено свечение баннера и сглажен разгон звёзд; в `DebugMenuPanelView` внедрён двусторонний кросс-слайд вкладок, в `ScoresPanelView` — направленная замена `online ↔ local` без скачка тулбара, в `UnderlineTabBar`/`SegmentedTabBar` зафиксирован `Bold` и защищён `SizeChanged`; исправлены `OverlayAnimator` (замер до `ScaleTo`, единый alpha, мягкий выход), `GlassButton`/`TapAnimation` и уход в игру без мигания меню, убрана галочка `✓` в кнопке `АКТУАЛЬНАЯ ВЕРСИЯ` (`86` тестов MSTest).
   - `v0.6024`: исключено наложение старого и нового текста при переходах и замедлены горизонтальные анимации — `SlidePanelHost` и `MenuViewModel` используют разнесённую прозрачность (`0 → 175 мс` гашение старого, `190 → 480 мс` проявление нового) при замедленном сдвиге (`480 мс` вертикаль / `460 мс` горизонталь `DebugTutorial`); кросс-слайд вкладок в `DebugMenuPanelView`, `UnderlineTabBar` и `SegmentedTabBar` замедлен до `400 мс` (с гашением старой вкладки в первую половину пути, `ScoresPanelView` `170+250 мс`); убрана шестерёнка у кнопки «Настройки» в паузе `GamePage`, исправлен ключ кнопки `Update_BtnUpdate` и текст `Загружаем установочный файл` в `UpdatePromptPanelView` (`87` тестов MSTest).
   - На этапах `v0.7`–`v1.0` поверх того же подключения LootLocker можно добавить `Player Storage` (облачный бэкап «Стрижа»), второй лидерборд Экспедиции, `Progressions`, `Triggers` (ежедневный бонус/промокоды) и `Feedback` — см. [`docs/roadmap.md` (§9)](../docs/roadmap.md#9-онлайн-сервисы-и-развитие-lootlocker).

---

## 3. Оставшийся техдолг (некритичный)

1. **Звуковая подсистема и виброотклик:** по решению пользователя отложены до `v0.8` (`IAudioService` + `Assets/Sounds/` + опциональный Haptic Feedback 15–30 мс, см. [`specs/v0.8-arsenal-bestiary-audio.md`](specs/v0.8-arsenal-bestiary-audio.md)).
2. **Альбомная ориентация:** по решению пользователя не поддерживается; приложение зафиксировано в портретном режиме (`MainActivity.cs`).
3. **Ключ LootLocker:** сейчас в `LootLockerLeaderboardService.cs` подключён тестовый `dev_...`-ключ (общий для телефона и эмулятора); перед финальной публикацией `v1.0` переключить на `prod_...`.
4. **Миграция `GameDraft` в `v0.7+`:** автоочистка при несовпадении `SchemaVersion` реализована в `v0.6019`, а мягкая миграция `v1 → v2` добавлена в `v0.6020`; при расширении `GameDraftPayload` в `v0.7`/`v0.9` обязательно инкрементировать `GameDraft.CurrentSchemaVersion` и добавлять мигратор.
