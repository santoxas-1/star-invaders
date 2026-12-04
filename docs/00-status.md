# Статус проекта

<!-- AUTO-DOCS:START status-meta -->
**Текущая версия:** **v0.6034** (`version.json`: `chat=6, build=34`, `versionCode=60034`)  
**Схема `GameDraft`:** `v8` (миграция с `v1`) · **Модульные тесты (`SpaceInvaders.Tests`):** **129** (19 файлов)
<!-- AUTO-DOCS:END -->
**Текущий этап:** Завершена веха **`v0.65`**, цикл полировки **`v0.6x`** и ранний рабочий каркас **Галактической карты секторов** (`v0.6031`): бесконечный режим переведён на экспедиции по 20-слойной прокручиваемой карте с 4 цветовыми зонами, 5 типами секторов (Патруль, Пояс астероидов, Элитный, Станция передышки, 2-фазный Сектор-Босс с выбором эвакуации `+25%` или Нового круга `21+`), 3 условиями среды, 5 накапливаемыми усилениями и схемой автосейва `GameDraft v8`. В Меню разработчика добавлены вкладки «Корабль» и «Читы» с живым применением, свободным телепортом по карте и DEV-защитой рекордов. Исправлено исчезновение текстуры корабля после любой правки в редакторе: спрайт теперь берётся по полному имени ресурса из профиля корабля, добавлен регрессионный тест. В `v0.6033` у игры появилась зацикленная музыка главного меню (петля `38.9 с`, тишина в бою, пауза в фоне) и ручная громкость музыки `0–100` во вкладке «Профиль» Меню разработчика, а в `v0.6034` петля стала по-настоящему бесшовной (плеер `AudioTrack` читает PCM по кольцу) и громкость музыки настраивается ползунком прямо в «Настройках».

---

## Что уже сделано

| Блок | Статус | Что внутри |
|---|---|---|
| Архитектура, DI и навигация | ✅ готово | `Microsoft.Extensions.DependencyInjection` в `App.xaml.cs`, `AppShell` (`Routing.RegisterRoute`, `IQueryAttributable`, единая модальная навигация для всех 7 вторичных экранов), `INavigationService`, декомпозиция `TutorialDirector` и `GameViewModel` |
| Модульное боевое ядро и враги | ✅ готово | `BattleWorld` + `DeterministicRng`, `SectorMapGenerator` + `SectorExpeditionDirector` (20-слойная карта с 5 типами секторов, 4 зонами, 3 условиями среды, 5 усилениями и Новым кругом `21+`), `ArcadeWaveDirector` (5 формаций + 2 эшелона + волны секторов и Пояс астероидов), `EnemyAiCoordinator` (плавный строй Разведчиков и Камикадзе), `GameFeelController`, `TutorialDirector` |
| Рендеринг 60 FPS | ✅ готово | Общий `SpriteCache`, слои `GameRenderer : IDisposable` (`PlayerShipRenderer`, `EnemyRendererRegistry`, `BattleEffectsRenderer`, `GameHudRenderer` с капсулой сектора, `SectorMapRenderer`, `RenderPalette : IDisposable`, `SpaceBackgroundRenderer : IDisposable` со сменой оттенка зон), `IntroSceneRenderer` |
| Управление и черновик `GameDraft` | ✅ готово | Потокобезопасный `DatabaseService` (`SemaphoreSlim`), выбор «Пальцем по экрану / Кнопки (`◀ ▶ Огонь`)» + клавиатура + скролл/тап карты `SectorMapController`; `GameDraft` (`Id=1/2`) с мягкой миграцией `v1..v7 → v8` и автоочисткой битых схем + кнопка «Начать заново» в паузе |
| Экраны, темы и локализация RU/EN | ✅ готово | `MenuPage`, `IntroPage`, `GamePage`, `ResultsPage`, `ScoresPage` (LootLocker), `SettingsPage`, `AboutPage`, `DebugMenuPage` (6 вкладок: «Корабль», «Читы», «Обучение», «Волны», «Обновления», «Профиль»; тестер волн/формаций/seed, редактор корабля и читы), `DebugTutorialPage` (17 чекпоинтов), `UpdatePromptPage`, `AppThemeBinding` + `CultureInfo` |
<!-- AUTO-DOCS:START status-tests -->
| Модульные тесты (`SpaceInvaders.Tests`) | ✅ готово | 129 MSTest-тестов (`net8.0`, 19 файлов): `ArcadeWaveAndAiTests` (28), `BalanceServiceTests` (2), `BattleWorldTests` (4), `DatabaseServiceTests` (2), `DeterministicRngTests` (2), `DevShipAndCheatsTests` (11), `DirectorsAndControllersTests` (4), `GameDraftSerializerTests` (8), `GameFeelControllerTests` (4), `HudScoreCounterTests` (4), `LocalizationResourceManagerTests` (1), `MenuAndDraftSeparationTests` (6), `MusicSettingsTests` (1), `OnlineLeaderboardTests` (9), `PlayerTests` (3), `SectorMapAndExpeditionTests` (6), `TzClosureTests` (9), `UiRedesignTests` (12), `UpdateServiceTests` (13) |
<!-- AUTO-DOCS:END -->
| Звук и виброотклик | 🟨 частично (`v0.6033`) | Музыка главного меню уже играет: пользовательский трек сведён в бесшовную петлю `38.9 с` и лежит в `Resources/raw/menu_loop.pcm` и играет через `AudioTrack` без разрыва на стыке, воспроизводится только в меню и его подэкранах (в бою, на интро и на результатах тишина), уходит в паузу при сворачивании приложения; громкость музыки `0–100` настраивается ползунком в «Настройках» (правая половина шкалы уже даёт `100 %`) и полем на вкладке «Профиль» в Меню разработчика, значение хранится в `Preferences`. Звуки выстрелов/взрывов, эмбиент и виброотклик 15–30 мс остаются в `v0.8` |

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
