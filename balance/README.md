# Баланс и цифры игры (`Star Invaders`)

Эта папка — **удобный справочник всех игровых чисел** (тайминги, прочность, урон, DPS, волны, цены в магазине станций и шансы выпадения).

Все актуальные параметры (`Статус: В игре`) здесь **синхронизированы** с JSON-конфигами игры в [`SpaceInvaders/Resources/Balance/`](../SpaceInvaders/Resources/Balance/): игра при запуске читает реальные цифры прямо из тех же конфигов.

> **Плановые таблицы (`[План]`):** финальные целевые цифры для вех `v0.7–v1.0` (жетоны забега и 6 веток магазина станций, 5 пушек с Рельсотроном, 7 угроз + 3 элитные модели + 4 босса и 16 накапливаемых модулей) зафиксированы в [`docs/roadmap.md`](../docs/roadmap.md) и [`AGENTS/specs/`](../AGENTS/specs/README.md); плановые разделы JSON/CSV здесь синхронизируются на старте вех `v0.7–v0.9`.

---

## Разделы

| Документ (Markdown) | Таблица для Excel (CSV) | Что внутри |
|---|---|---|
| [`timings.md`](timings.md) | [`csv/timings.csv`](csv/timings.csv) | Скорость диалогов, паузы этапов обучения, прилёт, отсчёт `3-2-1`, щит, ЭМИ, гиперпрыжок |
| [`ships-and-weapons.md`](ships-and-weapons.md) | [`csv/ships_and_weapons.csv`](csv/ships_and_weapons.csv) | «Авангард», «Стриж-1», множители двигателей `1..5`, урон, скорострельность, DPS и плановое оружие |
| [`enemies-and-bosses.md`](enemies-and-bosses.md) | [`csv/enemies_and_bosses.csv`](csv/enemies_and_bosses.csv) | HP, скорость, урон и очки астероидов, разведчика, камикадзе, босса и планового бестиария |
| [`waves-and-drops.md`](waves-and-drops.md) | [`csv/waves_and_drops.csv`](csv/waves_and_drops.csv) | Состав волн обучения и аркады, формулы масштабирования и шансы выпадения лута `[План]` |
| [`economy-and-upgrades.md`](economy-and-upgrades.md) | [`csv/economy_and_upgrades.csv`](csv/economy_and_upgrades.csv) | Награды жетонами, 6 веток прокачки и разовые товары магазина станций `[План]` |

---

## Как удобно менять баланс в Excel

1. Открой любой файл из [`csv/`](csv/) в Excel (кодировка UTF-8 с BOM, разделитель `;`).
2. Меняй нужные цифры в колонке **`Значение`** и сохрани CSV.
3. Запусти синхронизацию одной командой:
   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts\sync-balance.ps1
   ```
   Скрипт обновит JSON-конфиги игры в `SpaceInvaders/Resources/Balance/` и пересоберёт все `.md`-таблицы в `balance/`.
