# Чек-лист требований задания

Исходный текст задания — [`assignment.md`](assignment.md). Здесь он разложен по пунктам и связан с этапами.

Статусы: ✅ готово · 🟡 частично · ⬜ запланировано.

## Вариант 1 — игра

| Требование | Где реализуется | Статус |
|---|---|---|
| Игровое поле, обновление в реальном времени | `SKCanvasView` + игровой цикл 60 FPS (`GameRenderer.cs`, `GameViewModel.cs`) | ✅ готово |
| Управление: экранные кнопки | кнопки под полем `BtnLeft`, `BtnRight`, `BtnFire` → команды VM (`GamePage.xaml`) | ✅ готово |
| Управление: свайпы/перетаскивание | `PanGestureRecognizer` на холсте (`GamePage.xaml`, `GameViewModel.OnPan`) | ✅ готово |
| Управление: клавиатура | `MainActivity` KeyEvent → `IKeyboardService` (`KeyboardService.cs`) | ✅ готово |
| Столкновения | AABB в `GameEngine.cs` (снаряды, корабль, враги) | ✅ готово |
| Набор очков | `GameEngine.cs`, верхняя панель HUD (`GamePage.xaml`) | ✅ готово |
| Условия проигрыша/победы | жизни, вторжение врагов, волны (`GameEngine.cs`) | ✅ готово |
| Пауза | кнопка + сворачивание приложения (`GamePage.OnDisappearing`, `App.OnSleep`) | ✅ готово |
| Перезапуск | кнопка в паузе и на экране результата (`ResultsViewModel.PlayAgainCommand`) | ✅ готово |
| Экран результатов: текущий счёт | `ResultsPage.xaml` + `ResultsViewModel.ScoreQuery` | ✅ готово |
| Экран результатов: лучший за сессию | `IScoreService.SessionBestScore` (`ScoreService.cs`) | ✅ готово |
| Сохранение локального рекорда | SQLite `ScoreRecord` (`DatabaseService.cs`, `ScoreService.cs`) | ✅ готово |

## Общие требования

| Требование | Где реализуется | Статус |
|---|---|---|
| Адаптивный интерфейс (портрет/альбом) | виртуальные координаты 360×640, `GameRenderer.cs`, адаптивные `Grid` | ✅ готово |
| Слои Models / ViewModels / Views / Services | структура проекта `SpaceInvaders` | ✅ готово |
| Минимум логики в code-behind, команды VM | `CommunityToolkit.Mvvm` / команды `BaseViewModel` | ✅ готово |

## Навигация

| Требование | Где реализуется | Статус |
|---|---|---|
| Навигация через Shell (`Shell.Current.GoToAsync`) | `AppShell.xaml`, ViewModels | ✅ готово |
| Маршруты через `Routing.RegisterRoute` | `AppShell.xaml.cs` (game, results, scores, settings, about) | ✅ готово |
| Не менее трёх уровней | Меню (1) → Игра (2) → Результат (3) | ✅ готово |
| Передача параметров между страницами | `QueryProperty` (`ResultsViewModel.score`, `GameViewModel.difficulty`) | ✅ готово |
| Корректная обратная навигация | безопасный возврат в меню через `//menu` | ✅ готово |
| Минимум одна модальная страница | `SettingsPage` (`Shell.PresentationMode="ModalAnimated"`) | ✅ готово |
| Доступ через Shell.Flyout или TabBar | боковое меню `Flyout` в `AppShell.xaml` | ✅ готово |

## Темы

| Требование | Где реализуется | Статус |
|---|---|---|
| Светлая, тёмная, системная | `IThemeService`, `Application.Current.UserAppTheme` | ✅ готово |
| Системный режим следует теме устройства | `Application.Current.RequestedTheme` (`ThemeService.cs`) | ✅ готово |
| Ручное переключение с сохранением в Preferences | `SettingsPage.xaml`, ключ `"theme.mode"` | ✅ готово |
| Применение без перезапуска | динамические ресурсы стилей `App.xaml` | ✅ готово |
| Автопереключение по расписанию | `IThemeService.StartScheduleTimer()`, таймер 1 мин, время из настроек | ✅ готово |

## Локализация

| Требование | Где реализуется | Статус |
|---|---|---|
| Минимум 2 языка (ru + en) | `AppResources.resx`, `AppResources.en.resx` в `Resources/Strings/` | ✅ готово |
| Смена языка без перезапуска | `LocalizationResourceManager` с индексатором и `INotifyPropertyChanged` | ✅ готово |
| Локализация изображений | баннеры `banner_ru.png` и `banner_en.png` | ✅ готово |
| Локализация дат и чисел (`CultureInfo`) | форматирование рекордов через `CultureInfo` (`ScoresViewModel.cs`) | ✅ готово |

## SQLite

| Требование | Где реализуется | Статус |
|---|---|---|
| Инициализация БД при старте | `DatabaseService.InitAsync()` в `App.OnStart()` (`star_invaders.db3`) | ✅ готово |
| Таблица рекордов (счёт, дата, сложность) | `ScoreRecord` в SQLite | ✅ готово |
| Черновик текущей игры | `GameDraft` в SQLite | ✅ готово |
| Настройки игры | `GameSetting` в SQLite (ключ-значение) | ✅ готово |
| Автосохранение в `OnDisappearing` | `GamePage.OnDisappearing` → `GameViewModel.SaveDraftAsync()` | ✅ готово |
| Автосохранение при сворачивании (жизненный цикл MAUI/Forms) | `App.OnSleep()` → сохранение черновика партии | ✅ готово |
| Восстановление черновика | `GameViewModel.TryRestoreDraftAsync()` при `GamePage.OnAppearing()` | ✅ готово |
| Финальный результат при завершении | `ScoreService.SaveGameScoreAsync()` | ✅ готово |
| Простые настройки в Preferences | тема, язык, звук (`Preferences.Get/Set`) | ✅ готово |

## Вне задания (для качества)

| Пункт | Где реализуется | Статус |
|---|---|---|
| Три уровня сложности | `Difficulty` (Easy, Normal, Hard), профили `GameConfig.cs` | ✅ готово |
| Экран «О программе» | `AboutPage.xaml`, руководство по управлению и правила | ✅ готово |
| Свои спрайты и звуки без чужой графики | 39 процедурных спрайтов (`generate_assets.py`), звуковой синтез `ToneGenerator` | ✅ готово |
