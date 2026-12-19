"""Synthesises the wormhole's sounds: heavy, deep and ominous. Everything is generated, so there are no recordings to license.

    python make_sounds.py <output folder>      (needs numpy, scipy and ffmpeg)

Mouth sounds are mono, because the game places them in the world. The tunnel is stereo: it is heard all around.
"""
import pathlib, subprocess, sys
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve

RATE = 48000
rng = np.random.default_rng(1729)


def clock(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def sweep(freq):
    """A sine whose frequency follows the array given, in Hz."""
    return np.sin(2 * np.pi * np.cumsum(freq) / RATE)


def band(signal, low, high, order=2):
    return sosfilt(butter(order, [low, high], "bandpass", fs=RATE, output="sos"), signal)


def lowpass(signal, freq, order=2):
    return sosfilt(butter(order, freq, "lowpass", fs=RATE, output="sos"), signal)


def moving_band(signal, centres, width=0.35, steps=24):
    """Band-passed noise whose centre glides: crossfades between fixed filters, so it never clicks."""
    grid = np.geomspace(max(30, centres.min()), centres.max() * 1.0001, steps)
    where = np.interp(np.log(centres), np.log(grid), np.arange(steps))
    out = np.zeros_like(signal)
    for i, centre in enumerate(grid):
        weight = np.clip(1 - np.abs(where - i), 0, 1)
        if weight.any():
            out += band(signal, centre * (1 - width), min(centre * (1 + width), RATE * 0.45)) * np.sqrt(weight)
    return out


def space(signal, seconds, mix, predelay=0.03):
    """A dark, deep synthetic hall: lows ring longest, highs die first, after a short gap. Mono in, mono out."""
    t = clock(seconds)
    noise = rng.standard_normal(len(t))
    tail = (lowpass(noise, 250) * np.exp(-4.0 * t / seconds) * 2.2
            + band(noise, 250, 1800) * np.exp(-6.0 * t / seconds)
            + band(noise, 1800, 7000) * np.exp(-11.0 * t / seconds) * 0.5)
    tail = np.concatenate([np.zeros(int(predelay * RATE)), tail])
    wet = fftconvolve(np.concatenate([signal, np.zeros(len(tail))]), tail)[: len(signal) + len(tail)]
    dry = np.concatenate([signal, np.zeros(len(tail))])
    return dry * (1 - mix) + wet / (np.abs(wet).max() + 1e-9) * np.abs(signal).max() * mix * 1.6


def far_away(signal, echoes=((0.42, 0.38, 900), (0.95, 0.24, 520), (1.7, 0.14, 300))):
    """Makes a sound feel vast and far off: its top dulled, and echoes coming back later and darker, as off something
    enormous in the distance."""
    dull = lowpass(signal, 2400, 2)
    out = np.concatenate([dull, np.zeros(int(2.0 * RATE))])
    for delay, gain, dark in echoes:
        i = int(delay * RATE)
        echo = lowpass(dull, dark, 2) * gain
        out[i:i + len(echo)] += echo[: len(out) - i]
    return out


def gliding_lowpass(signal, cutoff, order=2, block=256):
    """A low-pass whose cutoff (Hz, one per sample) moves: re-designed every few milliseconds, state carried over."""
    out = np.empty_like(signal)
    zi = None
    for start in range(0, len(signal), block):
        fc = float(np.clip(cutoff[min(start, len(cutoff) - 1)], 20, RATE * 0.45))
        sos = butter(order, fc, "lowpass", fs=RATE, output="sos")
        if zi is None:
            zi = np.zeros((sos.shape[0], 2))
        out[start:start + block], zi = sosfilt(sos, signal[start:start + block], zi=zi)
    return out


def saw(freq):
    """A raw sawtooth following the frequencies given; filtered afterwards, so its aliasing is never heard."""
    phase = np.cumsum(freq) / RATE
    return 2 * (phase - np.floor(phase)) - 1


def thump(t, at, top=110, bottom=28, fall=9, decay=2.2):
    """A deep body hit: a sine plunging from top to bottom Hz."""
    since = np.clip(t - at, 0, None)
    return sweep(bottom + (top - bottom) * np.exp(-since * fall)) * np.exp(-since * decay) * (t >= at)


def drift(t, speed, seed):
    """-1..1, wandering at random about speed times a second: never a regular wobble."""
    local = np.random.default_rng(seed)
    walk = lowpass(local.standard_normal(len(t)), max(0.05, speed), 2)
    return walk / (np.abs(walk).max() + 1e-12)


def crackles(t, rate, seed, sharp=3000):
    """Sparse electric snaps at random moments; rate (per second, per sample) can change over time."""
    local = np.random.default_rng(seed)
    hits = local.random(len(t)) < rate / RATE
    impulses = hits * local.choice([-1, 1], len(t)) * (0.3 + local.random(len(t)))
    snap = np.exp(-np.arange(int(0.012 * RATE)) / (0.0018 * RATE)) * local.standard_normal(int(0.012 * RATE))
    return sosfilt(butter(2, sharp, "highpass", fs=RATE, output="sos"), fftconvolve(impulses, snap)[: len(t)])


def drone(t, root, cutoff, seed, spread=0.012, bend=None):
    """A huge, heavy hum with no oscillator in it (steady synth tones read as a console boot sound): noise rung through
    deep, narrow resonances on a low root and its overtones, each drifting on its own, over a dark broadband rumble that
    breathes. Pitched like an enormous machine or the ground itself, never like a synth. cutoff (Hz, per sample) opens
    and closes the rumble; bend multiplies the pitch."""
    local = np.random.default_rng(seed)
    pitch = np.ones_like(t) if bend is None else bend
    source = local.standard_normal(len(t))
    tones = np.zeros_like(t)
    for i, (ratio, gain, width) in enumerate(((1, 1.0, 0.035), (1.5, 0.55, 0.03), (2, 0.7, 0.03), (3, 0.4, 0.025), (4.2, 0.22, 0.02))):
        wander = 1 + (0.012 + spread) * drift(t, 0.15 + 0.05 * i, seed * 10 + i)
        tones += gain * moving_band(source, np.maximum(22, root * ratio * pitch * wander), width, 10)
    tones /= np.abs(tones).max() + 1e-9
    rumble = gliding_lowpass(local.standard_normal(len(t)), cutoff, order=3)
    rumble /= np.abs(rumble).max() + 1e-9
    breathe = 0.8 + 0.2 * drift(t, 0.12, seed * 10 + 9)
    # Mostly the deep resonances; the broadband rumble (heard as wind) only a dark undertone.
    rumble = lowpass(rumble, 140, 2)
    rumble /= np.abs(rumble).max() + 1e-9
    return np.tanh(1.5 * (1.0 * tones + 0.28 * rumble) * breathe)


def groan(t, at, seed, size=1.0, base=None):
    """Something enormous under strain: noise exciting a bank of narrow, inharmonic resonances, sagging in pitch."""
    local = np.random.default_rng(seed)
    base = base or (38 + 50 * local.random())
    length = 1.2 + 1.6 * local.random()
    since = t - at
    env = np.clip(since / (0.35 * length), 0, 1) ** 2 * np.exp(-np.clip(since - 0.35 * length, 0, None) / (0.5 * length)) * (since >= 0)
    if not env.any():
        return np.zeros_like(t)
    excite = local.standard_normal(len(t)) * env
    sag = 1 - 0.06 * np.clip(since / length, 0, 1)
    out = np.zeros_like(t)
    for mode, gain in ((1, 1.0), (1.59, .8), (2.14, .6), (2.83, .45), (3.51, .3), (4.27, .2)):
        out += gain * moving_band(excite, np.maximum(25, base * mode * sag), 0.015, 10)
    return size * out / (np.abs(out).max() + 1e-9)


def impact(t, at, size=1.0, top=85, bottom=26):
    """A vast low hit: a plunging sub, a distorted dark burst, and pressure rolling off."""
    since = np.clip(t - at, 0, None)
    on = t >= at
    sub = thump(t, at, top=top, bottom=bottom, fall=2.8, decay=0.7)
    burst = lowpass(rng.standard_normal(len(t)), 220, 3) * np.exp(-since * 2.4) * on                 # clean: no distortion fizz
    roll = band(rng.standard_normal(len(t)), 30, 80, 3) * np.exp(-since * 0.8) * on
    return size * (1.0 * sub + 0.35 * burst / (np.abs(burst).max() + 1e-9) + 0.5 * roll / (np.abs(roll).max() + 1e-9))


def swell_into(t, at, seconds=2.5):
    """A reversed impact rising into the moment 'at', and stopping dead there: the air sucked out before a hit."""
    n = int(seconds * RATE)
    hit = impact(clock(seconds), 0.0, 1.0, top=70, bottom=24)
    tail = space(hit, 2.0, 0.7)[:n]
    rev = tail[::-1] * np.linspace(0, 1, n) ** 2
    out = np.zeros_like(t)
    end = int(at * RATE)
    start = max(0, end - n)
    out[start:end] = rev[n - (end - start):]
    return out / (np.abs(out).max() + 1e-9)


def looped(make, seconds, overlap=2.0):
    """Renders a little too much and folds the end over the start, so the loop point can't be heard."""
    long = make(clock(seconds + overlap))
    n, k = int(seconds * RATE), int(overlap * RATE)
    fade = np.sin(np.linspace(0, np.pi / 2, k)) ** 2
    out = long[..., :n].copy()
    out[..., :k] = long[..., :k] * np.sqrt(fade) + long[..., n:n + k] * np.sqrt(1 - fade)
    return out


def opening():
    """10 s: from silence a vast hum rises and strains, metal-like groans, the air sucked out into the rip at 3.8 s
    (the horn is its own sound), then the hum opening up and growling louder while it tears, and a huge low hit as the
    ring completes at 10 s. No wind, no pure tones."""
    t = clock(12.0)
    rip, done = 3.8, 10.0
    strain = np.clip(t / rip, 0, 1)
    after = np.clip((t - rip) / (done - rip), 0, 1) * (t >= rip)
    cutoff = 110 + 240 * strain ** 2 + 620 * after ** 1.5 - 480 * np.clip((t - done) / 1.5, 0, 1) * (t >= done)
    level = 0.15 + 0.45 * strain ** 2 + 0.4 * after
    level = level * np.clip(1 - (t - done - 0.2) / 1.6, 0.35, 1)
    hum = drone(t, 30.9, cutoff, 61) * level
    groans = groan(t, 0.7, 62, .8) + groan(t, 2.3, 63, .9) + groan(t, 5.2, 64, 1.0) + groan(t, 7.1, 65, 1.0) + groan(t, 8.6, 66, .7)
    mix = (0.8 * hum / np.abs(hum).max() + 0.55 * groans / np.abs(groans).max() + 0.9 * swell_into(t, rip, 2.6)
           + 1.2 * impact(t, done, 1.0))
    return space(far_away(np.tanh(1.2 * mix)), 7.0, 0.48, predelay=0.12)


def horn():
    """The rip: a vast, low, breathing blast, like a foghorn the size of a moon heard from far off. Its pitch comes from
    noise rung through the overtones of a low note (not an oscillator), opening up hard, then darkening and sagging."""
    t = clock(7.0)
    bend = 1 - 0.07 * np.clip((t - 3.5) / 3.5, 0, 1) ** 2
    attack = np.clip(t / 0.12, 0, 1)
    body = np.where(t < 4.4, 1.0, np.exp(-(t - 4.4) * 1.4))
    source = rng.standard_normal(len(t))
    blast = np.zeros_like(t)
    for n, gain in ((1, 1.0), (2, 0.8), (3, 0.6), (4, 0.4), (5, 0.28), (6, 0.18), (7.1, 0.1)):
        bright = np.clip(1.4 - 0.25 * n * (0.4 + 0.6 * np.clip(t / 2.5, 0, 1)), 0, 1)       # high overtones fade first
        blast += gain * bright * moving_band(source, 41.2 * n * bend * (1 + 0.004 * drift(t, 0.5, 300 + int(n * 10))), 0.012, 10)
    blast = np.tanh(2.0 * blast / np.abs(blast).max()) * attack * body
    sub = band(rng.standard_normal(len(t)), 34, 52, 3) * attack * body
    hit = impact(t, 0.0, 0.8, top=110, bottom=30)
    return space(far_away(0.9 * blast + 0.5 * sub / np.abs(sub).max() + 0.7 * hit), 6.0, 0.45, predelay=0.1)


def arc(seed):
    """One lightning discharge: a hard crack with a deep thud, a buzzing, stuttering bolt that strikes twice, sizzle, and
    distant thunder rolling off."""
    local = np.random.default_rng(seed)
    t = clock(2.4)
    length = 0.25 + 0.2 * local.random()
    restrike = length * (0.34 + 0.08 * local.random())
    gate = (np.exp(-t / 0.05) + 0.8 * np.exp(-np.clip(t - restrike, 0, None) / 0.04) * (t >= restrike)) * (t < length + 0.05)
    buzz_f = (70 + 60 * local.random()) * (1 + 0.35 * lowpass(local.standard_normal(len(t)), 40) * 8)
    buzz = saw(buzz_f) * (0.6 + 0.4 * (local.random(len(t)) > 0.3))                     # chopped, unsteady
    buzz = band(np.tanh(3 * buzz), 180, 6500) * gate
    crack_n = int(0.02 * RATE)
    crack = np.zeros_like(t)
    for at in (0.0, restrike):
        i = int(at * RATE)
        burst = local.standard_normal(crack_n) * np.exp(-np.arange(crack_n) / (0.0035 * RATE))
        crack[i:i + crack_n] += burst[: len(t) - i]
    crack = sosfilt(butter(2, 900, "highpass", fs=RATE, output="sos"), crack)
    sizzle = crackles(t, 900 * np.exp(-t / (length * 0.8)), seed + 100, sharp=4000)
    thud = thump(t, 0, top=80, bottom=28, fall=4.5, decay=1.3) + 0.6 * thump(t, restrike, top=72, bottom=28, fall=4.5, decay=1.5)
    boom = band(local.standard_normal(len(t)), 30, 90, 3) * np.exp(-t * 1.1) * np.clip(t / 0.03, 0, 1)      # the body you feel
    sound = 0.7 * buzz / np.abs(buzz).max() + 1.0 * crack / np.abs(crack).max() + 0.25 * sizzle / np.abs(sizzle).max() + 0.9 * thud
    # The pop travels off: its noise tail darkens and falls away, as if it rolled out into the distance.
    fall_off = gliding_lowpass(local.standard_normal(len(t)), 70 + 1100 * np.exp(-t * 1.6), order=2) * np.exp(-t * 1.0) * np.clip(t / 0.02, 0, 1)
    sound = sound + 0.5 * fall_off / np.abs(fall_off).max() + 0.7 * boom / np.abs(boom).max()
    sound = np.tanh(1.4 * sound)
    roll = lowpass(local.standard_normal(int(3.6 * RATE)), 130, 3) * np.exp(-clock(3.6) * 0.9) * (0.55 + 0.45 * np.clip(drift(clock(3.6), 1.5, seed + 7), 0, 1))
    out = np.concatenate([sound, np.zeros(len(roll) - len(sound))])
    out += 0.5 * roll / np.abs(roll).max() * np.clip(clock(3.6) / 0.12, 0, 1)
    return space(far_away(out, ((0.6, 0.34, 420), (1.4, 0.22, 230), (2.4, 0.12, 150))), 4.0, 0.42, predelay=0.08)


def hum():
    """The open mouth: a vast, heavy, slowly breathing hum, with groans of strain. Seamless. (Thunder is its own sound.)"""
    def make(t):
        breath = 0.5 + 0.5 * np.sin(2 * np.pi * t / 8 + 0.8)
        cutoff = 150 + 70 * breath + 25 * np.sin(2 * np.pi * t / 5.3)
        body = drone(t, 30.9, cutoff, 71) * (0.8 + 0.2 * breath)
        groans = groan(t, 2.0, 72, 0.6) + groan(t, 9.4, 73, 0.5)
        whisper = np.zeros_like(t)
        source = band(rng.standard_normal(len(t)), 150, 3000)
        morph = 0.5 + 0.5 * drift(t, 0.25, 41)
        for (f1a, f1b), (f2a, f2b) in (((700, 300), (1200, 870)), ((500, 400), (1700, 2000))):
            whisper += moving_band(source, f1a + (f1b - f1a) * morph, 0.08, 12) + 0.6 * moving_band(source, f2a + (f2b - f2a) * morph, 0.06, 12)
        whisper *= np.clip(drift(t, 0.4, 43) * 1.6 - 0.2, 0, 1) ** 2
        mix = (0.85 * body / np.abs(body).max() + 0.35 * groans / (np.abs(groans).max() + 1e-9)
               + 0.05 * whisper / (np.abs(whisper).max() + 1e-9))
        wet = space(np.tanh(1.1 * mix), 3.5, 0.4, predelay=0.1)
        return wet[: len(t)]
    return looped(make, 16, overlap=4.0)


def tunnel():
    """The ride: inside the hum itself, both sides, throbbing slowly, groaning around you. Stereo, seamless, no wind."""
    def make(t):
        sides = []
        for side in (0, 1):
            cutoff = 200 + 90 * np.sin(2 * np.pi * (0.07 + 0.02 * side) * t + side * 2.1)
            body = drone(t, 30.9 * (1 + 0.004 * side), cutoff, 81 + side, spread=0.016)
            throb = 0.75 + 0.25 * np.sin(2 * np.pi * 0.9 * t + side * 0.6) ** 2
            groans = groan(t, 3.0 + 5 * side, 83 + side, 0.6) + groan(t, 10.0 - 2 * side, 85 + side, 0.5)
            sides.append(np.tanh(1.1 * (0.85 * body * throb / np.abs(body).max() + 0.4 * groans / (np.abs(groans).max() + 1e-9))))
        return np.stack(sides)
    return looped(make, 16)


def passing():
    """Going in or coming out: the air sucked out, then a deep, wide hit. Stereo, no wind."""
    t = clock(3.6)
    swell = swell_into(t, 0.55, 0.55)
    hit = impact(t, 0.55, 1.0, top=110, bottom=26)
    mono = np.tanh(1.3 * (0.8 * swell + 1.0 * hit))
    return np.stack([mono, np.concatenate([np.zeros(int(0.012 * RATE)), mono[: -int(0.012 * RATE)]])])


def closing():
    """10 s of giving way: the hum sags in pitch and darkens, groans come faster, the air is sucked out into the pinch at
    9.72 s, then a vast implosion and its pressure rolling away for seconds while space settles."""
    t = clock(10.0 + 5.0)
    pinch = 9.72
    fall = np.clip(t / pinch, 0, 1)
    before = t < pinch
    hum = drone(t, 30.9, 380 - 250 * fall ** 1.3, 91, bend=1 - 0.22 * fall ** 1.6) * (0.7 + 0.3 * fall) * before
    groans = sum(groan(t, at, 92 + i, 0.6 + 0.4 * at / pinch) for i, at in enumerate((0.9, 2.7, 4.2, 5.5, 6.7, 7.7, 8.6)))
    mix = (0.75 * hum / np.abs(hum).max() + 0.55 * groans / np.abs(groans).max() + 1.0 * swell_into(t, pinch, 3.0)
           + 1.4 * impact(t, pinch + 0.04, 1.0, top=95, bottom=27))
    return space(far_away(np.tanh(1.2 * mix)), 7.5, 0.5, predelay=0.12)


def thunder(seed):
    """Distant thunder, heavy and deep: a dull far crack, a long slow roll with a sub-heavy body you feel, and echoes
    rolling back late and dark off something enormous. About 14 s."""
    local = np.random.default_rng(seed)
    t = clock(8.0)
    roll = np.zeros_like(t)
    for _ in range(9):
        at = local.random() * 3.6
        since = np.clip(t - at, 0, None)
        roll += (0.4 + 0.6 * local.random()) * np.clip(since / 0.15, 0, 1) * np.exp(-since * (0.6 + 0.9 * local.random())) * (t >= at)
    noise = local.standard_normal(len(t))
    body = lowpass(noise, 140, 3) * roll
    sub = band(local.standard_normal(len(t)), 32, 75, 3) * roll
    grit = 0.18 * band(noise, 140, 500) * roll ** 2
    crack = lowpass(band(noise, 200, 1200) * np.exp(-t / 0.08), 900, 2) * 0.5
    dry = body / np.abs(body).max() + 1.1 * sub / np.abs(sub).max() + grit + crack
    dry = np.tanh(1.3 * dry)
    out = far_away(dry, ((1.1, 0.55, 300), (2.4, 0.36, 190), (3.9, 0.22, 120)))
    return space(out, 6.5, 0.5, predelay=0.15)


def refused():
    """The drive can't do it: two flat, falling tones."""
    t = clock(.9)
    tone = np.where(t < .34, np.sin(2 * np.pi * 174 * t) * (t < .28), np.sin(2 * np.pi * 130.5 * t) * np.exp(-(np.clip(t - .34, 0, None)) * 5))
    return np.tanh(1.6 * lowpass(tone, 900)) * np.clip(t / .01, 0, 1)


def alarm():
    """A reactor klaxon: two rough tones falling, with a breath between, so it loops without a seam."""
    t = clock(1.6)
    out = np.zeros_like(t)
    for start, f0, f1 in ((0.0, 610, 560), (0.55, 470, 430)):
        u = t - start
        on = (u >= 0) & (u < 0.5)
        f = f0 + (f1 - f0) * np.clip(u / 0.5, 0, 1)
        phase = 2 * np.pi * np.cumsum(np.where(on, f, 0)) / RATE
        tone = np.tanh(2.4 * (np.sin(phase) + 0.5 * np.sin(2 * phase + 0.4) + 0.33 * np.sin(3 * phase)))
        env = np.clip(u / 0.012, 0, 1) * np.clip((0.5 - u) / 0.05, 0, 1)
        out += np.where(on, tone * env * (0.82 + 0.18 * np.sin(2 * np.pi * 31 * t)), 0)
    return lowpass(out, 4200)


def horned(freq, drive=2.4):
    """A rough horn following a pitch, which may glide."""
    phase = 2 * np.pi * np.cumsum(freq) / RATE
    return np.tanh(drive * (np.sin(phase) + 0.5 * np.sin(2 * phase + 0.4) + 0.33 * np.sin(3 * phase)))


def gate(u, length, rise=0.01, fall=0.04):
    """1 from u = 0 until length, with soft edges; 0 elsewhere."""
    return np.clip(u / rise, 0, 1) * np.clip((length - u) / fall, 0, 1)


def alarm_siren():
    """Rises and falls like an air raid siren; as it ends so it begins."""
    t = clock(4.0)
    f = 430 + 330 * 0.5 * (1 - np.cos(2 * np.pi * t / 4.0))
    f *= round(f.sum() / RATE) / (f.sum() / RATE)      # a whole number of waves, or the loop would click
    return lowpass(np.tile(horned(f, 1.6), 2), 3000)[len(t):]  # (the filter has settled by the second time round)


def alarm_red():
    """Whoop, whoop: a sweep upwards, twice, then a breath."""
    t = clock(2.0)
    out = np.zeros_like(t)
    for start in (0.0, 0.85):
        u = t - start
        k = np.clip(u / 0.7, 0, 1)
        out += horned(np.where((u >= 0) & (u < 0.7), 330 + 620 * k ** 1.6, 0), 2.0) * gate(u, 0.7, 0.02, 0.05)
    return lowpass(out, 4200)


def alarm_beeps():
    t = clock(1.0)
    out = np.zeros_like(t)
    for k in range(4):
        u = t - k * 0.17
        out += np.tanh(1.8 * np.sin(2 * np.pi * 1180 * u) + 0.5 * np.sin(2 * np.pi * 2360 * u)) * gate(u, 0.09, 0.003, 0.012)
    return lowpass(out, 5200)


def alarm_buzzer():
    t = clock(1.4)
    tone = np.sign(np.sin(2 * np.pi * 104 * t)) * 0.6 + np.sign(np.sin(2 * np.pi * 156.5 * t)) * 0.4
    return lowpass(tone * gate(t, 0.8, 0.008, 0.03) * (0.8 + 0.2 * np.sin(2 * np.pi * 26 * t)), 2300)


def alarm_evacuation():
    """High and low in turn, half a second each."""
    t = clock(1.0)
    return lowpass(horned(np.where(t < 0.5, 740, 0), 1.5) * gate(t, 0.5, 0.008, 0.02) + horned(np.where(t >= 0.5, 555, 0), 1.5) * gate(t - 0.5, 0.5, 0.008, 0.02), 3600)


def alarm_core():
    """A great low horn that swells, with a metallic tick counting over it."""
    t = clock(3.0)
    horn1 = horned(np.full_like(t, 92.0), 2.8) * gate(t, 1.9, 0.35, 0.6) + 0.6 * horned(np.full_like(t, 138.0), 2.0) * gate(t, 1.9, 0.6, 0.5)
    ticks = np.zeros_like(t)
    for k in range(6):
        u = t - k * 0.5
        ticks += np.where(u >= 0, np.sin(2 * np.pi * 1870 * u) * np.exp(-np.clip(u, 0, None) * 55), 0)
    return lowpass(horn1, 1500) + 0.55 * ticks


def save(folder, name, samples, peak_db, fade_out=True):
    data = np.atleast_2d(samples)
    if fade_out:
        k = int(.25 * RATE)
        data = data.copy()
        data[:, -k:] *= np.linspace(1, 0, k)
    data = data / np.abs(data).max() * 10 ** (peak_db / 20)
    raw = (data.T * 32767).astype("<i2").tobytes()
    target = folder / f"{name}.ogg"
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "s16le", "-ar", str(RATE), "-ac", str(len(data)), "-i", "-",
                    "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact", "-c:a", "libvorbis", "-q:a", "6", str(target)], input=raw, check=True)
    print(f"{target.name:14} {data.shape[1] / RATE:5.1f} s  {len(data)} ch  {target.stat().st_size // 1024} KB")


if __name__ == "__main__":
    out = pathlib.Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    save(out, "open", opening(), -4)
    save(out, "horn", horn(), -3)
    for i in range(4):
        save(out, f"arc{i + 1}", arc(500 + i * 37), -4)
    for i in range(3):
        save(out, f"thunder{i + 1}", thunder(700 + i * 53), -4)
    save(out, "hum", hum(), -8, fade_out=False)
    save(out, "tunnel", tunnel(), -6, fade_out=False)
    save(out, "pass", passing(), -4)
    save(out, "close", closing(), -3)
    save(out, "refuse", refused(), -6)
    save(out, "alarm", alarm(), -5, fade_out=False)
    for make in (alarm_siren, alarm_red, alarm_beeps, alarm_buzzer, alarm_evacuation, alarm_core):
        save(out, make.__name__, make(), -5, fade_out=False)
