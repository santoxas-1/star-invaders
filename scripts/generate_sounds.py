# -*- coding: utf-8 -*-
"""
Генератор UI-звуков нажатия для игры Star Invaders.

Звуки собираются локально из профилей `scripts/sound_profiles.json`
(частота тона, гармоники с фазами и огибающая громкости) — сторонних
сэмплов в проекте нет, правило R8. На выходе 16-бит PCM WAV 44100 Гц моно:
этот формат напрямую читает Android SoundPool.

Использование:
  python scripts/generate_sounds.py              # в SpaceInvaders.Android\\Resources\\raw
  python scripts/generate_sounds.py --out DIR    # в произвольный каталог
"""

import argparse
import json
import math
import os
import sys
import wave

import numpy as np

SAMPLE_RATE = 44100

# Запас под 16-бит: копия референса не должна упираться в клиппинг
PEAK_LIMIT = 0.99

# Имена ассетов по назначению кнопки
SOUND_FILES = {
    "tap": "ui_click_tap.wav",
    "sel": "ui_click_sel.wav",
    "blocked": "ui_click_blocked.wav",
}


def load_profiles(path):
    with open(path, encoding="utf-8") as stream:
        data = json.load(stream)

    if int(data.get("sample_rate", 0)) != SAMPLE_RATE:
        raise SystemExit(f"Профили должны быть записаны на {SAMPLE_RATE} Гц")

    sounds = data.get("sounds") or {}
    missing = [key for key in SOUND_FILES if key not in sounds]
    if missing:
        raise SystemExit("В профилях нет звуков: " + ", ".join(missing))
    return sounds


def build_sound(sound):
    """Сумма гармоник с фазами, умноженная на огибающую и выровненная по RMS."""
    f0 = float(sound["f0"])
    duration = float(sound["duration"])
    frames = max(1, int(round(duration * SAMPLE_RATE)))
    t = np.arange(frames) / SAMPLE_RATE

    signal = np.zeros(frames)
    for index, (level_db, phase) in enumerate(sound["harmonics"], start=1):
        amplitude = 10.0 ** (float(level_db) / 20.0)
        signal += amplitude * np.cos(2.0 * np.pi * f0 * index * t + float(phase))

    envelope = np.asarray(sound["envelope"], dtype=float)
    if envelope.size >= 2:
        grid = np.arange(envelope.size) / envelope.size * duration
        signal *= np.interp(t, grid, envelope)

    target_rms = float(sound.get("rms", 0.2))
    current_rms = math.sqrt(float(np.mean(signal ** 2))) or 1e-9
    signal *= target_rms / current_rms

    peak = float(np.max(np.abs(signal))) or 1e-9
    if peak > PEAK_LIMIT:
        signal *= PEAK_LIMIT / peak
    return signal


def write_wav(path, signal):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    pcm = np.clip(np.rint(signal * 32767.0), -32768, 32767).astype("<i2")
    with wave.open(path, "wb") as wav:
        wav.setnchannels(1)
        wav.setsampwidth(2)
        wav.setframerate(SAMPLE_RATE)
        wav.writeframes(pcm.tobytes())


def main(argv):
    script_dir = os.path.dirname(os.path.abspath(__file__))
    project_root = os.path.dirname(script_dir)

    parser = argparse.ArgumentParser(description="Генератор UI-звуков Star Invaders")
    parser.add_argument("--out", metavar="DIR", help="каталог для WAV-файлов")
    parser.add_argument("--profiles", metavar="FILE", help="JSON с профилями звуков")
    args = parser.parse_args(argv)

    profiles_path = args.profiles or os.path.join(script_dir, "sound_profiles.json")
    out_dir = args.out or os.path.join(project_root, "SpaceInvaders.Android", "Resources", "raw")

    print(f"Профили: {profiles_path}")
    sounds = load_profiles(profiles_path)

    for key, file_name in SOUND_FILES.items():
        signal = build_sound(sounds[key])
        path = os.path.join(out_dir, file_name)
        write_wav(path, signal)
        milliseconds = signal.size * 1000.0 / SAMPLE_RATE
        peak_db = 20.0 * math.log10(max(1e-9, float(np.max(np.abs(signal)))))
        rms_db = 20.0 * math.log10(max(1e-9, math.sqrt(float(np.mean(signal ** 2)))))
        print(f"  [+] {file_name}  {milliseconds:.0f} мс  пик {peak_db:.1f} dBFS  RMS {rms_db:.1f} dBFS")

    print("Готово: 3 звука нажатия сгенерированы локально (R8).")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
