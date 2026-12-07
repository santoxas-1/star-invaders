# -*- coding: utf-8 -*-
"""
Подготовка боевой фоновой музыки для Star Invaders (`battle_loop.ogg`).

Берёт исходный трек (WAV или MP3), приводит к формату игры (48 кГц, стерео,
16-бит PCM s16le), отрезает тишину перед стартом, выделяет вступление и тело
строго по тактовой сетке, сшивает бесшовный стык петли, выравнивает громкость
под тему главного меню (`menu_loop.ogg`) и кодирует в OGG Vorbis (192 кбит/с).

Использование:
  python scripts/prepare_music.py C:\\path\\to\\track.mp3
  python scripts/prepare_music.py track.wav --bpm 120 --intro-bars 8 --body-bars 32
"""

import argparse
import math
import os
import re
import shutil
import subprocess
import sys
import wave

import numpy as np

SAMPLE_RATE = 48000
CHANNELS = 2
CROSSFADE_FRAMES = 2400  # 50 мс при 48 кГц
PEAK_CEIL_DBFS = -1.0    # потолок -1.0 dBFS (без клиппинга)


def find_ffmpeg():
    """Ищет ffmpeg в PATH или внутри пакета imageio-ffmpeg."""
    exe = shutil.which("ffmpeg")
    if exe:
        return exe
    try:
        import imageio_ffmpeg
        return imageio_ffmpeg.get_ffmpeg_exe()
    except Exception:
        return None


def load_audio_48k_stereo(input_path):
    """Читает WAV через stdlib или любой формат через ffmpeg -> float64 [-1, 1], (N, 2)."""
    ext = os.path.splitext(input_path)[1].lower()
    if ext == ".wav":
        with wave.open(input_path, "rb") as wf:
            sr = wf.getframerate()
            ch = wf.getnchannels()
            sw = wf.getsampwidth()
            nframes = wf.getnframes()
            if sr == SAMPLE_RATE and ch in (1, 2) and sw == 2:
                raw = np.frombuffer(wf.readframes(nframes), dtype=np.int16).astype(np.float64) / 32768.0
                if ch == 1:
                    raw = np.column_stack([raw, raw])
                else:
                    raw = raw.reshape(-1, 2)
                return raw

    ffmpeg = find_ffmpeg()
    if not ffmpeg:
        raise RuntimeError(
            "Для чтения '{}' нужен ffmpeg (или imageio-ffmpeg), либо подай WAV 48 кГц 16-бит.".format(input_path)
        )

    proc = subprocess.run(
        [ffmpeg, "-v", "error", "-i", input_path, "-ar", str(SAMPLE_RATE), "-ac", str(CHANNELS), "-f", "s16le", "-"],
        capture_output=True,
        check=True,
    )
    raw = np.frombuffer(proc.stdout, dtype=np.int16).astype(np.float64) / 32768.0
    return raw.reshape(-1, CHANNELS)


def measure_lufs(samples):
    """Измеряет интегрированную громкость (LUFS) и true peak через ffmpeg ebur128."""
    ffmpeg = find_ffmpeg()
    if not ffmpeg:
        return None, None
    pcm16 = np.clip(np.round(samples * 32767.0), -32768, 32767).astype(np.int16)
    proc = subprocess.run(
        [
            ffmpeg, "-f", "s16le", "-ar", str(SAMPLE_RATE), "-ac", str(CHANNELS), "-i", "-",
            "-af", "ebur128=peak=true", "-f", "null", "-",
        ],
        input=pcm16.tobytes(),
        capture_output=True,
    )
    text = proc.stderr.decode("utf-8", errors="replace")
    i_matches = re.findall(r"\bI:\s*(-?\d+(?:\.\d+)?)\s*LUFS", text)
    p_matches = re.findall(r"\bPeak:\s*(-?\d+(?:\.\d+)?)\s*dBFS", text)
    lufs = float(i_matches[-1]) if i_matches else None
    peak = float(p_matches[-1]) if p_matches else None
    return lufs, peak


def detect_start_frame(samples):
    """Находит первый заметный звук (выше -80 dBFS) для отрезания тишины кодировщика."""
    env = np.max(np.abs(samples), axis=1)
    idx = int(np.argmax(env > 1e-4))
    return idx


def soft_limit(samples, ceiling_linear):
    """Мягко поджимает редкие пики выше порога, сохраняя чистоту и потолок ceiling_linear."""
    peak = float(np.max(np.abs(samples)))
    if peak <= ceiling_linear:
        return samples
    thresh = ceiling_linear * 0.90
    headroom = ceiling_linear - thresh
    mag = np.abs(samples)
    over = mag > thresh
    out = samples.copy()
    excess = (mag[over] - thresh) / max(1e-9, headroom)
    out[over] = np.sign(samples[over]) * (thresh + headroom * np.tanh(excess))
    return np.clip(out, -ceiling_linear, ceiling_linear)


def save_audio(pcm16, output_path, bitrate="192k"):
    """Сохраняет 16-бит стерео PCM в .ogg (libvorbis) или сырой .pcm по расширению."""
    os.makedirs(os.path.dirname(os.path.abspath(output_path)), exist_ok=True)
    ext = os.path.splitext(output_path)[1].lower()
    if ext == ".pcm":
        with open(output_path, "wb") as f:
            f.write(pcm16.tobytes())
        return

    ffmpeg = find_ffmpeg()
    if not ffmpeg:
        raise RuntimeError("Для кодирования '{}' нужен ffmpeg (или imageio-ffmpeg).".format(output_path))

    subprocess.run(
        [
            ffmpeg, "-y", "-v", "error",
            "-f", "s16le", "-ar", str(SAMPLE_RATE), "-ac", str(CHANNELS), "-i", "-",
            "-c:a", "libvorbis", "-b:a", bitrate, output_path,
        ],
        input=pcm16.tobytes(),
        check=True,
    )


def build_battle_loop(
    input_path,
    output_path,
    menu_ref_path,
    bpm=120.0,
    intro_bars=8,
    body_bars=32,
    start_frame=None,
    fade_in_ms=0.0,
    preview_wav=None,
    bitrate="192k",
):
    samples = load_audio_48k_stereo(input_path)
    if start_frame is None:
        start_frame = detect_start_frame(samples)

    bar_frames = int(round(SAMPLE_RATE * 60.0 / bpm * 4.0))
    loop_start = intro_bars * bar_frames
    body_frames = body_bars * bar_frames
    total_frames = loop_start + body_frames

    end_frame = start_frame + total_frames
    if end_frame > len(samples):
        raise ValueError(
            "Трек короче нужной сетки: нужно {} кадров ({:.2f} с), есть {} ({:.2f} с).".format(
                end_frame, end_frame / SAMPLE_RATE, len(samples), len(samples) / SAMPLE_RATE
            )
        )

    clip = samples[start_frame:end_frame].copy()

    if fade_in_ms > 0.0:
        fade_frames = min(len(clip), int(round(SAMPLE_RATE * fade_in_ms / 1000.0)))
        if fade_frames > 0:
            t_in = np.linspace(0.0, 1.0, fade_frames)[:, None]
            clip[:fade_frames] *= 0.5 * (1.0 - np.cos(math.pi * t_in))

    # Сшиваем конец тела с тем, что звучало прямо перед началом тела (tail before loop_start):
    # первый проход Вступление -> Тело остаётся 100% нетронутым, а прыжок с конца на loop_start
    # сходится в ту же точку волны с нулевым щелчком.
    if intro_bars > 0 and loop_start >= CROSSFADE_FRAMES and body_frames > CROSSFADE_FRAMES:
        pre_loop_tail = clip[loop_start - CROSSFADE_FRAMES : loop_start]
        body_end_tail = clip[-CROSSFADE_FRAMES:]
        t = np.linspace(0.0, 1.0, CROSSFADE_FRAMES)[:, None]
        w_in = np.sin(0.5 * math.pi * t) ** 2
        w_out = 1.0 - w_in
        clip[-CROSSFADE_FRAMES:] = body_end_tail * w_out + pre_loop_tail * w_in

    # Выравниваем громкость под menu_loop (если доступен)
    target_lufs = -12.5
    target_rms = 0.17383
    if menu_ref_path and os.path.isfile(menu_ref_path):
        if menu_ref_path.lower().endswith(".pcm"):
            menu_arr = np.fromfile(menu_ref_path, dtype=np.int16).astype(np.float64) / 32768.0
            menu_arr = menu_arr.reshape(-1, CHANNELS)
        else:
            menu_arr = load_audio_48k_stereo(menu_ref_path)
        target_rms = float(np.sqrt(np.mean(menu_arr ** 2)))
        menu_lufs, _ = measure_lufs(menu_arr)
        if menu_lufs is not None:
            target_lufs = menu_lufs

    clip_lufs, _ = measure_lufs(clip)
    if clip_lufs is not None:
        gain_db = target_lufs - clip_lufs
        gain = 10.0 ** (gain_db / 20.0)
    else:
        clip_rms = float(np.sqrt(np.mean(clip ** 2)))
        gain = target_rms / max(1e-9, clip_rms)
        gain_db = 20.0 * math.log10(gain)

    clip = clip * gain
    ceil_lin = 10.0 ** (PEAK_CEIL_DBFS / 20.0)
    clip = soft_limit(clip, ceil_lin)

    pcm16 = np.clip(np.round(clip * 32767.0), -32768, 32767).astype(np.int16)

    save_audio(pcm16, output_path, bitrate=bitrate)

    if preview_wav:
        os.makedirs(os.path.dirname(os.path.abspath(preview_wav)), exist_ok=True)
        with wave.open(preview_wav, "wb") as wf:
            wf.setnchannels(CHANNELS)
            wf.setsampwidth(2)
            wf.setframerate(SAMPLE_RATE)
            wf.writeframes(pcm16.tobytes())

    norm = pcm16.astype(np.float64) / 32768.0
    out_rms = float(np.sqrt(np.mean(norm ** 2)))
    out_peak = float(np.max(np.abs(norm)))
    seam_jump = float(np.max(np.abs(norm[loop_start] - norm[-1])))
    out_lufs, out_tpk = measure_lufs(norm)

    print("Готово: {}".format(output_path))
    print("  start_frame : {} ({:.4f} s)".format(start_frame, start_frame / SAMPLE_RATE))
    print("  bpm         : {:.2f}, bar_frames={}".format(bpm, bar_frames))
    print("  loop_start  : {} frames ({:.3f} s, {} bars)".format(loop_start, loop_start / SAMPLE_RATE, intro_bars))
    print("  body_frames : {} frames ({:.3f} s, {} bars)".format(body_frames, body_frames / SAMPLE_RATE, body_bars))
    print("  total_frames: {} frames ({:.3f} s)".format(total_frames, total_frames / SAMPLE_RATE))
    print("  size_bytes  : {} ({:.2f} MB)".format(os.path.getsize(output_path), os.path.getsize(output_path) / 1e6))
    print("  gain_db     : {:+.2f} dB (target LUFS={:.2f})".format(gain_db, target_lufs))
    print("  output_rms  : {:.5f} ({:.2f} dBFS)".format(out_rms, 20.0 * math.log10(out_rms + 1e-12)))
    print("  output_peak : {:.5f} ({:.2f} dBFS)".format(out_peak, 20.0 * math.log10(out_peak + 1e-12)))
    if out_lufs is not None:
        print("  output_lufs : {:.2f} LUFS (true peak {:.2f} dBFS)".format(out_lufs, out_tpk))
    print("  seam_jump   : {:.6f} (last body -> loopStart)".format(seam_jump))


def main(argv):
    parser = argparse.ArgumentParser(description="Подготовка battle_loop.ogg из WAV/MP3")
    parser.add_argument("input", help="Путь к исходному WAV или MP3")
    parser.add_argument("--out", default=None, help="Выходной файл (.ogg или .pcm, по умолчанию SpaceInvaders.Android/Resources/raw/battle_loop.ogg)")
    parser.add_argument("--bpm", type=float, default=120.0, help="Темп трека в BPM (по умолчанию 120)")
    parser.add_argument("--intro-bars", type=int, default=8, help="Длина вступления в тактах (по умолчанию 8)")
    parser.add_argument("--body-bars", type=int, default=32, help="Длина зацикленного тела в тактах (по умолчанию 32)")
    parser.add_argument("--start-frame", type=int, default=None, help="Кадр начала первого такта (по умолчанию автодетект)")
    parser.add_argument("--fade-in-ms", type=float, default=0.0, help="Плавный вход в начале обрезанного трека в мс (по умолчанию 0)")
    parser.add_argument("--bitrate", default="192k", help="Битрейт OGG Vorbis (по умолчанию 192k)")
    parser.add_argument("--preview-wav", default=None, help="Опционально сохранить WAV для прослушивания")
    args = parser.parse_args(argv)

    project_root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    raw_dir = os.path.join(project_root, "SpaceInvaders.Android", "Resources", "raw")
    output_path = args.out or os.path.join(raw_dir, "battle_loop.ogg")
    menu_ogg = os.path.join(raw_dir, "menu_loop.ogg")
    menu_pcm = os.path.join(raw_dir, "menu_loop.pcm")
    menu_ref = menu_ogg if os.path.isfile(menu_ogg) else menu_pcm

    build_battle_loop(
        input_path=args.input,
        output_path=output_path,
        menu_ref_path=menu_ref,
        bpm=args.bpm,
        intro_bars=args.intro_bars,
        body_bars=args.body_bars,
        start_frame=args.start_frame,
        fade_in_ms=args.fade_in_ms,
        preview_wav=args.preview_wav,
        bitrate=args.bitrate,
    )
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
