# -*- coding: utf-8 -*-
"""
Генератор пиксельных спрайтов и локализованных баннеров для игры Star Invaders.
Создаёт оригинальные ретро-аркадные спрайты без использования сторонних ассетов (правило R8).
Формат: PNG с прозрачным фоном и чёткими пикселями (nearest-neighbor).
"""

import os
import sys
from PIL import Image

# ------------------------------------------------------------------------------
# Вспомогательные функции для рисования спрайтов по строковой сетке
# ------------------------------------------------------------------------------

def make_sprite(grid, palette, scale=1):
    """
    Создаёт RGBA изображение из массива строк по палитре.
    Пустые символы '.' имеют прозрачность 0.
    """
    h = len(grid)
    w = len(grid[0])
    img = Image.new("RGBA", (w * scale, h * scale), (0, 0, 0, 0))
    for r in range(h):
        row = grid[r]
        for c in range(w):
            ch = row[c]
            color = palette.get(ch, (0, 0, 0, 0))
            if color[3] > 0:
                for dy in range(scale):
                    for dx in range(scale):
                        img.putpixel((c * scale + dx, r * scale + dy), color)
    return img

def mirror_left_half(half_grid):
    """
    Принимает левую половину сетки и зеркалит её направо для идеальной симметрии.
    """
    full_grid = []
    for row in half_grid:
        full_grid.append(row + row[::-1])
    return full_grid


# ------------------------------------------------------------------------------
# 1. Корабль игрока (Player Ship) — 24x24 и 16x16
# ------------------------------------------------------------------------------

# 24x24 левая половина (12 колонок)
PLAYER_24_HALF = [
    "............",
    "...........#",
    "...........#",
    "..........##",
    "..........#G",
    ".........##G",
    ".........#GG",
    "........##GG",
    "........####",
    "........####",
    "..#....#####",
    "..#...######",
    ".###..######",
    ".###.#######",
    "####.#######",
    "############",
    "############",
    ".###.#######",
    "..##.####.##",
    ".....###..##",
    "......#....#",
    ".......FF...",
    "........F...",
    "............",
]
PLAYER_24_GRID = mirror_left_half(PLAYER_24_HALF)

PLAYER_24_PALETTE = {
    '.': (0, 0, 0, 0),
    '#': (40, 240, 90, 255),    # неоновый зелёный корпус
    'G': (0, 240, 255, 255),    # бирюзовый фонарь кабины
    'F': (255, 140, 20, 255),   # пламя двигателей
}

# 16x16 левая половина (8 колонок)
PLAYER_16_HALF = [
    ".......#",
    ".......#",
    "......##",
    "......#G",
    ".....###",
    ".....#GG",
    ".#...###",
    ".#..####",
    "###.####",
    "########",
    "########",
    ".###.###",
    "..##..##",
    "......F.",
    "........",
    "........",
]
PLAYER_16_GRID = mirror_left_half(PLAYER_16_HALF)


# ------------------------------------------------------------------------------
# 2. Враги (Squid, Crab, Octopus) — 16x16, по 2 кадра анимации
# ------------------------------------------------------------------------------

# Враг 1: Кальмар (Squid / верхний ряд, 30 очков, неоново-розовый)
SQUID_F1_HALF = [
    "...##...",
    "....##..",
    ".....###",
    "...#####",
    "..######",
    "..###EE#",
    "..###EE#",
    "..######",
    "...#####",
    "....####",
    "...###.#",
    "..###..#",
    "..##...#",
    "..##....",
    "...##...",
    "........",
]
SQUID_F1_GRID = mirror_left_half(SQUID_F1_HALF)

SQUID_F2_HALF = [
    "..##....",
    "...##...",
    ".....###",
    "...#####",
    "..######",
    "..###EE#",
    "..###EE#",
    "..######",
    "...#####",
    "....####",
    "...###.#",
    "..##...#",
    ".##....#",
    "##......",
    "##......",
    "........",
]
SQUID_F2_GRID = mirror_left_half(SQUID_F2_HALF)

SQUID_PALETTE = {
    '.': (0, 0, 0, 0),
    '#': (255, 50, 180, 255),   # неоновый пурпурный
    'E': (255, 255, 100, 255),  # светящиеся жёлтые глаза
}

# Враг 2: Краб (Crab / средний ряд, 20 очков, неоново-бирюзовый)
CRAB_F1_HALF = [
    "..##....",
    "..####..",
    "..###..#",
    "..######",
    ".#######",
    ".###EE##",
    ".###EE##",
    "########",
    ".#######",
    "..######",
    "...###.#",
    "..###...",
    "..##....",
    "...##...",
    "........",
    "........",
]
CRAB_F1_GRID = mirror_left_half(CRAB_F1_HALF)

CRAB_F2_HALF = [
    "....####",
    "..######",
    ".#######",
    ".###EE##",
    ".###EE##",
    "########",
    "########",
    ".#######",
    "..##.###",
    "..##..##",
    ".##.....",
    "##...###",
    "##..##..",
    "....##..",
    "........",
    "........",
]
CRAB_F2_GRID = mirror_left_half(CRAB_F2_HALF)

CRAB_PALETTE = {
    '.': (0, 0, 0, 0),
    '#': (0, 225, 255, 255),    # яркий циан
    'E': (255, 255, 255, 255),  # белые глаза
}

# Враг 3: Осьминог (Octopus / нижний ряд, 10 очков, янтарно-жёлтый)
OCTO_F1_HALF = [
    ".....###",
    "...#####",
    "..######",
    ".#######",
    ".###EE##",
    ".###EE##",
    "########",
    "########",
    ".#######",
    "..######",
    "..###..#",
    "..##...#",
    ".##....#",
    ".##.....",
    "..#.....",
    "........",
]
OCTO_F1_GRID = mirror_left_half(OCTO_F1_HALF)

OCTO_F2_HALF = [
    ".....###",
    "...#####",
    "..######",
    ".#######",
    ".###EE##",
    ".###EE##",
    "########",
    "########",
    ".#######",
    "..######",
    "...###.#",
    "...##..#",
    "..##...#",
    "..##....",
    ".###....",
    "........",
]
OCTO_F2_GRID = mirror_left_half(OCTO_F2_HALF)

OCTO_PALETTE = {
    '.': (0, 0, 0, 0),
    '#': (255, 215, 0, 255),    # золотисто-жёлтый
    'E': (235, 40, 40, 255),    # красные глаза
}


# ------------------------------------------------------------------------------
# 3. Снаряды (Лазер игрока и бомба пришельцев) — 8x16
# ------------------------------------------------------------------------------

BULLET_PLAYER_GRID = [
    "........",
    "...WW...",
    "..CWWC..",
    "..CWWC..",
    "..CWWC..",
    "..CWWC..",
    "..CWWC..",
    "..CWWC..",
    "..CWWC..",
    "..CWWC..",
    "..CWWC..",
    "..CWWC..",
    "...WW...",
    "...CC...",
    "........",
    "........",
]
BULLET_PLAYER_PALETTE = {
    '.': (0, 0, 0, 0),
    'W': (255, 255, 255, 255),  # белое лазерное ядро
    'C': (0, 240, 255, 220),    # голубая аура
}

# Зигзагообразная бомба пришельцев (2 кадра)
BULLET_ENEMY_F1_GRID = [
    "...YY...",
    "..RYYR..",
    "..RY....",
    "...YR...",
    "....YR..",
    "..RYYR..",
    "...YR...",
    "....YR..",
    "...YR...",
    "..RY....",
    "..RYYR..",
    "...YY...",
    "....R...",
    "........",
    "........",
    "........",
]
BULLET_ENEMY_F2_GRID = [
    "...YY...",
    "..RYYR..",
    "....YR..",
    "...YR...",
    "..RY....",
    "..RYYR..",
    "...YR...",
    "..RY....",
    "...YR...",
    "....YR..",
    "..RYYR..",
    "...YY...",
    "...R....",
    "........",
    "........",
    "........",
]
BULLET_ENEMY_PALETTE = {
    '.': (0, 0, 0, 0),
    'R': (255, 60, 30, 255),    # огненный красный
    'Y': (255, 230, 50, 255),   # электрический жёлтый
}


# ------------------------------------------------------------------------------
# 4. Взрывы — 16x16 (2 кадра) и 24x24
# ------------------------------------------------------------------------------

EXP_16_F1_GRID = [
    ".......O........",
    "....O..O..O.....",
    ".....O.YY.O.....",
    "...O..YYYY..O...",
    "....YYYYYYYY....",
    "..YYYWWWWYYYY...",
    ".OYYWWWWWWYYO...",
    "OYYWWWWWWWWYYO..",
    ".OYYWWWWWWYYO...",
    "..YYYWWWWYYYY...",
    "....YYYYYYYY....",
    "...O..YYYY..O...",
    ".....O.YY.O.....",
    "....O..O..O.....",
    ".......O........",
    "................",
]

EXP_16_F2_GRID = [
    "OO............OO",
    ".O...Y....Y...O.",
    "....YY....YY....",
    "...Y........Y...",
    "..Y..........Y..",
    ".Y...W....W...Y.",
    "O....W....W....O",
    "................",
    "................",
    "O....W....W....O",
    ".Y...W....W...Y.",
    "..Y..........Y..",
    "...Y........Y...",
    "....YY....YY....",
    ".O...Y....Y...O.",
    "OO............OO",
]

EXP_PALETTE = {
    '.': (0, 0, 0, 0),
    'W': (255, 255, 255, 255),  # белая вспышка
    'Y': (255, 230, 40, 255),   # горячий жёлтый
    'O': (255, 80, 20, 255),    # разлёт оранжевых искр
}

# Большой взрыв корабля игрока 24x24
EXP_24_HALF = [
    "............",
    "..O.........",
    "....O...O...",
    ".....O..O...",
    "......O.Y...",
    "...O...YYY..",
    "....YYYYYY..",
    "....YYWWWW..",
    ".O.YYWWWWW..",
    "..YYWWWWWW..",
    ".YYYWWWWWW..",
    "OYYWWWWWWW..",
    "OYYWWWWWWW..",
    ".YYYWWWWWW..",
    "..YYWWWWWW..",
    ".O.YYWWWWW..",
    "....YYWWWW..",
    "....YYYYYY..",
    "...O...YYY..",
    "......O.Y...",
    ".....O..O...",
    "....O...O...",
    "..O.........",
    "............",
]
EXP_24_GRID = mirror_left_half(EXP_24_HALF)


# ------------------------------------------------------------------------------
# 5. Бонусный НЛО (Mystery UFO) — 24x16
# ------------------------------------------------------------------------------

UFO_24_HALF = [
    "............",
    ".........WWW",
    ".......WWWWW",
    "......RRRRRR",
    ".....RRRRRRR",
    "....RYY#RYY#",
    "...RRRRRRRRR",
    "..RRRRRRRRRR",
    ".RRRRRRRRRRR",
    ".RRRRRRRRRRR",
    "..RRR..RRRRR",
    "...R....RRRR",
    ".........RRR",
    "..........CC",
    "............",
    "............",
]
UFO_24_GRID = mirror_left_half(UFO_24_HALF)

UFO_PALETTE = {
    '.': (0, 0, 0, 0),
    'W': (255, 255, 255, 255),  # купол
    'R': (240, 30, 60, 255),    # рубиновый корпус
    '#': (180, 10, 40, 255),    # шов иллюминаторов
    'Y': (255, 240, 80, 255),   # иллюминаторы
    'C': (0, 255, 255, 255),    # антигравитационный луч
}


# ------------------------------------------------------------------------------
# 6. Иконки жизней (Heart & Life) — 16x16
# ------------------------------------------------------------------------------

HEART_16_HALF = [
    "........",
    "........",
    "...###..",
    "..#####.",
    ".#######",
    ".#######",
    ".#######",
    ".#######",
    "..######",
    "...#####",
    "....####",
    ".....###",
    "......##",
    ".......#",
    "........",
    "........",
]
HEART_16_GRID = mirror_left_half(HEART_16_HALF)

HEART_PALETTE = {
    '.': (0, 0, 0, 0),
    '#': (245, 40, 70, 255),    # ретро сердце
}


# ------------------------------------------------------------------------------
# 7. Битовый пиксельный шрифт для локализованных баннеров
# ------------------------------------------------------------------------------

FONT_5X7 = {
    ' ': [
        "00000",
        "00000",
        "00000",
        "00000",
        "00000",
        "00000",
        "00000",
    ],
    # Латиница
    'A': [
        ".111.",
        "1...1",
        "1...1",
        "11111",
        "1...1",
        "1...1",
        "1...1",
    ],
    'D': [
        "1111.",
        "1...1",
        "1...1",
        "1...1",
        "1...1",
        "1...1",
        "1111.",
    ],
    'E': [
        "11111",
        "1....",
        "1....",
        "1111.",
        "1....",
        "1....",
        "11111",
    ],
    'I': [
        "11111",
        "..1..",
        "..1..",
        "..1..",
        "..1..",
        "..1..",
        "11111",
    ],
    'N': [
        "1...1",
        "11..1",
        "1.1.1",
        "1..11",
        "1...1",
        "1...1",
        "1...1",
    ],
    'R': [
        "1111.",
        "1...1",
        "1...1",
        "1111.",
        "1.1..",
        "1..1.",
        "1...1",
    ],
    'S': [
        ".1111",
        "1....",
        "1....",
        ".111.",
        "....1",
        "....1",
        "1111.",
    ],
    'T': [
        "11111",
        "..1..",
        "..1..",
        "..1..",
        "..1..",
        "..1..",
        "..1..",
    ],
    'V': [
        "1...1",
        "1...1",
        "1...1",
        "1...1",
        "1...1",
        ".1.1.",
        "..1..",
    ],
    # Кириллица
    'А': [
        ".111.",
        "1...1",
        "1...1",
        "11111",
        "1...1",
        "1...1",
        "1...1",
    ],
    'В': [
        "1111.",
        "1...1",
        "1...1",
        "1111.",
        "1...1",
        "1...1",
        "1111.",
    ],
    'Е': [
        "11111",
        "1....",
        "1....",
        "1111.",
        "1....",
        "1....",
        "11111",
    ],
    'З': [
        ".111.",
        "....1",
        "....1",
        "..11.",
        "....1",
        "....1",
        ".111.",
    ],
    'И': [
        "1...1",
        "1...1",
        "1..11",
        "1.1.1",
        "11..1",
        "1...1",
        "1...1",
    ],
    'К': [
        "1...1",
        "1..1.",
        "1.1..",
        "11...",
        "1.1..",
        "1..1.",
        "1...1",
    ],
    'М': [
        "1...1",
        "11.11",
        "1.1.1",
        "1...1",
        "1...1",
        "1...1",
        "1...1",
    ],
    'О': [
        ".111.",
        "1...1",
        "1...1",
        "1...1",
        "1...1",
        "1...1",
        ".111.",
    ],
    'С': [
        ".1111",
        "1....",
        "1....",
        "1....",
        "1....",
        "1....",
        ".1111",
    ],
    'Т': [
        "11111",
        "..1..",
        "..1..",
        "..1..",
        "..1..",
        "..1..",
        "..1..",
    ],
    'Х': [
        "1...1",
        "1...1",
        ".1.1.",
        "..1..",
        ".1.1.",
        "1...1",
        "1...1",
    ],
    'Ч': [
        "1...1",
        "1...1",
        "1...1",
        "11111",
        "....1",
        "....1",
        "....1",
    ],
}

def text_to_bitgrid(text, char_spacing=1):
    rows = ["" for _ in range(7)]
    for idx, ch in enumerate(text):
        glyph = FONT_5X7.get(ch, FONT_5X7[' '])
        for r in range(7):
            rows[r] += glyph[r].replace('.', '0')
            if idx < len(text) - 1:
                rows[r] += '0' * char_spacing
    return rows

def render_banner(width, height, lines_config, top_color, bot_color,
                  outline_color=(10, 10, 28, 255),
                  shadow_color=(25, 12, 45, 210),
                  left_alien=None, right_alien=None):
    """
    Создаёт двухстрочный ретро-баннер с градиентными буквами,
    обводкой, падающей тенью, декоративными пришельцами и звёздами.
    """
    banner = Image.new("RGBA", (width, height), (0, 0, 0, 0))

    # Маска для текста
    text_mask = [[0] * width for _ in range(height)]
    gradient_pos = [[0.0] * width for _ in range(height)]

    for text, px_size, start_y in lines_config:
        bitgrid = text_to_bitgrid(text)
        gw = len(bitgrid[0])
        gh = len(bitgrid)
        total_w = gw * px_size
        start_x = (width - total_w) // 2

        for r in range(gh):
            t = r / float(gh - 1) if gh > 1 else 0.5
            for c in range(gw):
                if bitgrid[r][c] == '1':
                    bx = start_x + c * px_size
                    by = start_y + r * px_size
                    for py in range(by, by + px_size):
                        for px in range(bx, bx + px_size):
                            if 0 <= px < width and 0 <= py < height:
                                text_mask[py][px] = 1
                                gradient_pos[py][px] = t

    # Накладываем обводку и тень
    outline_r = 1
    sh_dx, sh_dy = 2, 2

    for y in range(height):
        for x in range(width):
            if text_mask[y][x]:
                # Основной цвет текста по вертикальному градиенту
                t = gradient_pos[y][x]
                cr = int(top_color[0] * (1 - t) + bot_color[0] * t)
                cg = int(top_color[1] * (1 - t) + bot_color[1] * t)
                cb = int(top_color[2] * (1 - t) + bot_color[2] * t)
                ca = int(top_color[3] * (1 - t) + bot_color[3] * t)
                banner.putpixel((x, y), (cr, cg, cb, ca))
            else:
                # Проверяем обводку
                is_out = False
                for dy in range(-outline_r, outline_r + 1):
                    for dx in range(-outline_r, outline_r + 1):
                        ny, nx = y + dy, x + dx
                        if 0 <= ny < height and 0 <= nx < width and text_mask[ny][nx]:
                            is_out = True
                            break
                    if is_out:
                        break
                if is_out:
                    banner.putpixel((x, y), outline_color)
                else:
                    # Проверяем тень
                    sy, sx = y - sh_dy, x - sh_dx
                    if 0 <= sy < height and 0 <= sx < width and text_mask[sy][sx]:
                        banner.putpixel((x, y), shadow_color)

    # Добавляем декоративные звёздочки
    stars = [
        (16, 15), (38, 28), (72, 10), (145, 7), (215, 7), (288, 11), (344, 18),
        (22, 82), (58, 88), (112, 91), (248, 91), (302, 86), (338, 80)
    ]
    for sx, sy in stars:
        if 0 <= sx < width and 0 <= sy < height:
            banner.putpixel((sx, sy), (255, 255, 255, 255))
            for dx, dy in [(-1, 0), (1, 0), (0, -1), (0, 1)]:
                if 0 <= sx + dx < width and 0 <= sy + dy < height:
                    banner.putpixel((sx + dx, sy + dy), (180, 220, 255, 170))

    # Размещаем маленьких декоративных пришельцев слева и справа
    if left_alien is not None:
        banner.paste(left_alien, (14, 42), left_alien)
    if right_alien is not None:
        banner.paste(right_alien, (width - right_alien.width - 14, 42), right_alien)

    return banner


# ------------------------------------------------------------------------------
# Основная процедура генерации всех ассетов
# ------------------------------------------------------------------------------

def generate_all_assets(output_dir):
    os.makedirs(output_dir, exist_ok=True)
    generated = []

    def save(img, filename):
        path = os.path.join(output_dir, filename)
        img.save(path, format="PNG")
        generated.append(filename)
        print(f"  [+] {filename} ({img.width}x{img.height})")

    print(f"Генерация пиксельных спрайтов в каталог: {output_dir}")

    # 1. Игрок
    player_24 = make_sprite(PLAYER_24_GRID, PLAYER_24_PALETTE)
    player_16 = make_sprite(PLAYER_16_GRID, PLAYER_24_PALETTE)
    save(player_24, "player.png")
    save(player_24, "player_24.png")
    save(player_24, "player_ship.png")
    save(player_16, "player_16.png")

    # 2. Враги (Squid, Crab, Octopus)
    squid_1 = make_sprite(SQUID_F1_GRID, SQUID_PALETTE)
    squid_2 = make_sprite(SQUID_F2_GRID, SQUID_PALETTE)
    save(squid_1, "enemy_squid_1.png")
    save(squid_2, "enemy_squid_2.png")
    save(squid_1, "enemy_1_1.png")
    save(squid_2, "enemy_1_2.png")
    save(squid_1, "enemy_top_1.png")
    save(squid_2, "enemy_top_2.png")

    crab_1 = make_sprite(CRAB_F1_GRID, CRAB_PALETTE)
    crab_2 = make_sprite(CRAB_F2_GRID, CRAB_PALETTE)
    save(crab_1, "enemy_crab_1.png")
    save(crab_2, "enemy_crab_2.png")
    save(crab_1, "enemy_2_1.png")
    save(crab_2, "enemy_2_2.png")
    save(crab_1, "enemy_mid_1.png")
    save(crab_2, "enemy_mid_2.png")

    octo_1 = make_sprite(OCTO_F1_GRID, OCTO_PALETTE)
    octo_2 = make_sprite(OCTO_F2_GRID, OCTO_PALETTE)
    save(octo_1, "enemy_octopus_1.png")
    save(octo_2, "enemy_octopus_2.png")
    save(octo_1, "enemy_3_1.png")
    save(octo_2, "enemy_3_2.png")
    save(octo_1, "enemy_bot_1.png")
    save(octo_2, "enemy_bot_2.png")

    # 3. Снаряды
    bullet_p = make_sprite(BULLET_PLAYER_GRID, BULLET_PLAYER_PALETTE)
    save(bullet_p, "bullet_player.png")
    save(bullet_p, "bullet.png")
    save(bullet_p, "laser.png")

    bullet_e1 = make_sprite(BULLET_ENEMY_F1_GRID, BULLET_ENEMY_PALETTE)
    bullet_e2 = make_sprite(BULLET_ENEMY_F2_GRID, BULLET_ENEMY_PALETTE)
    save(bullet_e1, "bullet_enemy.png")
    save(bullet_e1, "bullet_enemy_1.png")
    save(bullet_e2, "bullet_enemy_2.png")
    save(bullet_e1, "enemy_bullet.png")

    # 4. Взрывы
    exp_1 = make_sprite(EXP_16_F1_GRID, EXP_PALETTE)
    exp_2 = make_sprite(EXP_16_F2_GRID, EXP_PALETTE)
    exp_24 = make_sprite(EXP_24_GRID, EXP_PALETTE)
    save(exp_1, "explosion.png")
    save(exp_1, "explosion_1.png")
    save(exp_2, "explosion_2.png")
    save(exp_24, "explosion_24.png")

    # 5. Бонусный НЛО
    ufo = make_sprite(UFO_24_GRID, UFO_PALETTE)
    save(ufo, "ufo.png")
    save(ufo, "mystery_ship.png")

    # 6. Жизни / HUD
    heart = make_sprite(HEART_16_GRID, HEART_PALETTE)
    save(player_16, "life.png")
    save(heart, "heart.png")

    # 7. Локализованные баннеры
    # Русская версия: "КОСМИЧЕСКИЕ ЗАХВАТЧИКИ"
    banner_ru = render_banner(
        width=360,
        height=100,
        lines_config=[
            ("КОСМИЧЕСКИЕ", 4, 16),
            ("ЗАХВАТЧИКИ", 4, 52),
        ],
        top_color=(255, 235, 50, 255),    # яркое аркадное золото
        bot_color=(255, 75, 20, 255),     # огненный оранжевый
        left_alien=squid_1,
        right_alien=crab_1
    )
    save(banner_ru, "banner_ru.png")

    # Английская версия: "STAR INVADERS"
    banner_en = render_banner(
        width=360,
        height=100,
        lines_config=[
            ("STAR", 5, 14),
            ("INVADERS", 5, 54),
        ],
        top_color=(0, 255, 255, 255),     # электрический бирюзовый
        bot_color=(255, 50, 180, 255),    # неоновый пурпурный
        left_alien=squid_1,
        right_alien=crab_1
    )
    save(banner_en, "banner_en.png")

    print(f"\nУспешно сгенерировано {len(generated)} файлов спрайтов и баннеров.")
    return generated


if __name__ == "__main__":
    # По умолчанию определяем целевой каталог относительно расположения скрипта
    script_dir = os.path.dirname(os.path.abspath(__file__))
    project_root = os.path.dirname(script_dir)
    default_out = os.path.join(project_root, "SpaceInvaders", "Resources", "Images")

    target_dir = sys.argv[1] if len(sys.argv) > 1 else default_out
    generate_all_assets(target_dir)
