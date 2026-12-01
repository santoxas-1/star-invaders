# Архитектура (актуальная после рефакторинга, v0.602)

## Принцип модульности

Код организован по принципу единственной ответственности (одна роль — один класс/модуль):
- Добавление нового врага = новый наследник `EnemyBase` + новый `IEnemyRenderer`, зарегистрированный в `EnemyRendererRegistry`.
- Добавление нового игрового режима (Обучение, Бесконечный режим, Кампания) = новый сценарий поверх общего боевого ядра `BattleWorld`.
- Все сервисы и ViewModel подключаются через DI в `App.xaml.cs` и навигацию через `INavigationService`.

---

## Слои приложения (`SpaceInvaders`)

| Слой | Что содержит | Назначение |
|---|---|---|
| **Models** | `BalanceConfig`, `GameConfig`, `Player`, `Bullet`, `Explosion`, `Difficulty`, `GameStatus`, `IntroSlide`, `DebugMoment`, `ScoreRecord`, `GameDraft`, `GameSetting` | Данные игры, схема баланса, конфигурация и модели SQLite |
| **Models/Enemies** | `EnemyBase`, `AsteroidEnemy`, `ScoutEnemy`, `DiverEnemy`, `TutorialBossEnemy` | Полиморфные враги (каждый хранит только свои данные и своё поведение) |
| **ViewModels** | `BaseViewModel`, `MenuViewModel`, `IntroViewModel`, `GameViewModel`, `ResultsViewModel`, `ScoresViewModel`, `SettingsViewModel`, `AboutViewModel`, `DebugMenuViewModel` | Состояние экранов и команды MVVM |
| **Views** | `AppShell`, `MenuPage`, `IntroPage`, `GamePage`, `ResultsPage`, `ScoresPage`, `SettingsPage`, `AboutPage`, `DebugMenuPage` | XAML-интерфейс поверх `AppShell` (скрытые `NavBar`/`TabBar`/`Flyout`) + модальный `SettingsPage` |
| **Controls** | `GlassButton` | Переиспользуемая стеклянная кнопка меню и оверлеев |
| **Rendering** | `SpriteCache`, `GameRenderer`, `IntroSceneRenderer`, `PixelFontRenderer`, `SpaceBackgroundRenderer` | Кэш ресурсов и координаторы рендеринга 60 FPS |
| **Rendering/Game** | `RenderPalette`, `IEnemyRenderer`, `EnemyRendererRegistry`, `AsteroidRenderer`, `ScoutRenderer`, `DiverRenderer`, `TutorialBossRenderer`, `PlayerShipRenderer`, `BattleEffectsRenderer`, `GameHudRenderer` | Модульные отрисовщики слоёв боя и врагов без переаллокации кистей |
| **Rendering/Intro** | `SlideParticleSystem`, `IntroEffectPalette`, `IIntroSlideEffect`, `Slide1CryoEffect`…`Slide4LaunchEffect` | Модульные эффекты сюжетных слайдов |
| **Services** | `BalanceService`, `BattleWorld`, `TutorialDirector`, `ArcadeWaveDirector`, `PlayerFlightController`, `DialogController`, `FrameLoop`, `NavigationService`, `GameDraftSerializer`, `OnScreenControlsLayout`, `DatabaseService`, `ScoreService`, `ThemeService`, `LocalizationService`, `LocalizationResourceManager`, `KeyboardService`, `DebugSettings` | Загрузка баланса (`Resources/Balance/*.json`), боевое ядро, сценарии, цикл 60 FPS, контроллеры, Shell-навигация, черновик `GameDraft`, геометрия экранных кнопок, БД, темы, локализация |
| **SpaceInvaders.Tests** | `BalanceServiceTests`, `PlayerTests`, `BattleWorldTests`, `DirectorsAndControllersTests`, `LocalizationResourceManagerTests`, `GameDraftSerializerTests`, `TzClosureTests` | Автономные MSTest-тесты (`net8.0`) баланса, физики/урона, боевого ядра, сериализации `GameDraft`, экранных кнопок и ViewModel |

---

## Навигация и DI

- Композиционный корень DI — `App.BuildServiceProvider()` в `App.xaml.cs`: регистрирует все сервисы (`IDatabaseService`, `IScoreService`, `IThemeService`, `ILocalizationService`, `IKeyboardService`, `INavigationService`) и ViewModel.
- В `App.OnStart()` запускается `IDatabaseService.InitAsync()` для создания таблиц SQLite.
- Все переходы между страницами идут через `INavigationService` (`NavigationService`) поверх `AppShell` (`Shell.Current.GoToAsync`, маршруты `Routing.RegisterRoute`, параметры `IQueryAttributable` и модальный `PushModalAsync` для `SettingsPage`) со скрытыми системными панелями.

---

## Игровой цикл

```
Device.StartTimer (60 FPS, dt)
  └─ GameViewModel.StepFrame(dt)
       ├─ PlayerFlightController  — прилёт и физика движения с инерцией
       ├─ DialogController        — посимвольная печать реплик Ареса-2
       ├─ TutorialDirector        — шаги обучения / переключение в ArcadeWaveDirector
       │    └─ BattleWorld        — обновление врагов (EnemyBase.Update), пуль, коллизий, взрывов, очков
       └─ GameRenderer.Draw       — фон, искры, пули, EnemyRendererRegistry, корабль, HUD
```
