# 01. Мобильные 2D-аркады на Xamarin / .NET MAUI / SkiaSharp и Flutter

В этом файле разобраны 3 открытых проекта на близком к `Star Invaders` стеке: два на C# + SkiaSharp и один на мобильном портретном движке Flutter/Flame с полной обвязкой ангара и апгрейдов.

---

## 1. `nichojo89/Xamarin-Space-Invaders` — тот же стек (`Xamarin.Forms` + `SkiaSharp`)

- **Репозиторий:** [github.com/nichojo89/Xamarin-Space-Invaders](https://github.com/nichojo89/Xamarin-Space-Invaders)
- **Стек:** `Xamarin.Forms` + `SkiaSharp.Views.Forms` (`SpaceInvadersSkia`, `SpaceInvadersSkia.Android`, `SpaceInvadersSkia.iOS`).
- **Ключевой файл:** `SpaceInvadersSkia/Game.cs`.

### Как реализовано внутри
1. **Игровой цикл:** наследник `SKCanvasView` (`Game : SKCanvasView`) запускает `Device.StartTimer(TimeSpan.FromMilliseconds(1000.0 / 30), TimerLoop)`. Внутри `TimerLoop()` замеряет реальный `dt` через `Stopwatch`, при падении FPS ниже половины пропускает кадр, иначе вызывает `InvalidateSurface()`.
2. **Отрисовка и сущности:**
   - Враги и корабль игрока хранятся прямо как `List<SKPath>` (`_aliens`), загруженные из SVG-строк (`SKPath.ParseSvgPathData(...)`) и сдвигаемые через `SKMatrix.CreateTranslation(...)`.
   - Пули — `List<SKPoint>`, коллизия проверяется через `alien.Contains(bullet.X, bullet.Y)`.
   - Управление — через `OnTouch(SKTouchEventArgs e)` (`Pressed`/`Moved` двигают координату корабля, тап по кругу кнопки в правом нижнем углу вызывает `Fire()`).

### Что важно заметить (и чего избегать)
В `Game.cs` допущены типичные ошибки прототипов на SkiaSharp, которых в `Star Invaders` уже удалось избежать:
- **Смешение логики и рендера:** вся физика, движение врагов и UI-тексты лежат прямо внутри `OnPaintSurface`.
- **Аллокации на каждом кадре:** в `OnPaintSurface` каждый кадр заново вызывается `SKPath.ParseSvgPathData(Constants.JetSVG)` и `new SKPath()` для кнопки стрельбы.
- **LINQ-аллокации в 60 FPS:** `.Select(...).Any(...)` и `.RemoveAll(...)` на каждом кадре нагружают сборщик мусора Android.

> **Вывод для `Star Invaders`:** наш текущий подход ([`BattleWorld.cs`](../../SpaceInvaders/Services/BattleWorld.cs) отдельно от [`GameRenderer.cs`](../../SpaceInvaders/Rendering/GameRenderer.cs), кэшированные `SKBitmap` в [`SpriteCache.cs`](../../SpaceInvaders/Rendering/SpriteCache.cs) и переиспользуемые `SKPaint`/`SKPath` в [`RenderPalette.cs`](../../SpaceInvaders/Rendering/Game/RenderPalette.cs)) архитектурно правильнее и не допускает GC-фризов.

---

## 2. `taublast/SpaceShooter` — .NET MAUI + SkiaSharp (DrawnUI) на 60+ FPS

- **Репозиторий:** [github.com/taublast/SpaceShooter](https://github.com/taublast/SpaceShooter)
- **Стек:** `.NET MAUI`, `SkiaSharp`, `DrawnUI` (виртуальные контролы, рисуемые напрямую в Skia-канву с аппаратным ускорением GL/Metal/Angle).
- **Ключевые файлы:**
  - `src/Shared/Game/SpaceShooter.cs`
  - `src/Shared/Game/Internals/IReusableSprite.cs`
  - `src/Shared/Game/SpaceShooter.EnemySprite.cs`
  - `src/Shared/Game/SpaceShooter.BulletSprite.cs`

### Как реализовано внутри
1. **Пулы переиспользуемых объектов (`Object Pooling`):**
   - Чтобы не создавать и не собирать мусором врагов, пули и взрывы в бою, при старте параллельно прогреваются фиксированные пулы (`MAX_ENEMIES = 24`, `MAX_BULLETS = 64`, `MAX_EXPLOSIONS = 24`).
   - Объекты реализуют интерфейс `IReusableSprite` (`IsActive`, `Uid`, `ResetAnimationState()`, `AnimateDisappearing()`). После окончания анимации взрыва спрайт не удаляется в GC, а возвращается в пул (`RemoveReusable(...)`).
2. **Кэширование графики на уровне элементов:**
   - Враги (`EnemySprite`) используют `UseCache = SkiaCacheType.Image` (растровый кэш), а пули (`BulletSprite`) — `UseCache = SkiaCacheType.Operations` (запись команд Skia-рисования).
   - Пересчёт кэшей происходит только при реальном изменении размеров экрана в `OnLayoutChanged()` (порог `0.5f`).
3. **Кэширование хитбокса на один кадр:**
   - В `EnemySprite.UpdateState(long time)` и `BulletSprite.UpdateState(long time)` проверка `if (_stateUpdated != time)` гарантирует, что `HitBox` пересчитывается максимум 1 раз за тик кадра, даже если столкновение проверяется с несколькими объектами.
4. **Потокобезопасные очереди и ручное обновление HUD:**
   - Анимации исчезновения завершаются асинхронно, поэтому удаление из сцены идёт через `ConcurrentQueue` (`_spritesToBeRemovedLater`) в конце кадра.
   - В комментарии к `UpdateScore()` отдельно отмечено: *счёт может меняться несколько раз за кадр, поэтому биндинги и текст обновляются один раз после завершения шага кадра*, чтобы не вызывать лишних перерисовок UI.
5. **Универсальный ввод:**
   - Единая таблица `Dictionary<InputKey, GameKey> ActionKeys` для клавиатуры и обработка жестов `ProcessGestures`: `Panning` двигает корабль, а `Tapped` / короткий `Up` (сдвиг меньше `20 px`) стреляет.

### Что полезно перенять в `Star Invaders`
- **Пул для `LootDrop` и новых снарядов (`v0.7`–`v0.8`):** для падающих кредитов/лома и веерных/ракетных снарядов стоит использовать фиксированные массивы или `ObjectPool` по образцу наших же [`HitSpark[48]`](../../SpaceInvaders/Services/GameFeelController.cs) и `IReusableSprite`, избегая `new` в бою.
- **Обновление HUD 1 раз за кадр:** проверять dirty-флаг при обновлении текстовых/биндинговых свойств во ViewModel (счёт, кредиты, стаки модулей).

---

## 3. `ufrshubham/spacescape` — портретный мобильный Space Shooter с Ангаром

- **Репозиторий:** [github.com/ufrshubham/spacescape](https://github.com/ufrshubham/spacescape)
- **Стек:** Flutter + Flame Engine + Hive (локальное хранилище) + Provider.
- **Ключевые файлы:**
  - `lib/game/game.dart`, `lib/game/player.dart`, `lib/game/enemy_manager.dart`, `lib/game/power_ups.dart`
  - `lib/models/spaceship_details.dart`, `lib/screens/select_spaceship.dart`

### Как реализовано внутри
1. **Фиксированное виртуальное разрешение и параллакс:**
   - Мир работает в логических координатах `Vector2(540, 960)` (`CameraComponent.withFixedResolution`), а `ParallaxComponent` крутит два слоя звёзд с разной скоростью (`velocityMultiplierDelta: 1.5`).
   - *Сравнение с нами:* в `Star Invaders` логика также работает в единой координатной системе арены поверх `SpaceBackgroundRenderer`.
2. **Паттерн `Command` для развязки игровых событий (`command.dart`):**
   - Когда игрок подбирает бонус (`Nuke`, `Freeze`, `MultiFire`, `Health` в `power_ups.dart`), бонус не ссылается напрямую на списки врагов или аудиоплеер — он кладёт объект `Command` в отложенную очередь `game.addCommand(...)`.
   - В `update(dt)` команды применяются ко всем компонентам подходящего типа (например, `Freeze` отправляет команды одновременно врагам, `EnemyManager` и `PowerUpManager`).
3. **Ангар и данные кораблей (`spaceship_details.dart` + `select_spaceship.dart`):**
   - Параметры кораблей описаны в статическом словаре `Spaceship.spaceships` (`name`, `cost`, `speed`, `spriteId`, `assetPath`, `level`).
   - В UI экрана `SelectSpaceship` состояние кнопки вычисляется строго из трёх состояний профиля: `isEquipped` («Выбран») / `isOwned` («Выбрать») / `canBuy` («Купить» + диалог нехватки монет с точной разницей `cost - money`).
   - Монеты начисляются в `PlayerData.money` при убийстве врагов и сразу сохраняются на диск.
4. **Спавн врагов по порогу прогресса (`enemy_manager.dart`):**
   - Враги описаны таблицей `EnemyData(killPoint, speed, spriteId, level, hMove)`. По мере роста очков/прогресса повышается `maxLevel`, открывая более быстрых и маневренных врагов (`hMove: true`).

### Что полезно перенять в `Star Invaders` (`v0.7`)
- **Состояния карточки в `HangarPage`:** чёткое разделение `Equipped / Owned / CanBuy / NotEnoughCredits` с подсказкой, сколько кредитов не хватает (для арсенала из 5 пушек в `v0.8`).
- **Очередь команд/событий внутри `BattleWorld`:** для триггерных модулей `v0.9` (например, «ЭМИ при срыве щита» или «Взрыв при убийстве») безопасно собирать события во время итерации по спискам врагов/пуль и применять в конце шага кадра, не ломая перебор коллекций (`InvalidOperationException`).
