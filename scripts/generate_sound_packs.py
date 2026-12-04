# -*- coding: utf-8 -*-
"""Генератор скачиваемых наборов звука нажатия (sound-packs/*.wav).

Набор — это ОДИН короткий клик: в приложении обычные кнопки играют его как
есть, вкладки и переключатели — выше (`x1.29`), заблокированные — ниже и тише
(`x0.72`). Поэтому отдельный WAV на каждый тип кнопки не нужен.

Все звуки синтезируются локально из математики (правило R8: без сторонних
сэмплов). Формат — 16-бит PCM 44100 Гц моно: его напрямую читает Android
SoundPool без декодирования.

Использование:
  python scripts/generate_sound_packs.py            # записать в sound-packs/
  python scripts/generate_sound_packs.py --out DIR  # записать в свой каталог
"""

import argparse
import json
import os
import sys
import wave

import numpy as np

SAMPLE_RATE = 44100
PEAK_DBFS = -6.0

# Три характера, которые пользователь выбрал после прослушивания:
#   clean  — ровный короткий «NES-тик» без сползания высоты;
#   arcade — высота за ~10 мс падает на квинту, как «пиу» в автомате;
#   clicky — тот же квадрат плюс микро-шум в атаке, ближе к реальной кнопке.
PACKS = {
    "clean_tick.wav": dict(
        f0=1046.5, f1=None, total_ms=55.0, decay_ms=16.0,
        harmonics=(1, 3, 5), attack_ms=1.2, release_ms=5.0, noise=0.0,
    ),
    "arcade.wav": dict(
        f0=1568.0, f1=1046.5, total_ms=60.0, decay_ms=15.0,
        harmonics=(1, 3, 5), attack_ms=1.0, release_ms=5.0, noise=0.0,
    ),
    "clicky.wav": dict(
        f0=1318.5, f1=None, total_ms=50.0, decay_ms=12.0,
        harmonics=(1, 3, 5), attack_ms=0.8, release_ms=4.0, noise=0.5,
    ),
}


def synthesize(f0, f1, total_ms, decay_ms, harmonics, attack_ms, release_ms, noise):
    """Квадрат с мягкой атакой и экспоненциальным затуханием, пик -6 dBFS."""
    duration = total_ms / 1000.0
    samples = int(SAMPLE_RATE * duration)
    t = np.arange(samples) / SAMPLE_RATE

    if f1 is None:
        freq = np.full(samples, f0)
    else:
        # Спуск на квинту за ~10 мс: быстрый, чтобы читался как «пиу», не как «боинг».
        freq = f1 + (f0 - f1) * np.exp(-t / 0.010)

    phase = 2.0 * np.pi * np.cumsum(freq) / SAMPLE_RATE
    body = np.zeros(samples)
    for harmonic in harmonics:
        body += np.sin(phase * harmonic) / harmonic

    # Мягкая атака и затухание без щелчков на краях.
    attack = 0.5 - 0.5 * np.cos(np.pi * np.clip(t / (attack_ms / 1000.0), 0.0, 1.0))
    decay = np.exp(-t / (decay_ms / 1000.0))
    release = 0.5 - 0.5 * np.cos(np.pi * np.clip((duration - t) / (release_ms / 1000.0), 0.0, 1.0))
    body *= attack * decay * release

    if noise > 0.0:
        rng = np.random.default_rng(7)
        tick = rng.standard_normal(samples) * np.exp(-t / 0.0007) * 0.25
        tick = np.convolve(tick, np.ones(8) / 8.0, mode="same")
        body += tick * noise

    body -= np.mean(body)
    peak = float(np.max(np.abs(body))) or 1.0
    return body * (10.0 ** (PEAK_DBFS / 20.0) / peak)


def write_wav(path, signal):
    pcm = np.clip(np.rint(signal * 32767.0), -32768, 32767).astype("<i2")
    with wave.open(path, "wb") as wav:
        wav.setnchannels(1)
        wav.setsampwidth(2)
        wav.setframerate(SAMPLE_RATE)
        wav.writeframes(pcm.tobytes())


def generate(out_dir):
    os.makedirs(out_dir, exist_ok=True)
    print(f"Наборы звука нажатия в каталог: {out_dir}")
    for name, params in PACKS.items():
        signal = synthesize(**params)
        path = os.path.join(out_dir, name)
        write_wav(path, signal)
        rms = 20.0 * np.log10(float(np.sqrt(np.mean(signal ** 2))) + 1e-9)
        print(f"  [+] {name:14s} {len(signal) / SAMPLE_RATE * 1000:3.0f} мс  "
              f"peak {PEAK_DBFS:+.0f} dBFS  RMS {rms:5.1f} dBFS  {os.path.getsize(path)} байт")


def update_manifest(out_dir):
    """Дописывает новые наборы в sound-packs/manifest.json, сохраняя стиль файла."""
    path = os.path.join(out_dir, "manifest.json")
    with open(path, "r", encoding="utf-8") as f:
        manifest = json.load(f)

    known = {pack["id"] for pack in manifest.get("packs", [])}
    new_packs = [
        {"id": "clean", "title": "Чистый тик", "titleEn": "Clean tick",
         "file": "clean_tick.wav"},
        {"id": "arcade", "title": "Аркадный", "titleEn": "Arcade",
         "file": "arcade.wav"},
        {"id": "clicky", "title": "С щелчком", "titleEn": "Clicky",
         "file": "clicky.wav"},
    ]

    for pack in new_packs:
        if pack["id"] in known:
            continue
        pack["bytes"] = os.path.getsize(os.path.join(out_dir, pack["file"]))
        manifest["packs"].append(pack)

    # Пишем в том же компактном стиле: один набор — одна строка.
    lines = ["{"]
    lines.append('  "version": %d,' % manifest.get("version", 1))
    lines.append('  "packs": [')
    packs = manifest["packs"]
    for index, pack in enumerate(packs):
        body = ", ".join(
            '"%s": %s' % (key, json.dumps(pack[key], ensure_ascii=False))
            for key in ("id", "title", "titleEn", "file", "bytes") if key in pack
        )
        comma = "," if index < len(packs) - 1 else ""
        lines.append("    { %s }%s" % (body, comma))
    lines.append("  ]")
    lines.append("}")
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")
    print(f"  [+] manifest.json: {len(packs)} наборов")


def main(argv):
    parser = argparse.ArgumentParser(description="Генератор наборов звука нажатия Star Invaders")
    parser.add_argument("--out", metavar="DIR", help="каталог для WAV (по умолчанию sound-packs)")
    args = parser.parse_args(argv)

    script_dir = os.path.dirname(os.path.abspath(__file__))
    project_root = os.path.dirname(script_dir)
    out_dir = args.out or os.path.join(project_root, "sound-packs")
    generate(out_dir)
    if os.path.isfile(os.path.join(out_dir, "manifest.json")):
        update_manifest(out_dir)
    print("\nГотово: 3 набора. Ассеты сгенерированы локально (R8).")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
