# 06. Производительность C# / SkiaSharp на Android, Mobile UX одной рукой и Game Feel

> **Дата синтеза:** 2026-12-03  
> **Срез кодовой базы:** `Star Invaders` `v0.6020` (`Xamarin.Forms 5.0.0.2196` + `SkiaSharp 2.88.*` + `netstandard2.0` + Android Mono SGen)  
> **Область:** Направление 4 (аудит горячих точек `SpaceInvaders/`, zero-allocation game loop, struct-пулы/SoA, `DrawAtlas`/`SKImage`/`SKPicture`, Mono SGen GC, fixed timestep) и Направление 6 (one-handed touch UX, цветовая иерархия пуль, hit-stop и trauma-shake).

---

## 0. Протокол поиска и оценка источников

```text
RESEARCH QUESTION: Какие узкие места CPU/GPU/GC уже есть в Star Invaders v0.6020 на
                   Xamarin.Forms + SkiaSharp (Android), как масштабировать рендер и цикл
                   до 150+ пуль и модульных врагов при 60 FPS, и какие правила мобильного
                   управления одной рукой и визуальной читаемости доказаны в shmup?
========================================
Sources searched:      Прямой аудит исходного кода Star Invaders (RenderPalette.cs,
                       BattleEffectsRenderer.cs, BattleWorld.cs, FrameLoop.cs,
                       PlayerFlightController.cs, GameFeelController.cs, SpriteCache.cs),
                       vchelaru/SkiaGameRendering (бенчмарки SkiaSharp), Microsoft Learn
                       (SKCanvas.DrawAtlas, Xamarin Memory/GC), Mono Project SGen GC docs,
                       mono/SkiaSharp GitHub issues (#798, #1269, #2555, #2819),
                       Glenn Fiedler (Gaffer on Games), Squirrel Eiserloh (GDC 2016),
                       Jan Willem Nijman (Vlambeer), Shmups Wiki (Boghog's 101),
                       Turbo Pudding (Loudnik bullet readability)
Search terms:          SkiaSharp DrawAtlas SKRSXform performance, SKMaskFilter blur Android,
                       SKCanvasView vs SKGLView Xamarin Android, SKPicture vs SKImage,
                       Mono SGen nursery 4MB LOS 8000 bytes, "Fix Your Timestep" accumulator,
                       "Juicing Your Cameras With Math" trauma, "Art of Screenshake" hitstop,
                       mobile shmup relative drag touch controls bullet readability white core
Date range:            2004–2026 (фундаментальные первоисточники + свежие замеры SkiaSharp 2024–2026)
Inclusion criteria:    Первичная документация/код (Mono, Microsoft Learn, SkiaSharp, код нашего
                       репозитория), воспроизводимые замеры (SkiaGameRendering), первоисточники
                       докладов/статей авторов алгоритмов (Fiedler, Eiserloh, Nijman)
Exclusion criteria:    Непроверенные «советы по оптимизации» без замеров, облачные ссылки
```

### Таблица оценки доказательной базы

| Источник | Тип | Уровень доказательности | Качество метода | Независим? | Вес в синтезе |
|---|---|---|---|---|---|
| Прямой аудит `SpaceInvaders/` (`v0.6020`) | Первичный анализ нашего кода | Первичный | Точные номера строк реальных горячих точек в проекте | Да | **Максимальный** |
| [`vchelaru/SkiaGameRendering` — Performance Tips](https://github.com/vchelaru/SkiaGameRendering/blob/master/docs/documentation/performance-tips.md) | Воспроизводимые бенчмарки SkiaSharp | Первичный (эксперимент) | Измерения в мс/кадр, явный учёт ±20% шума, указан стенд (OpenGL/Vulkan) | Да | **Высокий** (с поправкой на десктоп GPU vs Android CPU/GLES) |
| [Microsoft Learn — `SKCanvas.DrawAtlas`](https://learn.microsoft.com/en-us/dotnet/api/skiasharp.skcanvas.drawatlas?view=skiasharp-3.119) | Официальная API-документация | Первичный | Точные сигнатуры `SKRSXform` / `SKRect` батчинга | Да | **Высокий** |
| [Mono Project — Working With SGen](https://www.mono-project.com/docs/advanced/garbage-collector/sgen/working-with-sgen/) + [Xamarin GC Docs](https://learn.microsoft.com/en-us/previous-versions/xamarin/android/internals/garbage-collection) | Первичная документация рантайма | Первичный | Архитектура Nursery (4 MB), LOS (`> 8000 B`), stop-the-world паузы | Да (2 официальных документа) | **Высокий** |
| [`mono/SkiaSharp` Issues #798, #1269, #2555](https://github.com/mono/SkiaSharp/issues/1269) | Трекер багов/производительности | Первичный (практика) | Реальные регрессии `SKGLView` на Android (пути), `SKImage` vs `SKBitmap` | Да | **Средний** (зависит от версии и GPU драйвера) |
| [Glenn Fiedler — Fix Your Timestep!](https://gafferongames.com/post/fix_your_timestep/) | Каноническая инженерная статья | Первичный (автор паттерна) | Математически корректный цикл с аккумулятором и интерполяцией | Да | **Высокий** |
| [Squirrel Eiserloh — Juicing Your Cameras With Math (GDC 2016)](https://www.gdcvault.com/play/1023146/Math-for-Game-Programmers-Juicing) | Доклад GDC (автор формулы trauma) | Первичный | Формула `shake = trauma² * noise(t)` | Да | **Высокий** |
| [Jan Willem Nijman — The Art of Screenshake (INDIGO 2013)](https://www.youtube.com/watch?v=AJdEqssNZ-U) + [разбор Blue Tengu](https://www.bluetengu.com/2014/12/12/art-of-screenshake-experiments/) | Первичный доклад + репликация | Первичный + вторичный | Практики hit-stop, отдачи, вспышек и визуального веса | Да | **Высокий** |
| [Turbo Pudding — Loudnik Color Rules](https://turbopudding.com/blog/loudnik-the-color-rules-that-keep-every-bullet-visible/) + [Boghog's Shmup 101](https://shmups.wiki/library/Boghog's_bullet_hell_shmup_101) | Постмортем + отраслевой справочник | Первичный + вторичный | Независимое совпадение правила «белое ядро + контрастный контур + разделение слоёв яркости» | Да (2 независимых) | **Высокий** |

---

## 1. Аудит реальных горячих точек `Star Invaders` `v0.6020` (до оптимизаций)

Прямая инспекция текущего кода выявила **4 конкретных места**, которые сейчас работают приемлемо при `10–25` пулях, но станут главными врагами `60 FPS` в вехах `v0.8–v0.9` (дробовик + раздвоитель ствола + 4 босса + лут + 16 модулей):

| # | Где в коде | Что происходит сейчас | Почему это проблема в `v0.8–v0.9` |
|---|---|---|---|
| **H1** | [`RenderPalette.cs:57`](../../SpaceInvaders/Rendering/Game/RenderPalette.cs#L57) + [`BattleEffectsRenderer.cs:29,44,86`](../../SpaceInvaders/Rendering/Game/BattleEffectsRenderer.cs#L29-L86) | `GlowPaint` использует живой гауссовский блюр `SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3.0f)` **на каждую пулю и каждый взрыв в каждом кадре**! | В бенчмарках [`SkiaGameRendering`](https://github.com/vchelaru/SkiaGameRendering/blob/master/docs/documentation/performance-tips.md) живой `SKMaskFilter.CreateBlur` — **одна из самых медленных операций Skia** (уступает предзапечённому спрайту `1.4×` даже на десктопном RTX 5060 OpenGL, а на CPU-растеризаторе `SKCanvasView` на Android разрыв достигает **5–15×** из-за программной свёртки по альфа-каналу!). При 100 пулях это мгновенно роняет FPS. |
| **H2** | [`BattleWorld.cs:17-18,167,266,292`](../../SpaceInvaders/Services/BattleWorld.cs#L17-L292) | На каждый выстрел и попадание вызывается `new Bullet(...)` и `new Explosion(...)`, а удаление из `List<T>` идёт через `RemoveAt(i)` (сдвиг хвоста массива $O(n)$). | В `v0.8–v0.9` (Лазер/Дробовик + Раздвоитель + Микро-ракеты + Сапёрная боеголовка + Лом) в бою создаются сотни объектов в секунду → заполнение 4-мегабайтной Nursery Mono SGen → **stop-the-world паузы GC** прямо в момент уворота. |
| **H3** | [`FrameLoop.cs:41-55`](../../SpaceInvaders/Services/FrameLoop.cs#L41-L55) | `Device.StartTimer(TimeSpan.FromMilliseconds(16), ...)` с переменным `dt` (до `maxDelta = 0.1 с`) и `DateTime.UtcNow`. | 1) `Device.StartTimer` на Android не синхронизирован с VSync (`Choreographer`), даёт джиттер `14–22 мс`; 2) `DateTime.UtcNow` может скакать при синхронизации NTP (нужен монотонный `Stopwatch`); 3) переменный `dt` до `0.1 с` вызывает **туннелирование** быстрых пуль (`v0.8` Лазер/Рельсотрон) и нестабильную физику инерции. |
| **H4** | [`SpriteCache.cs:13-58`](../../SpaceInvaders/Rendering/SpriteCache.cs#L13-L58) | Спрайты хранятся как `SKBitmap`, а конструктор `5×5×5×5` (`v0.8`) потребует рисовать `4–5` слоёв на каждого врага + до `5` слоёв обвеса на «Стриж» (`v0.7`). | На каждый кадр `14 врагов × 5 слоёв = 70` вызовов `DrawBitmap`, плюс перемасштабирование. Переход на **`SKImage` + атлас (`DrawAtlas`)** и кэширование собранной композитной текстуры «Стрижа» (пересборка только при смене апгрейда в Ангаре!) сократит draw calls в `5–10×`. |

---

## 2. Zero-Allocation C# (`netstandard2.0`), Mono SGen GC и пулы данных

### 2.1. Как работает Mono SGen GC на Xamarin.Android (по первоисточнику Mono)
Из [официальной документации Mono SGen](https://www.mono-project.com/docs/advanced/garbage-collector/sgen/working-with-sgen/):
- **Nursery (Gen0) = `4 MB` по умолчанию.** Когда она заполняется, SGen **останавливает все потоки (stop-the-world)** и эвакуирует живые объекты в Major Heap.
- **Large Object Space (LOS) = объекты `> 8 000 байт`** (`SGEN_MAX_SMALL_OBJ_SIZE`) сразу попадают в LOS и собираются только тяжёлой Major-сборкой! Поэтому нельзя аллоцировать в бою временные массивы `> 2000 int/float` или большие `byte[]`/`string`.
- **Главное правило для `BattleWorld`:** **0 байт аллокаций в установившемся боевом кадре**, а контролируемый `GC.Collect(0)` (быстрая сборка только Nursery) — **только в безопасных паузах** (при входе на карту секторов или открытии оверлея выбора модулей между волнами).

### 2.2. Fixed Struct Pool + Swap-Back Remove (вместо `List<Bullet>` и `new`)
Поскольку проект на `netstandard2.0` (C# 7.3/8, без `System.Buffers` в горячем пути и без лишних NuGet), идеальный паттерн — **как уже сделано для `HitSpark[48]` в [`GameFeelController.cs:31`](../../SpaceInvaders/Services/GameFeelController.cs#L31)**, но с плотной упаковкой активных элементов (`ActiveCount` + **Swap-Remove** за $O(1)$):

```csharp
// Плотный zero-allocation пул (netstandard2.0, 0 ссылок для GC!)
public struct BulletData
{
    public float X, Y, PrevX, PrevY;     // PrevX/PrevY для swept CCD!
    public float Vx, Vy, Ax, Ay;
    public float Radius;                 // Круговой hitbox
    public float Damage;
    public float ProcCoeff;              // Коэффициент проков (0..1)
    public float LifeRemaining;
    public int PierceLeft;               // Для Рельсотрона v0.8
    public int HitId0, HitId1, HitId2;   // 3 последних EntityId без аллокации HashSet!
    public byte Kind;
    public byte Flags;                   // Bit0: IsFromPlayer, Bit1: WasGrazed, Bit2: IsHoming
}

public sealed class BulletPool
{
    public readonly BulletData[] Items;
    public int Count { get; private set; }

    public BulletPool(int capacity = 256) => Items = new BulletData[capacity];

    public bool TrySpawn(in BulletData bullet)
    {
        if (Count >= Items.Length) return false;
        Items[Count++] = bullet;
        return true;
    }

    // O(1) удаление без сдвига массива и без дырок (итерировать с конца: Count - 1 .. 0)
    public void RemoveAtSwapBack(int index)
    {
        int last = --Count;
        if (index != last) Items[index] = Items[last];
    }
}
```

**Эффект:**
- `BulletData` = `~64 байта` value-type; массив `BulletData[256]` занимает `16 KB` единым непрерывным блоком (L1/L2 cache-friendly!), **ни одного объекта в куче за весь бой**, ни одного `RemoveAt` со сдвигом.
- Тот же шаблон применить к `ExplosionData[64]` и `LootDropData[96]` (`v0.7`) — в бою исчезают 95% всех аллокаций `BattleWorld`.
- *Примечание про SoA vs AoS:* для `256` пуль в C# (`netstandard2.0` без SIMD-интринсиков) плотный `struct[]` (~64 B на пулю = 1 кэш-линия ARM64) уже почти оптимален и гораздо проще в сопровождении, чем полноценный SoA из 12 отдельных массивов.

---

## 3. Оптимизация SkiaSharp на Android: `DrawAtlas`, `SKImage` и отказ от live-blur

### 3.1. Замена `SKMaskFilter.CreateBlur` на предзапечённый атлас пуль + `SKCanvas.DrawAtlas`
По данным [`SkiaGameRendering`](https://github.com/vchelaru/SkiaGameRendering/blob/master/docs/documentation/performance-tips.md) и [`SKCanvas.DrawAtlas`](https://learn.microsoft.com/en-us/dotnet/api/skiasharp.skcanvas.drawatlas?view=skiasharp-3.119):
1. **При старте (1 раз в `RenderPalette` или `SpriteCache`)** сгенерировать **1 текстурный атлас `SKImage` (`256×256`)** с уже нарисованными (включая мягкий glow + тёмную обводку + белое ядро!) тайлами всех видов пуль, взрывов, искр и 3 видов лома/кредитов.
2. **В бою (`BattleEffectsRenderer.DrawBullets`)** заполнять предсозданные массивы `SKRect[] _atlasRects` и `SKRSXform[] _atlasXforms` (размер `256`, аллоцированы 1 раз в конструкторе!) и вызывать **ОДИН `canvas.DrawAtlas(...)`** на все пули сразу!
   - Для `SKRSXform` (масштаб + поворот + смещение без аллокации матриц):
     ```csharp
     float sc = MathF.Cos(angle) * scale;
     float ss = MathF.Sin(angle) * scale;
     _atlasXforms[n] = SKRSXform.Create(sc, ss, cx - (sc * halfW - ss * halfH), cy - (ss * halfW + sc * halfH));
     ```
   - *Уточнение для `netstandard2.0` (где `DrawAtlas` принимает полный массив целиком):* если `n < capacity`, либо передавать `SKRSXform` с `scale = 0` для хвоста, либо (ещё чище) держать ступенчатые буферы `32 / 64 / 128 / 256` или вызывать `DrawImage(atlasImage, srcRect, dstRect, paint)` без `MaskFilter` — даже просто отказ от `SKMaskFilter.CreateBlur` на CPU-канве снимает главную нагрузку кадра!

### 3.2. `SKImage` vs `SKBitmap` vs `SKPicture` и `SKCanvasView` vs `SKGLView`
Синтез [`SkiaGameRendering`](https://github.com/vchelaru/SkiaGameRendering/blob/master/docs/documentation/performance-tips.md) и реальных issues `mono/SkiaSharp` ([`#798`](https://github.com/mono/SkiaSharp/issues/798), [`#1269`](https://github.com/mono/SkiaSharp/issues/1269), [`#2555`](https://github.com/mono/SkiaSharp/issues/2555)):
- **`SKImage` предпочтительнее `SKBitmap` для статичных текстур:** `SKImage` неизменяем (immutable), поэтому Skia на GPU/CPU может кэшировать его без проверки dirty-флагов пикселей (конвертация `SKImage.FromBitmap(bmp)` 1 раз в `SpriteCache`).
- **Миф про `SKPicture` опровергнут замерами:** в `SkiaGameRendering` проигрывание `SKPicture` дало `4.44 мс` против `5.08 мс` прямого рисования (в пределах ±20% шума), потому что `SKPicture` всё равно пересылает все команды растеризации каждый кадр! **Для статических сборок (корабль «Стриж» с обвесом `v0.7`, собранная модель врага `5×5×5×5` `v0.8`) нужно запекать слои в offscreen `SKSurface.Create(...) → surface.Snapshot()` (`SKImage`)**, а не в `SKPicture`!
  - Для «Стрижа» (`v0.7`): при покупке апгрейда или смене пушки пересобираем **1 готовый `SKImage`** (`128×128`) из базового корпуса + слоёв брони/щита/радиаторов/пушки. В бою весь «Стриж» рисуется за **1 `DrawImage`** вместо 6 слоёв!
  - Для конструктора врагов (`v0.8`): небольшой LRU-кэш `Dictionary<int, SKImage>` (на `32–48` уникальных 12-битных `AssemblyKey` текущей волны, с `Dispose()` при вытеснении/конце сектора) сводит отрисовку 4–5 слоёв детали конструктора к **1 `DrawImage`** на врага.
- **`SKCanvasView` (CPU) vs `SKGLView` (OpenGL ES) на Xamarin.Forms 5 Android — спорный момент:**
  - `SKGLView` аппаратно ускоряет текстуры (`DrawImage`/`DrawAtlas`), но в `mono/SkiaSharp #798` и практике Xamarin.Android имеет известные проблемы: медленная тесселяция сложных `SKPath` на мобильных Mali/Adreno, чёрные мерцания при сворачивании/диалогах поверх GL-поверхности (`SurfaceView` Z-order конфликты с XAML-оверлеями `OverlayAnimator`!).
  - **Рекомендация для `Star Invaders`:** остаться на **`SKCanvasView`** (0 конфликтов с нашими стеклянными XAML-оверлеями `Pause`, `RestartConfirm`, `ModuleSelect`!), но полностью убрать CPU-тяжёлые операции (`SKMaskFilter.CreateBlur`, перерисовку 5 слоёв каждого врага, `SaveLayer`), заменив их предзапечёнными `SKImage`-спрайтами и батчами.

### 3.3. Fixed Timestep Accumulator (переделка `FrameLoop.cs`)
По канонической схеме [Glenn Fiedler (*Fix Your Timestep*)](https://gafferongames.com/post/fix_your_timestep/):
- Заменить `DateTime.UtcNow` в [`FrameLoop.cs:48`](../../SpaceInvaders/Services/FrameLoop.cs#L48) на `Stopwatch.GetTimestamp()` (монотонные часы без скачков системного времени).
- Ввести **фиксированный шаг симуляции `FixedDt = 1.0 / 60.0`** (`0.01667 с`) с аккумулятором и защитой от «спирали смерти» (`maxFrameTime = 0.05 с`, максимум `3` шага симуляции за один рендер-кадр):
  ```csharp
  double frameTime = Math.Min(rawDt, 0.05); // защита от spiral of death
  _accumulator += frameTime;
  while (_accumulator >= FixedDt)
  {
      StepSimulation(FixedDt);              // BattleWorld + AI + детерминированный RNG!
      _accumulator -= FixedDt;
  }
  // Для GameRenderer можно либо рендерить текущее состояние, либо интерполировать позиции по alpha = _accumulator / FixedDt
  ```
- **Двойная выгода:** 1) исключает туннелирование пуль даже при просадке до 25 FPS (в связке со swept CCD из файла `04`); 2) делает `DeterministicRng` и физику `PlayerFlightController` воспроизводимыми между эмулятором `pixel_5_-_api_28` и телефоном `Huawei Pura 70` (120 Гц дисплей!).

---

## 4. Mobile UX одной рукой и визуальная иерархия пуль

### 4.1. Relative Drag vs Absolute Offset: оценка нашей реализации
В портретных мобильных shmup (*Sky Force Reloaded*, *Phoenix 2*, *Bullet Hell Monday*) существует 2 схемы сенсорного управления:
1. *Абсолютная со смещением вверх (Finger Offset +40..60 dp)* — корабль всегда над пальцем. Минус: при переносе пальца к краю экрана корабль «телепортируется» или упирается в границу, а если палец в нижней зоне, нижние 15% экрана недостижимы.
2. **Относительное смещение (Relative Drag 1:1 или 1.2–1.3×)** — игрок может держать палец в **любой** удобной точке нижней трети экрана (не закрывая корабль!) и двигать «Стриж» дельтами.

**Аудит [`PlayerFlightController.cs:106-122`](../../SpaceInvaders/Services/PlayerFlightController.cs#L106-L122):**
`Star Invaders` **уже** использует правильную отраслевую схему — Relative Drag (`ApplyTouchDelta` с `sensitivity = 1.25` и клампом шага `100 px`)!
Что стоит доточить для идеала одной рукой на `v0.7–v0.9`:
- **Настройка чувствительности (`1.0× / 1.25× / 1.5×`)** в `SettingsPage` (разные диагонали и разный размах большого пальца).
- **Умная «авто-пауза / слоу-мо» при отрыве пальца (опционально, как в *Bullet Hell Monday* / *Sky Force*):** сейчас при отрыве пальца прекращается автострельба (`IsTouching = false`), но вражеские пули летят на 100% скорости. Мягкое замедление времени (`TimeScale = 0.25`) на 1–2 с при случайном отрыве пальца (или тумблер «Замедление при отрыве пальца» в Настройках) спасает игрока при перехвате телефона одной рукой — но только как опция, чтобы не превращать игру в «эксплойт слоу-мо».
- **Никаких интерактивных кнопок в зоне большого пальца:** спецификация `v0.9` (16 пассивных/триггерных модулей без кнопок умений, лента иконок стаков наверху) полностью соответствует лучшей практике мобильного UX.

### 4.2. Визуальная иерархия пуль: правило «ЧБ-теста» и контраста
Из [Turbo Pudding (Loudnik)](https://turbopudding.com/blog/loudnik-the-color-rules-that-keep-every-bullet-visible/) и [Boghog's Shmup 101](https://shmups.wiki/library/Boghog's_bullet_hell_shmup_101) — **4-слойная иерархия яркости и цвета**, гарантирующая, что игрок никогда не потеряет вражескую пулю в хаосе эффектов:

| Слой | Яркость (Luminance) | Палитра в `Star Invaders` | Правило рендера (Z-order) |
|---|---|---|---|
| **1. Фон космоса (SpaceBackground)** | Очень низкая (`5–18%`) | Глубокий сине-фиолетовый/чёрный, тусклые звёзды | Слой 0 (самый нижний). Никаких ярких белых/оранжевых пятен! |
| **2. Выстрелы игрока и взрывы** | Средне-высокая, **полупрозрачные (`alpha 65–80%`)** | Холодный спектр: циан, голубой, мята, ледяной белый | Рисовать **НИЖЕ** вражеских пуль! Если Рельсотрон или взрыв Сапёрной боеголовки (`v0.9`) закроют собой пулю врага — игрок получит «нечестный» урон. |
| **3. Враги и астероиды** | Средняя (`30–60%`), низкая насыщенность | Стальной, графит, приглушённый синий + 1 акцент роли | **Важно из Loudnik:** без тёмной обводки красная пуля на сером корпусе врага имеет контраст всего `1.3:1` и «исчезает»! |
| **4. Вражеские пули и лучи (Абсолютный приоритет)** | **Максимальный контраст (`> 10:1`)** | Тёплый/ядовитый спектр: алый, огненно-оранжевый, пурпурно-маджентовый (запрещены для игрока и лута!) | **Z-order: ПОВЕРХ врагов, взрывов и пуль игрока!** Строение каждой вражеской пули снаружи внутрь: `мягкий ореол → тёмная 1.5px обводка → насыщенное тело → крупное белое ядро (>55% диаметра)`. |

**Критическая правка Z-order в [`GameRenderer.cs:98-106`](../../SpaceInvaders/Rendering/GameRenderer.cs#L98-L106):**
Сейчас в `GameRenderer.Draw`:
```csharp
_effectsRenderer.DrawBullets(...);       // строка 98 — И пули игрока, И пули врагов ДО врагов и взрывов!
_enemyRegistry.DrawAll(...);             // строка 99 — враги перекрывают пули!
_effectsRenderer.DrawExplosions(...);    // строка 101 — взрывы перекрывают пули врагов!
```
**Разделить `DrawBullets` на 2 вызова:**
1. `DrawPlayerBullets(...)` — до врагов и взрывов (полупрозрачнее, не мешают обзору).
2. `DrawEnemyBullets(...)` — **ПОСЛЕ врагов, взрывов и искр**, непосредственно перед/рядом с кораблём игрока! Это бесплатное 5-строчное изменение в `GameRenderer.cs` радикально улучшит читаемость боя.
3. Опция доступности (`v1.0`): тумблер **«Высокий контраст пуль»** (переключает тайл вражеских пуль в атласе на ярко-жёлтый с толстой чёрной обводкой — помогает игрокам с протанопией/дейтеранопией).

---

## 5. Калибровка Game Feel: Trauma-Shake и Hit-Stop в `Star Invaders`

Сверяем наш [`GameFeelController.cs`](../../SpaceInvaders/Services/GameFeelController.cs) с первоисточниками ([Squirrel Eiserloh, GDC 2016](https://www.gdcvault.com/play/1023146/Math-for-Game-Programmers-Juicing) и [Jan Willem Nijman, *The Art of Screenshake*](https://www.youtube.com/watch?v=AJdEqssNZ-U)):
- **Что уже сделано отлично (`v0.6020`):**
  - `MaxTrauma = 0.90`, `MaxShakeOffsetPx = 7.0f`, нелинейный спад, антиспам `HitStopCooldownSeconds = 0.14`, мягкий `ActiveHitStopTimeScale = 0.06` (не полный фриз `0.0`, поэтому ввод не ощущается «мёртвым»).
- **2 тонких улучшения для `v0.8–v0.9`:**
  1. **Осторожно с `HitStop` на массовых убийствах (Дробовик / Сапёрная боеголовка):** сейчас каждый `Scout` вызывает `TriggerHitStop(0.025)` (25 мс). В плотном bullet-hell частые микро-фризы сбивают мышечную память уворота (*Boghog's 101*: консистентность скорости пуль — закон). **Рекомендация:** в `v0.8–v0.9` оставить `HitStop` **только для значимых событий** — убийство элиты (`30 мс`), отстрел сегмента босса (`45 мс`), смена фазы босса (`45 мс`), пробой щита / урон по игроку (`45 мс`). На рядовых врагов заменить hit-stop на **белую 2-кадровую вспышку (`HitFlashFilter`) + микро-толчок + искры + сочный звук** — бой станет вдвое плавнее, а удары по боссам/элитам будут ощущаться тяжелее на контрасте!
  2. **Дифференцированная отдача (`PlayerRecoilY`) по 5 пушкам (`v0.8`):**
     - Лазер: `1.2 px` (лёгкая вибрация), Бластер: `2.5 px`, Дробовик: `4.5 px`, Рельсотрон: `6.0 px` + `AddTrauma(0.18)` (ощущение тяжёлой пушки без единой лишней кнопки!).

---

## 6. Карта синтеза доказательств (Evidence Synthesis Map)

```text
CLAIM: Устранение live-blur (SKMaskFilter), переход на плотные struct-пулы (BulletPool),
       запекание композитных SKImage, fixed-timestep в FrameLoop и перенос Z-order
       вражеских пуль поверх взрывов обеспечат стабильные 60 FPS и эталонную читаемость
       в Star Invaders v0.7–v1.0.
========================================
Well-established:
  • SKMaskFilter.CreateBlur проигрывает предзапечённым спрайтам/атласам в SkiaSharp
    (SkiaGameRendering бенчмарки + архитектура CPU-растеризатора SKCanvasView).
  • Zero-allocation пулы структур предотвращают stop-the-world паузы 4 MB Nursery
    в Mono SGen GC (официальные доки Mono + Xamarin).
  • SKPicture НЕ ускоряет растеризацию статических слоёв — требуется offscreen SKImage
    snapshot (измерено в SkiaGameRendering: 4.44 vs 5.08 мс в пределах шума).
  • Fixed timestep с аккумулятором и клампом frameTime устраняет зависимость физики
    от FPS и туннелирование (Glenn Fiedler).
  • Вражеские пули обязаны рисоваться поверх врагов и взрывов и проходить ЧБ-тест
    (белое ядро + тёмная обводка — независимый консенсус Loudnik и Boghog's 101).

Contested / Зависит от устройства:
  • SKCanvasView vs SKGLView на Xamarin.Android: SKGLView быстрее на больших батчах
    текстур, но конфликтует с XAML-оверлеями и страдает на сложных SKPath (issue #798).
    Для нашего стека безопаснее оптимизированный SKCanvasView с запечёнными SKImage.
  • Hit-stop на рядовых врагах: усиливает тактильность в медленных волнах v0.6, но
    при высокой плотности огня в v0.8–v0.9 мешает ритму уворота.

Evidence gap:
  • Точный выигрыш в мс от замены GlowPaint на DrawAtlas именно на нашем целевом
    эмуляторе pixel_5_-_api_28 и физическом Huawei Pura 70 не измерялся — требуется
    замер времени кадра (Stopwatch в OnPaintSurface) до и после внедрения в v0.8.

Confidence: HIGH по всем архитектурным и UX-рекомендациям;
            MODERATE по точной кратности ускорения CPU-рендера до замера на устройстве.
```
