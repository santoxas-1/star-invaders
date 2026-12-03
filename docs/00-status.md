# Статус проекта

<!-- AUTO-DOCS:START status-meta -->
**Текущая версия:** **v0.6022** (`version.json`: `chat=6, build=22`, `versionCode=60022`)  
**Схема `GameDraft`:** `v2` (миграция с `v1`) · **Модульные тесты (`SpaceInvaders.Tests`):** **84** (16 файлов)
<!-- AUTO-DOCS:END -->
**Текущий этап:** Завершена веха **`v0.65`** и цикл глубокой полировки **`v0.6x`** (`v0.605`–`v0.6022`): редизайн вкладок (`SegmentedTabBar`/`UnderlineTabBar`), плавные slide-up панели (`SlidePanelHost` `350/400 мс`) с ~380 мс кроссфейдом смены темы и ~68% прозрачным светлым стеклом поверх живого космоса, встроенная обратная связь кнопки обновлений в «О программе», строгий офлайн-режим в «Мировом топе» с векторной иконкой позывного `Profile`, встроенные итоги вылета в `GameOverOverlay`, боевой `game-feel`, воспроизводимые корабельные формации и тактический ИИ бесконечного режима, потокобезопасный `DatabaseService`, мягкая миграция `GameDraft` `v1 → v2`, `IDisposable` для SkiaSharp-ресурсов, декомпозиция `TutorialDirector` и `GameViewModel`, тестер волн/формаций/seed в меню разработчика и полный контур автосинхронизации документации.

---

## Что уже сделано

| Блок | Статус | Что внутри |
|---|---|---|
| Архитектура, DI и навигация | ✅ готово | `Microsoft.Extensions.DependencyInjection` в `App.xaml.cs`, `AppShell` (`Routing.RegisterRoute`, `IQueryAttributable`, единая модальная навигация для всех 7 вторичных экранов), `INavigationService`, декомпозиция `TutorialDirector` и `GameViewModel` |
| Модульное боевое ядро и враги | ✅ готово | `BattleWorld` + `DeterministicRng`, `ArcadeWaveDirector` (5 формаций + баннер «Волна N»), `EnemyAiCoordinator` (слоты пикировщиков, стрейф-уворот, упреждение с фиксацией за 0.35 с, Last-Stand), `GameFeelController` (trauma-shake, hit-stop, искры, отдача, hit-kick, всплывающие очки), `TutorialDirector` |
| Рендеринг 60 FPS | ✅ готово | Общий `SpriteCache`, слои `GameRenderer : IDisposable` (`PlayerShipRenderer`, `EnemyRendererRegistry`, `BattleEffectsRenderer`, `GameHudRenderer`, `RenderPalette : IDisposable` с кэшем пунктира телеграфа, `SpaceBackgroundRenderer : IDisposable`), `IntroSceneRenderer` |
| Управление и черновик `GameDraft` | ✅ готово | Потокобезопасный `DatabaseService` (`SemaphoreSlim`), выбор «Пальцем по экрану / Кнопки (`◀ ▶ Огонь`)» + клавиатура; `GameDraft` (`Id=1/2`) с мягкой миграцией `v1 → v2` и автоочисткой битых схем + кнопка «Начать заново» в паузе |
| Экраны, темы и локализация RU/EN | ✅ готово | `MenuPage`, `IntroPage`, `GamePage`, `ResultsPage`, `ScoresPage` (LootLocker), `SettingsPage`, `AboutPage`, `DebugMenuPage` (включая тестер волн/формаций/seed), `DebugTutorialPage` (17 чекпоинтов), `UpdatePromptPage`, `AppThemeBinding` + `CultureInfo` |
<!-- AUTO-DOCS:START status-tests -->
| Модульные тесты (`SpaceInvaders.Tests`) | ✅ готово | 84 MSTest-тестов (`net8.0`, 16 файлов): `ArcadeWaveAndAiTests` (7), `BalanceServiceTests` (2), `BattleWorldTests` (4), `DatabaseServiceTests` (2), `DeterministicRngTests` (2), `DirectorsAndControllersTests` (4), `GameDraftSerializerTests` (5), `GameFeelControllerTests` (4), `HudScoreCounterTests` (4), `LocalizationResourceManagerTests` (1), `MenuAndDraftSeparationTests` (6), `OnlineLeaderboardTests` (9), `PlayerTests` (3), `TzClosureTests` (9), `UiRedesignTests` (9), `UpdateServiceTests` (13) |
<!-- AUTO-DOCS:END -->
| Звук и виброотклик | ⬜ перенесено в `v0.8` | По согласованию с пользователем на этапе `v0.65` игра остаётся без звука; озвучка, эмбиент и опциональный виброотклик 15–30 мс запланированы на `v0.8` |

---

## Что дальше

Полная согласованная дорожная карта до `v1.0` — [`roadmap.md`](roadmap.md), пошаговый план и Ассет-лист — [`implementation-plan.md`](implementation-plan.md):

1. **`v0.7` — Ангар и модульный «Стриж»:** кредиты/лом, Магнит, автодропы (`Импульс-магнит`, `Ремкомплект`), `HangarPage`, 5 систем с обвесом, слоу-мо `0.18×` при отрыве пальца, дуга щита/дым и 2.5D-параллакс.
2. **`v0.8` — Арсенал, Конструктор врагов (`625+` моделей) и полный Звук:** 5 сменных орудий (4 покупные открываются «Чёрными ящиками / Чертежами»), конструктор деталей (`5×5×5×5`) + Снайпер/Щитовик/Минёр/Ремонтник + Дрон-курьер + элитные надстройки + выборочные HP-бары, дропы `Перегрузка`/`ЭМИ-волна`, `IAudioService` и виброотклик.
3. **`v0.9` — Космическая карта секторов и боевые модули:** сложность по дистанции (без таймера), «Ангар-передышка», 16 модулей, спасательные капсулы (`1.5 с`), 3 мини-медали (`+20%..+60%`), S-звенья, отлёт `StartDeparture`, 4 босса, Эвакуация / Новый круг.
4. **`v1.0` — Нарратив Ареса-2, Достижения и Кодекс:** реплики (включая спасения и чертежи), 2 слайда победы, 15 достижений (с открытием модулей), энциклопедия, калибровка экономики с медалями и финальная полировка.

---

## Полезные ссылки

- Установка APK на телефон: [`../APK/README.md`](../APK/README.md) и [GitHub Releases](https://github.com/santoxas-1/star-invaders/releases).
- Архитектура проекта: [`architecture.md`](architecture.md).
- Чек-лист требований задания: [`assignment-checklist.md`](assignment-checklist.md).
- Исследование архитектуры, алгоритмов и баланса (`v0.7–v1.0`): [`research/README.md`](research/README.md).
- Архив ранних документов: [`archive/README.md`](archive/README.md).
- Служебная папка для ИИ-ассистентов: [`../AGENTS/AGENTS.md`](../AGENTS/AGENTS.md).
