# Статус проекта

**Дата среза:** 2026-12-02  
**Текущая версия:** **v0.6019** (`version.json`: `chat=6, build=19`)  
**Текущий этап:** Завершена веха **`v0.65`**, сетевые функции, комплексная доработка UX/навигации и чистка техдолга по итогам аудита (`v0.605`–`v0.6019`): новое главное меню без блокировки обучением, раздельные слоты `GameDraft` (`Id=1/2`) с автоудалением битых/устаревших схем, стеклянные диалоги, единые модальные переходы для всех 7 вторичных экранов, онлайн-лидерборд LootLocker, автообновление APK из GitHub Releases, счётчик очков в боевом HUD (`ScoreBadge`), оптимизация SkiaSharp (`GameHudRenderer`, `RemoveBannerStars`), удаление мёртвого `Difficulty` и вынос паролей подписи в локальный `Signing.local.props`.

---

## Что уже сделано

| Блок | Статус | Что внутри |
|---|---|---|
| Архитектура, DI и навигация | ✅ готово | `Microsoft.Extensions.DependencyInjection` в `App.xaml.cs`, `AppShell` (`Routing.RegisterRoute`, `IQueryAttributable`, единая модальная навигация для всех 7 вторичных экранов), `INavigationService` |
| Модульное боевое ядро и враги | ✅ готово | `BattleWorld`, `ArcadeWaveDirector`, `TutorialDirector`, полиморфные `EnemyBase` (`AsteroidEnemy`, `ScoutEnemy`, `DiverEnemy`, `TutorialBossEnemy`) |
| Рендеринг 60 FPS | ✅ готово | Общий `SpriteCache`, слои `GameRenderer` (`PlayerShipRenderer`, `EnemyRendererRegistry`, `BattleEffectsRenderer`, `GameHudRenderer` с кэшированными `SKPaint`/`SKPath`), модульные сцены `IntroSceneRenderer` |
| Управление и черновик `GameDraft` | ✅ готово | Выбор в Настройках «Пальцем по экрану / Кнопки (`◀ ▶ Огонь`)» + клавиатура; автосохранение/восстановление `GameDraft` (`Id=1/2`) в `OnDisappearing` и `App.OnSleep()`, автоочистка несовместимых схем + кнопка «Начать заново» в паузе |
| Экраны, темы и локализация RU/EN | ✅ готово | `MenuPage`, `IntroPage`, `GamePage`, `ResultsPage`, `ScoresPage` (сводка + `Волна N` + LootLocker), `SettingsPage`, `AboutPage`, `DebugMenuPage`, `DebugTutorialPage` (17 чекпоинтов), `UpdatePromptPage`, `AppThemeBinding` + `CultureInfo` |
| Модульные тесты (`SpaceInvaders.Tests`) | ✅ готово | 58 MSTest-тестов (`net8.0`, 11 файлов): `BalanceServiceTests` (2), `BattleWorldTests` (4), `DirectorsAndControllersTests` (4), `GameDraftSerializerTests` (3), `HudScoreCounterTests` (4), `LocalizationResourceManagerTests` (1), `MenuAndDraftSeparationTests` (6), `OnlineLeaderboardTests` (9), `PlayerTests` (3), `TzClosureTests` (9), `UpdateServiceTests` (13) |
| Звук и виброотклик | ⬜ перенесено в `v0.8` | По согласованию с пользователем на этапе `v0.65` игра остаётся без звука; озвучка, эмбиент и опциональный виброотклик 15–30 мс запланированы на `v0.8` |

---

## Что дальше

Полная согласованная дорожная карта до `v1.0` — [`roadmap.md`](roadmap.md), пошаговый план и Ассет-лист — [`implementation-plan.md`](implementation-plan.md):

1. **`v0.7` — Ангар и модульный «Стриж»:** кредиты/лом, Магнит, `HangarPage`, 5 систем корабля с визуальным обвесом.
2. **`v0.8` — Арсенал, Конструктор врагов (`625+` моделей) и полный Звук:** 5 сменных орудий на «Стриже», процедурный конструктор деталей (`5×5×5×5`) для Снайпера/Щитовика/Минёра/Ремонтника + элитные надстройки, `IAudioService`.
3. **`v0.9` — Космическая карта секторов и боевые модули:** сложность по дистанции (без таймера), «Ангар-передышка», 16 накапливаемых модулей, 4 босса с новыми моделями, Эвакуация / Новый круг.
4. **`v1.0` — Нарратив Ареса-2, Достижения и Кодекс:** реплики, 2 слайда победы, 15 достижений (с открытием редких модулей), энциклопедия и финальная полировка.

---

## Полезные ссылки

- Установка APK на телефон: [`../APK/README.md`](../APK/README.md) и [GitHub Releases](https://github.com/santoxas-1/star-invaders/releases).
- Архитектура проекта: [`architecture.md`](architecture.md).
- Чек-лист требований задания: [`assignment-checklist.md`](assignment-checklist.md).
- Служебная папка для ИИ-ассистентов: [`../AGENTS/AGENTS.md`](../AGENTS/AGENTS.md).
