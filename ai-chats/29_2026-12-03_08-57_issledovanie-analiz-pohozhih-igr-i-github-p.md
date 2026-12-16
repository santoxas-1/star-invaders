# 29. 🔍 Исследование｜Анализ похожих игр и GitHub-п

- **ID сессии:** `session-e971a173-8808-4244-b495-ed2c34d22511`
- **Начало:** 2026-12-03 08:57 (+05:00)
- **Последняя активность:** 2026-12-03 09:49 (+05:00)
- **Модель:** gemini-4-hydrogen

<!-- AI_SUMMARY_START -->
> **Краткая выжимка:** Ставилась задача изучить похожие игры и open-source проекты на GitHub и сохранить разборы в папке документации. Ассистент с экспертом по синтезу исследований изучил релевантные репозитории (SpaceShooter, Xamarin-Space-Invaders, spacescape, thetawave, BulletMLLib, stsmapgen и др.), создал документы 01–06 в docs/research/ и сводную матрицу, после чего провёл 4 раунда /grill-me из 16 вопросов и зафиксировал утверждённые инженерные решения в docs/research/README.md и спецификациях v0.7–v1.0.
>
> - **Тема:** Исследование аналогов на GitHub и согласование решений v0.7–v1.0
> - **Теги:** `исследование`, `архитектура`, `производительность`, `баланс`, `v0.7-v1.0`
> - **Итог:** Исследование
> - **Запросы и решения:** Запросы: исследовать похожие игры/GitHub-проекты и записать в папку; провести углублённое исследование; разобрать каждый пункт в интерактивных вопросах /grill-me и зафиксировать итоги в документах. Решения: приняты канон 5 веток Ангара по v0.7-hangar-swift.md, отказ от live-blur в пользу SKImage-атласов и Snapshot, struct[]-пулы, Fixed Timestep 1/60 с, Z-order вражеских пуль поверх врагов, круговой hurtbox r=6.5 px, Swept CCD с t_hit и HitId0..2, JSON-схема BulletEmitterStep и lock-on Снайпера, SoundPool + MediaPlayer, стабилизация 16 модулей + SpatialGrid 8x18, pity-счётчик + 3 RNG, карта Slay the Spire с 6 констрейнтами, BossRoot + BossSegment[], WaveBudget, мягкий Graze + GC.Collect(0), профайлер p95 и BalanceSimulationTests. Поправки: конструктор врагов не хардкодить под 5 вариантов; отклонены настройки высокого контраста пуль и чувствительности сенсора (Q15); адаптивная генетика invaderz оставлена как P2-идея (Q16).
> - **Проблемы и исправления:** Выявлен P0-рассинхрон между balance/economy-and-upgrades.md и AGENTS/specs/v0.7-hangar-swift.md, а также узкие места производительности (SKMaskFilter.CreateBlur, списки в BattleWorld, DateTime.UtcNow в FrameLoop). Сайт riskofrain2.wiki.gg оказался закрыт Cloudflare-челленджем и был исключён без обхода с опорой на альтернативные источники.
<!-- AI_SUMMARY_END -->

---

## 👤 Пользователь (2026-12-03 08:58 (+05:00))

ты иследователь 
посмотри дргуие игры/гитхаб проекты и тп похожее на нашу игру 
выпиши куда нибудь в папку что и как реализовано 
использую лююбые новыки и тп

<details>
<summary>🛠 Действия и проверки (65 опер., чтений/поисков: 29)</summary>

- 🔍 **Чтение / поиск (29):** `поиск:**/*`, `AGENTS.md`, `README.md`, `STAGES.md`, `SKILL.md`, `00-status.md`, `поиск:docs/**/*`, `поиск:AGENTS/**/*`, `поиск:SpaceInvaders/**/*.cs`, `architecture.md`, `v0.7-hangar-swift.md`, `v0.8-arsenal-bestiary-audio.md`, `v0.9-sector-map-modules.md`, `future-design.md`, `v1.0-narrative-achievements-codex.md` и ещё 11
- 🌐 **Веб-поиск/загрузка:** github xamarin forms skiasharp space invaders game, github C# shmup bullet hell engine architecture 
- 🌐 **Веб-поиск/загрузка:** github xamarin forms skiasharp space invaders game
- 🌐 **Веб-поиск/загрузка:** github procedural spaceship pixel art generator sprite
- 🌐 **Веб-поиск/загрузка:** github slay the spire FTL map generator algorithm C# python
- 🌐 **Веб-поиск/загрузка:** github roguelite space shooter C# open source Nova Drift Tyrian
- 🌐 **Веб-поиск/загрузка:** https://github.com/taublast/SpaceShooter
- 🌐 **Веб-поиск/загрузка:** https://github.com/nichojo89/Xamarin-Space-Invaders
- 🌐 **Веб-поиск/загрузка:** https://github.com/ufrshubham/spacescape
- 🌐 **Веб-поиск/загрузка:** https://github.com/yurkth/stsmapgen
- 🌐 **Веб-поиск/загрузка:** https://github.com/silverua/slay-the-spire-map-in-unity
- 🌐 **Веб-поиск/загрузка:** https://github.com/nichojo89/Xamarin-Space-Invaders/tree/main/SpaceInvadersSkia
- 🌐 **Веб-поиск/загрузка:** https://github.com/taublast/SpaceShooter/tree/main/src
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/silverua/slay-the-spire-map-in-unity/master/Assets/Scripts/MapGene
- 🌐 **Веб-поиск/загрузка:** https://github.com/yuigoto/infiniship
- 🌐 **Веб-поиск/загрузка:** https://github.com/ufrshubham/spacescape/tree/main/lib
- 🌐 **Веб-поиск/загрузка:** https://api.github.com/repos/nichojo89/Xamarin-Space-Invaders/git/trees/main?recursive=1
- 🌐 **Веб-поиск/загрузка:** https://api.github.com/repos/taublast/SpaceShooter/git/trees/main?recursive=1
- 🌐 **Веб-поиск/загрузка:** https://api.github.com/repos/ufrshubham/spacescape/git/trees/main?recursive=1
- 🌐 **Веб-поиск/загрузка:** https://api.github.com/repos/victorqribeiro/invaderz/git/trees/master?recursive=1
- 🌐 **Веб-поиск/загрузка:** https://api.github.com/repos/thetawavegame/thetawave-legacy/git/trees/main?recursive=1
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/nichojo89/Xamarin-Space-Invaders/main/SpaceInvadersSkia/Game.cs
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/victorqribeiro/invaderz/master/js/Genetics.js
- 🌐 **Веб-поиск/загрузка:** https://github.com/thetawavegame/thetawave-legacy
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/yuigoto/infiniship/master/HTML5/InfiniShip.js
- 🌐 **Веб-поиск/загрузка:** https://api.github.com/repos/thetawavegame/thetawave-legacy/git/trees/master?recursive=1
- 💻 **Команда (OK):** `python -c " import json, re for p in [r'C:\Users\20051\.gemini\antigravity-cli\brain\2a506ab5-0e75-46e3-bd37-8fc63e84780f\.system_generated\steps\59\output.txt'...`
- 🌐 **Веб-поиск/загрузка:** https://github.com/thetawavegame/thetawave
- 🌐 **Веб-поиск/загрузка:** https://github.com/viewizard/astromenace
- 🌐 **Веб-поиск/загрузка:** https://github.com/opentyrian/opentyrian
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/yurkth/stsmapgen/master/sketch.js
- 💻 **Команда (OK):** `@' import re for label, p in [     ("taublast/SpaceShooter", r"C:\Users\20051\.gemini\antigravity-cli\brain\2a506ab5-0e75-46e3-bd37-8fc63e84780f\.system_generat...`
- 🌐 **Веб-поиск/загрузка:** https://api.github.com/repos/thetawavegame/thetawave/git/trees/main?recursive=1
- 🌐 **Веб-поиск/загрузка:** https://api.github.com/repos/viewizard/astromenace/git/trees/master?recursive=1
- 🌐 **Веб-поиск/загрузка:** "Dave Bollinger" "Pixel Spaceships" algorithm grid symmetry
- 🌐 **Веб-поиск/загрузка:** "Nova Drift" OR "Sky Force Reloaded" OR "Cobalt Core" ship modules upgrades game design mechanics
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/taublast/SpaceShooter/main/src/Shared/Game/SpaceShooter.cs
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/taublast/SpaceShooter/main/src/Shared/Game/Internals/IReusableSpri
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/ufrshubham/spacescape/main/lib/game/game.dart
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/ufrshubham/spacescape/main/lib/models/spaceship_details.dart
- 🌐 **Веб-поиск/загрузка:** https://www.davebollinger.us/pixelspaceships
- 🌐 **Веб-поиск/загрузка:** https://blog.novadrift.io/path-of-exile-influence/
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/ufrshubham/spacescape/main/lib/game/enemy_manager.dart
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/ufrshubham/spacescape/main/lib/game/power_ups.dart
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/taublast/SpaceShooter/main/src/Shared/Game/SpaceShooter.EnemySprit
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/thetawavegame/thetawave/main/src/weapon/mod.rs
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/thetawavegame/thetawave/main/assets/data/abilities.ron
- 💻 **Команда (OK):** `@' import re for label, p in [     ("thetawave", r"C:\Users\20051\.gemini\antigravity-cli\brain\2a506ab5-0e75-46e3-bd37-8fc63e84780f\.system_generated\steps\83\...`
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/ufrshubham/spacescape/main/lib/game/game.dart
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/ufrshubham/spacescape/main/lib/screens/select_spaceship.dart
- 🌐 **Веб-поиск/загрузка:** github python procedural retro sound effects wav sfxr jsfxr pyfxr
- 🌐 **Веб-поиск/загрузка:** "Sky Force Reloaded" OR "Tyrian 2000" OR "Stereden" ship upgrades weapons boss design
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/thetawavegame/thetawave/main/assets/data/items.ron
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/thetawavegame/thetawave/main/assets/data/formation_pools.ron
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/thetawavegame/thetawave/main/src/camera/screen_shake.rs
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/ufrshubham/spacescape/main/lib/game/player.dart
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/viewizard/astromenace/master/src/object3d/space_ship/earth_space_f
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/thetawavegame/thetawave/main/src/spawnable/mob/mob_segment/mod.rs
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/thetawavegame/thetawave/main/assets/data/mob_segments.ron
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/victorqribeiro/invaderz/master/js/Invader.js
- 🌐 **Веб-поиск/загрузка:** https://raw.githubusercontent.com/taublast/SpaceShooter/main/src/Shared/Game/SpaceShooter.BulletSpri
- 📝 **Создан/перезаписан файл:** `C:\Users\20051\Desktop\РМП\Project\docs\research\README.md`
- 📝 **Создан/перезаписан файл:** `C:\Users\20051\Desktop\РМП\Project\docs\research\01-xamarin-skiasharp-mobile.md`
- 📝 **Создан/перезаписан файл:** `C:\Users\20051\Desktop\РМП\Project\docs\research\02-roguelite-shooters-and-weapons.md`
- 📝 **Создан/перезаписан файл:** `C:\Users\20051\Desktop\РМП\Project\docs\research\03-procgen-map-enemies-and-audio.md`
- 📝 **Создан/перезаписан файл:** `C:\Users\20051\Desktop\РМП\Project\docs\research\02-roguelite-shooters-and-weapons.md`

</details>

## 🤖 Ассистент (2026-12-03 09:06 (+05:00))

Изучил похожие игры и open-source проекты на GitHub по нашему стеку (`Xamarin.Forms` / `.NET MAUI` + `SkiaSharp`) и по механикам будущих вех (`v0.7`–`v1.0`: Ангар, сменное оружие, конструктор врагов, ветвящаяся карта секторов, стакающиеся модули и процедурный звук).

Все разборы с деталями реализации сохранены в папке [`docs/research/`](C:/Users/20051/Desktop/РМП/Project/docs/research/README.md):

1. **[README.md](C:/Users/20051/Desktop/РМП/Project/docs/research/README.md)** — сводная матрица «задача → аналог → что перенять» и оценка текущего `Star Invaders` (`v0.6020`).
2. **[01-xamarin-skiasharp-mobile.md](C:/Users/20051/Desktop/РМП/Project/docs/research/01-xamarin-skiasharp-mobile.md)** — мобильные 2D-аркады на близком стеке:
   - [nichojo89/Xamarin-Space-Invaders](https://github.com/nichojo89/Xamarin-Space-Invaders) (`Xamarin.Forms` + `SKCanvasView`): как устроен цикл и каких антипаттернов (парсинг `SKPath` и LINQ внутри `OnPaintSurface`) наш проект уже избежал.
   - [taublast/SpaceShooter](https://github.com/taublast/SpaceShooter) (`.NET MAUI` + `SkiaSharp` / `DrawnUI`): предсозданные пулы (`IReusableSprite`, `BulletsPool`, `EnemiesPool`), кэши `SkiaCacheType.Image`/`Operations`, кэширование `HitBox` раз за кадр и обновление текстового HUD один раз после шага кадра.
   - [ufrshubham/spacescape](https://github.com/ufrshubham/spacescape) (`Flutter` + `Flame`): паттерн `Command` для отложенных событий боя и экран Ангара (`SelectSpaceship`: состояния `Equipped / Owned / CanBuy` + диалог нехватки валюты).
3. **[02-roguelite-shooters-and-weapons.md](file:///C:/Users/20051/Desktop/РМП/Project/docs/research/02-roguelite-shooters-and-weapons.md)** — арсенал, модули и боссы:
   - **Референсные игры:** *Nova Drift* ([блог разработчика](https://blog.novadrift.io/path-of-exile-influence/) — пассивные и событийные триггеры вместо лишних кнопок HUD), *Sky Force Reloaded* (мобильный лут + магнит + постоянный Ангар), *Tyrian 2000* ([opentyrian/opentyrian](https://github.com/opentyrian/opentyrian)).
   - [viewizard/astromenace](https://github.com/viewizard/astromenace) (`earth_space_fighter.cpp`): таблица координатных точек крепления (`WeaponSlots`, `EnginesLocation`) — удобно перенести в [`PlayerShipRenderer.cs`](C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Rendering/Game/PlayerShipRenderer.cs) для обвеса «Стрижа».
   - [thetawavegame/thetawave](https://github.com/thetawavegame/thetawave) (`Rust` + `Bevy`): расчёт веера `SpreadPattern::Arc`/`Random`, пулы формаций с весами (`formation_pools.ron`), физика выпадения лута (`BrakeHorizontal` + `AttractToPlayer`) и **многосегментные боссы** (`MobSegmentComponent` + `disconnected_behaviors` — готовая схема под Дредноута-Бурильщика в `v0.9`).
4. **[03-procgen-map-enemies-and-audio.md](file:///C:/Users/20051/Desktop/РМП/Project/docs/research/03-procgen-map-enemies-and-audio.md)** — алгоритмы для `v0.8` и `v0.9`:
   - **Карта секторов (`v0.9`):** разбор чистого C#-генератора [silverua/slay-the-spire-map-in-unity](https://github.com/silverua/slay-the-spire-map-in-unity) (`MapGenerator.cs`: слои, пути снизу вверх, `EnsureAllNodesUsed`, устранение пересечений линий `RemoveCrossConnections`) и графового подхода [yurkth/stsmapgen](https://github.com/yurkth/stsmapgen) (Poisson Disk + Delaunay + A*).
   - **Конструктор врагов (`v0.8`):** симметричные спрайты [PixelSpaceships](https://www.davebollinger.us/pixelspaceships) / [yuigoto/infiniship](https://github.com/yuigoto/infiniship), эволюция волн в [victorqribeiro/invaderz](https://github.com/victorqribeiro/invaderz) (`Genetics.js`) и сравнение с нашей композитной сборкой `5×5×5×5`.
   - **Локальные WAV-звуки (`v0.8`):** схема синтеза в стиле `sfxr` для `scripts/generate_sounds.py` (осцилляторы, ADSR против щелчков, frequency slide, бесшовная склейка эмбиентов).

## 👤 Пользователь (2026-12-03 09:09 (+05:00))

@Специалист по синтезу исследований  выполни еще более глубокие иследование

<details>
<summary>🛠 Действия и проверки (4 опер., чтений/поисков: 3)</summary>

- 🔍 **Чтение / поиск (3):** `поиск:*`
- 🧠 **Призыв эксперта(ов):** Специалист по синтезу исследований
- 🧠 **Призыв эксперта(ов):** Специалист по синтезу исследований
- 🧠 **Призыв эксперта(ов):** Research Synthesist
- 🧠 **Призыв эксперта(ов):** Research Synthesist, Research Synthesist, Research Synthesist, Research Synthesist

</details>

## 🤖 Ассистент (2026-12-03 09:19 (+05:00))

Специалист по синтезу исследований (`agent-1`) уже завершил и записал первую часть углублённого разбора — [04-bullet-hell-collisions-and-bosses.md](docs/research/04-bullet-hell-collisions-and-bosses.md). Передал ему команду оформить оставшиеся два глубоких документа (`05-roguelite-math-economy-and-procgen.md`, `06-skiasharp-performance-and-mobile-ux.md`) и обновить сводный [README.md](docs/research/README.md) с матрицей приоритизации по вехам `v0.7–v1.0`. Ожидаю завершения.

<details>
<summary>🛠 Действия и проверки (0 опер., чтений/поисков: 1)</summary>

- 🔍 **Чтение / поиск (1):** `поиск:*`

</details>

## 🤖 Ассистент (2026-12-03 09:26 (+05:00))

Специалист по синтезу исследований провёл углублённый разбор по 6 направлениям с аудитом текущей кодовой базы (`v0.6020`) и проверенных первоисточников (GitHub-репозитории, бенчмарки, GDC/постмортемы, документация SkiaSharp/Android). Все материалы сохранены в `docs/research/`:

### Новые и обновлённые документы

1. **[04-bullet-hell-collisions-and-bosses.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/research/04-bullet-hell-collisions-and-bosses.md>)** — *Bullet-hell движки, коллизии, многосегментные боссы и бестаймерный пейсинг*
   - **Data-driven паттерны пуль:** разбор спецификации `BulletML`, C#-реализации `dmanning23/BulletMLLib` (`aim`/`absolute`/`relative`/`sequence` + `$rank`), батчевых движков `godot-blast-bullets-2d` и `BulletUpHell` → предложена компактная JSON-схема `BulletEmitterStep` без XML и бестаймерный `$rank(D, LoopIndex)`.
   - **Коллизии и геометрия:** бенчмарки Sven Hendriks (Brute-Force vs Spatial Hash и Swept CCD ~40–55 ns/тест с сортировкой по `t_hit` против туннелирования — критично для Рельсотрона и Щитовика в `v0.8`), плоская zero-allocation сетка `8×18` под арену `360 px`, асимметричный круговой hurtbox игрока (`r = 6.5 px`) и опциональный `Graze`.
   - **Боссы и пейсинг:** двухуровневый HFSM с lock-on телеграфом (`>= 0.35 с`) и `Bullet Clear` при смене фаз; схема `BossRoot + BossSegment[]` (`AnchorOffset`, локальное HP, `DisableWeapons`, защита от двойного `Pierce`) для Дредноута (`v0.9`); бестаймерный режиссёр волн `WaveBudget(D, W, L)` с квотами ролей и пилообразной кривой напряжения.

2. **[05-roguelite-math-economy-and-procgen.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/research/05-roguelite-math-economy-and-procgen.md>)** — *Математика roguelite-билдов, экономика Ангара, граф карты, силуэты `5×5×5×5` и Android `SoundPool`*
   - **Найден `P0`-рассинхрон до старта `v0.7`:** [economy-and-upgrades.md](<file:///C:/Users/20051/Desktop/РМП/Project/balance/economy-and-upgrades.md>) («Огневая мощь», объединённый «Корпус и щит», 5 цен на 4 перехода `1→5`) расходится с [v0.7-hangar-swift.md](<file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/v0.7-hangar-swift.md>) (раздельные «Броня» и «Щит», без «Огневой мощи»).
   - **Аудит 16 модулей из [roadmap.md:171–188](<file:///C:/Users/20051/Desktop/РМП/Project/docs/roadmap.md#L171-L188>):** выявлены 6 модулей с риском сломать баланс или FPS в `Loop 1+` (Затвор, Форсаж, Цепная дуга, Сапёрная боеголовка, ЭМИ-предохранитель, Раздвоитель). Предложены гиперболическое убывание ($1 - \frac{1}{1+kn}$), `ProcCoefficient` по 5 пушкам (`0.35` Дробовик .. `1.0` Бластер/Рельсотрон), внутренние кулдауны (`ICD`), капы сущностей, pity-счётчик на Легендарные (*Slay the Spire*) и 3 изолированных потока `DeterministicRng` (`MapRng` / `RewardRng` / `CombatRng`).
   - **Процедурная генерация и аудио:** 6 обязательных констрейнтов генератора карты (`v0.9`, 4 колонки под портрет `360 px`), фиксация опорного силуэта в конструкторе `5×5×5×5` (`v0.8`) с ЧБ-тестом, а для Android `IAudioService` — `SoundPool` (`maxStreams = 8–10`) + `MediaPlayer` для эмбиента, 4 уровня `priority` (voice stealing), per-sound cooldown `45–85 мс`, `rate` pitch jitter `±6%`, программный ducking и `AutoPause`/`AutoResume`.

3. **[06-skiasharp-performance-and-mobile-ux.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/research/06-skiasharp-performance-and-mobile-ux.md>)** — *Аудит производительности `v0.6020`, SkiaSharp/Mono GC, Fixed Timestep и Mobile UX*
   - **Горячие точки в текущем коде (`P0`):**
     - Живой `SKMaskFilter.CreateBlur` в [RenderPalette.cs:57](<file:///C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Rendering/Game/RenderPalette.cs#L57>) и [BattleEffectsRenderer.cs:29–86](<file:///C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Rendering/Game/BattleEffectsRenderer.cs#L29-L86>) на каждую пулю и взрыв → заменить на предзапечённый атлас `SKImage` + `SKCanvas.DrawAtlas`.
     - Слои «Стрижа» (`v0.7`) и враги `5×5×5×5` (`v0.8`, LRU-кэш 32–48 ключей) запекать через offscreen `SKSurface.Snapshot()` (`SKImage`), **не** `SKPicture` (по бенчмаркам `vchelaru/SkiaGameRendering` `SKPicture` не ускоряет растеризацию).
     - В [BattleWorld.cs:17–346](<file:///C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Services/BattleWorld.cs#L17-L346>) заменить `List<Bullet>`/`List<Explosion>` с `new` и `RemoveAt` на плотные zero-allocation `struct[]`-пулы (`BulletPool[256]`, `ExplosionPool[64]`, `LootDropData[96]`) с $O(1)$ swap-back удалением (снижает паузы 4 MB Nursery Mono SGen GC).
     - В [FrameLoop.cs:41–55](<file:///C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Services/FrameLoop.cs#L41-L55>) перейти с `DateTime.UtcNow` на монотонный `Stopwatch` + Fixed Timestep (`1/60 с`, кламп `0.05 с`).
   - **Mobile UX и читаемость:** в [GameRenderer.cs:98–103](<file:///C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Rendering/GameRenderer.cs#L98-L103>) разделить отрисовку пуль, чтобы **вражеские пули рисовались поверх врагов и взрывов** (схема «ореол → тёмная обводка → тело → белое ядро >55%»). Относительный drag в [PlayerFlightController.cs:106–122](<file:///C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Services/PlayerFlightController.cs#L106-L122>) уже соответствует эталону; `HitStop` стоит убрать с рядовых врагов и оставить только для элит, сегментов босса и пробоя щита.

4. **[README.md](<file:///C:/Users/20051/Desktop/РМП/Project/docs/research/README.md>)** — *Обновлённый индекс (`01`–`06`), сводная карта находок и матрица приоритизации (`P0`/`P1`/`P2`) по вехам `v0.7`, `v0.8`, `v0.9`, `v1.0` с привязкой к файлам `SpaceInvaders/`.*

### Ограничения и открытые пункты
- Источник `riskofrain2.wiki.gg` защищён Cloudflare-челленджем и был исключён без обхода (механики подтверждены по открытым разборам `teemo.dev` и первичной документации).
- Абсолютные миллисекунды рендера SkiaSharp/Mono на ARM64 (`pixel_5_-_api_28` / физическое устройство) и финальные константы 16 модулей потребуется подтвердить локальным профилированием и авто-симуляцией DPS в `SpaceInvaders.Tests` в ходе `v0.8`–`v1.0`.

## 👤 Пользователь (2026-12-03 09:34 (+05:00))

давай пройдемся по каждому моменту и решим полезно нам это или нет 
/grill-me

<details>
<summary>🛠 Действия и проверки (0 опер., чтений/поисков: 16)</summary>

- 🔍 **Чтение / поиск (16):** `README.md`, `AGENTS.md`, `economy-and-upgrades.md`, `v0.7-hangar-swift.md`, `поиск:*`, `00-status.md`, `RenderPalette.cs`, `GameRenderer.cs`, `FrameLoop.cs`, `BattleWorld.cs`

</details>

## 🤖 Ассистент (2026-12-03 09:36 (+05:00))

Разберём все находки из [`docs/research/`](C:/Users/20051/Desktop/РМП/Project/docs/research/README.md) по **дереву решений** в несколько коротких раундов: от фундамента (`v0.7` и база 60 FPS) к боевым механикам `v0.8`, глубокому roguelite `v0.9` и полировке `v1.0`.

На первом шаге (**Раунд 1 — Фундамент производительности, читаемость боя и веха `v0.7`**) я сверил рекомендации исследования с текущим кодом и спекой:

- В [`balance/economy-and-upgrades.md`](file:///C:/Users/20051/Desktop/РМП/Project/balance/economy-and-upgrades.md#L16-L24) сейчас 5 веток включают «Огневую мощь» и объединённый «Прочность корпуса и щит», а также указаны **5 цен** (`100 / 200 / 400 / 800 / 1600`) для 4 шагов прокачки `1 → 5`. В [`v0.7-hangar-swift.md`](C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/v0.7-hangar-swift.md#L28-L33) ветки уже другие: **раздельные** «Броня корпуса» и «Энергощит», без «Огневой мощи» (урон уходит в сменные пушки `v0.8`). Пока это не сведено, нельзя безопасно писать `HangarService` и `HangarPage`.
- В [`RenderPalette.cs`](file:///C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Rendering/Game/RenderPalette.cs#L57-L62) используется живой `SKMaskFilter.CreateBlur(..., 3.0f)`, в [`BattleWorld.cs`](C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Services/BattleWorld.cs#L16-L18) пули и взрывы живут в `List<Bullet>` / `List<Explosion>`, а в [`FrameLoop.cs`](C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Services/FrameLoop.cs#L39-L55) тик идёт по `DateTime.UtcNow` с переменным `dt`. На CPU-канве `SKCanvasView` на Android это прямые кандидаты на просадки FPS и паузы Mono SGen GC при росте плотности снарядов в `v0.8–v0.9`.
- В [`GameRenderer.cs`](file:///C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Rendering/GameRenderer.cs#L98-L103) `_effectsRenderer.DrawBullets` вызывается **до** `_enemyRegistry.DrawAll` и `_effectsRenderer.DrawExplosions`, поэтому вражеские пули могут прятаться за спрайтами врагов и взрывами.

---

❓ **Q1** - **Синхронизация веток и цен Ангара (`v0.7`)**: Берём ли за единственный источник правды 5 веток из [`v0.7-hangar-swift.md`](C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/v0.7-hangar-swift.md#L28-L33) (Броня корпуса, Энергощит, Маневровые сопла, Скорострельность, Магнит ресурсов — без отдельной «Огневой мощи») и приводим ли таблицу цен в [`economy-and-upgrades.md`](C:/Users/20051/Desktop/РМП/Project/balance/economy-and-upgrades.md#L18-L24) ровно к 4 реальным переходам (`1→2`, `2→3`, `3→4`, `4→5`)?

➡️ Да — канонизировать 5 веток по `v0.7-hangar-swift.md` и зафиксировать 4 цены переходов (убрав лишнюю 5-ю цену) до начала разработки `v0.7`.

---

❓ **Q2** - **Пакет оптимизации 60 FPS (`v0.7–v0.8`)**: Внедряем ли полный набор оптимизаций из аудита кода и бенчмарков `SkiaGameRendering`?
- Замена живого `SKMaskFilter.CreateBlur` на предзапечённый атлас `SKImage` (`DrawAtlas` / `DrawImage`).
- Offscreen-запекание слоёв «Стрижа» (`v0.7`) и конструктора врагов (`v0.8`) в `SKImage` через `SKSurface.Snapshot()` вместо `SKPicture` и вместо перерисовки слоёв каждый кадр.
- Перевод `Bullets`, `Explosions` и будущих `LootDrops` на плотные `struct[]`-пулы со swap-back удалением за $O(1)$ (0 аллокаций в бою).
- Перевод [`FrameLoop.cs`](file:///C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Services/FrameLoop.cs#L31-L60) на монотонный `Stopwatch` и Fixed Timestep `1/60 с` (с клампом `<= 0.05 с`).

➡️ Да — внедрить поэтапно: в `v0.7` запекание «Стрижа» и `LootDropData[96]`, в `v0.8` атлас пуль/взрывов, `BulletPool`/`ExplosionPool` и Fixed Timestep.

---

❓ **Q3** - **Читаемость боя и калибровка Game Feel (`v0.7–v0.8`)**: Принимаем ли полный пакет правок читаемости и честности боя?
- Разделить отрисовку пуль в [`GameRenderer.cs`](C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Rendering/GameRenderer.cs#L98-L103): пули игрока под врагами, вражеские пули **поверх врагов и взрывов**, с белым ядром и тёмной обводкой.
- Сузить hurtbox игрока до честного круга (`r = 6.5 px`, меньше визуального корпуса, как в bullet-hell).
- Снять `HitStop` с рядовых врагов (оставить только для элит, сегментов босса и пробоя щита), а для 5 пушек `v0.8` сделать разную отдачу `PlayerRecoilY`.

➡️ Да — Z-order пуль поправить уже в `v0.7`, а круговой hurtbox `r = 6.5 px`, перенос `HitStop` и отдачу по пушкам включить в `v0.8`.

---

❓ **Q4** - **Физика лута, hardpoints «Стрижа» и состояния карточек `HangarPage` (`v0.7`)**: Добавляем ли в `v0.7` эти три UX/архитектурных улучшения?
- Физика падающих кредитов/лома по схеме `BrakeHorizontal → Fall → AttractToPlayer` (короткий разлёт с торможением, плавное падение и ускорение к игроку при срабатывании Магнита).
- Явная таблица координат крепления (`Nose`, `LeftWing`, `RightWing`, `Engines`, `ShieldRing`) в [`PlayerShipRenderer.cs`](file:///C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Rendering/Game/PlayerShipRenderer.cs) вместо «магических чисел», с заделом под 5 пушек `v0.8`.
- 4 чётких состояния карточек Ангара (`Equipped / Owned / CanBuy / NotEnough` с показом точной нехватки кредитов) + обновление текстового HUD только при изменении значений (dirty-флаг).

➡️ Да — взять все три пункта в `v0.7`.

---

Ответь на эти 4 вопроса ниже (можно прямо в интерактивной карточке), и по твоим решениям перейдём к **Раунду 2** (`v0.8`: звук `SoundPool`, Swept CCD, JSON-паттерны пуль и силуэты врагов `5×5×5×5`).

## 👤 Пользователь (2026-12-03 09:37 (+05:00))

задавай вопросы интерактивно

## 🤖 Ассистент (2026-12-03 09:38 (+05:00))

Открываю интерактивную форму для **Раунда 1** (экономика `v0.7`, фундамент 60 FPS, читаемость боя и лут/Ангар):

### ❓ Интерактивный опрос

- **Q1 · Экономика v0.7:** Канонизируем ли 5 веток Ангара по AGENTS/specs/v0.7-hangar-swift.md и выравниваем цены под 4 шага (1→5)?
  - *Варианты:* Да, берём v0.7-hangar-swift.md (Рекомендуется) | Нет, оставить старую таблицу economy-and-upgrades.md | Другое: оставить все 6 веток
- **Q2 · Оптимизация 60 FPS:** Внедряем ли полный пакет оптимизации 60 FPS (отказ от live-blur, SKImage-запекание, struct[]-пулы, Fixed Timestep)?
  - *Варианты:* Да, берём весь пакет поэтапно в v0.7–v0.8 (Рекомендуется) | Частично: без переделки FrameLoop | Нет, отложить до реальных лагов
- **Q3 · Читаемость и Game Feel:** Принимаем ли правки читаемости боя и калибровку Game Feel (Z-order пуль, круговой hurtbox, перенос HitStop, разная отдача)?
  - *Варианты:* Да, берём всё в v0.7–v0.8 (Рекомендуется) | Только Z-order и контраст пуль | Нет, не нужно
- **Q4 · Лут, hardpoints и UX Ангара:** Включаем ли в v0.7 физику лута (разлёт→падение→магнит), hardpoints «Стрижа» и 4 состояния карточек Ангара?
  - *Варианты:* Да, берём всё в v0.7 (Рекомендуется) | Без физики разлёта лута (только hardpoints и карточки) | Нет, минимальный вариант v0.7

<details>
<summary>🛠 Действия и проверки (0 опер., чтений/поисков: 1)</summary>

- 🔍 **Чтение / поиск (1):** `v0.8-arsenal-bestiary-audio.md`

</details>

## 🤖 Ассистент (2026-12-03 09:41 (+05:00))

Отлично, **Раунд 1 полностью зафиксирован** (`Q1–Q4` приняты целиком):
- канон веток `v0.7` идёт по [`v0.7-hangar-swift.md`](file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/v0.7-hangar-swift.md) (синхронизируем 5 веток и 4 шага цен);
- закладываем фундамент 60 FPS (`SKImage`-запекание/атлас, `struct[]`-пулы со swap-back, Fixed Timestep `1/60 с`);
- переносим вражеские пули поверх врагов/взрывов + круговой hurtbox + пересмотр `HitStop` + разную отдачу;
- берём физику лута `BrakeHorizontal → Fall → AttractToPlayer`, hardpoints «Стрижа» и 4 состояния карточек `HangarPage`.

---

Переходим к **Раунду 2 — Механики `v0.8` (коллизии для 5 пушек, формат паттернов, читаемость `5×5×5×5` и Android-аудио)**.

По сверенным данным из [`v0.8-arsenal-bestiary-audio.md`](C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/v0.8-arsenal-bestiary-audio.md) и разборов [`04`](C:/Users/20051/Desktop/РМП/Project/docs/research/04-bullet-hell-collisions-and-bosses.md), [`05`](file:///C:/Users/20051/Desktop/РМП/Project/docs/research/05-roguelite-math-economy-and-procgen.md) и [`06`](file:///C:/Users/20051/Desktop/РМП/Project/docs/research/06-skiasharp-performance-and-mobile-ux.md) здесь 4 ключевых решения:

1. **Пробитие Рельсотрона и быстрые снаряды Лазера** создают две классические проблемы: туннелирование сквозь тонкий фронтальный щит `ShieldBearerEnemy` и двойной тик урона по одному врагу при `Pierce = 3`. Это решает **Swept CCD с сортировкой по `t_hit`** (~40–55 нс/тест) + `HitId0..2` прямо в `BulletData`.
2. **Атаки 4 новых врагов и будущих 4 боссов (`v0.9`)** можно писать россыпью на C# либо описать через компактный JSON-формат **`BulletEmitterStep`** (`aim`/`absolute`/`relative`/`sequence` + бестаймерный `$rank(D, LoopIndex)`), плюс зафиксировать у Снайпера двухфазный lock-on телеграф (`1.0 с` слежение + `0.5 с` фиксация).
3. **В конструкторе врагов `5×5×5×5` (625 комбинаций)** при полном рандоме легко потерять силуэт роли, а рисовать 5 слоёв поверх каждого врага дорого. Фиксация **1 опорного ролевого слота** оставляет по `125` уникальных сборок на роль с мгновенным узнаванием, а **LRU-кэш `SKImage` (`32–48` сборок)** + **ЧБ-тест в `generate_assets.py`** страхуют и FPS, и контраст.
4. **При Скорострельном лазере, Дробовике и стаях врагов** наивный `MediaPlayer` на SFX даёт задержку, «эффект пулемёта» и обрыв важных сигналов. Нативный **`SoundPool` (`maxStreams=8–10`)** + **`MediaPlayer` для эмбиента** с 4 приоритетами, cooldown-троттлингом (`45–85 мс`), pitch jitter (`±6%` + лесенка на лут) и ducking снимают эти проблемы сразу.

---

❓ **Q5** - **Swept CCD и защита `Pierce` (`v0.8`)**: Внедряем ли непрерывную проверку сегмента движения пули (**Swept CCD** с сортировкой по `t_hit`) и хранение `HitId0..2` в `BulletData` для Рельсотрона (`Pierce=3`), Лазера и фронтального щита Щитовика?

➡️ Да — взять Swept CCD с сортировкой по `t_hit` и `HitId0..2`, чтобы исключить пролёт сквозь щиты и двойной урон одной цели.

---

❓ **Q6** - **JSON-паттерны `BulletEmitterStep` и lock-on Снайпера (`v0.8`)**: Выносим ли паттерны стрельбы в лёгкий JSON-формат **`BulletEmitterStep`** (`aim`/`sequence`/`$rank(D, L)`) без XML, и фиксируем ли у Снайпера двухфазный телеграф (`1.0 с` наведение + `0.5 с` фиксация)?

➡️ Да — ввести `BulletEmitterStep` (единая база и для врагов `v0.8`, и для 4 боссов `v0.9`) + двухфазный lock-on телеграф Снайпера.

---

❓ **Q7** - **Опорные силуэты `5×5×5×5`, LRU-кэш и ЧБ-тест (`v0.8`)**: Фиксируем ли в конструкторе врагов **1 опорный ролевой слот** (`125` уникальных сборок на роль), добавляем ли **LRU-кэш запечённых `SKImage` (`32–48` слотов)** и автоматический **ЧБ-тест контраста** в `scripts/generate_assets.py`?

➡️ Да — все три меры сразу, чтобы 625+ комбинаций не ломали читаемость ролей и рендер 60 FPS.

---

❓ **Q8** - **Продвинутая аудио-архитектура Android (`v0.8`)**: Делаем ли в `AndroidAudioService` связку **`SoundPool` (`maxStreams=8–10`) + `MediaPlayer`** с 4 приоритетами, cooldown-троттлингом `45–85 мс`, pitch jitter `±6%` (и лесенкой на лут), ducking и `AutoPause`/`AutoResume`, а в `generate_sounds.py` — синтез с ADSR против щелчков?

➡️ Да — взять полный аудио-конвейер `SoundPool + MediaPlayer`, чтобы частая стрельба и взрывы звучали чисто без клиппинга и лагов.

---

Отвечай в интерактивной карточке ниже, и дальше разберём **Раунд 3** (глубокий roguelite `v0.9`: 16 модулей, карта секторов, многосегментные боссы и волновой режиссёр).

### ❓ Интерактивный опрос

- **Q5 · Swept CCD и Pierce:** Внедряем ли в v0.8 Swept CCD с сортировкой по t_hit и защиту HitId0..2 от двойного Pierce?
  - *Варианты:* Да, берём Swept CCD + HitId0..2 (Рекомендуется) | Только для быстрых/пробивающих пуль | Нет, оставить обычный AABB
- **Q6 · BulletEmitterStep и Снайпер:** Нужны ли JSON-схема паттернов BulletEmitterStep и двухфазный lock-on телеграф Снайпера?
  - *Варианты:* Да, берём BulletEmitterStep + lock-on (Рекомендуется) | Только lock-on Снайпера, стрельбу в C# | Нет, делать проще без JSON и 2 фаз
- **Q7 · Силуэты 5×5×5×5 и кэш:** Фиксируем ли опорный ролевой слот в конструкторе 5×5×5×5 с LRU-кэшем SKImage и ЧБ-тестом ассетов?
  - *Варианты:* Да, берём все три меры (Рекомендуется) | Без ЧБ-теста в generate_assets.py | Нет, рисовать послойно без ограничений
- **Q8 · Аудио SoundPool на Android:** Берём ли полную аудио-архитектуру на Android (SoundPool + MediaPlayer, приоритеты, троттлинг, pitch jitter, ducking)?
  - *Варианты:* Да, берём полный конвейер SoundPool (Рекомендуется) | Упрощённо: SoundPool без питча и ducking | Нет, сделать максимально простой плеер

<details>
<summary>🛠 Действия и проверки (0 опер., чтений/поисков: 3)</summary>

- 🔍 **Чтение / поиск (3):** `roadmap.md`, `v0.9-sector-map-modules.md`

</details>

## 🤖 Ассистент (2026-12-03 09:43 (+05:00))

Зафиксировал итоги **Раунда 2** (`Q5–Q8`):
- **Q5 (Swept CCD + `HitId0..2`)** — принято целиком.
- **Q6 (`BulletEmitterStep` + lock-on Снайпера)** — принято целиком.
- **Q7 (Силуэты + LRU-кэш + ЧБ-тест)** — принято **с твоей поправкой**: `5×5×5×5` трактуем как масштабируемый базовый ориентир, а в коде конструктора и `generate_assets.py` не захардкоживаем `5` — читаем число вариантов динамически, сохраняя 1 фиксированный ролевой слот, LRU-кэш `SKImage` и ЧБ-тест.
- **Q8 (Android `SoundPool + MediaPlayer`)** — принято целиком.

---

Переходим к **Раунду 3 — Глубокий roguelite `v0.9` (16 модулей, честный рандом наград, карта секторов и боссы/волны)**.

Я сверил предложения из [`04`](C:/Users/20051/Desktop/РМП/Project/docs/research/04-bullet-hell-collisions-and-bosses.md) и [`05`](C:/Users/20051/Desktop/РМП/Project/docs/research/05-roguelite-math-economy-and-procgen.md) с [`docs/roadmap.md`](file:///C:/Users/20051/Desktop/РМП/Project/docs/roadmap.md#L167-L188) и [`v0.9-sector-map-modules.md`](file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/v0.9-sector-map-modules.md):

1. **Аудит 16 модулей в `roadmap.md`** показал 6 модулей с риском поломки баланса или FPS в `Loop 1+`: *Ускоритель затвора* (мультипликативный разгон), *Форсажная присадка* (дёрганый сверхбыстрый корабль), *Цепная дуга* (бесконечные цепочки проков на Дробовике), *Сапёрная боеголовка* (взрывы на всю арену), *ЭМИ-предохранитель* (перманентный стан в паре со Щитовым вампиризмом) и *Раздвоитель ствола* (экспоненциальное размножение пуль). Лечится связкой **`ProcCoefficient` + гиперболы/капы/ICD + отложенная `Command`-очередь** и плоской сеткой **`SpatialGrid 8×18`** (0 аллокаций под радиусные поиски).
2. **В системе наград (`1 из 3` между волнами и реролл за `30` жетонов)** без pity-счётчика, анти-дублей и раздельных RNG-потоков игрок может либо пройти целый забег без единого Легендарного модуля, либо получать на реролле те же модули, а бой будет сдвигать сид наград.
3. **В ветвящейся карте секторов** на узком портретном экране `360 px` без строгих ограничений графа появляются пересекающиеся линии, «мёртвые» узлы, 2 Элиты подряд или отсутствие Передышки перед Боссом. Схема с **6 констрейнтами *Slay the Spire*** (4 колонки, 2 старта, без пересечений, Передышка перед Боссом, без `Elite→Elite` / `Respite→Respite`, разные потомки) полностью страхует от этого.
4. **Дредноут-Бурильщик (Дист. 10) с 3 отстреливаемыми частями** и 4 босса требуют чёткой иерархии хитбоксов (`BossRoot + BossSegment[]` с `AnchorOffset` и `Bullet Clear` при смене фаз), а волны без таймера — бюджетного режиссёра **`WaveBudget(D, W, L)`** с квотами ролей (чтобы не спавнились, например, 4 Ремонтника подряд).

---

❓ **Q9** - **Защита 16 модулей и `SpatialGrid` (`v0.9`)**: Внедряем ли в `RunBuildCalculator` и `BattleWorld` защитные ограничители (`ProcCoefficient` по 5 пушкам, гиперболы/капы/ICD для 6 опасных модулей, отложенную `Command`-очередь событий) и плоскую zero-allocation сетку **`SpatialGrid` (`8×18`)**?

➡️ Да — взять полный пакет стабилизации модулей и `SpatialGrid`, чтобы билды `Loop 1+` не ломали баланс, коллекции и 60 FPS.

---

❓ **Q10** - **Честный рандом наград (`v0.9`)**: Добавляем ли **pity-счётчик** на Легендарные модули, **анти-дубли** в тройке выбора и при реролле, а также **3 раздельных потока `DeterministicRng`** (`MapRng` / `RewardRng` / `CombatRng`)?

➡️ Да — все три меры сразу.

---

❓ **Q11** - **Карта секторов с 6 констрейнтами *Slay the Spire* (`v0.9`)**: Делаем ли полноценный граф карты в `SectorMapGenerator` по 6 правилам (4 колонки под портрет, 2+ старта, без пересечений, Передышка перед Боссом, без `Elite→Elite`/`Respite→Respite`, разнообразие потомков + тест на 1000 сидов)?

➡️ Да — взять генератор графа с 6 констрейнтами и автотестом на 1000 сидов.

---

❓ **Q12** - **Многосегментные боссы и режиссёр волн `WaveBudget` (`v0.9`)**: Берём ли архитектуру **`BossRoot + BossSegment[]`** (с `Bullet Clear` при смене фаз и защитой от двойного `Pierce`) и бестаймерный **`WaveBudget(D, W, L)`** с квотами ролей и очередью без повторов подряд?

➡️ Да — оба компонента в `v0.9`, они закрывают и 3-компонентного Дредноута, и честный пейсинг забега без таймера.

---

Выбирай решения в карточке ниже, и останется финальный **Раунд 4** — по P1/P2-опциям, тестированию баланса и полировке `v1.0`.

### ❓ Интерактивный опрос

- **Q9 · Баланс 16 модулей и Grid:** Внедряем ли ограничители для 16 модулей (ProcCoefficient, гиперболы/капы/ICD, Command-очередь) и SpatialGrid 8×18?
  - *Варианты:* Да, берём стабилизацию + SpatialGrid (Рекомендуется) | Стабилизация формул без SpatialGrid | Нет, оставить формулы roadmap.md как есть
- **Q10 · Pity и 3 потока RNG:** Нужны ли pity-счётчик на Легендарные модули, анти-дубли при реролле и 3 раздельных потока RNG?
  - *Варианты:* Да, берём всё (Рекомендуется) | Без pity-счётчика (только анти-дубли и 3 RNG) | Нет, оставить простой рандом
- **Q11 · Карта секторов StS:** Берём ли генератор карты секторов с 6 констрейнтами Slay the Spire и автотестом на 1000 сидов?
  - *Варианты:* Да, берём граф карты с 6 констрейнтами (Рекомендуется) | Упрощённый граф (только слои и Передышка) | Без графа: просто выбор из 2–3 карточек
- **Q12 · Боссы и WaveBudget:** Берём ли архитектуру BossRoot + BossSegment[] (с Bullet Clear) и бюджетный режиссёр волн WaveBudget(D, W, L)?
  - *Варианты:* Да, берём оба компонента (Рекомендуется) | Только BossSegment[], волны по простым таблицам | Нет, делать проще и точечно

## 🤖 Ассистент (2026-12-03 09:46 (+05:00))

Отлично, **Раунд 3 полностью зафиксирован** (`Q9–Q12` приняты целиком):
- стабилизируем 16 модулей (`ProcCoefficient`, гиперболы/капы/ICD, отложенная `Command`-очередь) + добавляем `SpatialGrid 8×18`;
- вводим pity-счётчик на Легендарные, анти-дубли тройки/реролла и 3 потока `DeterministicRng`;
- делаем `SectorMapGenerator` с 6 констрейнтами *Slay the Spire* и автотестом на 1000 сидов;
- реализуем боссов на архитектуре `BossRoot + BossSegment[]` с `Bullet Clear` и бестаймерного режиссёра волн `WaveBudget(D, W, L)`.

---

Финальный **Раунд 4 — Опциональные механики (`P1`/`P2`), верификация баланса и полировка `v1.0`**.

Осталось решить судьбу 4 последних пунктов из [`docs/research/README.md`](C:/Users/20051/Desktop/РМП/Project/docs/research/README.md#L74-L83):

1. **Мягкий `Graze` и зачистка памяти вне боя (`v0.9`, P2):** Раз мы уже сузили hurtbox игрока до круга `r = 6.5 px` (Q3), можно добавить скрытую микро-награду за рискованные увороты (`24 px` от пули → `2` искры + `-0.15 с` к таймеру восстановления щита) и вызов `GC.Collect(0)` исключительно при выходе на экран карты секторов (чтобы чистить поколение Nursery Mono SGen между боями).
2. **Профайлер кадра и авто-симулятор баланса (`v1.0`, P0/P1):** Чтобы не балансировать 16 модулей, 5 пушек и 20 дистанций «на глаз» и проверить реальные миллисекунды на ARM64, исследование предлагает добавить замер `p95` времени кадра в `DebugSettings`/`GamePage` и авто-симулятор `BalanceSimulationTests.cs` в `SpaceInvaders.Tests` (проверка кривой до `20 050 кр.` и отсутствия `NaN`/`Infinity` в формулах).
3. **Настройки доступности и комфорта (`v1.0`, P1):** Тумблер «Высокий контраст пуль» (ярко-жёлто-белые пули с толстой чёрной обводкой) и выбор чувствительности сенсора (`1.0× / 1.25× / 1.5×`) в `SettingsPage`.
4. **Адаптивные мутации деталей врагов в `LoopIndex >= 1` (`v1.0`, P2, идея `victorqribeiro/invaderz`):** Генетический отбор деталей, которые дольше жили в прошлом круге. В отличие от уже запланированных в [`docs/roadmap.md`](file:///C:/Users/20051/Desktop/РМП/Project/docs/roadmap.md#L118) понятных статовых модификаторов деталей (тяжёлые крылья = `+HP`, сдвоенные стволы = `+снаряд`), «эволюционная» адаптация делает волны менее предсказуемыми, сложнее тестируется и приносит мало пользы за свои `2–3` часа работы.

---

❓ **Q13** - **Мягкий `Graze` и `GC.Collect(0)` на карте секторов (`v0.9`)**: Добавляем ли в `v0.9` мягкий `Graze` (2 искры + `-0.15 с` к задержке щита при пролёте пули в `24 px`) и контролируемый `GC.Collect(0)` на экране карты (строго вне боя)?

➡️ Да — взять оба (трудозатраты ~1 час, хорошо вознаграждает точный уворот с круговым hurtbox и держит GC вне волн).

---

❓ **Q14** - **Профайлер кадра и авто-симулятор баланса (`v1.0`)**: Включаем ли в `v1.0` встроенный `Stopwatch`-профайлер кадра (`p95 < 16.6 мс` для `DebugSettings`/`GamePage`) и авто-симулятор DPS/экономики `BalanceSimulationTests.cs` в `SpaceInvaders.Tests`?

➡️ Да — оба инструмента напрямую закрывают риски производительности на реальном Android и сходимости баланса.

---

❓ **Q15** - **Доступность и чувствительность в `SettingsPage` (`v1.0`)**: Добавляем ли в `SettingsPage` тумблер **«Высокий контраст пуль»** и выбор **чувствительности сенсора** (`1.0× / 1.25× / 1.5×`)?

➡️ Да — полезные и недорогие (`1–2` часа) опции для разных экранов и комфортной игры одной рукой.

---

❓ **Q16** - **Адаптивная генетика врагов в `Loop >= 1` (`v1.0`, `invaderz`)**: Отказываемся ли от адаптивных мутаций деталей (подстройки под выживаемость в прошлом круге), ограничившись уже заложенными в `roadmap.md` детерминированными статовыми модификаторами деталей для Нового круга?

➡️ Да — отказаться от генетических мутаций `invaderz` и оставить понятные детерминированные модификаторы деталей из `roadmap.md` (чтобы не размывать баланс и тесты).

---

Отвечай на финальные 4 вопроса, после чего я сведу все принятые и отклонённые решения в единый список (и при твоём желании зафиксирую его прямо в проектных документах).

### ❓ Интерактивный опрос

- **Q13 · Graze и GC.Collect(0):** Добавляем ли в v0.9 мягкий Graze (-0.15 с к задержке щита) и контролируемый GC.Collect(0) на экране карты?
  - *Варианты:* Да, берём Graze + GC.Collect(0) (Рекомендуется) | Только GC.Collect(0), без Graze | Нет, не нужно ни то ни другое
- **Q14 · Профайлер и симулятор DPS:** Берём ли в v1.0 встроенный профайлер кадра (p95) и авто-симулятор экономики/DPS в SpaceInvaders.Tests?
  - *Варианты:* Да, берём профайлер + симулятор (Рекомендуется) | Только симулятор баланса в тестах | Нет, без профайлера и симулятора
- **Q15 · Контраст пуль и сенсор:** Добавляем ли в SettingsPage (v1.0) «Высокий контраст пуль» и чувствительность сенсора (1.0× / 1.25× / 1.5×)?
  - *Варианты:* Да, берём обе опции в SettingsPage (Рекомендуется) | Только чувствительность сенсора | Нет, не добавлять в SettingsPage
- **Q16 · Генетика invaderz в Loop 1+:** Отказываемся ли от адаптивных мутаций деталей (invaderz) в Loop 1+, ограничившись статовыми модификаторами деталей из roadmap.md?
  - *Варианты:* Да, отказаться от генетики (Рекомендуется) | Нет, оставить как P2-идею для v1.0

## 🤖 Ассистент (2026-12-03 09:46 (+05:00))

Все 4 раунда (16 решений) пройдены, ветки дерева разобраны. Вот итоговая карта того, **что берём в работу, что корректируем и от чего отказываемся**:

---

### 1. Веха `v0.7` — Ангар, Экономика и «Стриж»
| Решение | Вердикт | Что делаем |
|---|---|---|
| **Q1. Синхронизация веток и цен Ангара** | ✅ **Принято** | Канонизируем 5 веток из [`v0.7-hangar-swift.md`](C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/v0.7-hangar-swift.md#L28-L33) (Броня, Щит, Сопла, Скорострельность, Магнит — без «Огневой мощи»), приводим [`economy-and-upgrades.md`](file:///C:/Users/20051/Desktop/РМП/Project/balance/economy-and-upgrades.md#L18-L24) к 4 реальным переходам (`1→2..4→5`). |
| **Q2 (часть 1). База 60 FPS для `v0.7`** | ✅ **Принято** | Offscreen-запекание слоёв «Стрижа» в `SKImage` (`SKSurface.Snapshot`), а не `SKPicture`; zero-allocation пул `LootDropData[96]` со swap-back удалением. |
| **Q3 (часть 1). Z-order пуль** | ✅ **Принято** | В [`GameRenderer.cs`](C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Rendering/GameRenderer.cs#L98-L103) разделяем отрисовку: пули игрока до врагов, вражеские пули **поверх врагов и взрывов**. |
| **Q4. Лут, hardpoints и UX Ангара** | ✅ **Принято** | Физика лута `BrakeHorizontal → Fall → AttractToPlayer`, таблица hardpoints в [`PlayerShipRenderer.cs`](C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Rendering/Game/PlayerShipRenderer.cs), 4 состояния карточек `HangarPage` (`Equipped / Owned / CanBuy / NotEnough`) + dirty-флаг HUD. |

---

### 2. Веха `v0.8` — Арсенал (5 пушек), Конструктор врагов и Звук
| Решение | Вердикт | Что делаем |
|---|---|---|
| **Q2 (часть 2). Рендер и цикл 60 FPS** | ✅ **Принято** | Убираем живой `SKMaskFilter.CreateBlur` из [`RenderPalette.cs`](C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Rendering/Game/RenderPalette.cs#L57) → предзапечённый атлас `SKImage` (`DrawAtlas` / `DrawImage`); переводим `Bullets` и `Explosions` в [`BattleWorld.cs`](C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Services/BattleWorld.cs#L17-L18) на `struct[]`-пулы; в [`FrameLoop.cs`](C:/Users/20051/Desktop/РМП/Project/SpaceInvaders/Services/FrameLoop.cs#L31-L60) ставим `Stopwatch` + Fixed Timestep `1/60 с`. |
| **Q3 (часть 2). Hurtbox и Game Feel** | ✅ **Принято** | Белое ядро + тёмная обводка вражеских пуль, круговой hurtbox игрока (`r = 6.5 px`), `HitStop` только на элитах/сегментах босса/пробое щита, разная отдача `PlayerRecoilY` по 5 пушкам. |
| **Q5. Swept CCD и защита `Pierce`** | ✅ **Принято** | Непрерывный Swept CCD с сортировкой по `t_hit` + `HitId0..2` в `BulletData` (Рельсотрон, Лазер, фронтальный щит Щитовика). |
| **Q6. `BulletEmitterStep` и lock-on** | ✅ **Принято** | Лёгкий JSON-формат паттернов `BulletEmitterStep` (`aim`/`sequence`/`$rank(D, L)`) + двухфазный телеграф Снайпера (`1.0 с` слежение + `0.5 с` фиксация). |
| **Q7. Конструктор врагов и кэш** | ✏️ **С правкой** | `5×5×5×5` считаем масштабируемым ориентиром (не хардкодим `5` в коде и `generate_assets.py`); фиксируем 1 опорный ролевой слот, LRU-кэш `SKImage` (`32–48` сборок) и ЧБ-тест в `generate_assets.py`. |
| **Q8. Android-аудио `SoundPool`** | ✅ **Принято** | `SoundPool` (`maxStreams=8–10`) + `MediaPlayer` для эмбиента, 4 приоритета, cooldown `45–85 мс`, pitch jitter `±6%` (+ лесенка лута), ducking, `AutoPause`/`AutoResume` и ADSR в `generate_sounds.py`. |

---

### 3. Веха `v0.9` — Карта секторов, 16 модулей и Боссы
| Решение | Вердикт | Что делаем |
|---|---|---|
| **Q9. Защита 16 модулей и `SpatialGrid`** | ✅ **Принято** | `ProcCoefficient` по 5 пушкам, гиперболы/капы/ICD для 6 рискованных модулей, отложенная `Command`-очередь событий в `BattleWorld` и плоская сетка `SpatialGrid 8×18`. |
| **Q10. Честный рандом наград** | ✅ **Принято** | Pity-счётчик на Легендарные модули, анти-дубли в тройке и при реролле, 3 раздельных потока `DeterministicRng` (`MapRng` / `RewardRng` / `CombatRng`). |
| **Q11. Карта секторов (`StS`)** | ✅ **Принято** | `SectorMapGenerator` с 6 констрейнтами (4 колонки, 2+ старта, без пересечений, Передышка перед Боссом, без `Elite→Elite` / `Respite→Respite`, разнообразие потомков) + тест на 1000 сидов. |
| **Q12. Боссы и `WaveBudget`** | ✅ **Принято** | `BossRoot + BossSegment[]` с `AnchorOffset` и `Bullet Clear` при смене фаз + бестаймерный волновой режиссёр `WaveBudget(D, W, L)` с квотами ролей. |
| **Q13. Мягкий `Graze` и `GC.Collect(0)`** | ✅ **Принято (P2)** | `2` искры + `-0.15 с` задержки щита при пролёте пули в `24 px` и контролируемый `GC.Collect(0)` только на экране карты секторов. |

---

### 4. Веха `v1.0` — Полировка и проверка
| Решение | Вердикт | Что делаем |
|---|---|---|
| **Q14. Профайлер и симулятор баланса** | ✅ **Принято** | `Stopwatch`-профайлер `p95` кадра в `DebugSettings`/`GamePage` + авто-симулятор `BalanceSimulationTests.cs` в `SpaceInvaders.Tests`. |
| **Q15. Контраст пуль и чувствительность сенсора** | ❌ **Отклонено** | Не добавляем в `SettingsPage` ни тумблер «Высокий контраст пуль», ни переключатель чувствительности сенсора. |
| **Q16. Адаптивные мутации деталей в `Loop 1+`** | 🟡 **Оставлено как P2** | Оставляем идею мутаций из `invaderz` в бэклоге `v1.0` с приоритетом `P2` (делаем, если останется время после основного объёма `v1.0`). |

---

Подтверди, что итоговый список отражает всё точно — и скажи, нужно ли сейчас:
1. обновить матрицу в [`docs/research/README.md`](C:/Users/20051/Desktop/РМП/Project/docs/research/README.md) (убрать отклонённый `Q15`, уточнить `Q7` про масштабируемость `5×5×5×5` и зафиксировать статус `Утверждено` по всем пунктам);
2. или сразу дополнительно пофиксить рассинхрон таблиц в [`balance/economy-and-upgrades.md`](C:/Users/20051/Desktop/РМП/Project/balance/economy-and-upgrades.md) (или оставить до старта ветки `v0.7`).

## 👤 Пользователь (2026-12-03 09:47 (+05:00))

зафиксируй в документах

<details>
<summary>🛠 Действия и проверки (14 опер., чтений/поисков: 6)</summary>

- 🔍 **Чтение / поиск (6):** `поиск:*`, `v1.0-narrative-achievements-codex.md`, `sync-balance.ps1`, `README.md`
- ✏️ **Изменён файл:** `docs/research/README.md`
- ✏️ **Изменён файл:** `docs/research/README.md`
- ✏️ **Изменён файл:** `AGENTS/specs/v0.7-hangar-swift.md`
- ✏️ **Изменён файл:** `AGENTS/specs/v0.8-arsenal-bestiary-audio.md`
- ✏️ **Изменён файл:** `AGENTS/specs/v0.9-sector-map-modules.md`
- ✏️ **Изменён файл:** `AGENTS/specs/v1.0-narrative-achievements-codex.md`
- ✏️ **Изменён файл:** `AGENTS/specs/v0.7-hangar-swift.md`
- ✏️ **Изменён файл:** `AGENTS/specs/v0.8-arsenal-bestiary-audio.md`
- ✏️ **Изменён файл:** `AGENTS/specs/v0.9-sector-map-modules.md`
- ✏️ **Изменён файл:** `AGENTS/specs/v1.0-narrative-achievements-codex.md`
- ✏️ **Изменён файл:** `docs/research/README.md`
- ✏️ **Изменён файл:** `AGENTS/specs/v0.7-hangar-swift.md`
- ✏️ **Изменён файл:** `AGENTS/specs/v1.0-narrative-achievements-codex.md`
- 💻 **Команда (OK):** `git status -s`

</details>

## 🤖 Ассистент (2026-12-03 09:49 (+05:00))

Все согласованные решения зафиксированы в документах:

1. **[docs/research/README.md](C:/Users/20051/Desktop/РМП/Project/docs/research/README.md)** — обновлена матрица приоритизации (`Q7` отмечен как масштабируемый ориентир без хардкода `5`, `Q15` помечен как отклонённый) и добавлен раздел **«5. Статус утверждения по итогам ревью с пользователем (2026-12-03)»** (`Q1–Q14` утверждены, `Q16` оставлен как `P2`-идея в бэклоге `v1.0`, `Q15` отклонён).
2. **[AGENTS/specs/v0.7-hangar-swift.md](file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/v0.7-hangar-swift.md)** — добавлен раздел **«3. Согласованные инженерные решения»** (канон 5 веток + 4 шага цен, offscreen `SKImage` для «Стрижа», `LootDropData[96]` + `BrakeHorizontal → Fall → AttractToPlayer`, hardpoints в `PlayerShipRenderer`, Z-order вражеских пуль поверх врагов/взрывов, 4 состояния карточек `HangarPage` + dirty-флаг HUD).
3. **[AGENTS/specs/v0.8-arsenal-bestiary-audio.md](file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/v0.8-arsenal-bestiary-audio.md)** — добавлен раздел **«3. Согласованные инженерные решения»** (атлас `SKImage` вместо `SKMaskFilter.CreateBlur`, `BulletPool`/`ExplosionPool`, Fixed Timestep `1/60 с`, Swept CCD с `t_hit` и `HitId0..2`, круговой hurtbox `r = 6.5 px`, перенос `HitStop`, `PlayerRecoilY`, `BulletEmitterStep` + 2-фазный lock-on Снайпера, масштабируемый конструктор с 1 фиксированным ролевым слотом + LRU-кэш `SKImage` + ЧБ-тест, `SoundPool + MediaPlayer`).
4. **[AGENTS/specs/v0.9-sector-map-modules.md](file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/v0.9-sector-map-modules.md)** — добавлен раздел **«3. Согласованные инженерные решения»** (`ProcCoefficient`, гиперболы/капы/ICD и `Command`-очередь, `SpatialGrid 8×18`, pity-счётчик + анти-дубли + 3 потока RNG, 6 констрейнтов карты *Slay the Spire*, `BossRoot + BossSegment[]` с `Bullet Clear`, `WaveBudget(D, W, L)`, мягкий `Graze` + `GC.Collect(0)` на карте).
5. **[AGENTS/specs/v1.0-narrative-achievements-codex.md](file:///C:/Users/20051/Desktop/РМП/Project/AGENTS/specs/v1.0-narrative-achievements-codex.md)** — добавлен раздел **«3. Согласованные инженерные решения»** (`Stopwatch`-профайлер кадра `p95`, симулятор баланса `BalanceSimulationTests.cs`, `P2`-бэклог для адаптивных мутаций `invaderz`, и явный запрет на добавление опций высокого контраста пуль / чувствительности сенсора в `SettingsPage`).

Код и ресурсы приложения не изменялись (только `.md`-документация); таблицы `balance/economy-and-upgrades.md` и `Resources/Balance/*.json` синхронизируем на старте ветки `v0.7`.
