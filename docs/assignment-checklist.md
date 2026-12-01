# Чек-лист требований задания (честный аудит)

Исходный текст задания — [`assignment.md`](assignment.md). Здесь требования сопоставлены с фактическим состоянием кода после архитектурного рефакторинга.

Статусы: ✅ работает · 🟡 частично · ⬜ не реализовано / сознательно изменено.

---

## Вариант 1 — игра

| Требование | Где в коде | Статус |
|---|---|---|
| Игровое поле, обновление в реальном времени | `SKCanvasView` + цикл 60 FPS (`GameRenderer`, `GameViewModel`) | ✅ работает |
| Управление: экранные кнопки, перетаскивание, клавиатура | `GamePage`, `PlayerFlightController`, `IKeyboardService` | ✅ работает |
| Столкновения, набор очков, победа/поражение, пауза, перезапуск | `BattleWorld`, `TutorialDirector`, `ArcadeWaveDirector`, `GameViewModel` | ✅ работает |
| Сохранение локального рекорда | `IScoreService.SaveGameScoreAsync` при Game Over + `DatabaseService` | ✅ работает |

---

## Общие требования и навигация

| Требование | Где в коде | Статус |
|---|---|---|
| Адаптивный интерфейс и слои `Models / ViewModels / Views / Services` | Виртуальная сетка `360×640`, чёткое разделение слоёв и контроллеров | ✅ работает |
| DI-контейнер и минимум логики в code-behind | `App.xaml.cs` (`ServiceCollection`), переходы через `INavigationService` | ✅ работает |
| Навигация | Единый `INavigationService` поверх `NavigationPage` (`AppShell` и `Flyout` сознательно убраны под игровой UX) | 🟡 изменено под проект |

---

## Темы, локализация и SQLite

| Требование | Где в коде | Статус |
|---|---|---|
| Светлая / тёмная / системная тема и расписание | `IThemeService` подключён в DI и `SettingsViewModel` | ✅ работает |
| Локализация (RU + EN, баннеры, `CultureInfo`) | `ILocalizationService` подключён в DI, `AppResources.resx`, `banner_ru/en.png` | ✅ работает |
| SQLite: инициализация при старте и рекорды | `DatabaseService.InitAsync()` в `App.OnStart()`, `ScoreRecord`, `ScoreService` | ✅ работает |
| SQLite: автосохранение черновика партии (`GameDraft`) | Таблица и методы в `DatabaseService` готовы, автосохранение в бою ещё не подключено | 🟡 частично |

---

## Дополнительные фичи

| Пункт | Где в коде | Статус |
|---|---|---|
| Сюжетное вступление и 3-шаговое обучение с боссом | `IntroPage`, `IntroSceneRenderer`, `TutorialDirector` | ✅ работает |
| Скрытое меню разработчика (17 чекпоинтов) | `DebugMenuPage`, `DebugSettings`, `DebugCatalog` | ✅ работает |
| Свои спрайты и слайды без чужой графики | `Resources/Images/`, `SpriteCache` | ✅ работает |
| Звуковые эффекты | `IAudioService` / `Assets/Sounds/` | ⬜ не реализовано |
