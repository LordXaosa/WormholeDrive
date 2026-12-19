"""Mixes the preview loop's soundtrack from the same events the page plays (soundTick), for the recorded video.
    python mix_audio.py <Sounds folder> <strikes json> <loop seconds> <open seconds> <hold seconds> <out.wav>
Tails that run past the end wrap round to the start, so the video loops without a seam."""
import json, subprocess, sys, wave
import numpy as np

RATE = 48000
folder, strikes, loop, opening, hold, out = sys.argv[1], json.loads(sys.argv[2]), *map(float, sys.argv[3:6]), sys.argv[6]
ship_at = float(sys.argv[7]) if len(sys.argv) > 7 else None   # a ship coming out: its pass sound


def load(name):
    raw = subprocess.run(["ffmpeg", "-loglevel", "error", "-i", f"{folder}/{name}.ogg", "-f", "f32le", "-ac", "1", "-ar", str(RATE), "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, "<f4").astype(np.float64)


n = int(loop * RATE)
mix = np.zeros(n)


def place(sound, at, volume=1.0):
    start = int(at * RATE)
    for i in range(0, len(sound), n):
        piece = sound[i:i + n]
        idx = (start + i + np.arange(len(piece))) % n
        np.add.at(mix, idx, piece * volume)


place(load("open"), 0.001)
place(load("horn"), opening * 0.38)  # MouthCycle.WarpUntil
place(load("close"), opening + hold)
if ship_at is not None:
    place(np.mean(np.frombuffer(subprocess.run(["ffmpeg", "-loglevel", "error", "-i", f"{folder}/pass.ogg", "-f", "f32le", "-ac", "1", "-ar", str(RATE), "-"], capture_output=True, check=True).stdout, "<f4").reshape(-1, 1), 1).astype(np.float64), ship_at, 0.8)
place(load("thunder1"), opening + 1.6, 0.9)
place(load("thunder3"), opening + 6.2, 0.7)
arcs = [load(f"arc{i}") for i in range(1, 5)]
for at, direction in strikes:
    place(arcs[direction % 4], at, 0.55 + 0.45 * ((direction * 37) % 100) / 100)
hum = load("hum")
t = np.arange(n) / RATE
envelope = np.where(t < opening, np.minimum(1, t / 6), np.where(t < opening + hold, 1, np.maximum(0, 1 - (t - opening - hold) / 2.5)))
mix += 0.8 * np.resize(hum, n) * envelope

mix = np.tanh(mix / max(1e-9, np.percentile(np.abs(mix), 99.9)) * 0.9) * 0.89
data = (np.repeat(mix[:, None], 2, axis=1) * 32767).astype("<i2")
with wave.open(out, "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(data.tobytes())
print(out, f"{n / RATE:.1f} s")
