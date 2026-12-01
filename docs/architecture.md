# Архитектура (фактическая, срез v0.602)

## Слои приложения (`SpaceInvaders`)

| Слой | Что содержит сейчас | Назначение |
|---|---|---|
| **Models** | `GameState`, `GameConfig`, `Player`, `Enemy`, `EnemyType`, `Bullet`, `Explosion`, `Difficulty`, `GameStatus`, `IntroSlide`, `DebugMoment`, `ScoreRecord`, `GameDraft`, `GameSetting` | Данные игры, конфигурация и модели SQLite без UI |
| **ViewModels** | `BaseViewModel`, `MenuViewModel`, `IntroViewModel`, `GameViewModel`, `ResultsViewModel`, `ScoresViewModel`, `SettingsViewModel`, `AboutViewModel`, `DebugMenuViewModel` | Состояние экранов и команды MVVM |
| **Views** | `MenuPage`, `IntroPage`, `GamePage`, `ResultsPage`, `ScoresPage`, `SettingsPage`, `AboutPage`, `DebugMenuPage` (XAML + code-behind) | Экранный интерфейс; на `GamePage` и `IntroPage` размещён холст `SKCanvasView` |
| **Rendering** | `GameRenderer`, `IntroSceneRenderer`, `PixelFontRenderer`, `SpaceBackgroundRenderer` | Отрисовка космического поля, кораблей, врагов, босса, частиц, HUD и интро-сцен через SkiaSharp |
| **Services** | `GameEngine`, `TutorialDirector`, `DatabaseService`, `ScoreService`, `ThemeService`, `LocalizationService`, `LocalizationResourceManager`, `KeyboardService`, `DebugSettings` (и интерфейсы `IDatabaseService`, `IScoreService`, `IThemeService`, `ILocalizationService`, `IKeyboardService`) | Игровая логика, сценарий обучения, хранение данных, темы, перевод и отладочные переходы |

---

## Структура репозитория

```
.
├── README.md                    описание проекта для человека
├── AGENTS.md                    указатель для ИИ
├── version.json                 источник правды для версии (chat / build)
├── SpaceInvaders.sln            решение Visual Studio
├── SpaceInvaders/               общий проект netstandard2.0
│   ├── App.xaml(.cs)            точка входа и жизненный цикл (OnSleep)
│   ├── AppShell.xaml(.cs)       заготовка Shell (сейчас не используется как MainPage)
│   ├── Models/
│   ├── ViewModels/
│   ├── Views/
│   ├── Rendering/
│   ├── Services/
│   ├── Controls/                пустая заготовка
│   └── Resources/
│       ├── Images/              PNG/JPG спрайты кораблей, астероидов, босса, слайдов, баннеров
│       └── Strings/             AppResources.resx (ru), AppResources.en.resx (en)
├── SpaceInvaders.Android/       Android-хед (MonoAndroid v13.0 / API 33)
│   ├── MainActivity.cs          обработка клавиш и жизненный цикл Android
│   ├── Properties/AndroidManifest.xml
│   └── Resources/               иконки mipmap, цвета, стили
├── APK/                         локальная папка для актуального APK (в .gitignore, кроме README)
├── scripts/                     bump-version.ps1, clean-build.ps1, publish-release.ps1, generate_assets.py
├── scenario/                    сюжет и тайминги обучения
├── docs/                        документация для человека
└── AGENTS/                      инструкции, регламенты и спецификации для ИИ
```

---

## Навигация и экраны

- Фактически приложение стартует через `MainPage = new NavigationPage(new MenuPage())` (`App.xaml.cs`), а не через `AppShell`.
- Из главного меню (`MenuPage`) доступны:
  - **Вступление / Обучение / Бесконечный режим** → `IntroPage` и `GamePage`
  - **Рекорды** → `ScoresPage`
  - **Настройки** → `SettingsPage` (в т.ч. из меню паузы во время боя)
  - **О программе** → `AboutPage`
  - **Меню разработчика** → `DebugMenuPage` (открывается в режиме разработчика после 7 тапов по версии)
- После завершения боя из `GamePage` открывается `ResultsPage`.

---

## Игровой цикл и управление

- Виртуальное поле фиксировано (`360×640`), масштабируется под экран устройства при отрисовке в `GameRenderer`.
- Игровой цикл обновляется с шагом `dt`: `GameViewModel` → `GameEngine.Update(dt)` / `TutorialDirector` → `SKCanvasView.InvalidateSurface()` → `GameRenderer.Draw(...)`.
- Управление: экранные кнопки (`BtnLeft`, `BtnRight`, `BtnFire`), перетаскивание пальцем с поддержкой мультитача, физическая/эмуляторная клавиатура (`MainActivity` → `KeyboardService`).

---

## Хранение данных и настройки

- **SQLite (`sqlite-net-pcl`):** модели `ScoreRecord`, `GameDraft`, `GameSetting` и сервис `DatabaseService` реализованы.
- **Preferences:** тема, язык, настройки отладки (`DebugSettings`), прогресс обучения.

---

## Текущие расхождения и техдолг (`v0.602`)

1. **Заглушка DI в `App.xaml.cs`:** `App.Services` не инициализируется, `App.GetService<T>()` возвращает `null`, а `DatabaseService.InitAsync()` не вызывается в `App.OnStart()`. Из-за этого сервисы, завязанные на `App.GetService<T>()`, не подключаются автоматически.
2. **Неиспользуемый `AppShell`:** файл `AppShell.xaml` присутствует в проекте, но корневой страницей выставлен `NavigationPage`.
3. **Пустая папка `Controls/` и отсутствие звука:** папка `SpaceInvaders/Controls/` пуста; `IAudioService` и `Assets/Sounds/` ещё не реализованы.
4. **Крупные классы:** `TutorialDirector.cs` (1466 строк), `GameRenderer.cs` (1352 строки) и `IntroSceneRenderer.cs` (1069 строк) стоит разделить на модули перед развитием Ангара (`v0.7`).
