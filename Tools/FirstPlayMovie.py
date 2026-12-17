"""Encode the actual Unity first-play frames with the game's timed sound cues.
Run after FryFirstPlay.Run -seat 0 -players 1 -showFry. Requires FFmpeg, SciPy and NumPy.
The mix is reconstructed from game events, not a headset recording.
"""
import argparse
from functools import lru_cache
import math
from pathlib import Path
import subprocess

import numpy as np
from scipy.io import wavfile
from scipy.signal import resample_poly

ROOT = Path(__file__).resolve().parents[1]
RATE, FPS = 48000, 30


@lru_cache(None)
def samples(name):
    file = (ROOT / name).resolve()
    if ROOT / "Assets" not in file.parents or file.suffix.lower() != ".wav":
        raise ValueError(name)
    rate, wave = wavfile.read(file)
    divisor = 1.0 if wave.dtype.kind == "f" else float(2 ** (wave.dtype.itemsize * 8 - 1))
    wave = wave.astype(np.float32) / divisor
    if wave.ndim == 1:
        wave = np.repeat(wave[:, None], 2, axis=1)
    if rate != RATE:
        common = math.gcd(rate, RATE)
        wave = resample_poly(wave, RATE // common, rate // common, axis=0)
    if file.stem == "TideScore":
        # Match FirstLight.OpeningSound: splice at the blackout, fade out at 10s.
        cut = round(RATE * 7.25)
        wave = np.concatenate([wave[:cut], wave[round(RATE * 10.5):round(RATE * 13.25)]])
        for a, b, v0, v1 in [(7.09, 7.25, 1, 0), (7.25, 7.77, 0, 1),
                             (7.88, 9.63, .91, .91), (9.63, 10, .91, 0)]:
            region = wave[round(RATE * a):round(RATE * b)]
            x = np.linspace(0, 1, len(region), dtype=np.float32)
            region *= (v0 + (v1 - v0) * x*x*(3-2*x))[:, None]
    return wave


def encode(seat):
    folder = ROOT / "Logs" / "FirstPlay" / str(seat)
    frames = int((folder / "length.txt").read_text())
    if frames < 300 or any(not (folder / f"img{i:05}.jpg").exists() for i in range(frames)):
        raise ValueError("Missing frames. Render with -showFry first.")
    total = frames * RATE // FPS
    tracks, cues = [], []
    for line in (folder / "sound.tsv").read_text(encoding="utf-8-sig").splitlines():
        index, background, gain, path = line.split("\t")
        (tracks if background == "1" else cues).append((int(index)*RATE//FPS, float(gain), path))
    out = np.zeros((total, 2), np.float32)
    pos = {}
    for j, (start, gain, path) in enumerate(tracks):
        end = min(tracks[j+1][0], total) if j+1 < len(tracks) else total
        song = samples(path)
        if "TideScore" in path:
            end = min(end, start + len(song))
        k = pos.get(path, 0) if "Nursery" in path else 0
        while start < end:
            size = min(end-start, len(song)-k)
            out[start:start+size] = song[k:k+size] * gain
            start += size
            k = (k + size) % len(song)
        pos[path] = k
    for start, gain, path in cues:
        data = samples(path)[:max(0, total-start)]
        out[start:start+len(data)] += data * gain
    out[-RATE//3:] *= np.linspace(1, 0, RATE//3)[:, None]
    wavfile.write(folder / "game.wav", RATE, (31000 * np.tanh(out)).astype(np.int16))
    target = ROOT / "Builds" / "Models" / f"FryFirstPlay-{seat}.mp4"
    target.parent.mkdir(exist_ok=True, parents=True)
    subprocess.run(["ffmpeg", "-hide_banner", "-y", "-loglevel", "error", "-framerate", str(FPS),
                    "-i", str(folder / "img%05d.jpg"), "-i", str(folder / "game.wav"),
                    "-t", f"{frames / FPS:.5f}", "-c:v", "libx264", "-threads", "4",
                    "-preset", "veryfast", "-vf", "scale=1440:1080:out_range=tv,format=yuv420p",
                    "-crf", "16", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart",
                    str(target)], check=True)
    print(target, frames, len(tracks), "tracks,", len(cues), "effects")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--seat", type=int, default=0)
    encode(parser.parse_args().seat)
