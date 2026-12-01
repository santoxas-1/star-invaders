# Статус проекта

**Дата среза:** 2026-12-01  
**Текущая версия:** **v0.602** (`version.json`: `chat=6, build=2`)  
**Текущий этап:** Проведён полный архитектурный рефакторинг кода под модульную ООП-структуру («3НФ» для классов): подключён DI и инициализация SQLite при старте, введён единый `INavigationService` поверх `NavigationPage`, удалены мёртвые заготовки (`GameEngine`, `AppShell`, пустая `Controls/`), враги переведены на полиморфизм (`EnemyBase`), бой вынесен в общее ядро `BattleWorld`, а `GameRenderer`, `IntroSceneRenderer` и `GameViewModel` разделены на компактные модули.

---

## Что уже сделано

| Блок | Статус | Что внутри |
|---|---|---|
| Архитектура, DI и навигация | ✅ готово | `Microsoft.Extensions.DependencyInjection` в `App.xaml.cs`, `DatabaseService.InitAsync()` в `OnStart()`, `INavigationService` |
| Модульное боевое ядро и враги | ✅ готово | `BattleWorld`, `ArcadeWaveDirector`, `TutorialDirector`, полиморфные `EnemyBase` (`AsteroidEnemy`, `ScoutEnemy`, `DiverEnemy`, `TutorialBossEnemy`) |
| Рендеринг 60 FPS | ✅ готово | Общий `SpriteCache`, слои `GameRenderer` (`PlayerShipRenderer`, `EnemyRendererRegistry`, `BattleEffectsRenderer`, `GameHudRenderer`), модульные сцены `IntroSceneRenderer` |
| Контроллеры и экраны | ✅ готово | `PlayerFlightController`, `DialogController`, `FrameLoop`, `Controls/GlassButton`, `GameViewModel`, `MenuPage`, `IntroPage`, `GamePage`, `SettingsPage`, `DebugMenuPage` (17 чекпоинтов) |
| Локализация RU/EN и клавиатура | ✅ готово | Динамическое обновление `LocalizationResourceManager` (включая `SettingsPage` и баннеры), ввод клавиатуры через `MainActivity` → `IKeyboardService` |
| Сохранение рекордов | ✅ готово | `ScoreService.SaveGameScoreAsync(...)` вызывается при Game Over в бесконечном режиме |
| Модульные тесты (`SpaceInvaders.Tests`) | ✅ готово | MSTest (`net8.0`): `BalanceService`, `Player`, `BattleWorld`, `TutorialDirector`, `ArcadeWaveDirector`, `DialogController`, `KeyboardService`, `LocalizationResourceManager` |
| Звук | ⬜ не начато | Звуковая подсистема (`IAudioService`, `Assets/Sounds/`) пока не добавлена |

---

## Что дальше

1. **Этап 10 — Ангар и прокачка (`v0.7`):** валюта (кредиты), экран `HangarPage`, ветки прокачки щита и корпуса (см. [`plan.md`](plan.md) и [`future-design.md`](future-design.md)).
2. **Этап 11 — Кампания и карта секторов:** подключается как новый сценарий поверх уже готового `BattleWorld` и `EnemyBase`.

---

## Полезные ссылки

- Установка APK на телефон: [`../APK/README.md`](../APK/README.md) и [GitHub Releases](https://github.com/santoxas-1/star-invaders/releases).
- Архитектура проекта: [`architecture.md`](architecture.md).
- Чек-лист требований задания: [`assignment-checklist.md`](assignment-checklist.md).
- Служебная папка для ИИ-ассистентов: [`../AGENTS/AGENTS.md`](../AGENTS/AGENTS.md).
