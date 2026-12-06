# -*- coding: utf-8 -*-
"""
Генератор звуков нажатия кнопок меню: ретро-аркадный «блип» в духе Star Invaders.

Звук синтезируется локально из математики (правило R8: без сторонних сэмплов).
На выходе — 16-бит PCM WAV 44100 Гц моно: этот формат напрямую читает
Android SoundPool без декодирования.

Из одной «ретро-аркадной» основы получаются три характера:
  tap     — обычные кнопки: средний звонкий блип (~80 мс);
  select  — вкладки и переключатели: выше и короче (~65 мс);
  blocked — заблокированные кнопки: ниже, глуше и тише (~100 мс).

Использование:
  python scripts/generate_sounds.py                 # записать в Android Resources/raw
  python scripts/generate_sounds.py --out DIR       # записать в свой каталог
"""

import argparse
import os
import sys
import wave

import numpy as np

SAMPLE_RATE = 44100

# Общий пик -6 dBFS: звук заметный, но не громкий.
PEAK_DBFS = -6.0

# Основа: высота стартует с 1200 Гц и за ~18 мс сползает к 700 Гц —
# этот «спуск» и даёт узнаваемый аркадный «пилик».
BASE_HZ = 700.0
GLIDE_HZ = 500.0
GLIDE_TAU = 0.018

VARIANTS = {
    "tap": dict(pitch=1.00, decay_ms=24.0, total_ms=80.0, bright_hz=5200.0, harmonics=(1, 3, 5, 7), gain_db=0.0),
    "sel": dict(pitch=1.29, decay_ms=19.0, total_ms=66.0, bright_hz=6400.0, harmonics=(1, 3, 5, 7), gain_db=0.0),
    "blocked": dict(pitch=0.72, decay_ms=34.0, total_ms=100.0, bright_hz=1600.0, harmonics=(1, 3), gain_db=-3.0),
}


def synthesize_shop_open():
    """Мягкий восходящий sci-fi отклик при выезде шторки осмотра."""
    duration = 0.082
    samples = int(SAMPLE_RATE * duration)
    t = np.arange(samples) / SAMPLE_RATE
    freq = 640.0 + 340.0 * (1.0 - np.exp(-t / 0.028))
    phase = np.cumsum(2.0 * np.pi * freq / SAMPLE_RATE)
    body = np.sin(phase) + 0.28 * np.sin(phase * 2.0)
    body *= np.exp(-t / 0.032) * (1.0 - np.exp(-t / 0.002))
    body *= np.clip((duration - t) / 0.006, 0.0, 1.0)
    body = spectral_filter(body, low_hz=220.0, high_hz=4200.0)
    peak = float(np.max(np.abs(body))) or 1.0
    return body * (10.0 ** ((PEAK_DBFS - 2.0) / 20.0) / peak)


def synthesize_shop_buy():
    """Приятный двухнотный звон успешной сделки и установки модуля."""
    duration = 0.175
    samples = int(SAMPLE_RATE * duration)
    t = np.arange(samples) / SAMPLE_RATE
    split = int(0.058 * SAMPLE_RATE)

    def tone(t_arr, hz, decay):
        p = 2.0 * np.pi * hz * t_arr
        sig = np.sin(p) + 0.30 * np.sin(2.0 * p) + 0.12 * np.sin(3.0 * p)
        return sig * np.exp(-t_arr / decay) * (1.0 - np.exp(-t_arr / 0.0015))

    body = np.zeros(samples)
    body[:split] = tone(t[:split], 880.0, 0.045) * 0.85
    t2 = t[split:] - t[split]
    body[split:] += tone(t2, 1318.5, 0.075)
    body *= np.clip((duration - t) / 0.008, 0.0, 1.0)
    body = spectral_filter(body, low_hz=240.0, high_hz=6400.0)
    peak = float(np.max(np.abs(body))) or 1.0
    return body * (10.0 ** ((PEAK_DBFS + 0.5) / 20.0) / peak)


def synthesize_shop_denied():
    """Тихий двойной приглушённый отказ при нехватке жетонов или полном корпусе."""
    duration = 0.135
    samples = int(SAMPLE_RATE * duration)
    t = np.arange(samples) / SAMPLE_RATE
    body = np.zeros(samples)
    for start_s, hz in ((0.0, 260.0), (0.062, 210.0)):
        idx = int(start_s * SAMPLE_RATE)
        dt = t[idx:] - start_s
        p = 2.0 * np.pi * hz * dt
        pulse = (np.sin(p) + 0.35 * np.sin(3.0 * p)) * np.exp(-dt / 0.022)
        pulse *= (1.0 - np.exp(-dt / 0.002))
        body[idx:] += pulse
    body *= np.clip((duration - t) / 0.006, 0.0, 1.0)
    body = spectral_filter(body, low_hz=110.0, high_hz=1500.0)
    peak = float(np.max(np.abs(body))) or 1.0
    return body * (10.0 ** ((PEAK_DBFS - 2.5) / 20.0) / peak)


def spectral_filter(signal, low_hz=None, high_hz=None):
    """Мягкий фильтр в частотной области: убирает низкий гул и лишний верх."""
    spectrum = np.fft.rfft(signal)
    freqs = np.fft.rfftfreq(signal.size, 1.0 / SAMPLE_RATE)
    gain = np.ones_like(freqs)
    if low_hz:
        gain *= freqs ** 2 / (freqs ** 2 + low_hz ** 2)
    if high_hz:
        gain *= high_hz ** 2 / (freqs ** 2 + high_hz ** 2)
    return np.fft.irfft(spectrum * gain, n=signal.size)


def synthesize(pitch, decay_ms, total_ms, bright_hz, harmonics, gain_db):
    """Собирает ретро-блип: квадратная волна с падающей высотой и мягкой атакой."""
    duration = total_ms / 1000.0
    samples = int(SAMPLE_RATE * duration)
    t = np.arange(samples) / SAMPLE_RATE

    freq = BASE_HZ * pitch + GLIDE_HZ * pitch * np.exp(-t / GLIDE_TAU)
    phase = np.cumsum(2.0 * np.pi * freq / SAMPLE_RATE)

    body = np.zeros(samples)
    for harmonic in harmonics:
        body += np.sin(phase * harmonic) / harmonic
    body += 0.18 * np.sin(phase * 2.0)

    body *= np.exp(-t / (decay_ms / 1000.0))
    attack = 1.0 - np.exp(-t / 0.0008)
    release = np.clip((duration - t) / 0.004, 0.0, 1.0)
    body *= attack * release
    body = spectral_filter(body, low_hz=160.0, high_hz=bright_hz)

    peak = float(np.max(np.abs(body))) or 1.0
    return body * (10.0 ** ((PEAK_DBFS + gain_db) / 20.0) / peak)


def write_wav(path, signal):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    pcm = np.clip(np.rint(signal * 32767.0), -32768, 32767).astype("<i2")
    with wave.open(path, "wb") as wav:
        wav.setnchannels(1)
        wav.setsampwidth(2)
        wav.setframerate(SAMPLE_RATE)
        wav.writeframes(pcm.tobytes())


SHOP_VARIANTS = {
    "open": synthesize_shop_open,
    "buy": synthesize_shop_buy,
    "denied": synthesize_shop_denied,
}


def generate(out_dir):
    print(f"Звуки нажатия (ретро-аркадный блип) в каталог: {out_dir}")
    for kind, params in VARIANTS.items():
        signal = synthesize(**params)
        path = os.path.join(out_dir, f"ui_click_{kind}.wav")
        write_wav(path, signal)
        rms = 20.0 * np.log10(float(np.sqrt(np.mean(signal ** 2))) + 1e-9)
        print(f"  [+] {os.path.basename(path)}  {len(signal) / SAMPLE_RATE * 1000:3.0f} мс  RMS {rms:5.1f} dBFS")

    for kind, builder in SHOP_VARIANTS.items():
        signal = builder()
        path = os.path.join(out_dir, f"ui_shop_{kind}.wav")
        write_wav(path, signal)
        rms = 20.0 * np.log10(float(np.sqrt(np.mean(signal ** 2))) + 1e-9)
        print(f"  [+] {os.path.basename(path)}  {len(signal) / SAMPLE_RATE * 1000:3.0f} мс  RMS {rms:5.1f} dBFS")


def main(argv):
    parser = argparse.ArgumentParser(description="Генератор звуков нажатия Star Invaders")
    parser.add_argument("--out", metavar="DIR", help="каталог для WAV (по умолчанию Resources/raw)")
    args = parser.parse_args(argv)

    script_dir = os.path.dirname(os.path.abspath(__file__))
    project_root = os.path.dirname(script_dir)
    out_dir = args.out or os.path.join(project_root, "SpaceInvaders.Android", "Resources", "raw")
    generate(out_dir)
    print("\nГотово: 3 файла. Ассеты сгенерированы локально (R8).")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
