<!-- AUTO-DOCS:START arch-header -->
# Архитектура (актуальная, `v0.7014`)

> **Версия:** `0.7014` (`versionCode: 70014`) · **Схема `GameDraft`:** `v12` (миграция с `v1`) · **Тесты:** `241` (`29` файлов MSTest)
<!-- AUTO-DOCS:END -->

## Принцип модульности

Код организован по принципу единственной ответственности (одна роль — один класс/модуль):
- Добавление нового врага = новый наследник `EnemyBase` + новый `IEnemyRenderer`, зарегистрированный в `EnemyRendererRegistry`.
- Добавление нового игрового режима (Обучение, Бесконечный режим, будущая Экспедиция) = новый сценарий поверх общего боевого ядра `BattleWorld`.
- Все сервисы и ViewModel подключаются через DI в [`App.xaml.cs`](../SpaceInvaders/App.xaml.cs) и навигацию через `INavigationService` ([`NavigationService.cs`](../SpaceInvaders/Services/NavigationService.cs)).

---

## Слои приложения (`SpaceInvaders`, `SpaceInvaders.Android`, `SpaceInvaders.Tests`)

<!-- AUTO-DOCS:START arch-layers -->
| Слой | Файлы в коде | Назначение |
|---|---|---|
| **Models** | `AppUpdateInfo`, `BalanceConfig`, `BattleFeedbackModels`, `Bullet`, `ClickSoundPack`, `DebugMoment`, `EnemyType`, `Explosion`, `GameConfig`, `GameDraft`, `GameSetting`, `GameStatus`, `IntroSlide`, `LootDrop`, `OnlineLeaderboardModels`, `PelmeniProjectile`, `Player`, `RunUpgradeState`, `ScoreRecord`, `SectorMapModels`, `ShopModels`, `WaveFormationType` | Модели игры, баланс, настройки, конфиг и таблицы SQLite |
| **Models/Enemies** | `AsteroidEnemy`, `BossEnemyBase`, `ConvoyCargoEnemy`, `DiverEnemy`, `EnemyBase`, `HamsterHopperEnemy`, `MatryonaBossEnemy`, `ScoutEnemy`, `TutorialBossEnemy` | Полиморфные враги (наследники `EnemyBase`) |
| **ViewModels** | `AboutViewModel`, `BaseViewModel`, `DebugMenuViewModel`, `DebugMenuViewModel.Dev`, `DebugMenuViewModel.Sounds`, `DebugNumericRow`, `DebugSoundRowViewModel`, `DebugTutorialViewModel`, `GameViewModel`, `IntroViewModel`, `MenuViewModel`, `ResultsViewModel`, `ScoresViewModel`, `SettingsViewModel`, `ShopViewModel`, `UpdatePromptViewModel` | Состояние экранов и команды MVVM |
| **Views** | `App`, `AppShell`, `AboutPage`, `DebugMenuPage`, `DebugTutorialPage`, `GamePage`, `IntroPage`, `MenuPage`, `ResultsPage`, `ScoresPage`, `SettingsPage`, `UpdatePromptPage` | XAML-страницы поверх `AppShell` (игровые + 7 модальных экранов) |
| **Controls** | `BackArrowButton`, `GlassButton`, `OverlayAnimator`, `PageHeader`, `SectorIconView`, `SegmentedTabBar`, `SegmentedTabItem`, `ShopIconView`, `ShopStatBarView`, `ShopTileView`, `SlidePanelHost`, `TapAnimation`, `UnderlineTabBar`, `VectorIconView` | Переиспользуемые XAML-контролы и аниматоры нажатий/оверлеев |
| **Rendering** | `GameRenderer`, `IntroSceneRenderer`, `PixelFontRenderer`, `SpaceBackgroundRenderer`, `SpriteCache` | Кэш ресурсов и координаторы рендеринга 60 FPS (`IDisposable`) |
| **Rendering/Game** | `AsteroidRenderer`, `BattleEffectsRenderer`, `EnemyRendererRegistry`, `EnemyRenderers`, `GameHudRenderer`, `HamsterRenderers`, `HudCapsuleMetrics`, `IEnemyRenderer`, `PelmeniProjectileRenderer`, `PlayerShipRenderer`, `RenderPalette`, `SectorMapRenderer` | Модульные слои отрисовки боя и реестр рендереров врагов |
| **Rendering/Intro** | `IntroSlideEffects`, `SlideEffectsCore` | Эффекты сюжетных слайдов интро и эпилога |
| **Services** | `ArcadeWaveDirector`, `BalanceService`, `BattleWorld`, `ClickSoundKind`, `ClickSoundPackService`, `ClickSoundSettings`, `ClickSounds`, `DatabaseService`, `DebugSettings`, `DeterministicRng`, `DevShipSettings`, `DevSoundSettings`, `DialogController`, `EnemyAiCoordinator`, `FrameLoop`, `GameDraftSerializer`, `GameFeelController`, `GameInputCoordinator`, `GameSessionPersistence`, `GitHubUpdateService`, `IAppPackageInstaller`, `IClickSoundPlayer`, `IDatabaseService`, `IKeyboardService`, `ILocalizationService`, `IMusicService`, `INavigationService`, `IOnlineLeaderboardService`, `IPlayerProfileService`, `IScoreService`, `IThemeService`, `IUpdateService`, `KeyboardService`, `LocalizationResourceManager`, `LocalizationService`, `LootLockerLeaderboardService`, `MusicFade`, `MusicLoopLayout`, `MusicLoopMath`, `MusicSettings`, `MusicTrackState`, `NavigationService`, `NullClickSoundPlayer`, `NullMusicService`, `OnScreenControlsLayout`, `PlayerFlightController`, `RunWallet`, `ScoreHudAnimator`, `ScoreService`, `SectorExpeditionDirector`, `SectorMapController`, `SectorMapGenerator`, `ShopPreviewService`, `ThemeService`, `TutorialBossCoordinator`, `TutorialCheckpointSeeder`, `TutorialDirector`, `TutorialDraftMapper`, `TutorialWaveSpawner` | Баланс (`Resources/Balance/*.json`), ядро `BattleWorld`, ИИ, `GameFeel`, директоры, БД, сеть, темы, локализация, навигация |
| **SpaceInvaders.Android** | `MainActivity`, `Services/AndroidAppPackageInstaller`, `Services/AndroidClickSoundService`, `Services/AndroidMusicService`, `Services/MusicResourceLoader` | Android-хед `v13.0`: жизненный цикл, клавиатура, установщик APK (`FileProvider`) |
| **SpaceInvaders.Tests** | `ArcadeWaveAndAiTests`, `BalanceServiceTests`, `BattleWorldTests`, `ClickSoundPackServiceTests`, `ClickSoundSettingsTests`, `DatabaseServiceTests`, `DeterministicRngTests`, `DevShipAndCheatsTests`, `DevSoundSettingsTests`, `DirectorsAndControllersTests`, `GameDraftSerializerTests`, `GameFeelControllerTests`, `HamsterDumplingMechanicsTests`, `HudScoreCounterTests`, `LocalizationResourceManagerTests`, `MenuAndDraftSeparationTests`, `MusicFadeTests`, `MusicLoopMathTests`, `MusicSettingsTests`, `MusicTrackStateTests`, `OnlineLeaderboardTests`, `PlayerTests`, `RunTokensAndLootTests`, `SectorMapAndExpeditionTests`, `ShopPreviewTests`, `SwipeTabsPagerTests`, `TzClosureTests`, `UiRedesignTests`, `UpdateServiceTests` | Автономные MSTest-тесты (`net8.0`, 241 тест.) ядра, ИИ, баланса, БД, сети и UI-логики |
<!-- AUTO-DOCS:END -->

---

## Навигация и DI

- Композиционный корень DI — `App.BuildServiceProvider()` в [`App.xaml.cs`](../SpaceInvaders/App.xaml.cs); Android-платформа дополнительно регистрирует `IAppPackageInstaller` (`AndroidAppPackageInstaller`).
- В `App.OnStart()` очищаются старые скачанные `.apk` и запускается потокобезопасная инициализация SQLite `IDatabaseService.InitAsync()` (`SemaphoreSlim`).
- Все переходы между страницами идут через `INavigationService` (`NavigationService`) поверх [`AppShell`](../SpaceInvaders/AppShell.xaml.cs) со скрытыми системными панелями (`NavBarIsVisible="False"`, `TabBarIsVisible="False"`, `FlyoutBehavior="Disabled"`):
  - Игровые экраны (`intro`, `game`) открываются через `Shell.Current.GoToAsync(...)` с параметрами (`IQueryAttributable`).
  - Все **7 вторичных экранов** (`ResultsPage`, `ScoresPage`, `SettingsPage`, `AboutPage`, `UpdatePromptPage`, `DebugMenuPage`, `DebugTutorialPage`) открываются единым модальным стеком (`PushModalAsync` / `PopModalAsync`).

<!-- AUTO-DOCS:START arch-di-routes -->
| Реестр | Элементы из кода |
|---|---|
| **DI Singletons (`App.xaml.cs`)** | `IBalanceService` (`BalanceService.Current`), `IDatabaseService` → `DatabaseService`, `IScoreService` → `ScoreService`, `IThemeService` → `ThemeService`, `ILocalizationService` → `LocalizationService`, `IKeyboardService` → `KeyboardService`, `INavigationService` → `NavigationService`, `IPlayerProfileService` → `PlayerProfileService`, `IOnlineLeaderboardService` → `LootLockerLeaderboardService`, `IAppPackageInstaller` → `DefaultAppPackageInstaller`, `IMusicService` → `NullMusicService`, `IClickSoundPlayer` → `NullClickSoundPlayer`, `IUpdateService` → `GitHubUpdateService`, `RunWallet`, `IShopPreviewService` (`sp => new ShopPreviewService(
                Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetService<RunWallet>(sp`) |
| **DI Transients (`App.xaml.cs`)** | `MenuViewModel`, `SettingsViewModel`, `DebugMenuViewModel`, `DebugTutorialViewModel`, `AboutViewModel`, `ScoresViewModel`, `ResultsViewModel`, `ShopViewModel` |
| **Маршруты `AppShell`** | `intro` → `IntroPage`, `game` → `GamePage`, `results` → `ResultsPage`, `scores` → `ScoresPage`, `settings` → `SettingsPage`, `about` → `AboutPage`, `debug` → `DebugMenuPage`, `debugTutorial` → `DebugTutorialPage` |
<!-- AUTO-DOCS:END -->

---

## Игровой цикл и координаторы

```text
FrameLoop (Device.StartTimer ~60 FPS, dt с клампом maxDelta)
  └─ GameViewModel.StepFrame(dt)
       ├─ GameInputCoordinator     — свайп/перетаскивание, экранные кнопки и клавиатура
       ├─ PlayerFlightController   — прилёт на поле и физика полёта с инерцией
       ├─ DialogController         — посимвольная печать реплик Ареса-2
       ├─ TutorialDirector         — сценарий обучения (TutorialWaveSpawner / TutorialBossCoordinator / TutorialCheckpointSeeder)
       │    ├─ ArcadeWaveDirector  — бесконечные волны, 5 формаций, баннер волны, воспроизводимый DeterministicRng
       │    ├─ EnemyAiCoordinator  — тактический ИИ по тирам (слоты пикировщиков, уворот, упреждение, Last-Stand)
       │    └─ BattleWorld         — враги (EnemyBase), пули, коллизии, взрывы, очки и GameFeelController (shake, hit-stop, искры, hit-kick)
       ├─ GameSessionPersistence   — раздельные GameDraft (Id=1 аркада / Id=2 обучение, миграция v1→v2) и запись рекордов
       ├─ ScoreHudAnimator         — плавное добегание и пульс счётчика очков (ScoreBadge)
       └─ GameRenderer (: IDisposable) — фон, искры, пули, EnemyRendererRegistry, корабль, эффекты и HUD
```

---

## Скрытое меню разработчика (`DEV`)

- **Активация:** `7` быстрых тапов по номеру версии внизу [`MenuPage.xaml`](../SpaceInvaders/Views/MenuPage.xaml) переключают `DebugSettings.Enabled` (состояние сохраняется в `Preferences`, появляется суффикс `DEV` и кнопка «Меню разработчика» на `MenuPage` и в `PauseOverlay`).
- **Разделы [`DebugMenuPage`](../SpaceInvaders/Views/DebugMenuPage.xaml):**
  - вход в [`DebugTutorialPage`](../SpaceInvaders/Views/DebugTutorialPage.xaml) (**17 чекпоинтов** обучения из `DebugMoment.cs` + предпросмотр 6 сюжетных слайдов);
  - тестер бесконечного режима (выбор номера волны, формации `WaveFormationType` и `seed` для `DeterministicRng`);
  - переключатель канала обновлений (`Стабильные` / `Сборки (0.60x)`);
  - управление позывным и сброс лимита смен для `LootLockerLeaderboardService`.
- Историческая ранняя спецификация первой версии DEV-меню сохранена в [`AGENTS/specs/archive/dev-menu.md`](../AGENTS/specs/archive/dev-menu.md).
