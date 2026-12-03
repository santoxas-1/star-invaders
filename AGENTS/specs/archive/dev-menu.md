# Меню разработчика и дебаг-режим

> **Архивный документ:** первоначальная спецификация меню разработчика времён `v0.602` (часть описаний ниже устарела: сейчас используется `AppShell`, `DI`, `DebugMenuPage` + `DebugTutorialPage`, а обучение не блокирует основное меню). Актуальная архитектура DEV-меню описана в [`docs/architecture.md`](../../../docs/architecture.md), а статус — в [`AGENTS/STAGES.md`](../../STAGES.md).

**Статус:** реализовано в `0.602` на ветке `feature/debug-menu` и расширено в `v0.605–v0.6020`.
**Цель:** быстро проверять слайды и любой момент обучения, не проходя игру заново, и сохранить эту возможность для будущих этапов (Ангар, новые волны, новые слайды).
**Связанные документы:** [`../../../docs/architecture.md`](../../../docs/architecture.md), [`../../../docs/decisions.md`](../../../docs/decisions.md), [`../../GIT_WORKFLOW.md`](../../GIT_WORKFLOW.md).

---

## 1. Задача

Пользователь хочет:

- включать скрытый режим разработчика;
- открывать из него меню с тестовыми переходами;
- прыгать на любой момент обучения: старт полёта, подсказки HUD, астероиды, волны, фазы босса, ЭМИ, гиперпрыжок, финал;
- отдельно смотреть все 6 слайдов (4 вступления + 2 эпилога);
- сбрасывать флаг обучения, чтобы снова проверить скрытую кнопку бесконечного режима;
- в будущем так же добавлять новые моменты, не переделывая экран.

В первую версию **не входит**: читы (бессмертие, урон, замедление), плавающая панель в бою, прыжки в аркаду, сброс рекордов и БД, FPS-счётчик, починка тем и языка.

---

## 2. Как это выглядит для пользователя

### 2.1. Включение

1. Главное меню, внизу по центру — версия `v0.601`.
2. 7 быстрых тапов по версии (окно 2.5 секунды) — режим разработчика включается.
3. Появляется сообщение «Режим разработчика включён», версия подсвечивается и получает суффикс `DEV`.
4. Ещё 7 тапов — режим выключается, всё возвращается как было.

Пока режим выключен, в интерфейсе нет ни одной подсказки о нём. Это важно: преподаватель видит обычную игру.

### 2.2. Вход в настройки и меню разработчика

В меню паузы появляется третья кнопка — шестерёнка с подписью «Настройки». Она открывает страницу `SettingsPage` (только параметры игры и интерфейса, без отладки). Настройки открываются поверх игры, игра остаётся на паузе и не пересоздаётся.

Если режим разработчика включён, кнопка **«МЕНЮ РАЗРАБОТЧИКА»** появляется отдельно **вне настроек** в двух местах:

- в главном меню (`MenuPage`) — под кнопками «Обучение» / «Бесконечный режим»;
- в меню паузы (`PauseOverlay`) — четвёртой кнопкой под «На главный экран».

Пока режим выключен, обе кнопки скрыты.

### 2.3. Меню разработчика

Полноэкранный тёмный экран в стиле игры, без верхней панели навигации. Сверху стрелка назад, ниже прокручиваемый список разделов:

- «Слайды» — 6 строк: вступление 1–4, эпилог 1–2. Тап открывает слайд в режиме предпросмотра.
- «Шаг 1. Полёт и HUD» — 7 моментов.
- «Шаг 2. Волны» — 4 момента.
- «Шаг 3. Босс» — 5 моментов.
- «Финал» — 1 момент.
- «Данные» — сброс обучения с подтверждением.

Внизу подсказка: «7 тапов по версии в главном меню — выключить режим».

### 2.4. Прыжок

Тап по моменту:

1. текущая игра получает новое состояние;
2. меню разработчика и настройки закрываются;
3. игрок оказывается в выбранном моменте, игра продолжается с этого места;
4. никакой анимации прилёта и перезапуска уровня нет.

Прыжок делается **в текущем экземпляре игры**, а не через новую страницу. Причина: новая `GamePage` создаст новый `GameViewModel`, сбросит счёт, состояние и потребует заново проходить прилёт. Нам нужно менять состояние уже идущего боя.

### 2.5. Слайды

Слайд открывается как обычная `IntroPage`, но:

- начинается с выбранного номера;
- после последнего слайда возвращает в меню разработчика, а не запускает игру;
- кнопка «Пропустить» в предпросмотре тоже возвращает назад.

Эпилог проверяется так же: 2 слайда, после второго — возврат.

### 2.6. Сброс обучения

Кнопка «Сбросить обучение»:

1. спрашивает подтверждение;
2. удаляет `Preferences` ключ `TutorialCompleted`;
3. сообщает, что флаг сброшен и применится при выходе в главное меню.

Кнопка бесконечного режима в главном меню снова скроется. Обучение запускается кнопкой «Новая игра».

---

## 3. Что уже есть в коде

| Факт | Где |
|---|---|
| Приложение стартует с `NavigationPage(new MenuPage())`, Shell не используется | `SpaceInvaders/App.xaml.cs` |
| `App.GetService<T>()` всегда возвращает `null`, `App.Services` не заполняется | `SpaceInvaders/App.xaml.cs` |
| `SettingsPage` нигде не открывается: на неё нет ни одного перехода | поиск по `SpaceInvaders/**/*.cs` |
| `SettingsViewModel.CloseCommand` использует `Shell.Current` | `SpaceInvaders/ViewModels/SettingsViewModel.cs` |
| `SettingsPage` дважды задаёт `BindingContext`: в XAML и в code-behind | `SpaceInvaders/Views/SettingsPage.xaml`, `.xaml.cs` |
| `GamePage.OnAppearing` всегда заново запускает анимацию прилёта | `SpaceInvaders/Views/GamePage.xaml.cs` |
| `IntroViewModel` не умеет начинать с произвольного слайда | `SpaceInvaders/ViewModels/IntroViewModel.cs` |
| Обучение — конечный автомат из 15 стадий, диалоги идут через `SetDialog` | `SpaceInvaders/Services/TutorialDirector.cs` |
| У `Enemy` и `Player` публичные сеттеры `Hp`, `Shield`, `BossPhase`, `IsInvulnerable` | `SpaceInvaders/Models/Enemy.cs`, `Player.cs` |

Из этого следуют две вещи. Первая: вход в настройки нужно не только нарисовать, но и починить. Вторая: документация `00-status.md` описывает Shell и DI, которых в текущем коде нет; план опирается на код.

---

## 4. Проблемы, которые чиним попутно

Без этого меню разработчика некуда повесить.

1. **Настройки недоступны.** Добавляем кнопку в паузу и передаём в страницу текущий `GameViewModel`.
2. **Закрытие настроек падает.** `CloseCommand` заменяется на событие `RequestClose`, страница делает `Navigation.PopAsync()`.
3. **Двойной `BindingContext`.** Убираем строку из XAML, оставляем создание в code-behind.
4. **Повторный прилёт.** В `GamePage` появляется флаг `_sessionStarted`: анимация прилёта только при первом появлении, игровой цикл — при каждом.
5. **Нет стартового слайда.** В `IntroPage` и `IntroViewModel` добавляются `startSlide` и `isPreview`.
6. **Нет способа пересобрать момент.** В `TutorialDirector` добавляется `DebugJumpTo`.

---

## 5. Ключевое решение: чекпоинт, а не присваивание стадии

Стадию нельзя просто переключить: `Stage = TutorialStage.BossFight` не создаст босса, не выставит ему 3000 HP, не покажет реплику и не сбросит таймеры. Каждая стадия опирается на состояние мира.

Поэтому каждый момент — это чекпоинт: метод, который заново собирает мир под этот момент.

```
Reset(player, true)        сброс списков, флагов, таймеров, HP и щита
Stage = ...                нужная стадия
Enemies/Bullets            спавн нужных врагов или очистка
Player                     HP, щит, оружие, выжженность
Highlight...               подсветка HUD
SetDialog(key, mood, ...)  реплика
_stageTimer и флаги        чтобы момент не проскочил сам
```

Вся подготовка живёт в одном `switch` внутри `TutorialDirector.DebugJumpTo`. Это один источник правды: если меняется логика стадии, чекпоинт правится рядом с ней, а не в отдельном файле.

Публичный API:

```csharp
// Ставит игру на выбранный момент обучения
public void DebugJumpTo(DebugMoment moment, Player player)
```

`GameViewModel` вызывает его из своего `JumpToMoment` и дополнительно снимает паузу, отменяет прилёт и сбрасывает модалки.

---

## 6. Каталог моментов

Новый файл `SpaceInvaders/Models/DebugMoment.cs`:

- `enum DebugMoment` — идентификаторы моментов;
- `enum DebugGroup` — Шаг 1, Шаг 2, Шаг 3, Финал;
- `class DebugMomentInfo` — момент, группа, заголовок, пояснение;
- `class DebugSlideInfo` — эпилог/вступление, индекс, заголовок, пояснение;
- `static class DebugCatalog` — массивы `Moments` и `Slides`.

Экранные строки строятся из каталога, поэтому новый момент появляется в меню сам. Добавление в будущем: значение в `enum`, строка в `DebugCatalog`, `case` в `DebugJumpTo`. Разметку трогать не нужно.

### 6.1. Моменты обучения

| Момент | Стадия | Что собирает | Реплика |
|---|---|---|---|
| `TutorialFlightStart` | `FlightCheck` | корабль в центре, оружие выключено, подсветок нет, ждёт касания | `Tut_Step1_Start` (3.6 с, показывается сама) |
| `TutorialFlightMoved` | `AsteroidWarningPause` | корабль в центре, оружие выключено | `Tut_Step1_Moved` (5.5 с); после паузы 2.0 с появляются астероиды и включается оружие |
| `TutorialHudHealth` | `HudExplainHealth` | подсветка корпуса | `Tut_Step1_ExplainHealth` (2.5 с) |
| `TutorialHudShield` | `HudExplainShield` | подсветка щита | `Tut_Step1_ExplainShield` (2.5 с) |
| `TutorialHudSettings` | `HudExplainSettings` | подсветка шестерёнки | `Tut_Step1_ExplainSettings` (2.5 с) |
| `TutorialAsteroids` | `AsteroidTest` | 3 больших и 5 малых астероидов, оружие включено | без реплики |
| `TutorialRockBroken` | `RockBrokenPause` | пусто, оружие включено | `Tut_Step1_RockBroken` (3.5 с) |
| `TutorialWave1` | `Wave1Scouts` | 4 разведчика, подкрепление после 70 % | `Tut_Step2_Spawn` (5.5 с) |
| `TutorialWave1Cleared` | `Wave1ClearedPause` | пусто | без реплики; через 3.5 с сама уйдёт в волну 2 |
| `TutorialWave2` | `Wave2Divers` | 4 камикадзе, подкрепление | `Tut_Step2_Wave2` (5.5 с) |
| `TutorialWave2Cleared` | `Wave2ClearedPause` | пусто | `Tut_Step2_Cleared` (4.5 с); через 1.5 с паузы — босс |
| `TutorialBoss` | `BossFight` | босс 3000 HP, фаза 1, по центру на высоте 158 | `Tut_Step3_BossSpawn` (5.5 с) |
| `TutorialBossPhase2` | `BossFight` | босс: `MaxHp` 3000, текущий `Hp` 2000, фаза 2 | `Tut_Step3_BossPhase2` |
| `TutorialBossCore` | `BossOvercharge` | босс 900 HP, фаза 3, неуязвим, `Overcharging`, заряд с нуля | `Tut_Step3_BossCoreCharge` (4.0 с) |
| `TutorialEmpHit` | `BossOvercharge` | босс 900 HP, фаза 3; игрок: щит 0, оружие выжжено, HP 18, луч ЭМИ | `Tut_Step3_BossEmpHit` (2.0 с) |
| `TutorialHyperjump` | `Hyperjump` | босс 900 HP, игрок выжжен, HP 18 | `Tut_Step3_Hyperjump` (3.0 с); через 3 с обучение завершается |
| `TutorialCompleted` | `Completed` | пусто, модалка «Обучение пройдено» | без реплики |

Пояснения к таблице:

- «Сама уйдёт» — это штатное поведение стадии; пауза доступна кнопкой, если нужно рассмотреть.
- У `TutorialBossPhase2` `MaxHp` остаётся 3000, а текущее `Hp` — 2000: иначе полоса здоровья босса будет неправильной.
- `TutorialBoss`, `TutorialBossPhase2`, `TutorialBossCore`, `TutorialEmpHit` и `TutorialHyperjump` ставят босса сразу на боевую высоту (`TargetY = 158`, `BehaviorState = Patrol` или `Overcharging`), иначе он будет медленно влетать снизу и момент будет выглядеть не так.
- `TutorialEmpHit` включает `EmpBeamTimer`, `EmpBeamX`, `EmpBeamTopY` и `ScreenShakeTimer`, чтобы удар было видно сразу.
- `TutorialHyperjump` запускает стадию, и она сама доигрывает 3 секунды, завершает обучение и открывает эпилог. Это настоящий финал, а не картинка.
- `TutorialCompleted` пишет `TutorialCompleted` и показывает модалку на месте, без перехода в эпилог: эпилог смотрится из раздела «Слайды». После проверки флаг можно сбросить.

### 6.2. Слайды

| Строка | Что открывает |
|---|---|
| `Вступление 1` | `IntroPage(false, 0, true)` |
| `Вступление 2` | `IntroPage(false, 1, true)` |
| `Вступление 3` | `IntroPage(false, 2, true)` |
| `Вступление 4` | `IntroPage(false, 3, true)` |
| `Эпилог 1` | `IntroPage(true, 0, true)` |
| `Эпилог 2` | `IntroPage(true, 1, true)` |

Третий параметр — предпросмотр. В нём «Далее», «Пропустить» и конец слайдов возвращают в меню разработчика.

---

## 7. Прыжок: что меняется в игре

### 7.1. `GameViewModel.JumpToMoment`

Добавляется публичный метод:

```csharp
// Пересобирает текущий бой на выбранном моменте обучения
public void JumpToMoment(DebugMoment moment)
{
    IsPaused = false;
    IsCountingDown = false;
    IsGameOver = false;
    IsTutorialCompletedModal = false;
    _pendingTutorialCompletedModal = false;
    _isArriving = false;
    _isTouching = false;
    _countdownRemaining = 0;
    _vx = 0;
    _vy = 0;

    double centerX = (GameConfig.VirtualWidth - Player.Width) / 2;
    Player.SetPosition(centerX, GameConfig.PlayerStartY, 0, GameConfig.VirtualWidth,
        GameConfig.PlayerMinY, GameConfig.VirtualHeight);
    _targetX = centerX;
    _targetY = GameConfig.PlayerStartY;

    IsDialogVisible = false;
    Director.DebugJumpTo(moment, Player);

    Renderer.SetArrivalEffects(0f, 1.0f, 0f);
    RequestInvalidateSurface?.Invoke();
}
```

Порядок важен: сначала снимаются пауза и прилёт, потом пересобирается директор. Если оставить `_isArriving = true`, `UpdateStageFlow` ничего не сделает, потому что при прилёте стадии не обновляются.

### 7.2. `TutorialDirector.DebugJumpTo`

Внутри — `Reset(player, true)` и `switch` по моменту. Пример для двух моментов:

```csharp
case DebugMoment.TutorialAsteroids:
    Stage = TutorialStage.AsteroidTest;
    player.WeaponsEnabled = true;
    SpawnInitialAsteroids();
    break;

case DebugMoment.TutorialBoss:
    Stage = TutorialStage.BossFight;
    SpawnTutorialBoss();
    PlaceBossAtTarget();
    SetDialog("Tut_Step3_BossSpawn", SlideMood.Alert, DialogHoldSeconds);
    break;
```

Вспомогательные методы внутри директора:

- `PlaceBossAtTarget()` — ставит живого босса на `TargetY`, `BehaviorState = Patrol`, `Y` и `X` по центру.
- `ApplyEmpState(player)` — выжигает щит и оружие, ставит HP не выше 18, включает луч и тряску; используется в `TutorialEmpHit` и `TutorialHyperjump`.
- `ClearEnemyBullets()` — убирает пули босса перед зарядом ядра и ЭМИ.

Никакой рефлексии и обхода приватных полей: метод живёт в самом `TutorialDirector` и видит всё, что нужно.

### 7.3. Флаги, которые обязательно сбрасывать

`Reset` уже чистит большинство, но чекпоинт дополнительно следит:

- `_stageTimer = 0` — иначе стадия мгновенно уйдёт дальше;
- `_quietAfterDialogTimer = 0` — иначе «тихий зазор» закончится сразу;
- `_isDialogTyping = false` — иначе реплика будет ждать печати;
- `_playerFireTimer = 0`;
- `_hasTouchedInFlightCheck = false` для старта полёта;
- `_wave1Reinforced = false`, `_wave2Reinforced = false`, `_saidDiverWarning = false`;
- `_empHitApplied = false` для заряда ядра и `true` для готового ЭМИ;
- подсветки HUD: включаем ровно одну или ни одной.

---

## 8. Экран меню разработчика

Новые файлы:

- `SpaceInvaders/ViewModels/DebugMenuViewModel.cs`;
- `SpaceInvaders/Views/DebugMenuPage.xaml`;
- `SpaceInvaders/Views/DebugMenuPage.xaml.cs`.

ViewModel:

- `List<DebugMomentItem> Step1`, `Step2`, `Step3`, `Final`;
- `List<DebugSlideItem> Slides`;
- `ICommand ResetTutorialCommand`;
- события `RequestJump`, `RequestPreviewSlide`, `RequestResetTutorial`;
- каждый элемент строки хранит `Title`, `Note`, `Command`.

Страница:

- тёмный фон `#050811`, без верхней панели;
- шапка: стрелка назад, заголовок «МЕНЮ РАЗРАБОТЧИКА», подзаголовок «Тестовые переходы»;
- `ScrollView` с секциями; строки — стеклянные карточки, как в остальной игре;
- тап по строке вызывает команду;
- внизу подсказка про 7 тапов.

Поведение:

- прыжок: `_game.JumpToMoment(moment)`, затем два `PopAsync` (меню и настройки) с проверкой вершины стека;
- слайд: `PushAsync(new IntroPage(isEpilogue, index, true))`, меню остаётся в стеке;
- сброс: подтверждение, `Preferences.Remove(GameConfig.TutorialCompletedKey)`, сообщение.

Если режим разработчика выключен, страница показывает только сообщение «Режим выключен» и кнопку назад. Это защита, а не штатный сценарий.

---

## 9. Вход и настройки

### 9.1. Семь тапов по версии

`MenuPage`:

- прозрачный `Frame` вокруг подписи версии с `TapGestureRecognizer`;
- счётчик тапов и время последнего тапа;
- окно 2.5 секунды: если пауза больше, счётчик начинается заново;
- на седьмом тапе `DebugSettings.Enabled` переключается, счётчик обнуляется;
- `DisplayAlert` сообщает состояние;
- цвет версии и суффикс `DEV` обновляются сразу.

`DebugSettings` — отдельный маленький класс в `SpaceInvaders/Services`:

```csharp
// Скрытый режим разработчика, переживает перезапуск приложения
public static class DebugSettings
{
    private const string Key = "debug.enabled";

    public static bool Enabled
    {
        get { return Preferences.Get(Key, false); }
        set { Preferences.Set(Key, value); }
    }
}
```

### 9.2. Кнопки в меню паузы и главном меню

В `PauseOverlay` добавляются:
- третья кнопка: шестерёнка 22×22 и подпись «Настройки». Рисуется тем же `GameRenderer.DrawGearIcon`, что и кнопка паузы; обработчик выносится в общий метод;
- отдельная четвёртая кнопка «МЕНЮ РАЗРАБОТЧИКА» (видна только при `DebugSettings.Enabled`).

`GameViewModel` получает `OpenSettingsCommand`, `OpenDebugMenuCommand`, `ShowDebugButton` и события `RequestOpenSettings`, `RequestOpenDebugMenu`. `MenuViewModel` и `MenuPage` получают аналогичную отдельную кнопку `BtnDebugMenu`, видимую при `DebugSettings.Enabled`, которая открывает `DebugMenuPage(null)` (при прыжке создаётся `GamePage(true, false, moment)` без анимации прилёта).

### 9.3. Починка `SettingsPage`

- Конструктор `SettingsPage()` без зависимостей от `Shell` и отладки.
- `CloseCommand` больше не трогает `Shell.Current`: ViewModel поднимает `RequestClose`, страница делает `PopAsync`.
- Удаляется `Shell.PresentationMode` из XAML.
- Удаляется второй `BindingContext` из XAML.
- В шапку добавляется стрелка назад; нижняя кнопка «Закрыть» остаётся.

### 9.4. Повторный прилёт

`GamePage`:

```csharp
private bool _sessionStarted;

protected override void OnAppearing()
{
    base.OnAppearing();

    if (!_sessionStarted)
    {
        _sessionStarted = true;
        _viewModel.StartArrivalAnimation();
    }

    _viewModel.StartGameLoop();
}
```

`Retry` по-прежнему вызывает `StartArrivalAnimation` явно.

---

## 10. Слайды

`IntroPage`:

```csharp
public IntroPage(bool isEpilogue, int startSlide = 0, bool isPreview = false)
```

`IntroViewModel`:

- конструктор получает `startSlide`;
- `LoadSlide` вызывается с нужным индексом после создания сцены;
- индекс ограничивается диапазоном;
- `isPreview` запоминается;
- `OnRequestFinishStory`: если предпросмотр — `PopAsync`, иначе текущая логика с `GamePage`.

Важно: при предпросмотре не создаётся `GamePage` и не пишется прогресс.

---

## 11. Изменения по файлам

Новые:

| Файл | Что внутри |
|---|---|
| `SpaceInvaders/Models/DebugMoment.cs` | `DebugMoment`, `DebugGroup`, `DebugMomentInfo`, `DebugSlideInfo`, `DebugCatalog` |
| `SpaceInvaders/Services/DebugSettings.cs` | скрытый флаг в `Preferences` |
| `SpaceInvaders/ViewModels/DebugMenuViewModel.cs` | списки строк, команды, события |
| `SpaceInvaders/Views/DebugMenuPage.xaml` | разметка экрана |
| `SpaceInvaders/Views/DebugMenuPage.xaml.cs` | навигация, прыжок, сброс |

Изменяемые:

| Файл | Правка |
|---|---|
| `SpaceInvaders/Services/TutorialDirector.cs` | `DebugJumpTo` и вспомогательные методы |
| `SpaceInvaders/ViewModels/GameViewModel.cs` | `JumpToMoment`, `OpenSettingsCommand`, событие |
| `SpaceInvaders/Views/GamePage.xaml` | кнопка настроек в паузе |
| `SpaceInvaders/Views/GamePage.xaml.cs` | флаг первого появления, открытие настроек, общий рисунок шестерёнки |
| `SpaceInvaders/Views/MenuPage.xaml` | прозрачная рамка вокруг версии |
| `SpaceInvaders/Views/MenuPage.xaml.cs` | счётчик 7 тапов |
| `SpaceInvaders/ViewModels/MenuViewModel.cs` | суффикс `DEV`, обновление версии |
| `SpaceInvaders/Views/SettingsPage.xaml` | раздел «Отладка», стрелка назад, чистка `Shell` |
| `SpaceInvaders/Views/SettingsPage.xaml.cs` | конструктор с игрой, закрытие, открытие меню |
| `SpaceInvaders/ViewModels/SettingsViewModel.cs` | события закрытия и открытия меню, видимость раздела |
| `SpaceInvaders/Views/IntroPage.xaml.cs` | стартовый слайд и предпросмотр |
| `SpaceInvaders/ViewModels/IntroViewModel.cs` | стартовый индекс и возврат из предпросмотра |
| `README.md` | ссылка на статус и описание |
| `docs/00-status.md` | строка о текущей задаче |

---

## 12. Этапы внедрения

1. **Вернуть настройки в игру.** Кнопка в паузе, `SettingsPage(game)`, `RequestClose`, чистка XAML, флаг `_sessionStarted`. Сборка, проверка: пауза → настройки → закрыть → игра на паузе, прилёт не повторяется.
2. **Скрытый режим.** `DebugSettings`, 7 тапов, суффикс `DEV`, сообщение. Проверка: включение и выключение.
3. **Каталог и прыжок.** `DebugMoment`, `DebugCatalog`, `DebugJumpTo`, `JumpToMoment`. Проверка: прыжки через временную кнопку или сразу через меню из шага 4.
4. **Меню разработчика.** ViewModel, страница, раздел «Отладка», навигация, сброс. Проверка всех моментов шага 1 и 2.
5. **Слайды.** Параметры `IntroPage`, предпросмотр, возврат. Проверка 6 слайдов.
6. **Прогон и выпуск.** Сборка без ошибок, проверка на `pixel_5_-_api_28`, `adb logcat` на исключения, версия `0.602`, APK, обновление статусов, коммит и push.

Код пишется в ветке `feature/debug-menu`. В `master` — только после проверки и нуля ошибок сборки.

---

## 13. Проверка

Сборка (команда из `AGENTS/SETUP.md`, раздел 8):

```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\amd64\MSBuild.exe" `
  "C:\Users\20051\Desktop\РМП\Project\SpaceInvaders.sln" /t:Build /p:Configuration=Debug /v:m
```

Ожидание: 0 ошибок.

Сценарий на эмуляторе `pixel_5_-_api_28`:

1. Главное меню: 7 тапов по версии → сообщение, `DEV`, раздел «Отладка» появляется в настройках.
2. «Новая игра» → обучение → пауза → «Настройки» → «Меню разработчика».
3. Каждый момент шага 1: проверить стадию, врагов, оружие, подсветку, реплику.
4. Каждый момент шага 2: проверить волну, подкрепление, переход к следующей.
5. Каждый момент шага 3: проверить HP и фазу босса, заряд, ЭМИ, гиперпрыжок.
6. «Обучение пройдено»: модалка, флаг записан; после сброса кнопка бесконечного режима снова скрыта.
7. Слайды: 6 штук, после последнего — возврат в меню разработчика.
8. Закрыть настройки без прыжка: пауза на месте, «Продолжить» работает, прилёт не повторяется.
9. Аппаратная кнопка «Назад»: меню разработчика → настройки → пауза.
10. Свернуть и развернуть приложение в меню разработчика: без падений.
11. 7 тапов → режим выключен, раздел и `DEV` исчезли.

Отдельно: `adb logcat` не должен содержать `NullReferenceException`, `InvalidOperationException` при навигации и прыжках.

---

## 14. Риски и ограничения

- **Настройки сейчас нерабочие как экран.** Темы и язык не применяются, потому что `SettingsViewModel` получает `null`-сервисы (`App.GetService` всегда `null`). Это отдельная задача; для меню разработчика нужен только раздел «Отладка». Если преподаватель откроет настройки, переключатели темы и языка могут не сработать — это было и до нас.
- **Прыжок в `Hyperjump` завершает обучение по-настоящему** и пишет флаг. Это сделано специально, чтобы проверить реальный финал и эпилог. После проверки — «Сбросить обучение».
- **Прыжок в `Completed` тоже пишет флаг**, но показывает модалку на месте. Эпилог смотрится из слайдов.
- **Стадии с автопереходом** (`HudExplainHealth`, `Wave1Cleared`, `RockBroken` и т. п.) уходят дальше сами. Если нужно рассмотреть — пауза.
- **Момент может выглядеть не так, как в полном прохождении**, если стадия опирается на предыдущий контекст, которого нет. Такие места чинятся настройкой чекпоинта, а не изменением самой стадии.
- **7 тапов по мелкой подписи** — жест скрытый, но неочевидный. Поэтому есть подсказка в меню разработчика и сообщение при включении.
- **Скрытый режим хранится в `Preferences`.** После переустановки приложения он выключен. Это нормально.
- **Аркада не входит в v1.** Прыжок в волну 5/10 требует другого корабля и отдельного запуска; иначе тестируется не аркадный баланс, а учебный «Авангард» с двойными миниганами.

---

## 15. Что дальше, за пределами v1

- Прыжки в аркаду: `ArcadeWave1/5/10` с отдельным `GamePage(false)` или параметром стартовой волны.
- Читы: бессмертие, урон, замедление, «убить босса» — отдельный раздел с переключателями.
- Флаги фич: например, `hangar.enabled`, чтобы включать будущий Ангар без прохождения.
- Список всех реплик Ареса с проигрыванием и проверкой переносов.
- Сохранение последнего чекпоинта, чтобы после перезапуска сразу попадать в него.
- Плавающая панель в бою для быстрых прыжков без паузы.
- FPS и статистика рендера.

---

## 16. Принятые решения

1. Название раздела / кнопки входа — «Меню разработчика», причём кнопка вынесена отдельно **вне настроек** (в `MenuPage` и `PauseOverlay`) и зависит только от включённого дебаг-режима (`DebugSettings.Enabled`).
2. Прыжок в гиперпрыжок и финал пишет флаг обучения — запись разрешена, чтобы проверять финал целиком.
3. Аркада — отложена: первая версия только обучение и слайды.
4. Реализовано в версии `0.602`.
