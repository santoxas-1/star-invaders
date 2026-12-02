# Статус проекта

**Дата среза:** 2026-12-02  
**Текущая версия:** **v0.6018** (`version.json`: `chat=6, build=18`)  
**Текущий этап:** Завершена веха **`v0.65`**, сетевые функции и комплексная доработка UX/навигации (`v0.608`–`v0.6018`): новое главное меню из 7 кнопок без блокировки основным обучением, раздельные слоты `GameDraft` для бесконечного режима и обучения, стеклянные диалоги вместо `DisplayAlert`, единые модальные переходы и отступы по эталону `SettingsPage`, упругая анимация нажатий (`GlassButton` + `TapAnimation`), векторные стрелки `BackArrowButton`, онлайн-таблица рекордов LootLocker, автообновление APK из GitHub Releases и стеклянный счётчик очков в правом верхнем углу боевого HUD (вне обучения).

---

## Что уже сделано

| Блок | Статус | Что внутри |
|---|---|---|
| Архитектура, DI и навигация | ✅ готово | `Microsoft.Extensions.DependencyInjection` в `App.xaml.cs`, `AppShell` (`Routing.RegisterRoute`, `IQueryAttributable`, модальный `SettingsPage`), `INavigationService` |
| Модульное боевое ядро и враги | ✅ готово | `BattleWorld`, `ArcadeWaveDirector`, `TutorialDirector`, полиморфные `EnemyBase` (`AsteroidEnemy`, `ScoutEnemy`, `DiverEnemy`, `TutorialBossEnemy`) |
| Рендеринг 60 FPS | ✅ готово | Общий `SpriteCache`, слои `GameRenderer` (`PlayerShipRenderer`, `EnemyRendererRegistry`, `BattleEffectsRenderer`, `GameHudRenderer`), модульные сцены `IntroSceneRenderer` |
| Управление и черновик `GameDraft` | ✅ готово | Выбор в Настройках «Пальцем по экрану / Кнопки (`◀ ▶ Огонь`)» + клавиатура; автосохранение/восстановление `GameDraft` в `OnDisappearing` и `App.OnSleep()` + кнопка «Начать заново» в паузе |
| Экраны, темы и локализация RU/EN | ✅ готово | `MenuPage`, `IntroPage`, `GamePage`, `ResultsPage`, `ScoresPage` (сводка + `Волна N`), `SettingsPage`, `AboutPage`, `DebugMenuPage` + `DebugTutorialPage` (17 чекпоинтов), `AppThemeBinding` + `CultureInfo` |
| Модульные тесты (`SpaceInvaders.Tests`) | ✅ готово | 52 MSTest-теста (`net8.0`): `BalanceService`, `Player`, `BattleWorld`, `TutorialDirector`, `ArcadeWaveDirector`, `DialogController`, `KeyboardService`, `LocalizationResourceManager`, `GameDraftSerializer`, `OnScreenControlsLayout`, `ScoresViewModel`, `ResultsViewModel`, `SettingsViewModel`, `AboutViewModel`, `DebugMenuViewModel`, `DebugTutorialViewModel`, `GameViewModel`, `MenuViewModel`, `DatabaseService`, `UpdateServiceTests`, `OnlineLeaderboardTests` |
| Звук | ⬜ перенесено в `v0.8` | По согласованию с пользователем на этапе `v0.65` игра остаётся без звука; озвучка и эмбиент запланированы на `v0.8` |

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
