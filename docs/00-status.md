# Статус проекта

**Дата среза:** 2026-12-01  
**Текущая версия:** **v0.604** (`version.json`: `chat=6, build=4`)  
**Текущий этап:** Завершена веха **`v0.65` — Закрытие всех обязательных требований ТЗ**: навигация переведена на `AppShell` со скрытыми системными панелями, на `MenuPage` добавлены стеклянные кнопки «Таблица рекордов», «Настройки» и «О программе», `ResultsPage` / `ScoresPage` / `AboutPage` полностью локализованы и переведены на `AppThemeBinding` с форматированием через `CultureInfo`, подключено автосохранение/автовосстановление черновика `GameDraft` (`SchemaVersion` + `PayloadJson`) для обучения и аркады, добавлен выбор схемы управления (пальцем или экранные кнопки `◀ ▶ ОГОНЬ`), а ориентация жёстко зафиксирована в портретном режиме.

---

## Что уже сделано

| Блок | Статус | Что внутри |
|---|---|---|
| Архитектура, DI и навигация | ✅ готово | `Microsoft.Extensions.DependencyInjection` в `App.xaml.cs`, `AppShell` (`Routing.RegisterRoute`, `IQueryAttributable`, модальный `SettingsPage`), `INavigationService` |
| Модульное боевое ядро и враги | ✅ готово | `BattleWorld`, `ArcadeWaveDirector`, `TutorialDirector`, полиморфные `EnemyBase` (`AsteroidEnemy`, `ScoutEnemy`, `DiverEnemy`, `TutorialBossEnemy`) |
| Рендеринг 60 FPS | ✅ готово | Общий `SpriteCache`, слои `GameRenderer` (`PlayerShipRenderer`, `EnemyRendererRegistry`, `BattleEffectsRenderer`, `GameHudRenderer`), модульные сцены `IntroSceneRenderer` |
| Управление и черновик `GameDraft` | ✅ готово | Выбор в Настройках «Пальцем по экрану / Экранные кнопки (`◀ ▶ ОГОНЬ`)» + клавиатура; автосохранение/восстановление `GameDraft` в `OnDisappearing` и `App.OnSleep()` + кнопка «Начать заново» в паузе |
| Экраны, темы и локализация RU/EN | ✅ готово | `MenuPage`, `IntroPage`, `GamePage`, `ResultsPage`, `ScoresPage` (без демо-заглушек), `SettingsPage`, `AboutPage`, `DebugMenuPage` (17 чекпоинтов), `AppThemeBinding` + `CultureInfo` |
| Модульные тесты (`SpaceInvaders.Tests`) | ✅ готово | 20 MSTest-тестов (`net8.0`): `BalanceService`, `Player`, `BattleWorld`, `TutorialDirector`, `ArcadeWaveDirector`, `DialogController`, `KeyboardService`, `LocalizationResourceManager`, `GameDraftSerializer`, `OnScreenControlsLayout`, `ScoresViewModel`, `ResultsViewModel` |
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
