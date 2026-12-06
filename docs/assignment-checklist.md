# Чек-лист требований задания (честный аудит)

<!-- AUTO-DOCS:START checklist-version -->
Исходный текст задания — [`assignment.md`](assignment.md). Здесь требования сопоставлены с фактическим состоянием кода на **`v0.6046`** (после закрытия вехи `v0.65`, сетевых функций, цикла полировки `v0.6x` и чистки по аудиту).
<!-- AUTO-DOCS:END -->

Статусы: ✅ работает · 🟡 частично · ⬜ не реализовано / сознательно изменено.

---

## Вариант 1 — игра

| Требование | Где в коде | Статус |
|---|---|---|
| Игровое поле, обновление в реальном времени | `SKCanvasView` + цикл 60 FPS (`GameRenderer`, `GameViewModel`) | ✅ работает |
| Управление: экранные кнопки, перетаскивание, клавиатура | Выбор в `SettingsPage` («Пальцем по экрану» / «Кнопки (◀ ▶ Огонь)»), `OnScreenControlsLayout`, `PlayerFlightController`, `IKeyboardService` | ✅ работает |
| Столкновения, набор очков, победа/поражение, пауза, перезапуск | `BattleWorld`, `TutorialDirector`, `ArcadeWaveDirector`, `GameViewModel`, `PauseOverlay` («Начать заново») | ✅ работает |
| Экран результатов и сохранение локального рекорда | `ResultsPage` / `ResultsViewModel` (переход с `GameOverOverlay`), `IScoreService.SaveGameScoreAsync` + `DatabaseService` | ✅ работает |

---

## Общие требования и навигация

| Требование | Где в коде | Статус |
|---|---|---|
| Слои `Models / ViewModels / Views / Services` и портретный интерфейс | Виртуальная сетка `360×640`, чёткое разделение слоёв, портретная фиксация в `MainActivity.cs` (альбом отключён по решению пользователя) | ✅ работает |
| DI-контейнер и минимум логики в code-behind | `App.xaml.cs` (`ServiceCollection`), переходы через `INavigationService` | ✅ работает |
| Навигация через `AppShell` | `AppShell` (`Routing.RegisterRoute`, `Shell.Current.GoToAsync`, `IQueryAttributable`, единая модальная навигация для всех 7 вторичных экранов в `NavigationService`), `NavBar`/`TabBar`/`Flyout` скрыты под космический дизайн; доступ к разделам с `MenuPage` | ✅ работает |

---

## Темы, локализация и SQLite

| Требование | Где в коде | Статус |
|---|---|---|
| Светлая / тёмная / системная тема (расписание убрано по решению пользователя) | `IThemeService`, `AppThemeBinding` на `SettingsPage`, `ResultsPage`, `ScoresPage`, `AboutPage`, `DebugMenuPage`, `DebugTutorialPage`, `UpdatePromptPage` | ✅ работает |
| Локализация (RU + EN, баннеры, `CultureInfo`) | `ILocalizationService`, `AppResources.resx` / `AppResources.en.resx`, `banner_ru/en.png`, форматирование чисел и дат через `CultureInfo` | ✅ работает |
| SQLite: инициализация при старте и рекорды | `DatabaseService.InitAsync()` в `App.OnStart()`, `ScoreRecord`, `ScoreService`, честный `EmptyView` на `ScoresPage` + онлайн-рейтинг LootLocker | ✅ работает |
| SQLite: автосохранение черновика партии (`GameDraft`) | `GameDraft` (`Id=1` бесконечный / `Id=2` обучение, `SchemaVersion` + `PayloadJson`, мягкая миграция `v1 → v2`), `GameDraftSerializer`, автосохранение в `OnDisappearing` и `App.OnSleep()`, автоочистка несовместимых схем, автовосстановление при входе | ✅ работает |

---

## Дополнительные фичи

| Пункт | Где в коде | Статус |
|---|---|---|
| Сюжетное вступление и 3-шаговое обучение с боссом | `IntroPage`, `IntroSceneRenderer` (с микроанимациями), `TutorialDirector` | ✅ работает |
| Скрытое меню разработчика (17 чекпоинтов + тестер волн/формаций/seed) | `DebugMenuPage`, `DebugTutorialPage`, `DebugSettings`, `DebugCatalog` | ✅ работает |
| Онлайн-лидерборд и автообновление APK | `LootLockerLeaderboardService` (`game_highscores`), `GitHubUpdateService` (ETag + 30с кулдаун), `UpdatePromptPage`, счётчик очков HUD (`ScoreBadge`) | ✅ работает |
| Свои спрайты и слайды без чужой графики | `Resources/Images/`, `SpriteCache` | ✅ работает |
| Звуковые эффекты и виброотклик | Перенесены в `v0.8` по решению пользователя | ⬜ в планах (`v0.8`) |
