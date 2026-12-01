# Статус проекта

**Дата среза:** 2026-12-01  
**Текущая версия:** **v0.603** (`version.json`: `chat=6, build=3`)  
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

Полная согласованная дорожная карта до `v1.0` — [`roadmap.md`](roadmap.md), пошаговый план из 15 шагов и Ассет-лист — [`implementation-plan.md`](implementation-plan.md):

1. **`v0.65` — Закрытие всех обязательных требований ТЗ:** `AppShell` под капотом (без изменения дизайна), доступ к разделам на `MenuPage`, локализация и темы на `ResultsPage`/`ScoresPage`, автосейв `GameDraft`, базовый `IAudioService` + настройки звука/управления.
2. **`v0.7` — Ангар и модульный «Стриж»:** кредиты/лом, Магнит, `HangarPage`, 5 систем корабля с визуальным обвесом.
3. **`v0.8` — Арсенал, Конструктор врагов (`625+` моделей) и полный Звук:** 5 сменных орудий на «Стриже», процедурный конструктор деталей (`5×5×5×5`) для Снайпера/Щитовика/Минёра/Ремонтника + элитные надстройки.
4. **`v0.9` — Космическая карта секторов и боевые модули:** сложность по дистанции (без таймера), «Ангар-передышка», 16 накапливаемых модулей, 4 босса с новыми моделями, Эвакуация / Новый круг.
5. **`v1.0` — Нарратив Ареса-2, Достижения и Кодекс:** реплики, 2 слайда победы, 15 достижений (с открытием редких модулей), энциклопедия и финальная полировка.

---

## Полезные ссылки

- Установка APK на телефон: [`../APK/README.md`](../APK/README.md) и [GitHub Releases](https://github.com/santoxas-1/star-invaders/releases).
- Архитектура проекта: [`architecture.md`](architecture.md).
- Чек-лист требований задания: [`assignment-checklist.md`](assignment-checklist.md).
- Служебная папка для ИИ-ассистентов: [`../AGENTS/AGENTS.md`](../AGENTS/AGENTS.md).
