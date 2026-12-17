# -*- coding: utf-8 -*-
"""
Автосинхронизация и проверка актуальности документации Star Invaders из кода.

Источники правды:
  - version.json, SpaceInvaders/Models/GameConfig.cs, AndroidManifest.xml
  - SpaceInvaders/SpaceInvaders.csproj (версии NuGet)
  - SpaceInvaders/App.xaml.cs (DI), SpaceInvaders/AppShell.xaml.cs (маршруты)
  - SpaceInvaders/Models/GameDraft.cs (версия схемы), DebugMoment.cs (чекпоинты)
  - Дерево классов SpaceInvaders/, SpaceInvaders.Android/, SpaceInvaders.Tests/ ([TestMethod])
  - SpaceInvaders/Resources/Balance/*.json (характеристики для docs/wiki.md и сверка balance/*.md)

Использование:
  python scripts/sync_docs.py                # обновить AUTO-DOCS блоки и проверить целостность
  python scripts/sync_docs.py --check        # только проверка (0 правок, выход != 0 при расхождениях)
  python scripts/sync_docs.py --list-changed # обновить и вывести пути изменённых файлов
"""

from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path
from typing import Dict, List, Optional, Tuple

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent.parent

# Импортируем описания полей баланса из sync_balance.py без дублирования
sys.path.insert(0, str(Path(__file__).resolve().parent))
try:
    import sync_balance  # type: ignore
except ImportError:
    sync_balance = None

SKIP_DIRS = {".git", "bin", "obj", ".vs", ".mnemon", "packages", "TestResults", "NuGet", "out"}

PACKAGE_PURPOSES = {
    "Xamarin.Forms": "UI-фреймворк (стек XF5, не обновлять)",
    "Xamarin.Essentials": "Preferences, жизненный цикл, файлы",
    "SkiaSharp.Views.Forms": "Игровой холст `SKCanvasView` и 2D-рендер",
    "CommunityToolkit.Mvvm": "`ObservableObject`, `[ObservableProperty]`, команды",
    "Microsoft.Extensions.DependencyInjection": "DI-контейнер в `App.xaml.cs`",
    "sqlite-net-pcl": "Локальная БД SQLite (`ScoreRecord`, `GameDraft`, `GameSetting`)",
    "SQLitePCLRaw.bundle_green": "Нативный SQLite-драйвер под Android и `net8.0`",
}

OBSOLETE_PATHS = (
    "docs/plan.md",
    "docs/changelog-v0.1.md",
    "docs/future-design.md",
    "docs/git-workflow.md",
    "AGENTS/specs/dev-menu.md",
    "AGENTS/specs/v0.65-tz-closure.md",
)


def read_text(path: Path) -> str:
    return path.read_text(encoding="utf-8-sig")


def detect_newline(raw: str) -> str:
    return "\r\n" if "\r\n" in raw else "\n"


def write_text_preserve_eol(path: Path, content: str, eol: str) -> None:
    normalized = content.replace("\r\n", "\n").replace("\r", "\n")
    if eol == "\r\n":
        normalized = normalized.replace("\n", "\r\n")
    with path.open("w", encoding="utf-8", newline="") as f:
        f.write(normalized)


def fmt_num(val) -> str:
    if isinstance(val, float):
        if abs(val - round(val)) < 1e-6:
            return str(int(round(val)))
        return f"{val:.4f}".rstrip("0").rstrip(".")
    return str(val)


def collect_code_facts() -> dict:
    # 1. Версия из version.json, GameConfig.cs и AndroidManifest.xml
    ver_data = json.loads(read_text(ROOT / "version.json"))
    chat = int(ver_data["chat"])
    build = int(ver_data["build"])
    ver_name = f"0.{chat}0{build}"
    ver_code = chat * 10000 + build

    game_cfg_text = read_text(ROOT / "SpaceInvaders" / "Models" / "GameConfig.cs")
    m_app_ver = re.search(r'AppVersion\s*=\s*"([^"]+)"', game_cfg_text)
    app_version = m_app_ver.group(1) if m_app_ver else ""

    manifest_text = read_text(ROOT / "SpaceInvaders.Android" / "Properties" / "AndroidManifest.xml")
    m_mver = re.search(r'android:versionName="([^"]+)"', manifest_text)
    m_mcode = re.search(r'android:versionCode="(\d+)"', manifest_text)
    manifest_ver = m_mver.group(1) if m_mver else ""
    manifest_code = int(m_mcode.group(1)) if m_mcode else -1

    # 2. NuGet-пакеты из SpaceInvaders.csproj
    csproj_text = read_text(ROOT / "SpaceInvaders" / "SpaceInvaders.csproj")
    packages = re.findall(r'<PackageReference\s+Include="([^"]+)"\s+Version="([^"]+)"', csproj_text)

    # 3. Версия схемы GameDraft и число DEV-чекпоинтов
    draft_text = read_text(ROOT / "SpaceInvaders" / "Models" / "GameDraft.cs")
    m_schema = re.search(r"CurrentSchemaVersion\s*=\s*(\d+)", draft_text)
    m_min_schema = re.search(r"MinSupportedSchemaVersion\s*=\s*(\d+)", draft_text)
    draft_schema = int(m_schema.group(1)) if m_schema else 1
    draft_min_schema = int(m_min_schema.group(1)) if m_min_schema else 1

    debug_moment_text = read_text(ROOT / "SpaceInvaders" / "Models" / "DebugMoment.cs")
    debug_checkpoints = len(re.findall(r"\bnew\s+DebugMomentInfo\b", debug_moment_text))

    # 4. DI из App.xaml.cs и маршруты из AppShell.xaml.cs
    app_cs = read_text(ROOT / "SpaceInvaders" / "App.xaml.cs")
    singletons: List[str] = []
    for m in re.finditer(r"services\.(?:Add|TryAdd)Singleton<([^,>]+)(?:,\s*([^>]+))?>\s*\(([^)]*)\)", app_cs):
        iface = m.group(1).strip()
        impl = (m.group(2) or "").strip()
        arg = (m.group(3) or "").strip()
        if impl:
            singletons.append(f"`{iface}` → `{impl}`")
        elif arg:
            singletons.append(f"`{iface}` (`{arg}`)")
        else:
            singletons.append(f"`{iface}`")
    transients = [f"`{m.group(1).strip()}`" for m in re.finditer(r"services\.AddTransient<([^>]+)>", app_cs)]

    shell_cs = read_text(ROOT / "SpaceInvaders" / "AppShell.xaml.cs")
    routes = [f"`{m.group(1)}` → `{m.group(2)}`" for m in re.finditer(r'Routing\.RegisterRoute\(\s*"([^"]+)"\s*,\s*typeof\(([^)]+)\)\s*\)', shell_cs)]

    # 5. Файлы слоёв приложения
    si_dir = ROOT / "SpaceInvaders"
    android_dir = ROOT / "SpaceInvaders.Android"

    def list_cs(folder: Path) -> List[str]:
        if not folder.exists():
            return []
        return sorted(f.stem for f in folder.glob("*.cs"))

    def list_controls(folder: Path) -> List[str]:
        if not folder.exists():
            return []
        names = set()
        for f in folder.iterdir():
            if not f.is_file():
                continue
            if f.name.endswith(".xaml"):
                names.add(f.stem)
            elif f.suffix == ".cs" and not f.name.endswith(".xaml.cs"):
                names.add(f.stem)
        return sorted(names)

    def list_views(folder: Path) -> List[str]:
        if not folder.exists():
            return []
        return sorted(f.stem for f in folder.glob("*.xaml"))

    android_files = sorted(
        [
            *[f.stem for f in android_dir.glob("*.cs")],
            *[f"Services/{f.stem}" for f in (android_dir / "Services").glob("*.cs") if (android_dir / "Services").exists()],
        ]
    )

    # 6. Тесты MSTest
    tests_dir = ROOT / "SpaceInvaders.Tests"
    test_counts: List[Tuple[str, int]] = []
    for f in sorted(tests_dir.glob("*.cs")):
        cnt = len(re.findall(r"\[TestMethod\]", read_text(f)))
        if cnt > 0:
            test_counts.append((f.stem, cnt))
    total_tests = sum(c for _, c in test_counts)

    # 7. Баланс для Wiki
    ships_json = json.loads(read_text(si_dir / "Resources" / "Balance" / "ships_and_weapons.json"))
    enemies_json = json.loads(read_text(si_dir / "Resources" / "Balance" / "enemies_and_bosses.json"))

    # 8. Списки файлов документации и скриптов
    docs_root_mds = sorted(f.name for f in (ROOT / "docs").glob("*.md"))
    docs_research_mds = sorted(f.name for f in (ROOT / "docs" / "research").glob("*.md"))
    docs_archive_mds = sorted(f.name for f in (ROOT / "docs" / "archive").glob("*.md"))
    agents_root_mds = sorted(f.name for f in (ROOT / "AGENTS").glob("*.md"))
    agents_specs_mds = sorted(f.name for f in (ROOT / "AGENTS" / "specs").glob("*.md"))
    agents_specs_archive_mds = sorted(f.name for f in (ROOT / "AGENTS" / "specs" / "archive").glob("*.md"))
    scripts_files = sorted(f.name for f in (ROOT / "scripts").iterdir() if f.is_file() and f.suffix in (".ps1", ".py"))
    balance_mds = sorted(f.name for f in (ROOT / "balance").glob("*.md"))
    scenario_mds = sorted(f.name for f in (ROOT / "scenario").glob("*.md"))

    return {
        "chat": chat,
        "build": build,
        "ver_name": ver_name,
        "ver_code": ver_code,
        "app_version": app_version,
        "manifest_ver": manifest_ver,
        "manifest_code": manifest_code,
        "packages": packages,
        "pkg_dict": dict(packages),
        "draft_schema": draft_schema,
        "draft_min_schema": draft_min_schema,
        "debug_checkpoints": debug_checkpoints,
        "singletons": singletons,
        "transients": transients,
        "routes": routes,
        "layers": {
            "Models": list_cs(si_dir / "Models"),
            "Models/Enemies": list_cs(si_dir / "Models" / "Enemies"),
            "ViewModels": list_cs(si_dir / "ViewModels"),
            "Views": ["App", "AppShell", *list_views(si_dir / "Views")],
            "Controls": list_controls(si_dir / "Controls"),
            "Rendering": list_cs(si_dir / "Rendering"),
            "Rendering/Game": list_cs(si_dir / "Rendering" / "Game"),
            "Rendering/Intro": list_cs(si_dir / "Rendering" / "Intro"),
            "Services": list_cs(si_dir / "Services"),
            "SpaceInvaders.Android": android_files,
            "SpaceInvaders.Tests": [name for name, _ in test_counts],
        },
        "test_counts": test_counts,
        "total_tests": total_tests,
        "ships_json": ships_json,
        "enemies_json": enemies_json,
        "tree": {
            "docs_root": docs_root_mds,
            "docs_research": docs_research_mds,
            "docs_archive": docs_archive_mds,
            "agents_root": agents_root_mds,
            "agents_specs": agents_specs_mds,
            "agents_specs_archive": agents_specs_archive_mds,
            "scripts": scripts_files,
            "balance": balance_mds,
            "scenario": scenario_mds,
        },
    }


def build_blocks(f: dict) -> Dict[str, Dict[str, str]]:
    ver = f["ver_name"]
    code = f["ver_code"]
    chat = f["chat"]
    build = f["build"]
    pkg = f["pkg_dict"]
    test_summary = ", ".join(f"`{name}` ({cnt})" for name, cnt in f["test_counts"])

    # docs/00-status.md
    status_meta = (
        f"**Текущая версия:** **v{ver}** (`version.json`: `chat={chat}, build={build}`, `versionCode={code}`)  \n"
        f"**Схема `GameDraft`:** `v{f['draft_schema']}` (миграция с `v{f['draft_min_schema']}`) · "
        f"**Модульные тесты (`SpaceInvaders.Tests`):** **{f['total_tests']}** ({len(f['test_counts'])} файлов)"
    )
    status_tests = (
        f"| Модульные тесты (`SpaceInvaders.Tests`) | ✅ готово | "
        f"{f['total_tests']} MSTest-тестов (`net8.0`, {len(f['test_counts'])} файлов): {test_summary} |"
    )

    # docs/architecture.md
    arch_header = (
        f"# Архитектура (актуальная, `v{ver}`)\n\n"
        f"> **Версия:** `{ver}` (`versionCode: {code}`) · "
        f"**Схема `GameDraft`:** `v{f['draft_schema']}` (миграция с `v{f['draft_min_schema']}`) · "
        f"**Тесты:** `{f['total_tests']}` (`{len(f['test_counts'])}` файлов MSTest)"
    )

    layer_purposes = {
        "Models": "Модели игры, баланс, настройки, конфиг и таблицы SQLite",
        "Models/Enemies": "Полиморфные враги (наследники `EnemyBase`)",
        "ViewModels": "Состояние экранов и команды MVVM",
        "Views": "XAML-страницы поверх `AppShell` (игровые + 7 модальных экранов)",
        "Controls": "Переиспользуемые XAML-контролы и аниматоры нажатий/оверлеев",
        "Rendering": "Кэш ресурсов и координаторы рендеринга 60 FPS (`IDisposable`)",
        "Rendering/Game": "Модульные слои отрисовки боя и реестр рендереров врагов",
        "Rendering/Intro": "Эффекты сюжетных слайдов интро и эпилога",
        "Services": "Баланс (`Resources/Balance/*.json`), ядро `BattleWorld`, ИИ, `GameFeel`, директоры, БД, сеть, темы, локализация, навигация",
        "SpaceInvaders.Android": "Android-хед `v13.0`: жизненный цикл, клавиатура, установщик APK (`FileProvider`)",
        "SpaceInvaders.Tests": f"Автономные MSTest-тесты (`net8.0`, {f['total_tests']} тест.) ядра, ИИ, баланса, БД, сети и UI-логики",
    }
    arch_layers_lines = [
        "| Слой | Файлы в коде | Назначение |",
        "|---|---|---|",
    ]
    for layer_name, purpose in layer_purposes.items():
        items = ", ".join(f"`{x}`" for x in f["layers"][layer_name])
        arch_layers_lines.append(f"| **{layer_name}** | {items} | {purpose} |")
    arch_layers = "\n".join(arch_layers_lines)

    arch_di_routes = "\n".join(
        [
            "| Реестр | Элементы из кода |",
            "|---|---|",
            f"| **DI Singletons (`App.xaml.cs`)** | {', '.join(f['singletons'])} |",
            f"| **DI Transients (`App.xaml.cs`)** | {', '.join(f['transients'])} |",
            f"| **Маршруты `AppShell`** | {', '.join(f['routes'])} |",
        ]
    )

    # docs/assignment-checklist.md
    checklist_version = (
        f"Исходный текст задания — [`assignment.md`](assignment.md). Здесь требования сопоставлены с фактическим состоянием кода на "
        f"**`v{ver}`** (после закрытия вехи `v0.65`, сетевых функций, цикла полировки `v0.6x` и чистки по аудиту)."
    )

    # docs/setup.md и AGENTS/SETUP.md
    setup_apk_version = f"- локально в папке **`APK/SpaceInvaders_<версия>.apk`** (текущая версия — `SpaceInvaders_{ver}.apk`)."

    setup_pkg_lines = ["| Пакет | Версия | Зачем |", "|---|---|---|"]
    agents_pkg_lines = ["| Пакет | Версия |", "|---|---|"]
    for name, pver in f["packages"]:
        purpose = PACKAGE_PURPOSES.get(name, "NuGet-зависимость проекта")
        setup_pkg_lines.append(f"| `{name}` | `{pver}` | {purpose} |")
        agents_pkg_lines.append(f"| `{name}` | `{pver}` |")
    setup_packages = "\n".join(setup_pkg_lines)
    agents_setup_packages = "\n".join(agents_pkg_lines)

    # docs/roadmap.md
    roadmap_header = (
        f"> **Статус документа:** Утверждённая дорожная карта (текущая база — [`v{ver}`](../CHANGELOG.md); "
        f"веха `v0.65` завершена, следующий этап — `v0.7`)  "
    )

    # docs/wiki.md
    vg = f["ships_json"]["vanguard"]
    sw = f["ships_json"]["swift1"]
    en = f["enemies_json"]
    rl = en["asteroidLarge"]
    rs = en["asteroidSmall"]
    sc = en["scout"]
    dv = en["diver"]
    bs = en["tutorialBoss"]
    hm = en["hamsterHopper"]
    mt = en["matryonaBoss"]
    p2_hp = int(round(bs["hp"] * bs["phase2HpRatio"]))
    p3_hp = int(round(bs["phase3HpThreshold"]))
    mt_p2_hp = int(round(mt["hp"] * mt["phase2HpRatio"]))

    wiki_live_stats = "\n".join(
        [
            "## Твои корабли",
            "",
            "| Корабль | Название | Прочность | Щит | Вооружение и скорость | Особенности |",
            "|:---:|---|:---:|:---:|---|---|",
            f"| <img src=\"../SpaceInvaders/Resources/Images/player_ship_2.png\" alt=\"Авангард\" width=\"76\" /> | **«Авангард»** | `{fmt_num(vg['maxHp'])}` | `{fmt_num(vg['maxShield'])}` | {vg['barrels']} минигана (`{fmt_num(vg['bulletDamage'])}` урон) · скорость `{fmt_num(vg['baseSpeed'])}` | Мощный экспериментальный перехватчик в прологе и обучении. |",
            f"| <img src=\"../SpaceInvaders/Resources/Images/player_ship.png\" alt=\"Стриж-1\" width=\"76\" /> | **«Стриж-1»** | `{fmt_num(sw['maxHp'])}` | `{fmt_num(sw['maxShield'])}` | Плазменный бластер (`{fmt_num(sw['bulletDamage'])}` урон) · скорость `{fmt_num(sw['baseSpeed'])}` | Лёгкий манёвренный истребитель, на котором ты выходишь в бесконечный сектор. |",
            "| <img src=\"../SpaceInvaders/Resources/Images/player_ship_1.png\" alt=\"Модификация с носовой пушкой\" width=\"76\" /> | **Модификация** | — | — | Носовое орудие | Промежуточный вариант корпуса с центральной пушкой. |",
            "",
            "---",
            "",
            "## Космические угрозы и враги",
            "",
            "### Астероиды",
            "",
            "| Спрайт | Тип | Прочность | Урон | Очки | Поведение |",
            "|:---:|---|:---:|:---:|:---:|---|",
            f"| <img src=\"../SpaceInvaders/Resources/Images/asteroid_1.png\" alt=\"Большой астероид\" width=\"64\" /> | **Большой астероид** | `{fmt_num(rl['hp'])}` | `{fmt_num(rl['ramDamage'])}` | `{rl['points']}` | Дрейфует сверху; при разрушении раскалывается на **{rl['minShards']}–{rl['maxShards']}** малых осколка. |",
            f"| <img src=\"../SpaceInvaders/Resources/Images/asteroid_small_1.png\" alt=\"Малый осколок\" width=\"44\" /> | **Малый осколок** | `{fmt_num(rs['hp'])}` | `{fmt_num(rs['ramDamage'])}` | `{rs['points']}` | Быстрый обломок после раскола; разрушается при столкновении. |",
            "",
            "### Боевые единицы Роя",
            "",
            "| Спрайт | Противник | Прочность | Урон | Очки | Как действует в бою |",
            "|:---:|---|:---:|:---:|:---:|---|",
            f"| <img src=\"../SpaceInvaders/Resources/Images/enemy_scout.png\" alt=\"Дрон-разведчик\" width=\"58\" /> | **Дрон-разведчик** | `{fmt_num(sc['hp'])}` | `{fmt_num(sc['bulletDamage'])}` | `{sc['points']}` | Держит строй и периодически стреляет плазмой вниз. |",
            f"| <img src=\"../SpaceInvaders/Resources/Images/enemy_diver.png\" alt=\"Камикадзе\" width=\"58\" /> | **Пикирующий камикадзе** | `{fmt_num(dv['hp'])}` | `{fmt_num(dv['ramDamage'])}` | `{dv['points']}` | Перед рывком подсвечивает траекторию пунктиром (`{fmt_num(dv['telegraphSeconds'])} с`) и срывается на таран — успей уйти в сторону. |",
            f"| <img src=\"../SpaceInvaders/Resources/Images/enemy_hamster.png\" alt=\"Хомяк-попрыгун\" width=\"58\" /> | **Хомяк-попрыгун** | `{fmt_num(hm['hp'])}` | `{fmt_num(hm['pelmeniDamage'])}` | `{hm['points']}` | Со 2-й зоны скачет по дугам и бросает пельмени. После первой атаки пытается украсть `{hm['stealTokens']}` жетонов из кошелька и `{fmt_num(hm['fleeSeconds'])} с` удирает; успей сбить до кражи или побега. |",
            "",
            "---",
            "",
            "## Передовой босс",
            "",
            "<img align=\"right\" src=\"../SpaceInvaders/Resources/Images/boss_tutorial.png\" alt=\"Передовой босс\" width=\"120\" />",
            "",
            f"- **Прочность:** `{fmt_num(bs['hp'])}` · **Награда:** `{bs['points']}` очков",
            f"- **Фаза 1 (`{fmt_num(bs['hp'])}` → `{p2_hp}` HP):** патрулирует верх экрана, чередует веер из 3 лучей (`{fmt_num(bs['phase1FanDamage'])}` урона) и парный залп с крыльев (`{fmt_num(bs['phase1AimedDamage'])}` урона).",
            f"- **Фаза 2 (`{p2_hp}` → `{p3_hp}` HP):** ускоряется, атакует чаще (`{fmt_num(bs['phase2Damage'])}` урона: веер, дуплет и перекрёстный огонь).",
            f"- **Фаза 3 (ниже `{p3_hp}` HP):** перегружает ядро (временно неуязвим) и бьёт **ЭМИ-разрядом**, который выжигает щит в `0` и оставляет `{fmt_num(bs['empRemainHpCap'])}` прочности корпуса перед экстренным гиперпрыжком.",
            "",
            "<br clear=\"right\" />",
            "",
            "---",
            "",
            "## Матрёна-Пельменница — босс 12-го слоя",
            "",
            "<img align=\"right\" src=\"../SpaceInvaders/Resources/Images/boss_matryona.png\" alt=\"Матрёна-Пельменница\" width=\"130\" />",
            "",
            f"- **Прочность:** `{fmt_num(mt['hp'])}` на первом круге · **Награда:** как у прежнего босса 12-го слоя",
            f"- **Первая фаза (100–55% HP):** прыгает между тремя насестами и раз в `{fmt_num(mt['phase1ThrowIntervalSeconds'])} с` бросает крупный пельмень по дуге. Его можно сбить (`{fmt_num(mt['bigPelmeniHp'])}` HP), иначе в конце полёта он делится на `{mt['smallPelmeniCount']}` мелких пельменя с уроном `{fmt_num(mt['smallPelmeniDamage'])}` каждый.",
            f"- **Вторая фаза (ниже `{mt_p2_hp}` HP):** прыгает и бросает чаще (`{fmt_num(mt['phase2ThrowIntervalSeconds'])}` с), один раз выпускает из кастрюли `{mt['summonCount']}` хомячат-поварят с HP `{fmt_num(mt['summonHp'])}` и уроном пельменя `{fmt_num(mt['summonPelmeniDamage'])}`. Хомячата тоже умеют красть по `{hm['stealTokens']}` жетонов; при гибели Матрёны украденное возвращается.",
            "- **Особенность:** Матрёна всегда уязвима — у неё нет неуязвимой перегрузки и ЭМИ. В обучении и на слоях 6, 18, 24 остаётся прежний Перехватчик Роя.",
            "",
            "<br clear=\"right\" />",
        ]
    )

    # AGENTS/AGENTS.md
    xf_ver = pkg.get("Xamarin.Forms", "5.0.0.2196")
    skia_ver = pkg.get("SkiaSharp.Views.Forms", "2.88.8")
    agents_status_meta = "\n".join(
        [
            "| Пункт | Состояние |",
            "|---|---|",
            f"| Текущая версия | **v{ver}** (`version.json`: `chat={chat}, build={build}`, `versionCode={code}`) |",
            f"| Тесты и схема `GameDraft` | **{f['total_tests']}** MSTest-тестов (`{len(f['test_counts'])}` файлов, `SpaceInvaders.Tests`), `GameDraft.CurrentSchemaVersion = {f['draft_schema']}`, DEV-чекпоинтов: **{f['debug_checkpoints']}** |",
            f"| Стек | Xamarin.Forms `{xf_ver}`, SkiaSharp `{skia_ver}`, Visual Studio 2022 Community `17.14.45` |",
        ]
    )

    t = f["tree"]
    docs_tree_lines = []
    for name in t["docs_root"]:
        docs_tree_lines.append(f"│   ├── {name}")
    docs_tree_lines.append(f"│   ├── research\\                ({', '.join(t['docs_research'])})")
    docs_tree_lines.append(f"│   └── archive\\                 ({', '.join(t['docs_archive'])})")

    agents_tree_lines = []
    for name in t["agents_root"]:
        agents_tree_lines.append(f"    ├── {name}")
    agents_tree_lines.append(f"    └── specs\\                   ({', '.join(t['agents_specs'])})")
    agents_tree_lines.append(f"        └── archive\\             ({', '.join(t['agents_specs_archive'])})")

    repo_map_lines = [
        "```text",
        ". (корень git-репозитория star-invaders)",
        "├── README.md                    вход для человека: описание, запуск, ссылки на релизы",
        "├── CHANGELOG.md                 история версий и подрелизов (для человека)",
        "├── AGENTS.md                    вход для ИИ",
        "├── .gitignore                   bin/, obj/, .vs/, out/, *.mSYM/, *.apk, *.keystore, Signing.local.props",
        "├── .gitattributes               LF-переносы для .githooks/* и *.sh",
        "├── .githooks/pre-commit         автосинхронизация и проверка доков перед коммитом",
        "├── .github/workflows/docs-check.yml  CI-проверка документации на GitHub Actions",
        "├── version.json                 источник правды для версии (chat / build)",
        "├── SpaceInvaders.sln            решение Visual Studio",
        "├── SpaceInvaders\\               общий проект netstandard2.0",
        "│   ├── Controls\\                GlassButton, BackArrowButton, OverlayAnimator, TapAnimation",
        "│   ├── Models\\                  игровые модели, конфиг, БД, Enemies\\ (EnemyBase и подклассы)",
        "│   ├── ViewModels\\              MVVM ViewModel-и экранов",
        "│   ├── Views\\                   XAML-страницы (игровые + 7 модальных экранов)",
        "│   ├── Rendering\\               SpriteCache, GameRenderer, IntroSceneRenderer, Game\\, Intro\\",
        "│   ├── Services\\                BalanceService, BattleWorld, директоры, ИИ, GameFeel, БД, сеть, темы, локализация, навигация",
        "│   └── Resources\\               Balance\\ (*.json), Images\\ (спрайты и слайды), Strings\\ (RESX ru/en)",
        "├── SpaceInvaders.Android\\       Android-хед v13.0 (API 33), Signing.local.props.example",
        f"├── SpaceInvaders.Tests\\         модульные тесты MSTest (net8.0): {f['total_tests']} тестов в {len(f['test_counts'])} файлах",
        "├── APK\\                         локальный релизный APK (в .gitignore, кроме README.md)",
        f"├── balance\\                     {', '.join(t['balance'])} + csv\\*.csv (синхронизируются с Resources/Balance/*.json)",
        f"├── scripts\\                     {', '.join(t['scripts'])}",
        f"├── scenario\\                    {', '.join(t['scenario'])}",
        "├── sound-packs\\                manifest.json + WAV финалистов (наборы звука нажатий, качаются с GitHub)",
        "├── docs\\                        документация для человека",
        *docs_tree_lines,
        "└── AGENTS\\                      служебная документация для ИИ",
        *agents_tree_lines,
        "```",
    ]
    repo_map = "\n".join(repo_map_lines)

    return {
        "docs/00-status.md": {
            "status-meta": status_meta,
            "status-tests": status_tests,
        },
        "docs/architecture.md": {
            "arch-header": arch_header,
            "arch-layers": arch_layers,
            "arch-di-routes": arch_di_routes,
        },
        "docs/assignment-checklist.md": {
            "checklist-version": checklist_version,
        },
        "docs/setup.md": {
            "setup-apk-version": setup_apk_version,
            "setup-packages": setup_packages,
        },
        "docs/roadmap.md": {
            "roadmap-header": roadmap_header,
        },
        "docs/wiki.md": {
            "wiki-live-stats": wiki_live_stats,
        },
        "AGENTS/AGENTS.md": {
            "agents-status-meta": agents_status_meta,
            "repo-map": repo_map,
        },
        "AGENTS/SETUP.md": {
            "agents-setup-packages": agents_setup_packages,
        },
    }


MARKER_PATTERN = re.compile(
    r"(<!--\s*AUTO-DOCS:START\s+([A-Za-z0-9_-]+)\s*-->)\r?\n(.*?)\r?\n(<!--\s*AUTO-DOCS:END\s*-->)",
    re.DOTALL,
)


def apply_blocks_to_file(rel_path: str, expected_blocks: Dict[str, str], check_only: bool) -> Tuple[bool, List[str]]:
    path = ROOT / rel_path
    if not path.exists():
        return False, [f"Отсутствует целевой файл для автообновления: {rel_path}"]

    raw = read_text(path)
    eol = detect_newline(raw)
    normalized = raw.replace("\r\n", "\n")

    found_ids: List[str] = []
    errors: List[str] = []
    stale_blocks: List[str] = []

    def repl(match: re.Match) -> str:
        start_tag, block_id, current_body, end_tag = match.group(1), match.group(2), match.group(3), match.group(4)
        found_ids.append(block_id)
        if block_id not in expected_blocks:
            errors.append(f"{rel_path}: неизвестный маркер AUTO-DOCS '{block_id}'")
            return match.group(0)
        new_body = expected_blocks[block_id].replace("\r\n", "\n").strip("\n")
        if current_body != new_body:
            stale_blocks.append(block_id)
        return f"{start_tag}\n{new_body}\n{end_tag}"

    updated = MARKER_PATTERN.sub(repl, normalized)

    for req_id in expected_blocks:
        if req_id not in found_ids:
            errors.append(f"{rel_path}: потерян обязательный маркер AUTO-DOCS '{req_id}'")
        elif found_ids.count(req_id) > 1:
            errors.append(f"{rel_path}: дублируется маркер AUTO-DOCS '{req_id}'")

    if errors:
        return False, errors

    if stale_blocks:
        if check_only:
            return False, [f"{rel_path}: устарели авто-блоки ({', '.join(stale_blocks)}) — запустите scripts/sync-docs.ps1"]
        write_text_preserve_eol(path, updated, eol)
        return True, []

    return False, []


def strip_code_spans(md_text: str) -> str:
    # Убираем fenced code blocks и inline code, чтобы не ловить примеры из кода
    text = re.sub(r"```.*?```", "", md_text, flags=re.DOTALL)
    text = re.sub(r"`[^`\n]+`", "", text)
    return text


def iter_markdown_files() -> List[Path]:
    result: List[Path] = []
    for p in ROOT.rglob("*.md"):
        rel_parts = set(p.relative_to(ROOT).parts[:-1])
        if rel_parts & SKIP_DIRS:
            continue
        result.append(p)
    return sorted(result)


def validate_integrity(facts: dict) -> List[str]:
    errors: List[str] = []

    # 1. Консистентность версий
    ver = facts["ver_name"]
    code = facts["ver_code"]
    if facts["app_version"] != ver:
        errors.append(f"Рассинхрон версии: version.json={ver}, а GameConfig.AppVersion={facts['app_version']}")
    if facts["manifest_ver"] != ver or facts["manifest_code"] != code:
        errors.append(
            f"Рассинхрон AndroidManifest.xml: versionName={facts['manifest_ver']} (ожид. {ver}), "
            f"versionCode={facts['manifest_code']} (ожид. {code})"
        )

    # 2. Проверка ссылок и старых путей во всех .md
    link_re = re.compile(r"\[[^\]]*\]\(([^)]+)\)")
    src_re = re.compile(r'src="([^"]+)"')
    archive_set = {
        "docs/plan.md",
        "docs/changelog-v0.1.md",
        "docs/future-design.md",
        "docs/git-workflow.md",
        "AGENTS/specs/dev-menu.md",
        "AGENTS/specs/v0.65-tz-closure.md",
    }

    for md_path in iter_markdown_files():
        rel_md = md_path.relative_to(ROOT).as_posix()
        is_archive_or_changelog = (
            "/archive/" in f"/{rel_md}"
            or rel_md == "CHANGELOG.md"
        )
        cleaned = strip_code_spans(read_text(md_path))

        targets: List[str] = []
        for m in link_re.finditer(cleaned):
            targets.append(m.group(1))
        for m in src_re.finditer(cleaned):
            targets.append(m.group(1))

        for raw_target in targets:
            t = raw_target.strip()
            if not t or t.startswith(("http://", "https://", "mailto:", "#")):
                continue
            clean_target = t.split("#", 1)[0].strip()
            if not clean_target:
                continue
            resolved = (md_path.parent / clean_target).resolve()
            if not resolved.exists():
                errors.append(f"Битая ссылка в {rel_md}: '{raw_target}'")
                continue
            try:
                resolved_rel = resolved.relative_to(ROOT).as_posix()
                if not is_archive_or_changelog and resolved_rel in archive_set:
                    errors.append(f"Ссылка на устаревший/удалённый путь в {rel_md}: '{raw_target}' -> '{resolved_rel}'")
            except ValueError:
                pass

        if not is_archive_or_changelog:
            for obs in OBSOLETE_PATHS:
                # Проверяем точное вхождение старого пути вне контекста archive/
                pattern = re.compile(rf"(?<![/\w]){re.escape(obs)}(?![/\w-])")
                if pattern.search(cleaned):
                    errors.append(f"Упоминание устаревшего пути '{obs}' в {rel_md}")

    # 3. Сверка balance/*.md (Статус = В игре) с Resources/Balance/*.json
    if sync_balance is not None:
        checks = [
            ("timings.json", "timings.md", sync_balance.TIMING_FIELDS),
            ("ships_and_weapons.json", "ships-and-weapons.md", sync_balance.SHIP_FIELDS),
            ("enemies_and_bosses.json", "enemies-and-bosses.md", sync_balance.ENEMY_FIELDS),
            ("waves_and_drops.json", "waves-and-drops.md", sync_balance.WAVE_FIELDS),
        ]
        row_re = re.compile(r"^\|\s*[^|]+\|\s*`([^`]*)`\s*\|\s*[^|]+\|\s*([^|]+?)\s*\|\s*[^|]+\|\s*`([^`]+)`\s*\|$")
        for json_name, md_name, fields in checks:
            data = sync_balance.load_json(json_name)
            md_path = ROOT / "balance" / md_name
            if not md_path.exists():
                errors.append(f"Отсутствует balance/{md_name}")
                continue
            md_vals: Dict[str, str] = {}
            for line in read_text(md_path).splitlines():
                m = row_re.match(line.strip())
                if m:
                    md_vals[m.group(3).strip()] = m.group(1).strip()
            for row_id, _, _, path, _, status, _ in fields:
                if status != "В игре":
                    continue
                expected = sync_balance.fmt_val(sync_balance.get_path(data, path))
                actual = md_vals.get(row_id)
                if actual != expected:
                    errors.append(
                        f"Рассинхрон balance/{md_name} ({row_id}): в .md '{actual}', в {json_name} '{expected}' — "
                        f"запустите scripts/sync-docs.ps1 -SyncBalanceFromJson"
                    )

    return errors


def main() -> int:
    parser = argparse.ArgumentParser(description="Автосинхронизация и валидация документации Star Invaders")
    parser.add_argument("--check", action="store_true", help="Только проверка актуальности (без записи файлов)")
    parser.add_argument("--list-changed", action="store_true", help="Вывести только пути изменённых файлов")
    args = parser.parse_args()

    facts = collect_code_facts()
    blocks_by_file = build_blocks(facts)

    changed_files: List[str] = []
    all_errors: List[str] = []

    for rel_path, expected_blocks in blocks_by_file.items():
        changed, errs = apply_blocks_to_file(rel_path, expected_blocks, check_only=args.check)
        if changed:
            changed_files.append(rel_path)
        all_errors.extend(errs)

    all_errors.extend(validate_integrity(facts))

    if args.list_changed:
        for fpath in changed_files:
            print(fpath)
        for err in all_errors:
            print(f"[ERROR] {err}", file=sys.stderr)
        return 1 if all_errors else 0

    if args.check:
        if all_errors:
            print("Docs check FAILED:")
            for err in all_errors:
                print(f"  - {err}")
            return 1
        print(
            f"Docs check OK: v{facts['ver_name']} (code {facts['ver_code']}), "
            f"{facts['total_tests']} tests in {len(facts['test_counts'])} files, "
            f"{len(blocks_by_file)} synced files, 0 broken links."
        )
        return 0

    if changed_files:
        print(f"Updated AUTO-DOCS blocks in {len(changed_files)} file(s):")
        for fpath in changed_files:
            print(f"  - {fpath}")
    else:
        print("AUTO-DOCS blocks are already up to date.")

    if all_errors:
        print("Integrity errors detected:")
        for err in all_errors:
            print(f"  - {err}")
        return 1

    print(f"Docs sync & check OK: v{facts['ver_name']}, {facts['total_tests']} tests, 0 broken links.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
