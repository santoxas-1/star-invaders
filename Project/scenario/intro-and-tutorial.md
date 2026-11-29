# Сценарий: Вступление и Обучение («Star Invaders»)

Документ описывает сюжетную рамку **вступления**, **обучающего вылета** и **эпилога на станции** для игры *Star Invaders*. Расширение основной кампании и экономики (секторы, ангар, прокачка за лом) остаётся за рамками этого сценария — см. [`../docs/future-design.md`](../docs/future-design.md).

---

## 1. Паспорт нарратива

- **Тон:** бодрый sci-fi с ворчливым армейско-техническим юмором. Без затянутых монологов: каждая реплика читается за 2–3 секунды на экране смартфона.
- **Действующие лица и корабли:**
  - **ИИ «Арес-2» (`Ares-2`)** — экс-боевой тактический модуль, сосланный в резервный ангар за скверный характер. Ворчит на обстоятельства, но искренне оживает, когда начинается настоящая перестрелка.
  - **Курсант (`Cadet`)** — игрок. Молчаливый стажёр, которого разбудили не за выдающиеся заслуги, а по протоколу «Последний в очереди» — просто потому, что его криокапсула оказалась ближе всех к выходу.
  - **«Авангард» (`Vanguard`)** — мощный экспериментальный перехватчик на время вступления и обучения (сильное вооружение, высокая скорость). Нужен, чтобы игрок сразу почувствовал мощь корабля, а затем потерял его в завязке.
  - **«Стриж-1» (`Swift-1`)** — потрёпанный, но исправный учебно-боевой борт с базовым бластером. На нём игрок начинает основную игру после эвакуации на станцию.

### Схема потока сцен

```text
[Вступление: 4 слайда]
        │
        ▼
[Обучение на «Авангарде»]
  1. Свободный полёт и калибровка по астероиду
  2. Внезапный контакт (2 дрона + 1 пикирующий камикадзе)
  3. Мини-босс → перелом на ~50% HP → потеря щитов и пушек → слепой гиперпрыжок
        │
        ▼
[Эпилог на космической станции: 2 слайда]
  5. Дрейф обломков и буксировка в док станции
  6. «Ресурсов на ремонт нет» → пересадка на «Стриж-1» → выход в основную игру
```

---

## 2. Вступление (Слайды брифинга)

**Формат UI:** 4 коротких полноэкранных слайда поверх тёмного космического фона (`#0D1117` / звёздное поле). Сверху/по центру — простая иллюстрация или спрайт, снизу — плашка рации «Ареса-2» и кнопки **`Далее` / `Next`** и **`Пропустить` / `Skip`**.

### Слайд 1 — Тревога и криосон
- **Визуал:** мигающий красный сигнал тревоги на тёмном фоне, силуэт криокапсулы.
- **Спикер:** `АРЕС-2` / `ARES-2`
- **RU:** *«Внимание, тревога периметра! Все эскадрильи отрезаны в соседнем секторе. Запускаю протокол „Последний в очереди“... Поздравляю, курсант: твоя капсула оказалась ближе всех к двери.»*
- **EN:** *"Perimeter alert! All squadrons are cut off in the next sector. Initiating 'Last in Line' protocol... Congrats, cadet: your cryo-pod was closest to the door."*

### Слайд 2 — Обиженный ИИ
- **Визуал:** иконка угловатого боевого модуля с горящим синим/оранжевым индикатором.
- **Спикер:** `АРЕС-2` / `ARES-2`
- **RU:** *«Я — Арес-2, бывший тактический ИИ крейсера, сосланный нянчить стажёров. Не смотри на меня так: да, я хотел на пенсию, а не лететь в космос с полусонным новичком.»*
- **EN:** *"I'm Ares-2, an ex-cruiser tactical AI exiled to babysit rookies. Don't look at me like that—I expected retirement, not babysitting a half-asleep cadet in deep space."*

### Слайд 3 — Прототип «Авангард»
- **Визуал:** крупный спрайт мощного истребителя (`player_ship.png` с подсветкой сопел).
- **Спикер:** `АРЕС-2` / `ARES-2`
- **RU:** *«Раз уж у нас ЧП, открываю опечатанный бокс. Полетишь на прототипе „Авангард“: усиленные пушки, свежие щиты, дури — на целый взвод. Только не поцарапай краску!»*
- **EN:** *"Since it's an emergency, I'm unsealing the restricted bay. You're flying the 'Vanguard' prototype: heavy cannons, fresh shields, firepower for a whole squad. Just don't scratch the paint!"*

### Слайд 4 — Выход со станции
- **Визуал:** корабль на фоне туманности и звёзд (плавный переход на игровой холст `GamePage`).
- **Спикер:** `АРЕС-2` / `ARES-2`
- **RU:** *«Шлюзы открыты, двигатели на полную. Сейчас проверим, не забыл ли ты в криосне, где у штурвала право и лево. Поехали!»*
- **EN:** *"Airlocks open, engines at full thrust. Let's check if cryo-sleep wiped your memory of left and right. Let's move!"*

---

## 3. Обучение (Плашки рации в полёте)

**Формат UI:** компактная полупрозрачная плашка рации в верхней части `GameCanvas` (не перекрывает зону под пальцем и не ставит игру на паузу). Текст держится 3–4 секунды или сменяется по игровому триггеру.

### Шаг 1. Полёт и калибровка по астероиду

| Триггер | Событие в игре | Реплика Ареса-2 (RU) | Реплика Ареса-2 (EN) |
|---|---|---|---|
| `tut_step1_start` | Старт полёта на «Авангарде» | *«Проведи пальцем по экрану — маневровые струи откликаются мгновенно. Прогрей сопла, курсант.»* | *"Drag your finger across the screen—RCS thrusters respond instantly. Warm up those nozzles, cadet."* |
| `tut_step1_moved` | Игрок сдвинулся; сверху выплывает крупный тренировочный астероид | *«Неплохо, об обшивку шлюза не притёрся. Теперь проверь курсовые пушки на этом булыжнике впереди.»* | *"Not bad, didn't even scrape the airlock. Now test the main cannons on that rock ahead."* |
| `tut_step1_rock_broken` | Мощные выстрелы «Авангарда» легко дробят и сносят астероид | *«Бам! Вот это я понимаю — калибр! Признаюсь, в боевом кресле мне нравится куда больше, чем на складе.»* | *"Boom! Now that's firepower! Gotta admit, a combat cockpit beats warehouse duty any day."* |

### Шаг 2. Внезапный контакт («Это не учения!»)

| Триггер | Событие в игре | Реплика Ареса-2 (RU) | Реплика Ареса-2 (EN) |
|---|---|---|---|
| `tut_step2_spawn` | На экране появляются 2 дрона-разведчика и 1 пикирующий камикадзе | *«Так, секунду... Откуда здесь мишени? Сканер опознавания... Ох. Это не голограммы. Настоящие разведчики Роя!»* | *"Hold on... Who spawned targets here? Running IFF scan... Oh. Those aren't holograms. Real Swarm scouts!"* |
| `tut_step2_combat_on` | Через 2 сек после `tut_step2_spawn` | *«Отменяю учебный лимит. Боевой режим активен — разбери эту мелочь на запчасти!»* | *"Training limiter off. Combat mode engaged—turn that junk into scrap!"* |
| `tut_step2_diver` | Камикадзе срывается в пике на игрока | *«Внимание, один пошёл на таран! Уводи „Авангард“ в сторону!»* | *"Heads up, one is diving straight at us! Dodge sideways!"* |
| `tut_step2_cleared` | Все 3 врага уничтожены | *«Чисто! Ну ты посмотри на них — прилетели на прототип с пукалками. Ещё пара таких вылетов, и нам выпишут медаль!»* | *"All clear! Imagine rushing a prototype with pea-shooters. Two more flights like this and we're getting medals!"* |

### Шаг 3. Мини-босс и экстренный гиперпрыжок

| Триггер | Событие в игре | Реплика Ареса-2 (RU) | Реплика Ареса-2 (EN) |
|---|---|---|---|
| `tut_step3_boss_spawn` | Сверху выходит крупный передовой перехватчик с полоской HP | *«Рано обрадовался... На радаре жирная отметка. Крупный перехватчик! Щиты полные — жги по центру!»* | *"Spoke too soon... Massive radar signature. Heavy interceptor! Shields are full—light it up!"* |
| `tut_step3_boss_75` | HP босса падает ниже 75% | *«Отлично пошло! Его броня сыпется быстрее, чем моя самооценка на складе!»* | *"Looking good! Its armor is melting faster than my pride in storage!"* |
| `tut_step3_boss_50` | **Скриптовый перелом** на ~50% HP: босс заряжает мощный ЭМИ/лазерный залп и попадает по игроку | *«Стоп — он перегружает ядро! Уходи... Чёрт! Щиты в ноль, орудия выжгло!»* | *"Wait—it's overcharging its core! Evade— Damn! Shields offline, weapons fried!"* |
| `tut_step3_hyperjump` | Экран вспыхивает тревогой; «Авангард» искрит и уходит в экстренный прыжок | *«Главная шина горит! Врубаю слепой гиперпрыжок, пока нас не добили! Держись, курсант!»* | *"Main bus is frying! Triggering blind hyperjump before we're spaced! Hang on, cadet!"* |

---

## 4. Эпилог на космической станции (2 слайда)

После вспышки гиперпрыжка обучение завершается двумя короткими слайдами (кнопка **`Далее` / `Next`** → **`В бой!` / `To Battle!`**).

### Слайд 5 — Аварийный выход и буксировка
- **Визуал:** обгоревший, обесточенный «Авангард» дрейфует в пустоте; к нему подходят огни станционного буксира.
- **Спикер:** `АРЕС-2` / `ARES-2`
- **RU:** *«Связь есть? Мы живы... вроде бы. Нас выбросило на границе отдалённой орбитальной станции. Местные буксиры уже подцепили нашу консервную банку и тащат в ремонтный док.»*
- **EN:** *"Comms up? We're alive... mostly. Dropped out of hyperspace near a remote orbital station. Local tugboats already hooked our tin can and are towing us into drydock."*

### Слайд 6 — Пустой склад и пересадка на «Стриж-1»
- **Визуал:** док станции; побитый «Авангард» за лентой оцепления, а на стартовой площадке стоит маленький скромный кораблик «Стриж-1».
- **Спикер:** `АРЕС-2` / `ARES-2`
- **RU:** *«Плохие новости: на станции нет ни запчастей, ни ресурсов для „Авангарда“ — его законсервировали до лучших времён. Нас с тобой пересадили на старый добрый „Стриж-1“ с базовым бластером. Не кривись, зато летает! А на пушки покруче заработаешь в бою сам.»*
- **EN:** *"Bad news: the station has zero parts or resources to rebuild the 'Vanguard'—it's mothballed for now. They moved us into a beat-up 'Swift-1' with a basic blaster. Don't grimace—at least it flies! Want better guns? Earn them out there."*

---

## 5. Ключи локализации (`AppResources.resx` / `AppResources.en.resx`)

Готовая заготовка строковых ключей для переноса в ресурсные файлы проекта:

| Ключ | RU (`AppResources.resx`) | EN (`AppResources.en.resx`) |
|---|---|---|
| `Story_Speaker_Ares` | `АРЕС-2` | `ARES-2` |
| `Story_Btn_Next` | `ДАЛЕЕ` | `NEXT` |
| `Story_Btn_Skip` | `ПРОПУСТИТЬ` | `SKIP` |
| `Story_Btn_Launch` | `В БОЙ!` | `LAUNCH!` |
| `Story_Intro_1` | `Внимание, тревога периметра! Все эскадрильи отрезаны в соседнем секторе. Запускаю протокол «Последний в очереди»... Поздравляю, курсант: твоя капсула оказалась ближе всех к двери.` | `Perimeter alert! All squadrons are cut off in the next sector. Initiating 'Last in Line' protocol... Congrats, cadet: your cryo-pod was closest to the door.` |
| `Story_Intro_2` | `Я — Арес-2, бывший тактический ИИ крейсера, сосланный нянчить стажёров. Не смотри на меня так: да, я хотел на пенсию, а не лететь в космос с полусонным новичком.` | `I'm Ares-2, an ex-cruiser tactical AI exiled to babysit rookies. Don't look at me like that—I expected retirement, not babysitting a half-asleep cadet in deep space.` |
| `Story_Intro_3` | `Раз уж у нас ЧП, открываю опечатанный бокс. Полетишь на прототипе «Авангард»: усиленные пушки, свежие щиты, дури — на целый взвод. Только не поцарапай краску!` | `Since it's an emergency, I'm unsealing the restricted bay. You're flying the 'Vanguard' prototype: heavy cannons, fresh shields, firepower for a whole squad. Just don't scratch the paint!` |
| `Story_Intro_4` | `Шлюзы открыты, двигатели на полную. Сейчас проверим, не забыл ли ты в криосне, где у штурвала право и лево. Поехали!` | `Airlocks open, engines at full thrust. Let's check if cryo-sleep wiped your memory of left and right. Let's move!` |
| `Tut_Step1_Start` | `Проведи пальцем по экрану — маневровые струи откликаются мгновенно. Прогрей сопла, курсант.` | `Drag your finger across the screen—RCS thrusters respond instantly. Warm up those nozzles, cadet.` |
| `Tut_Step1_Moved` | `Неплохо, об обшивку шлюза не притёрся. Теперь проверь курсовые пушки на этом булыжнике впереди.` | `Not bad, didn't even scrape the airlock. Now test the main cannons on that rock ahead.` |
| `Tut_Step1_RockBroken` | `Бам! Вот это я понимаю — калибр! Признаюсь, в боевом кресле мне нравится куда больше, чем на складе.` | `Boom! Now that's firepower! Gotta admit, a combat cockpit beats warehouse duty any day.` |
| `Tut_Step2_Spawn` | `Так, секунду... Откуда здесь мишени? Сканер опознавания... Ох. Это не голограммы. Настоящие разведчики Роя!` | `Hold on... Who spawned targets here? Running IFF scan... Oh. Those aren't holograms. Real Swarm scouts!` |
| `Tut_Step2_CombatOn` | `Отменяю учебный лимит. Боевой режим активен — разбери эту мелочь на запчасти!` | `Training limiter off. Combat mode engaged—turn that junk into scrap!` |
| `Tut_Step2_Diver` | `Внимание, один пошёл на таран! Уводи «Авангард» в сторону!` | `Heads up, one is diving straight at us! Dodge sideways!` |
| `Tut_Step2_Cleared` | `Чисто! Ну ты посмотри на них — прилетели на прототип с пукалками. Ещё пара таких вылетов, и нам выпишут медаль!` | `All clear! Imagine rushing a prototype with pea-shooters. Two more flights like this and we're getting medals!` |
| `Tut_Step3_BossSpawn` | `Рано обрадовался... На радаре жирная отметка. Крупный перехватчик! Щиты полные — жги по центру!` | `Spoke too soon... Massive radar signature. Heavy interceptor! Shields are full—light it up!` |
| `Tut_Step3_Boss75` | `Отлично пошло! Его броня сыпется быстрее, чем моя самооценка на складе!` | `Looking good! Its armor is melting faster than my pride in storage!` |
| `Tut_Step3_Boss50` | `Стоп — он перегружает ядро! Уходи... Чёрт! Щиты в ноль, орудия выжгло!` | `Wait—it's overcharging its core! Evade— Damn! Shields offline, weapons fried!` |
| `Tut_Step3_Hyperjump` | `Главная шина горит! Врубаю слепой гиперпрыжок, пока нас не добили! Держись, курсант!` | `Main bus is frying! Triggering blind hyperjump before we're spaced! Hang on, cadet!` |
| `Story_Epilogue_1` | `Связь есть? Мы живы... вроде бы. Нас выбросило на границе отдалённой орбитальной станции. Местные буксиры уже подцепили нашу консервную банку и тащат в ремонтный док.` | `Comms up? We're alive... mostly. Dropped out of hyperspace near a remote orbital station. Local tugboats already hooked our tin can and are towing us into drydock.` |
| `Story_Epilogue_2` | `Плохие новости: на станции нет ни запчастей, ни ресурсов для «Авангарда» — его законсервировали до лучших времён. Нас с тобой пересадили на старый добрый «Стриж-1» с базовым бластером. Не кривись, зато летает! А на пушки покруче заработаешь в бою сам.` | `Bad news: the station has zero parts or resources to rebuild the 'Vanguard'—it's mothballed for now. They moved us into a beat-up 'Swift-1' with a basic blaster. Don't grimace—at least it flies! Want better guns? Earn them out there.` |
