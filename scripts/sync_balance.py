# -*- coding: utf-8 -*-
"""
Двусторонняя синхронизация баланса Star Invaders:
  - Режим по умолчанию (Excel-first): balance/csv/*.csv -> Resources/Balance/*.json -> balance/*.md
  - Режим --from-json: Resources/Balance/*.json -> balance/csv/*.csv + balance/*.md
"""

import argparse
import csv
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
JSON_DIR = ROOT / "SpaceInvaders" / "Resources" / "Balance"
BALANCE_DIR = ROOT / "balance"
CSV_DIR = BALANCE_DIR / "csv"

CSV_HEADERS = ["Id", "Раздел", "Параметр", "Значение", "Ед. изм.", "Статус", "Примечание"]


def load_json(name: str) -> dict:
    with (JSON_DIR / name).open("r", encoding="utf-8") as f:
        return json.load(f)


def save_json(name: str, data: dict) -> None:
    with (JSON_DIR / name).open("w", encoding="utf-8") as f:
        json.dump(data, f, ensure_ascii=False, indent=2)
        f.write("\n")


def get_path(data: dict, path: list):
    cur = data
    for key in path:
        cur = cur[key]
    return cur


def set_path(data: dict, path: list, value) -> None:
    cur = data
    for key in path[:-1]:
        cur = cur[key]
    cur[path[-1]] = value


def parse_typed(raw: str, current_val):
    s = raw.strip()
    if isinstance(current_val, bool):
        return s.lower() in ("1", "true", "да", "yes")
    if isinstance(current_val, int):
        return int(float(s.replace(",", ".")))
    if isinstance(current_val, float):
        return float(s.replace(",", "."))
    return s


def fmt_val(val) -> str:
    if isinstance(val, float):
        text = f"{val:.4f}".rstrip("0").rstrip(".")
        return text if text else "0"
    return str(val)


def read_csv_values(csv_path: Path) -> dict[str, str]:
    if not csv_path.exists():
        return {}
    result = {}
    with csv_path.open("r", encoding="utf-8-sig", newline="") as f:
        reader = csv.DictReader(f, delimiter=";")
        for row in reader:
            row_id = (row.get("Id") or "").strip()
            if row_id:
                result[row_id] = (row.get("Значение") or "").strip()
    return result


def write_csv(csv_path: Path, rows: list[list[str]]) -> None:
    csv_path.parent.mkdir(parents=True, exist_ok=True)
    with csv_path.open("w", encoding="utf-8-sig", newline="") as f:
        writer = csv.writer(f, delimiter=";")
        writer.writerow(CSV_HEADERS)
        for r in rows:
            writer.writerow(r)


def write_md(md_path: Path, title: str, intro: str, rows: list[list[str]], extra_sections: str = "") -> None:
    lines = [
        f"# {title}",
        "",
        intro,
        "",
        "> Редактировать можно прямо в Excel через CSV-файл, затем запустить `powershell -File scripts\\sync-balance.ps1`.",
        "",
    ]

    grouped: dict[str, list[list[str]]] = {}
    for row in rows:
        grouped.setdefault(row[1], []).append(row)

    for section, sec_rows in grouped.items():
        lines.append(f"## {section}")
        lines.append("")
        lines.append("| Параметр | Значение | Ед. изм. | Статус | Примечание | ID |")
        lines.append("|---|---|---|---|---|---|")
        for r in sec_rows:
            _, _, param, val, unit, status, note = r
            lines.append(f"| {param} | `{val}` | {unit} | {status} | {note} | `{r[0]}` |")
        lines.append("")

    if extra_sections:
        lines.append(extra_sections.rstrip())
        lines.append("")

    md_path.write_text("\n".join(lines), encoding="utf-8")


# Схемы соответствия полей JSON <-> строки CSV/MD
TIMING_FIELDS = [
    ("timing.dialog.chars_per_sec", "Диалоги и слайды", "Скорость печати в бою", ["dialogCharsPerSecond"], "симв/с", "В игре", "Реплики Ареса-2 в DialogController"),
    ("timing.intro.chars_per_sec", "Диалоги и слайды", "Скорость печати на слайдах", ["introDialogCharsPerSecond"], "симв/с", "В игре", "Интро и эпилог (IntroViewModel)"),
    ("timing.intro.next_delay", "Диалоги и слайды", "Задержка кнопки «Далее»", ["introNextButtonDelaySeconds"], "сек", "В игре", "Защита от случайного тапа на слайдах"),
    ("timing.dialog.hold", "Диалоги и слайды", "Длительность показа реплики", ["dialogHoldSeconds"], "сек", "В игре", "Базовое время после окончания печати"),
    ("timing.dialog.quiet_gap", "Диалоги и слайды", "Тихая пауза после реплики", ["quietGapSeconds"], "сек", "В игре", "Пауза без текста перед следующим этапом"),
    ("timing.flight.prompt_hold", "Этапы обучения", "Показ подсказки полёта", ["flightPromptHoldSeconds"], "сек", "В игре", "Шаг FlightCheck"),
    ("timing.hud.explain_hold", "Этапы обучения", "Показ подсказки HUD", ["hudExplainHoldSeconds"], "сек", "В игре", "Подсветка HP, щита и паузы"),
    ("timing.asteroid.warning_gap", "Этапы обучения", "Пауза перед астероидами", ["asteroidWarningGapSeconds"], "сек", "В игре", "Зазор после фразы перед включением пушек"),
    ("timing.rock.broken_hold", "Этапы обучения", "Пауза после астероидов", ["rockBrokenHoldSeconds"], "сек", "В игре", "Реплика после уничтожения пояса"),
    ("timing.wave1.cleared_delay", "Этапы обучения", "Пауза после 1-й волны", ["wave1ClearedDelaySeconds"], "сек", "В игре", "Перед 2-й волной с камикадзе"),
    ("timing.wave2.cleared_hold", "Этапы обучения", "Показ фразы после 2-й волны", ["wave2ClearedHoldSeconds"], "сек", "В игре", "Перед вылетом босса"),
    ("timing.wave2.cleared_gap", "Этапы обучения", "Зазор перед боссом", ["wave2ClearedGapSeconds"], "сек", "В игре", "Тихая пауза перед появлением босса"),
    ("timing.player.arrival", "Полёт, щит и пауза", "Анимация прилёта корабля", ["arrivalDurationSeconds"], "сек", "В игре", "Вылет снизу в начале боя"),
    ("timing.player.overshoot", "Полёт, щит и пауза", "Перелёт при торможении", ["arrivalOvershootOffsetY"], "px", "В игре", "Инерция прилёта корабля"),
    ("timing.pause.countdown_step", "Полёт, щит и пауза", "Шаг отсчёта 3-2-1", ["countdownStepDurationSeconds"], "сек", "В игре", "Длительность одной цифры после паузы"),
    ("timing.shield.regen_delay", "Полёт, щит и пауза", "Задержка регенерации щита", ["shieldRegenDelaySeconds"], "сек", "В игре", "Пауза после последнего урона"),
    ("timing.shield.regen_rate", "Полёт, щит и пауза", "Скорость зарядки щита", ["shieldRegenRatePerSecond"], "ед/с", "В игре", "Восстановление щита в секунду"),
    ("timing.player.invuln", "Полёт, щит и пауза", "Неуязвимость после урона", ["playerInvulnSeconds"], "сек", "В игре", "Защита от двойного попадания"),
    ("timing.flight.min_dist", "Полёт, щит и пауза", "Мин. дистанция проверки полёта", ["flightCheckMinDistance"], "px", "В игре", "Сколько нужно пролететь в шаге 1"),
    ("timing.flight.min_sec", "Полёт, щит и пауза", "Мин. время проверки полёта", ["flightCheckMinSeconds"], "сек", "В игре", "Сколько лететь после касания в шаге 1"),
    ("timing.boss.core_charge", "Босс и финал обучения", "Заряд ядра босса (фаза 3)", ["bossCoreChargeSeconds"], "сек", "В игре", "Время перед ударом ЭМИ"),
    ("timing.boss.emp_beam", "Босс и финал обучения", "Длительность ЭМИ-луча", ["bossEmpBeamSeconds"], "сек", "В игре", "Фиолетовый луч по игроку"),
    ("timing.boss.emp_shake", "Босс и финал обучения", "Тряска экрана от ЭМИ", ["bossEmpScreenShakeSeconds"], "сек", "В игре", "Длительность тряски камеры"),
    ("timing.boss.emp_hold", "Босс и финал обучения", "Показ реплики после ЭМИ", ["bossEmpPostHitHoldSeconds"], "сек", "В игре", "Реплика о выжженных системах"),
    ("timing.boss.emp_gap", "Босс и финал обучения", "Зазор перед гиперпрыжком", ["bossEmpPostHitGapSeconds"], "сек", "В игре", "Перед запуском гиперпрыжка"),
    ("timing.hyperjump.duration", "Босс и финал обучения", "Длительность гиперпрыжка", ["hyperjumpDurationSeconds"], "сек", "В игре", "До перехода на слайды эпилога"),
    ("timing.arcade.wave_delay", "Аркадный режим", "Пауза между волнами аркады", ["arcadeWaveDelaySeconds"], "сек", "В игре", "Задержка спавна следующей волны"),
]


SHIP_FIELDS = [
    ("ship.vanguard.max_hp", "Корабль «Авангард» (обучение)", "Прочность корпуса", ["vanguard", "maxHp"], "HP", "В игре", "Стартовый прототип в обучении"),
    ("ship.vanguard.max_shield", "Корабль «Авангард» (обучение)", "Ёмкость щита", ["vanguard", "maxShield"], "ед.", "В игре", "Силовой щит прототипа"),
    ("ship.vanguard.engine_lvl", "Корабль «Авангард» (обучение)", "Уровень двигателей", ["vanguard", "engineUpgradeLevel"], "ур.", "В игре", "Определяет множитель скорости"),
    ("ship.vanguard.base_speed", "Корабль «Авангард» (обучение)", "Базовая скорость", ["vanguard", "baseSpeed"], "px/с", "В игре", "Умножается на множитель двигателя"),
    ("ship.vanguard.fire_cd", "Корабль «Авангард» (обучение)", "Пауза между залпами", ["vanguard", "fireCooldownSeconds"], "сек", "В игре", "Парные миниганы"),
    ("ship.vanguard.bullet_dmg", "Корабль «Авангард» (обучение)", "Урон 1 пули", ["vanguard", "bulletDamage"], "ед.", "В игре", "За залп 2 пули"),
    ("ship.vanguard.bullet_speed", "Корабль «Авангард» (обучение)", "Скорость пули", ["vanguard", "bulletSpeed"], "px/с", "В игре", "Отрицательная = вверх"),
    ("ship.vanguard.barrels", "Корабль «Авангард» (обучение)", "Количество стволов", ["vanguard", "barrels"], "шт.", "В игре", "2 минигана"),
    ("ship.swift1.max_hp", "Корабль «Стриж-1» (аркада)", "Прочность корпуса", ["swift1", "maxHp"], "HP", "В игре", "Основной корабль после эпилога"),
    ("ship.swift1.max_shield", "Корабль «Стриж-1» (аркада)", "Ёмкость щита", ["swift1", "maxShield"], "ед.", "В игре", "Базовый щит без прокачки"),
    ("ship.swift1.engine_lvl", "Корабль «Стриж-1» (аркада)", "Уровень двигателей", ["swift1", "engineUpgradeLevel"], "ур.", "В игре", "Базовый 1-й уровень"),
    ("ship.swift1.base_speed", "Корабль «Стриж-1» (аркада)", "Базовая скорость", ["swift1", "baseSpeed"], "px/с", "В игре", "Базовая скорость корабля"),
    ("ship.swift1.fire_cd", "Корабль «Стриж-1» (аркада)", "Пауза между выстрелами", ["swift1", "fireCooldownSeconds"], "сек", "В игре", "Базовый курсовой бластер"),
    ("ship.swift1.bullet_dmg", "Корабль «Стриж-1» (аркада)", "Урон 1 выстрела", ["swift1", "bulletDamage"], "ед.", "В игре", "Базовый урон бластера"),
    ("ship.swift1.bullet_speed", "Корабль «Стриж-1» (аркада)", "Скорость пули", ["swift1", "bulletSpeed"], "px/с", "В игре", "Отрицательная = вверх"),
    ("ship.swift1.barrels", "Корабль «Стриж-1» (аркада)", "Количество стволов", ["swift1", "barrels"], "шт.", "В игре", "1 курсовой бластер"),
    ("engine.mult.1", "Множители двигателей", "Двигатель уровень 1", ["engineMultipliers", 0], "x", "В игре", "100% скорости"),
    ("engine.mult.2", "Множители двигателей", "Двигатель уровень 2", ["engineMultipliers", 1], "x", "В игре", "110% скорости"),
    ("engine.mult.3", "Множители двигателей", "Двигатель уровень 3", ["engineMultipliers", 2], "x", "В игре", "120% скорости (как у «Авангарда»)"),
    ("engine.mult.4", "Множители двигателей", "Двигатель уровень 4", ["engineMultipliers", 3], "x", "В игре", "130% скорости"),
    ("engine.mult.5", "Множители двигателей", "Двигатель уровень 5", ["engineMultipliers", 4], "x", "В игре", "145% скорости"),
]


ENEMY_FIELDS = [
    ("enemy.rock_big.hp", "Астероиды", "Большой астероид — HP", ["asteroidLarge", "hp"], "HP", "В игре", "Раскалывается при гибели"),
    ("enemy.rock_big.points", "Астероиды", "Большой астероид — очки", ["asteroidLarge", "points"], "очк.", "В игре", "Начисляются в BattleWorld"),
    ("enemy.rock_big.ram_dmg", "Астероиды", "Большой астероид — урон игроку", ["asteroidLarge", "ramDamage"], "ед.", "В игре", "При столкновении"),
    ("enemy.rock_big.self_ram", "Астероиды", "Большой астероид — урон себе", ["asteroidLarge", "selfRamDamage"], "ед.", "В игре", "При таране игрока"),
    ("enemy.rock_big.min_shards", "Астероиды", "Мин. осколков при расколе", ["asteroidLarge", "minShards"], "шт.", "В игре", "Вылетают веером"),
    ("enemy.rock_big.max_shards", "Астероиды", "Макс. осколков при расколе", ["asteroidLarge", "maxShards"], "шт.", "В игре", "Вылетают веером"),
    ("enemy.rock_small.hp", "Астероиды", "Малый астероид / осколок — HP", ["asteroidSmall", "hp"], "HP", "В игре", "Общее HP малых камней"),
    ("enemy.rock_small.points", "Астероиды", "Малый астероид — очки", ["asteroidSmall", "points"], "очк.", "В игре", "Очки за уничтожение"),
    ("enemy.rock_small.ram_dmg", "Астероиды", "Малый астероид — урон игроку", ["asteroidSmall", "ramDamage"], "ед.", "В игре", "Разрушается при столкновении"),
    ("enemy.scout.hp", "Дрон-разведчик (Scout)", "HP (обучение)", ["scout", "hp"], "HP", "В игре", "Базовая прочность в обучении"),
    ("enemy.scout.points", "Дрон-разведчик (Scout)", "Очки (обучение)", ["scout", "points"], "очк.", "В игре", "Начисляются за сбитие"),
    ("enemy.scout.bullet_speed", "Дрон-разведчик (Scout)", "Скорость плазмы", ["scout", "bulletSpeed"], "px/с", "В игре", "Полёт снаряда вниз"),
    ("enemy.scout.bullet_dmg", "Дрон-разведчик (Scout)", "Урон плазмы", ["scout", "bulletDamage"], "ед.", "В игре", "Попадание по игроку"),
    ("enemy.scout.shoot_min", "Дрон-разведчик (Scout)", "Мин. пауза стрельбы", ["scout", "shootMinSeconds"], "сек", "В игре", "Базовый интервал залпа"),
    ("enemy.scout.shoot_extra", "Дрон-разведчик (Scout)", "Случайная добавка к паузе", ["scout", "shootRandomExtraSeconds"], "сек", "В игре", "0..N сек поверх базовой паузы"),
    ("enemy.diver.hp", "Пикирующий камикадзе (Diver)", "HP (обучение)", ["diver", "hp"], "HP", "В игре", "Базовая прочность в обучении"),
    ("enemy.diver.points", "Пикирующий камикадзе (Diver)", "Очки (обучение)", ["diver", "points"], "очк.", "В игре", "Начисляются за сбитие"),
    ("enemy.diver.telegraph", "Пикирующий камикадзе (Diver)", "Длительность телеграфа", ["diver", "telegraphSeconds"], "сек", "В игре", "Пунктирная линия прицела"),
    ("enemy.diver.speed_base", "Пикирующий камикадзе (Diver)", "Базовая скорость пикирования", ["diver", "diveBaseSpeed"], "px/с", "В игре", "Рывок на игрока"),
    ("enemy.diver.speed_bonus", "Пикирующий камикадзе (Diver)", "Бонус скорости по колонке", ["diver", "diveColumnBonusSpeed"], "px/с", "В игре", "Вариативность между дронами"),
    ("enemy.diver.ram_dmg", "Пикирующий камикадзе (Diver)", "Урон тарана", ["diver", "ramDamage"], "ед.", "В игре", "При попадании по кораблю"),
    ("enemy.boss.hp", "Босс обучения (TutorialBoss)", "Полное HP босса", ["tutorialBoss", "hp"], "HP", "В игре", "3 стадии по полоске HP"),
    ("enemy.boss.points", "Босс обучения (TutorialBoss)", "Очки за босса", ["tutorialBoss", "points"], "очк.", "В игре", "Базовая награда"),
    ("enemy.boss.phase2_ratio", "Босс обучения (TutorialBoss)", "Порог 2-й стадии", ["tutorialBoss", "phase2HpRatio"], "доля", "В игре", "2/3 HP (2000 из 3000)"),
    ("enemy.boss.phase3_hp", "Босс обучения (TutorialBoss)", "Порог 3-й стадии (ЭМИ)", ["tutorialBoss", "phase3HpThreshold"], "HP", "В игре", "Неуязвимость и заряд ядра"),
    ("enemy.boss.speed1", "Босс обучения (TutorialBoss)", "Скорость маятника (фаза 1)", ["tutorialBoss", "phase1Speed"], "px/с", "В игре", "Горизонтальный патруль"),
    ("enemy.boss.speed2", "Босс обучения (TutorialBoss)", "Скорость маятника (фаза 2)", ["tutorialBoss", "phase2Speed"], "px/с", "В игре", "Ускоренный патруль"),
    ("enemy.boss.cd1", "Босс обучения (TutorialBoss)", "Интервал атак (фаза 1)", ["tutorialBoss", "phase1ShootCooldown"], "сек", "В игре", "Чередует 2 приёма"),
    ("enemy.boss.cd2", "Босс обучения (TutorialBoss)", "Интервал атак (фаза 2)", ["tutorialBoss", "phase2ShootCooldown"], "сек", "В игре", "Чередует 3 приёма"),
    ("enemy.boss.fan1_dmg", "Босс обучения (TutorialBoss)", "Урон веера (фаза 1)", ["tutorialBoss", "phase1FanDamage"], "ед.", "В игре", "3-лучевой залп"),
    ("enemy.boss.aim1_dmg", "Босс обучения (TutorialBoss)", "Урон крыльев (фаза 1)", ["tutorialBoss", "phase1AimedDamage"], "ед.", "В игре", "Парный прицельный залп"),
    ("enemy.boss.p2_dmg", "Босс обучения (TutorialBoss)", "Урон залпов (фаза 2)", ["tutorialBoss", "phase2Damage"], "ед.", "В игре", "Веер, дуплет, перекрёстный"),
    ("enemy.boss.emp_cap", "Босс обучения (TutorialBoss)", "Остаток HP игрока после ЭМИ", ["tutorialBoss", "empRemainHpCap"], "HP", "В игре", "Выжигает щит в 0 и режет HP"),
    ("enemy.hamster.hp", "Хомяк-попрыгун (HamsterHopper)", "Базовое HP", ["hamsterHopper", "hp"], "HP", "В игре", "Умножается на множитель сектора"),
    ("enemy.hamster.points", "Хомяк-попрыгун (HamsterHopper)", "Очки за сбитие", ["hamsterHopper", "points"], "очк.", "В игре", "Начисляются в BattleWorld"),
    ("enemy.hamster.width", "Хомяк-попрыгун (HamsterHopper)", "Ширина", ["hamsterHopper", "width"], "px", "В игре", "Логическая ширина спрайта и хитбокса"),
    ("enemy.hamster.height", "Хомяк-попрыгун (HamsterHopper)", "Высота", ["hamsterHopper", "height"], "px", "В игре", "Логическая высота спрайта и хитбокса"),
    ("enemy.hamster.first_layer", "Хомяк-попрыгун (HamsterHopper)", "Первый слой появления", ["hamsterHopper", "firstHamsterLayer"], "слой", "В игре", "Со 2-й зоны карты, слой 7"),
    ("enemy.hamster.later_chance", "Хомяк-попрыгун (HamsterHopper)", "Шанс на последующих волнах", ["hamsterHopper", "spawnChanceLaterWaves"], "доля", "В игре", "Первая волна сектора — гарантированно"),
    ("enemy.hamster.pelmeni_dmg", "Хомяк-попрыгун (HamsterHopper)", "Урон малого пельменя", ["hamsterHopper", "pelmeniDamage"], "ед.", "В игре", "Полёт по дуге в игрока"),
    ("enemy.hamster.pelmeni_flight", "Хомяк-попрыгун (HamsterHopper)", "Время полёта малого пельменя", ["hamsterHopper", "pelmeniFlightSeconds"], "сек", "В игре", "Дуга с гравитацией"),
    ("enemy.hamster.gravity", "Хомяк-попрыгун (HamsterHopper)", "Гравитация пельменя", ["hamsterHopper", "lobGravity"], "px/с²", "В игре", "Баллистическая траектория"),
    ("enemy.hamster.hop_duration", "Хомяк-попрыгун (HamsterHopper)", "Длительность прыжка", ["hamsterHopper", "hopDurationSeconds"], "сек", "В игре", "Прыжки между верхними насестами"),
    ("enemy.hamster.hop_arc", "Хомяк-попрыгун (HamsterHopper)", "Высота дуги прыжка", ["hamsterHopper", "hopArcHeight"], "px", "В игре", "Подъём над линией насеста"),
    ("enemy.hamster.perch_pause", "Хомяк-попрыгун (HamsterHopper)", "Пауза на насесте", ["hamsterHopper", "perchPauseSeconds"], "сек", "В игре", "Перед замахом"),
    ("enemy.hamster.windup", "Хомяк-попрыгун (HamsterHopper)", "Замах перед атакой", ["hamsterHopper", "attackWindupSeconds"], "сек", "В игре", "Надувает щёки перед броском или кражей"),
    ("enemy.hamster.steal", "Хомяк-попрыгун (HamsterHopper)", "Кража из кошелька", ["hamsterHopper", "stealTokens"], "жетоны", "В игре", "Один раз за жизнь, затем побег"),
    ("enemy.hamster.flee", "Хомяк-попрыгун (HamsterHopper)", "Окно побега с добычей", ["hamsterHopper", "fleeSeconds"], "сек", "В игре", "Убей до истечения — жетоны вернутся"),
    ("enemy.matryona.hp", "Матрёна-Пельменница (MatryonaBoss)", "Базовое HP босса", ["matryonaBoss", "hp"], "HP", "В игре", "Слой 12; растёт на кругах"),
    ("enemy.matryona.points", "Матрёна-Пельменница (MatryonaBoss)", "Базовые очки", ["matryonaBoss", "points"], "очк.", "В игре", "Как у прежнего босса на 12-м слое"),
    ("enemy.matryona.width", "Матрёна-Пельменница (MatryonaBoss)", "Ширина", ["matryonaBoss", "width"], "px", "В игре", "Логическая ширина спрайта и хитбокса"),
    ("enemy.matryona.height", "Матрёна-Пельменница (MatryonaBoss)", "Высота", ["matryonaBoss", "height"], "px", "В игре", "Логическая высота спрайта и хитбокса"),
    ("enemy.matryona.layer", "Матрёна-Пельменница (MatryonaBoss)", "Слой босса", ["matryonaBoss", "bossLayer"], "слой", "В игре", "Заменяет прежнего босса только здесь"),
    ("enemy.matryona.phase2_ratio", "Матрёна-Пельменница (MatryonaBoss)", "Порог второй фазы", ["matryonaBoss", "phase2HpRatio"], "доля", "В игре", "Ниже 55% HP"),
    ("enemy.matryona.dwell1", "Матрёна-Пельменница (MatryonaBoss)", "Пауза между прыжками (фаза 1)", ["matryonaBoss", "phase1JumpDwellSeconds"], "сек", "В игре", "Перед следующим прыжком"),
    ("enemy.matryona.dwell2", "Матрёна-Пельменница (MatryonaBoss)", "Пауза между прыжками (фаза 2)", ["matryonaBoss", "phase2JumpDwellSeconds"], "сек", "В игре", "Прыгает чаще"),
    ("enemy.matryona.jump_time", "Матрёна-Пельменница (MatryonaBoss)", "Длительность прыжка", ["matryonaBoss", "jumpDurationSeconds"], "сек", "В игре", "Полёт между насестами"),
    ("enemy.matryona.jump_arc", "Матрёна-Пельменница (MatryonaBoss)", "Высота дуги прыжка", ["matryonaBoss", "jumpArcHeight"], "px", "В игре", "Подъём кастрюли над насестом"),
    ("enemy.matryona.throw1", "Матрёна-Пельменница (MatryonaBoss)", "Интервал броска (фаза 1)", ["matryonaBoss", "phase1ThrowIntervalSeconds"], "сек", "В игре", "Один крупный пельмень"),
    ("enemy.matryona.throw2", "Матрёна-Пельменница (MatryonaBoss)", "Интервал броска (фаза 2)", ["matryonaBoss", "phase2ThrowIntervalSeconds"], "сек", "В игре", "Бросает чаще"),
    ("enemy.matryona.big_hp", "Матрёна-Пельменница (MatryonaBoss)", "Прочность крупного пельменя", ["matryonaBoss", "bigPelmeniHp"], "HP", "В игре", "Можно сбить до деления"),
    ("enemy.matryona.big_dmg", "Матрёна-Пельменница (MatryonaBoss)", "Урон крупного пельменя", ["matryonaBoss", "bigPelmeniDamage"], "ед.", "В игре", "Попадание по игроку"),
    ("enemy.matryona.big_flight", "Матрёна-Пельменница (MatryonaBoss)", "Время полёта крупного пельменя", ["matryonaBoss", "bigPelmeniFlightSeconds"], "сек", "В игре", "В конце полёта делится, если цел"),
    ("enemy.matryona.small_count", "Матрёна-Пельменница (MatryonaBoss)", "Число мелких пельменей", ["matryonaBoss", "smallPelmeniCount"], "шт.", "В игре", "Веер после деления"),
    ("enemy.matryona.small_dmg", "Матрёна-Пельменница (MatryonaBoss)", "Урон малого пельменя босса", ["matryonaBoss", "smallPelmeniDamage"], "ед.", "В игре", "Осколки крупного пельменя"),
    ("enemy.matryona.summon_count", "Матрёна-Пельменница (MatryonaBoss)", "Хомячат при переходе во 2-ю фазу", ["matryonaBoss", "summonCount"], "шт.", "В игре", "Один раз за бой"),
    ("enemy.matryona.summon_hp", "Матрёна-Пельменница (MatryonaBoss)", "Базовое HP хомячонка-поварёнка", ["matryonaBoss", "summonHp"], "HP", "В игре", "Умножается на множитель слоя"),
    ("enemy.matryona.summon_points", "Матрёна-Пельменница (MatryonaBoss)", "Очки за хомячонка", ["matryonaBoss", "summonPoints"], "очк.", "В игре", "Начисляются за сбитие"),
    ("enemy.matryona.summon_dmg", "Матрёна-Пельменница (MatryonaBoss)", "Урон пельменя хомячонка", ["matryonaBoss", "summonPelmeniDamage"], "ед.", "В игре", "Маленькие тоже умеют красть жетоны"),
]


WAVE_FIELDS = [
    ("wave.tut.w1_count", "Волны обучения", "Стартовых врагов в волне 1", ["tutorial", "wave1InitialCount"], "шт.", "В игре", "4 разведчика"),
    ("wave.tut.w2_count", "Волны обучения", "Стартовых врагов в волне 2", ["tutorial", "wave2InitialCount"], "шт.", "В игре", "2 разведчика + 2 камикадзе"),
    ("wave.tut.reinf_ratio", "Волны обучения", "Порог вызова подкрепления", ["tutorial", "reinforcementKilledRatio"], "доля", "В игре", "0.70 = при >=70% убитых"),
    ("wave.tut.big_rocks", "Волны обучения", "Больших астероидов на старте", ["tutorial", "initialBigAsteroids"], "шт.", "В игре", "Этап AsteroidTest"),
    ("wave.tut.small_rocks", "Волны обучения", "Малых астероидов на старте", ["tutorial", "initialSmallAsteroids"], "шт.", "В игре", "Этап AsteroidTest"),
    ("wave.arc.base_scouts", "Бесконечный режим", "Базовое число разведчиков", ["arcade", "baseScouts"], "шт.", "В игре", "+1 за каждую волну до лимита"),
    ("wave.arc.max_scouts", "Бесконечный режим", "Максимум разведчиков в волне", ["arcade", "maxScouts"], "шт.", "В игре", "Потолок разведчиков"),
    ("wave.arc.scout_hp", "Бесконечный режим", "Базовое HP разведчика в аркаде", ["arcade", "scoutBaseHp"], "HP", "В игре", "На 1-й волне"),
    ("wave.arc.scout_hp_step", "Бесконечный режим", "Прирост HP каждые 2 волны", ["arcade", "scoutHpPerTwoWaves"], "HP", "В игре", "Рост сложности"),
    ("wave.arc.scout_pts", "Бесконечный режим", "Очки за разведчика в аркаде", ["arcade", "scoutPoints"], "очк.", "В игре", "За сбитие в аркаде"),
    ("wave.arc.diver_start", "Бесконечный режим", "С какой волны идут камикадзе", ["arcade", "diverStartWave"], "волна", "В игре", "Появляются со 2-й волны"),
    ("wave.arc.max_divers", "Бесконечный режим", "Максимум камикадзе в волне", ["arcade", "maxDivers"], "шт.", "В игре", "Потолок пикирующих"),
    ("wave.arc.diver_hp", "Бесконечный режим", "HP камикадзе в аркаде", ["arcade", "diverHp"], "HP", "В игре", "Прочность камикадзе"),
    ("wave.arc.diver_pts", "Бесконечный режим", "Очки за камикадзе в аркаде", ["arcade", "diverPoints"], "очк.", "В игре", "За сбитие в аркаде"),
]


def sync_file(json_name: str, csv_name: str, md_name: str, title: str, intro: str, fields: list, from_json: bool, extra_md_fn=None):
    data = load_json(json_name)
    csv_path = CSV_DIR / csv_name

    if not from_json:
        csv_vals = read_csv_values(csv_path)
        changed = False
        for row_id, _, _, path, _, _, _ in fields:
            if row_id in csv_vals and csv_vals[row_id] != "":
                cur = get_path(data, path)
                new_val = parse_typed(csv_vals[row_id], cur)
                if new_val != cur:
                    set_path(data, path, new_val)
                    changed = True
        if changed:
            save_json(json_name, data)

    rows = []
    for row_id, section, param, path, unit, status, note in fields:
        val = get_path(data, path)
        rows.append([row_id, section, param, fmt_val(val), unit, status, note])

    extra_rows_for_csv = []
    extra_md = ""
    if extra_md_fn is not None:
        extra_rows_for_csv, extra_md = extra_md_fn(data, from_json, csv_path)

    write_csv(csv_path, rows + extra_rows_for_csv)
    write_md(BALANCE_DIR / md_name, title, intro, rows, extra_md)


def ships_extra(data: dict, from_json: bool, csv_path: Path):
    csv_vals = {} if from_json else read_csv_values(csv_path)
    if not from_json and csv_vals:
        changed = False
        for w in data.get("plannedWeapons", []):
            wid = w["id"]
            for field, key in [("dmg", "damage"), ("cd", "cooldown"), ("proj", "projectiles"), ("price", "price")]:
                rid = f"weapon.{wid}.{field}"
                if rid in csv_vals and csv_vals[rid] != "":
                    nv = parse_typed(csv_vals[rid], w[key])
                    if nv != w[key]:
                        w[key] = nv
                        changed = True
        if changed:
            save_json("ships_and_weapons.json", data)

    extra_rows = []
    lines = ["## Сводный расчёт DPS (выстрелов и урона в секунду)", "", "| Корабль / Оружие | Стволы | Урон | Пауза (сек) | Расчётный DPS | Цена | Статус |", "|---|---|---|---|---|---|---|"]
    for key, label in [("vanguard", "Прототип «Авангард»"), ("swift1", "«Стриж-1» (базовый)")]:
        s = data[key]
        dps = (s["bulletDamage"] * s["barrels"]) / max(0.01, s["fireCooldownSeconds"])
        lines.append(f"| {label} | {s['barrels']} | `{fmt_val(s['bulletDamage'])}` | `{fmt_val(s['fireCooldownSeconds'])}` | **`{dps:.1f}`** | `0` | В игре |")

    for w in data.get("plannedWeapons", []):
        wid = w["id"]
        dps = (w["damage"] * w["projectiles"]) / max(0.01, w["cooldown"])
        st = "В игре" if w["price"] == 0 else "План"
        lines.append(f"| {w['name']} | {w['projectiles']} | `{fmt_val(w['damage'])}` | `{fmt_val(w['cooldown'])}` | **`{dps:.1f}`** | `{w['price']}` | {st} |")
        extra_rows.append([f"weapon.{wid}.dmg", "Оружие (план)", f"{w['name']} — урон", fmt_val(w["damage"]), "ед.", st, "За выстрел/снаряд"])
        extra_rows.append([f"weapon.{wid}.cd", "Оружие (план)", f"{w['name']} — пауза", fmt_val(w["cooldown"]), "сек", st, "Интервал стрельбы"])
        extra_rows.append([f"weapon.{wid}.price", "Оружие (план)", f"{w['name']} — цена", fmt_val(w["price"]), "кредиты", st, "Магазин Ангара"])

    return extra_rows, "\n".join(lines)


def enemies_extra(data: dict, from_json: bool, csv_path: Path):
    csv_vals = {} if from_json else read_csv_values(csv_path)
    if not from_json and csv_vals:
        changed = False
        for e in data.get("plannedEnemies", []):
            eid = e["id"]
            for field, key in [("hp", "hp"), ("dmg", "damage"), ("pts", "points")]:
                rid = f"enemy.plan.{eid}.{field}"
                if rid in csv_vals and csv_vals[rid] != "":
                    nv = parse_typed(csv_vals[rid], e[key])
                    if nv != e[key]:
                        e[key] = nv
                        changed = True
        if changed:
            save_json("enemies_and_bosses.json", data)

    extra_rows = []
    lines = ["## Плановый бестиарий и боссы кампании `[План]`", "", "| Враг / Босс | HP | Урон | Очки | Особенность |", "|---|---|---|---|---|"]
    for e in data.get("plannedEnemies", []):
        eid = e["id"]
        lines.append(f"| {e['name']} | `{fmt_val(e['hp'])}` | `{fmt_val(e['damage'])}` | `{e['points']}` | {e['note']} |")
        extra_rows.append([f"enemy.plan.{eid}.hp", "Плановый бестиарий", f"{e['name']} — HP", fmt_val(e["hp"]), "HP", "План", e["note"]])
        extra_rows.append([f"enemy.plan.{eid}.dmg", "Плановый бестиарий", f"{e['name']} — урон", fmt_val(e["damage"]), "ед.", "План", e["note"]])
        extra_rows.append([f"enemy.plan.{eid}.pts", "Плановый бестиарий", f"{e['name']} — очки", fmt_val(e["points"]), "очк.", "План", e["note"]])

    return extra_rows, "\n".join(lines)


def waves_extra(data: dict, from_json: bool, csv_path: Path):
    csv_vals = {} if from_json else read_csv_values(csv_path)
    if not from_json and csv_vals:
        changed = False
        for d in data.get("plannedDrops", []):
            did = d["id"]
            rid = f"drop.{did}.chance"
            if rid in csv_vals and csv_vals[rid] != "":
                nv = parse_typed(csv_vals[rid], d["chancePercent"])
                if nv != d["chancePercent"]:
                    d["chancePercent"] = nv
                    changed = True
            rid_amt = f"drop.{did}.amount"
            if rid_amt in csv_vals and csv_vals[rid_amt] != "":
                if csv_vals[rid_amt] != d["amount"]:
                    d["amount"] = csv_vals[rid_amt]
                    changed = True
        if changed:
            save_json("waves_and_drops.json", data)

    extra_rows = []
    lines = ["## Шансы выпадения жетонов и бонусов `[План]`", "", "| Предмет / Бонус | Источник | Шанс (%) | Количество / Эффект |", "|---|---|---|---|"]
    for d in data.get("plannedDrops", []):
        did = d["id"]
        lines.append(f"| {d['name']} | {d['source']} | `{fmt_val(d['chancePercent'])}%` | `{d['amount']}` |")
        extra_rows.append([f"drop.{did}.chance", "Шансы выпадения (план)", f"{d['name']} — шанс", fmt_val(d["chancePercent"]), "%", "План", d["source"]])
        extra_rows.append([f"drop.{did}.amount", "Шансы выпадения (план)", f"{d['name']} — кол-во", d["amount"], "ед.", "План", d["source"]])

    return extra_rows, "\n".join(lines)


def sync_economy(from_json: bool):
    data = load_json("economy_and_upgrades.json")
    csv_path = CSV_DIR / "economy_and_upgrades.csv"
    csv_vals = {} if from_json else read_csv_values(csv_path)

    rew_fields = [
        ("econ.reward.tutorial", "Награды в жетонах [План]", "Прохождение обучения", ["plannedRewards", "tutorialCompletionCredits"], "жетоны", "План", "Обучение — отдельный режим: ни дропа, ни жетонов"),
        ("econ.reward.wave_base", "Награды в жетонах [План]", "База за зачищенную волну", ["plannedRewards", "arcadeWaveClearBaseCredits"], "жетоны", "План", "Фикс за каждую волну"),
        ("econ.reward.wave_bonus", "Награды в жетонах [План]", "Прибавка за номер волны", ["plannedRewards", "arcadeWaveBonusPerWave"], "жетоны", "План", "Умножается на номер волны в секторе"),
        ("econ.reward.boss", "Награды в жетонах [План]", "Награда за босса", ["plannedRewards", "bossKillCredits"], "жетоны", "План", "Сразу в кошелёк, без падающих жетонов"),
    ]

    if not from_json and csv_vals:
        changed = False
        for rid, _, _, path, _, _, _ in rew_fields:
            if rid in csv_vals and csv_vals[rid] != "":
                cur = get_path(data, path)
                nv = parse_typed(csv_vals[rid], cur)
                if nv != cur:
                    set_path(data, path, nv)
                    changed = True
        for up in data.get("plannedUpgrades", []):
            uid = up["id"]
            for i in range(len(up["prices"])):
                rid_p = f"econ.up.{uid}.lvl{i+1}.price"
                if rid_p in csv_vals and csv_vals[rid_p] != "":
                    nv = parse_typed(csv_vals[rid_p], up["prices"][i])
                    if nv != up["prices"][i]:
                        up["prices"][i] = nv
                        changed = True
                rid_v = f"econ.up.{uid}.lvl{i+1}.val"
                if rid_v in csv_vals and csv_vals[rid_v] != "":
                    if csv_vals[rid_v] != up["levels"][i]:
                        up["levels"][i] = csv_vals[rid_v]
                        changed = True
        for item in data.get("plannedShopItems", []):
            rid_p = f"econ.item.{item['id']}.price"
            if rid_p in csv_vals and csv_vals[rid_p] != "":
                nv = parse_typed(csv_vals[rid_p], item["price"])
                if nv != item["price"]:
                    item["price"] = nv
                    changed = True
        if changed:
            save_json("economy_and_upgrades.json", data)

    rows = []
    for rid, section, param, path, unit, status, note in rew_fields:
        rows.append([rid, section, param, fmt_val(get_path(data, path)), unit, status, note])

    extra_rows = []
    md_lines = ["## Магазин станций: ветки прокачки по уровням `1 → 5` `[План]`", "", "| Ветка | Ур. 1 | Ур. 2 | Ур. 3 | Ур. 4 | Ур. 5 | Цены (1→5) | Ед. изм. |", "|---|---|---|---|---|---|---|---|"]
    for up in data.get("plannedUpgrades", []):
        uid = up["id"]
        lvls = " | ".join(f"`{v}`" for v in up["levels"])
        prices = " / ".join(str(p) for p in up["prices"])
        md_lines.append(f"| {up['name']} | {lvls} | `{prices}` | {up['unit']} |")
        for i in range(len(up["prices"])):
            extra_rows.append([f"econ.up.{uid}.lvl{i+1}.val", up["name"], f"Уровень {i+1} — значение", up["levels"][i], up["unit"], "План", "Параметр прокачки"])
            extra_rows.append([f"econ.up.{uid}.lvl{i+1}.price", up["name"], f"Уровень {i+1} — цена", str(up["prices"][i]), "жетоны", "План", "Стоимость улучшения"])

    shop_items = data.get("plannedShopItems", [])
    if shop_items:
        md_lines += ["", "## Магазин станций: разовые товары `[План]`", "", "| Товар | Цена | Особенность |", "|---|---|---|"]
        for item in shop_items:
            md_lines.append(f"| {item['name']} | `{item['price']}` | {item['note']} |")
            extra_rows.append([f"econ.item.{item['id']}.price", "Разовые товары", f"{item['name']} — цена", str(item["price"]), "жетоны", "План", item["note"]])

    write_csv(csv_path, rows + extra_rows)
    write_md(
        BALANCE_DIR / "economy-and-upgrades.md",
        "Экономика забега, жетоны и магазин станций",
        "Награды жетонами, шесть веток прокачки и разовые товары магазина на «Станции передышки» для Этапа 11 (`v0.7`).",
        rows,
        "\n".join(md_lines),
    )


def write_readme() -> None:
    content = """# Баланс и цифры игры (`Star Invaders`)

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
   powershell -ExecutionPolicy Bypass -File scripts\\sync-balance.ps1
   ```
   Скрипт обновит JSON-конфиги игры в `SpaceInvaders/Resources/Balance/` и пересоберёт все `.md`-таблицы в `balance/`.
"""
    (BALANCE_DIR / "README.md").write_text(content, encoding="utf-8")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--from-json", action="store_true", help="Сгенерировать CSV и MD из JSON без чтения CSV")
    args = parser.parse_args()

    BALANCE_DIR.mkdir(parents=True, exist_ok=True)
    CSV_DIR.mkdir(parents=True, exist_ok=True)

    sync_file("timings.json", "timings.csv", "timings.md", "Тайминги игры и этапов", "Все длительности, задержки, перезарядка щита и паузы этапов.", TIMING_FIELDS, args.from_json)
    sync_file("ships_and_weapons.json", "ships_and_weapons.csv", "ships-and-weapons.md", "Корабли, двигатели и оружие", "Характеристики кораблей, множители двигателей и расчёт DPS.", SHIP_FIELDS, args.from_json, ships_extra)
    sync_file("enemies_and_bosses.json", "enemies_and_bosses.csv", "enemies-and-bosses.md", "Враги и боссы", "Здоровье, скорость, урон и очки текущих и плановых врагов.", ENEMY_FIELDS, args.from_json, enemies_extra)
    sync_file("waves_and_drops.json", "waves_and_drops.csv", "waves-and-drops.md", "Волны и шансы выпадения", "Параметры волн обучения, формулы бесконечного режима и шансы выпадения жетонов из противников.", WAVE_FIELDS, args.from_json, waves_extra)
    sync_economy(args.from_json)
    write_readme()
    print("Balance sync completed successfully.")


if __name__ == "__main__":
    main()
