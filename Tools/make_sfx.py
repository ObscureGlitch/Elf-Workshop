"""Procedural SFX for Elf Workshop. Pure Python (no numpy), no downloads.

Run from the ElfWorkshop folder:  python Tools/make_sfx.py
Writes 44.1 kHz mono 16-bit WAVs to Assets/Art/Audio/Resources/, where Sfx.Play("name") loads them.
Seeded, so reruns give identical files.
"""
import math, os, random, struct, wave

SR = 44100
OUT = os.path.join("Assets", "Art", "Audio", "Resources")
rng = random.Random(7)


def silence(sec):
    return [0.0] * int(SR * sec)


def mix(dst, src, at_sec=0.0, gain=1.0):
    o = int(at_sec * SR)
    for i, v in enumerate(src):
        if o + i < len(dst):
            dst[o + i] += v * gain
    return dst


def noise(sec):
    return [rng.uniform(-1, 1) for _ in range(int(SR * sec))]


def lowpass(x, cutoff):
    a = 1 - math.exp(-2 * math.pi * cutoff / SR)
    y, out = 0.0, []
    for v in x:
        y += a * (v - y)
        out.append(y)
    return out


def highpass(x, cutoff):
    lp = lowpass(x, cutoff)
    return [v - l for v, l in zip(x, lp)]


def bandpass(x, lo, hi):
    return lowpass(highpass(x, lo), hi)


def tone(freq, sec, decay, partials=((1, 1.0),)):
    """Sum of sine partials (ratio, amp), each with an exponential decay; 3 ms attack to avoid clicks."""
    n = int(SR * sec)
    out = []
    for i in range(n):
        t = i / SR
        v = sum(a * math.exp(-t / (decay * (1.0 / r) ** 0.5)) * math.sin(2 * math.pi * freq * r * t) for r, a in partials)
        out.append(v * min(1.0, t / 0.003))
    return out


def sweep(f0, f1, sec, decay):
    out, ph = [], 0.0
    n = int(SR * sec)
    for i in range(n):
        t = i / SR
        f = f0 * (f1 / f0) ** (i / n)
        ph += 2 * math.pi * f / SR
        out.append(math.sin(ph) * math.exp(-t / decay) * min(1.0, t / 0.002))
    return out


BELL = ((1, 1.0), (2.0, 0.5), (2.76, 0.35), (5.4, 0.15))  # inharmonic bell partials


def note(midi):
    return 440.0 * 2 ** ((midi - 69) / 12)


def sleigh_bells(sec, density=25):
    out = silence(sec)
    t = 0.0
    while t < sec - 0.05:
        hit = tone(rng.uniform(4800, 5600), 0.06, 0.02, ((1, 1.0), (1.41, 0.6), (1.73, 0.4)))
        mix(out, hit, t, rng.uniform(0.3, 1.0))
        t += rng.expovariate(density)
    return out


# ---------- the sounds ----------

def crinkle():  # paper sheet sprayed or stuck: dry crackly bursts
    out = silence(0.32)
    for _ in range(28):
        at = rng.uniform(0, 0.24)
        grain = highpass(noise(rng.uniform(0.004, 0.018)), 2500)
        grain = [v * math.exp(-i / (SR * 0.004)) for i, v in enumerate(grain)]
        mix(out, grain, at, rng.uniform(0.3, 1.0))
    return [v * (1 - i / len(out)) ** 0.5 for i, v in enumerate(out)]


def tape_rip():  # pulled tape: buzzy torn noise with a rising tooth rate, then a little "thwip"
    sec = 0.42
    body = bandpass(noise(sec), 700, 5000)
    out, ph = [], 0.0
    for i, v in enumerate(body):
        t = i / SR
        ph += 2 * math.pi * (30 + 60 * t / sec) / SR
        env = min(1.0, t / 0.02) * (1 - t / sec) ** 0.7
        out.append(v * abs(math.sin(ph)) * env)
    out += silence(0.1)
    return mix(out, sweep(1400, 350, 0.07, 0.03), 0.4, 0.5)


def shake_rattle():  # gift being shaken: woody clacks and rustle grains
    sec = 1.2
    out = silence(sec)
    t = 0.0
    while t < sec - 0.03:
        clack = tone(rng.uniform(700, 1100), 0.03, 0.008)
        rustle = bandpass(noise(0.025), 1500, 6000)
        rustle = [v * math.exp(-i / (SR * 0.006)) for i, v in enumerate(rustle)]
        g = rng.uniform(0.4, 1.0)
        mix(out, clack, t, g)
        mix(out, rustle, t, g * 0.6)
        t += rng.uniform(0.045, 0.07)
    return out


def score_ding():  # score revealed
    return tone(note(84), 1.4, 0.5, BELL)  # C6


def score_great():  # great wrap: quick rising bell arpeggio plus sleigh bells
    out = silence(1.7)
    for k, m in enumerate((84, 88, 91, 96)):  # C6 E6 G6 C7
        mix(out, tone(note(m), 1.2, 0.45, BELL), k * 0.09, 0.8)
    return mix(out, sleigh_bells(0.8), 0.0, 0.35)


def jingle():  # round start / title sting: original bell melody over sleigh bells
    out = silence(2.4)
    melody = ((79, 0.0), (84, 0.18), (83, 0.36), (79, 0.54), (81, 0.72), (84, 0.9), (88, 1.1))
    for m, at in melody:
        mix(out, tone(note(m), 1.1, 0.35, BELL), at, 0.7)
    return mix(out, sleigh_bells(1.6, 30), 0.0, 0.4)


def pop():  # pick something up
    return sweep(320, 950, 0.08, 0.03)


def bonk():  # something lands or hits
    thud = lowpass(noise(0.12), 400)
    thud = [v * math.exp(-i / (SR * 0.025)) for i, v in enumerate(thud)]
    return mix(sweep(190, 85, 0.14, 0.04), thud, 0.0, 1.5)


def tear():  # a stack of paper ripping off in one piece: longer, lower rip with a crinkly tail
    sec = 0.38
    body = bandpass(noise(sec), 300, 3500)
    out, ph = [], 0.0
    for i, v in enumerate(body):
        t = i / SR
        ph += 2 * math.pi * (55 - 25 * t / sec) / SR   # tooth rate slows as it lets go
        env = min(1.0, t / 0.01) * (1 - t / sec) ** 0.5
        out.append(v * (0.4 + 0.6 * abs(math.sin(ph))) * env)
    return mix(out + silence(0.1), crinkle(), 0.25, 0.4)


def windup():  # before the shake: ratchet clicks that speed up and rise in pitch
    sec = 0.7
    out = silence(sec + 0.05)
    t, gap = 0.0, 0.09
    while t < sec:
        f = 600 + 900 * t / sec
        click = tone(f, 0.02, 0.005, ((1, 1.0), (2.3, 0.4)))
        mix(out, click, t, 0.5 + 0.5 * t / sec)
        t += gap
        gap = max(0.025, gap * 0.88)
    return out


SOUNDS = {
    "sfx_crinkle": crinkle,
    "sfx_tape_rip": tape_rip,
    "sfx_shake_rattle": shake_rattle,
    "sfx_score_ding": score_ding,
    "sfx_score_great": score_great,
    "sfx_jingle": jingle,
    "sfx_pop": pop,
    "sfx_bonk": bonk,
    "sfx_tear": tear,
    "sfx_windup": windup,
}


def write(name, samples):
    peak = max(1e-9, max(abs(v) for v in samples))
    data = b"".join(struct.pack("<h", int(32767 * 0.8 * v / peak)) for v in samples)  # normalize to -2 dBFS
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data)
    return len(samples) / SR


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for name, make in SOUNDS.items():
        sec = write(name, make())
        assert 0.05 < sec < 3.0, f"{name} has an odd length: {sec:.2f}s"
        print(f"{name}.wav  {sec:.2f}s")
