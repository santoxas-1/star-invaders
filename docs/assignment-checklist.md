# Чек-лист требований задания (честный аудит на v0.602)

Исходный текст задания — [`assignment.md`](assignment.md). Здесь требования сопоставлены с фактическим состоянием кода.

Статусы: ✅ работает · 🟡 код есть / требует доводки · ⬜ не реализовано.

---

## Вариант 1 — игра

| Требование | Где в коде | Статус |
|---|---|---|
| Игровое поле, обновление в реальном времени | `SKCanvasView` + игровой цикл (`GameRenderer.cs`, `GameViewModel.cs`) | ✅ работает |
| Управление: экранные кнопки | Кнопки под полем в `GamePage.xaml` → команды `GameViewModel` | ✅ работает |
| Управление: свайпы/перетаскивание | Touch / перетаскивание в `GamePage.xaml.cs` + `GameViewModel` | ✅ работает |
| Управление: клавиатура | `MainActivity` KeyEvent → `IKeyboardService` (`KeyboardService.cs`) | ✅ работает |
| Столкновения | AABB в `GameEngine.cs` (снаряды, корабль, враги, астероиды) | ✅ работает |
| Набор очков и волны | `GameEngine.cs`, `TutorialDirector.cs`, HUD (`GamePage.xaml`) | ✅ работает |
| Условия проигрыша/победы, пауза, перезапуск | `GameEngine.cs`, `GamePage.xaml.cs`, `App.OnSleep()` | ✅ работает |
| Экран результатов: текущий счёт и лучший за сессию | `ResultsPage.xaml` + `ResultsViewModel.cs` | ✅ работает |
| Сохранение локального рекорда | `ScoreRecord`, `DatabaseService.cs`, `ScoreService.cs` | 🟡 требует подключения DI (`App.GetService` сейчас возвращает `null`) |

---

## Общие требования и навигация

| Требование | Где в коде | Статус |
|---|---|---|
| Адаптивный интерфейс (портрет/альбом) | Виртуальные координаты `360×640`, `GameRenderer.cs`, адаптивная вёрстка XAML | ✅ работает |
| Слои `Models / ViewModels / Views / Services` | Структура проекта `SpaceInvaders` | ✅ работает |
| Минимум логики в code-behind, команды VM | Команды MVVM в `ViewModels/` | 🟡 частично (`GamePage.xaml.cs` 237 строк из-за мультитача/жизненного цикла) |
| Навигация (3+ уровня, модальные настройки) | `NavigationPage` (`MenuPage` → `GamePage` → `ResultsPage`, `SettingsPage`) | 🟡 работает на `NavigationPage`, но `AppShell` / `Shell.Current.GoToAsync` не подключены как `MainPage` |

---

## Темы, локализация и SQLite

| Требование | Где в коде | Статус |
|---|---|---|
| Светлая / тёмная / системная тема и расписание | `ThemeService.cs`, `SettingsViewModel.cs` | 🟡 код есть, но `SettingsViewModel` получает `null` из `App.GetService<IThemeService>()` |
| Локализация (RU + EN, баннеры, `CultureInfo`) | `AppResources.resx`, `AppResources.en.resx`, `LocalizationService.cs`, `banner_ru/en.png` | 🟡 ресурсы есть, но `LocalizationResourceManager` получает `null` из `App.GetService<ILocalizationService>()` |
| SQLite (рекорды, черновик, настройки) | `DatabaseService.cs`, `ScoreRecord`, `GameDraft`, `GameSetting` | 🟡 таблицы и методы написаны, нужно инициализировать `App.Services` и вызвать `InitAsync()` в `App.OnStart()` |

---

## Вне задания и дополнительные фичи

| Пункт | Где в коде | Статус |
|---|---|---|
| Сюжетное вступление и 3-шаговое обучение с боссом | `IntroPage`, `IntroSceneRenderer.cs`, `TutorialDirector.cs` | ✅ работает |
| Скрытое меню разработчика (17 чекпоинтов) | `DebugMenuPage`, `DebugSettings.cs`, `DebugMoment.cs` | ✅ работает |
| Свои спрайты и слайды без чужой графики | `Resources/Images/` + `scripts/generate_assets.py` | ✅ работает |
| Звуковые эффекты | `IAudioService` / `Assets/Sounds/` | ⬜ не реализовано |
