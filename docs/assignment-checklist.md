# Чек-лист требований задания (честный аудит)

Исходный текст задания — [`assignment.md`](assignment.md). Здесь требования сопоставлены с фактическим состоянием кода после закрытия вехи `v0.65`.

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
| Навигация через `AppShell` | `AppShell` (`Routing.RegisterRoute`, `Shell.Current.GoToAsync`, `IQueryAttributable`, модальный `SettingsPage`), `NavBar`/`TabBar`/`Flyout` скрыты под космический дизайн; доступ к разделам с `MenuPage` | ✅ работает |

---

## Темы, локализация и SQLite

| Требование | Где в коде | Статус |
|---|---|---|
| Светлая / тёмная / системная тема (расписание убрано по решению пользователя) | `IThemeService`, `AppThemeBinding` на `SettingsPage`, `ResultsPage`, `ScoresPage`, `AboutPage` | ✅ работает |
| Локализация (RU + EN, баннеры, `CultureInfo`) | `ILocalizationService`, `AppResources.resx` / `AppResources.en.resx`, `banner_ru/en.png`, форматирование чисел и дат через `CultureInfo` | ✅ работает |
| SQLite: инициализация при старте и рекорды | `DatabaseService.InitAsync()` в `App.OnStart()`, `ScoreRecord`, `ScoreService`, честный `EmptyView` на `ScoresPage` | ✅ работает |
| SQLite: автосохранение черновика партии (`GameDraft`) | `GameDraft` (`SchemaVersion` + `PayloadJson`), `GameDraftSerializer`, автосохранение в `OnDisappearing` и `App.OnSleep()`, автовосстановление при входе | ✅ работает |

---

## Дополнительные фичи

| Пункт | Где в коде | Статус |
|---|---|---|
| Сюжетное вступление и 3-шаговое обучение с боссом | `IntroPage`, `IntroSceneRenderer`, `TutorialDirector` | ✅ работает |
| Скрытое меню разработчика (17 чекпоинтов) | `DebugMenuPage`, `DebugSettings`, `DebugCatalog` | ✅ работает |
| Свои спрайты и слайды без чужой графики | `Resources/Images/`, `SpriteCache` | ✅ работает |
| Звуковые эффекты | Перенесено в `v0.8` по решению пользователя | ⬜ в планах (`v0.8`) |
