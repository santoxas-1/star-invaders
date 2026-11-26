# Архитектура

## Слои

| Слой | Что содержит | Правило |
|---|---|---|
| **Models** | `GameState`, `Player`, `Enemy`, `Bullet`, `GameConfig`, `ScoreRecord`, `GameDraft`, `GameSetting`, перечисления | Только данные и простая логика, без UI |
| **ViewModels** | `MenuViewModel`, `GameViewModel`, `ResultsViewModel`, `ScoresViewModel`, `SettingsViewModel`, `AboutViewModel` | Состояние экрана и команды, без прямых обращений к Android |
| **Views** | XAML-страницы + `GameCanvasView` (связка `SKCanvasView` с рисовальщиком) | Минимум code-behind: только то, что нельзя выразить в XAML |
| **Services** | `GameEngine`, `GameLoopService`, `IDatabaseService`, `ISettingsService`, `IThemeService`, `ILocalizationService`, `IAudioService`, `IKeyboardService`, `IScoreService` | Вся логика работы с БД, темами, языком, звуком, вводом |

Вспомогательные папки: `Rendering/` (рисовальщик кадра), `Resources/` (спрайты, шрифты, строки), `Controls/` (переиспользуемые элементы).

## Структура файлов (план)

```
Project/
  SpaceInvaders.sln
  SpaceInvaders/                     общий проект netstandard2.0
    App.xaml(.cs)
    AppShell.xaml(.cs)
    Models/
    ViewModels/
    Views/
    Controls/
    Rendering/
    Services/
    Resources/
      Images/                        спрайты PNG, баннеры ru/en
      Fonts/
      Styles/                        цвета, стили для светлой/тёмной темы
      Strings/                       AppResources.resx, AppResources.en.resx
  SpaceInvaders.Android/             хед
    MainActivity.cs                  клавиатура, жизненный цикл
    Services/                        AndroidAudioService, AndroidKeyboardService
    Assets/                          wav-звуки
  docs/
```

## Навигация (Shell, 3 уровня)

```
Flyout (уровень 1)
├── Главное меню ............... AppShell, корневой маршрут //
│     ├── Игра ............... GamePage        (уровень 2, маршрут game)
│     │     └── Результат .... ResultsPage     (уровень 3, маршрут results, параметр score)
│     ├── Рекорды ........... ScoresPage      (уровень 2, маршрут scores)
│     ├── Настройки ......... SettingsPage    (модальная, маршрут settings)
│     └── О программе ....... AboutPage       (уровень 2, маршрут about)
```

- Маршруты регистрируются в `AppShell`/`App` через `Routing.RegisterRoute`.
- Переход: `Shell.Current.GoToAsync("game?difficulty=Hard")`, параметры читаются `QueryProperty`.
- Возврат из результата: `goToAsync("//menu")` — в главное меню, не в середину партии.
- Настройки открываются модально: `Navigation.PushModalAsync` / отдельный модальный Shell-раздел.

## Игровой цикл

```
Timer (60 FPS, IDispatcherTimer, дельта в секундах)
   └─ GameViewModel.Tick(dt)
         ├─ GameEngine.Update(dt)   — физика, столкновения, очки, спавн
         └─ canvasView.InvalidateSurface()   → PaintSurface → GameRenderer.Draw(canvas, state)
```

- Таймер стартует при появлении страницы, останавливается в `OnDisappearing` и при сворачивании.
- Вся логика в `GameEngine` — её можно тестировать без экрана.
- Поле задаётся в виртуальных координатах (360×640), при отрисовке масштабируется: `scale = min(ширина/360, высота/640)`.

## Управление

- **Кнопки** «влево / вправо / огонь» под полем — `Command` из `GameViewModel`, `Pressed`/`Released` для непрерывного движения.
- **Перетаскивание** — `PanGestureRecognizer` на холсте двигает корабль по X.
- **Клавиатура** — `MainActivity.OnKeyDown/OnKeyUp` → `IKeyboardService` → события в `GameViewModel` (стрелки и пробел на эмуляторе).

## База данных (SQLite, sqlite-net-pcl)

```sql
CREATE TABLE ScoreRecord (
  Id          INTEGER PRIMARY KEY AUTOINCREMENT,
  Score       INTEGER NOT NULL,
  DateUtc     TEXT    NOT NULL,   -- ISO 8601, к показу через CultureInfo
  Difficulty  INTEGER NOT NULL,   -- 0 Easy, 1 Normal, 2 Hard
  Wave        INTEGER NOT NULL
);

CREATE TABLE GameDraft (
  Id          INTEGER PRIMARY KEY CHECK (Id = 1),  -- один черновик
  Difficulty  INTEGER,
  Score       INTEGER,
  Lives       INTEGER,
  Wave        INTEGER,
  PlayerX     REAL,
  EnemiesJson TEXT,               -- позиции и жизни врагов
  SavedAtUtc  TEXT
);

CREATE TABLE GameSetting (
  Key   TEXT PRIMARY KEY,
  Value TEXT
);
```

- БД инициализируется при старте приложения (`CREATE TABLE IF NOT EXISTS`).
- Запись рекорда — при завершении партии; черновик — при уходе со страницы и сворачивании; черновик удаляется после завершения партии.

## Preferences (не SQLite)

| Ключ | Значение |
|---|---|
| `theme.mode` | `system` / `light` / `dark` |
| `theme.schedule.enabled` | `true` / `false` |
| `theme.schedule.darkFrom` / `theme.schedule.darkTo` | `HH:mm` |
| `language` | `ru` / `en` |
| `sound.enabled` | `true` / `false` |

## Темы

- Светлая/тёмная/системная: `Application.Current.UserAppTheme` (`Unspecified` = как в системе).
- В XAML — `AppThemeBinding` для цветов и картинок.
- Смена темы применяется без перезапуска: сервис меняет `UserAppTheme` и уведомляет страницы.
- Расписание: `IThemeService` держит таймер раз в минуту и сравнивает локальное время с `darkFrom`/`darkTo` из `Preferences`.

## Локализация

- RESX: `Resources/Strings/AppResources.resx` (ru) и `AppResources.en.resx` (en), обращение через `LocalizationResourceManager`.
- `LocalizationResourceManager` — синглтон с `INotifyPropertyChanged` и индексатором: `{Binding [Menu_Play], Source={x:Static loc:LocalizationResourceManager.Instance}}` — строки обновляются на лету.
- Язык хранится в `Preferences`, применяется без перезапуска (перерисовка страниц по событию сервиса).
- Локализованные изображения: баннеры `banner_ru.png` / `banner_en.png`, выбор по текущему языку.
- Даты и числа в рекордах — через `CultureInfo` выбранного языка.

## Звук

- `IAudioService` + `DependencyService`; Android-реализация на `MediaPlayer` (пул на 3–4 звука).
- WAV лежат в `SpaceInvaders.Android/Assets/Sounds`, копируются через `AssetManager`.
- Выключатель — `Preferences` + проверка перед каждым воспроизведением.

## Адаптивность

- Игровое поле — виртуальная сетка, при повороте пересчитывается масштаб.
- Страницы — `Grid`/`FlexLayout` с пропорциями, без фиксированных пикселей.
- Тест: портрет 1080×2340 и альбом 2340×1080 на `pixel_5_-_api_28`.
