"""Festive music loop: the public-domain "Jingle Bells" chorus (Pierpont, 1857) on music-box bells, an oom-pah
bass and soft sleigh bells. Seamless loop (note tails wrap to the start). Uses make_sfx's synth helpers.

Run from ElfWorkshop:  python Tools/make_music.py [out_dir]   ->  music_festive.wav (44.1 kHz mono 16-bit)
"""
import math, os, sys
sys.path.insert(0, os.path.dirname(__file__))
from make_sfx import SR, BELL, tone, note, sleigh_bells, lowpass, write
import make_sfx

BEAT = 0.42   # ~143 bpm, bouncy
G4, A4, B4, C5, D5 = 67, 69, 71, 72, 74
L1 = [(B4, 1), (B4, 1), (B4, 2), (B4, 1), (B4, 1), (B4, 2), (B4, 1), (D5, 1), (G4, 1.5), (A4, 0.5), (B4, 4)]
L2 = [(C5, 1), (C5, 1), (C5, 1.5), (C5, 0.5), (C5, 1), (B4, 1), (B4, 1), (B4, 0.5), (B4, 0.5), (B4, 1), (A4, 1), (A4, 1), (B4, 1), (A4, 2), (D5, 2)]
L4 = L2[:9] + [(D5, 1), (D5, 1), (C5, 1), (A4, 1), (G4, 4)]
MELODY = L1 + L2 + L1 + L4
BARS = ["G", "G", "G", "G", "C", "G", "D", "D", "G", "G", "G", "G", "C", "G", "D", "G"]
CHORD = {"G": (43, (55, 59, 62)), "C": (48, (55, 60, 64)), "D": (50, (54, 57, 62))}   # bass, triad (G3 B3 D4 etc.)
PLUCK = ((1, 1.0), (2, 0.35), (3, 0.12))


def build():
    beats = sum(d for _, d in MELODY)
    assert beats == 64, beats
    n = int(round(beats * BEAT * SR))
    out = [0.0] * n

    def put(samples, at, gain):   # wraps tails past the end back to the start: a seamless loop
        o = int(at * SR)
        for i, v in enumerate(samples):
            out[(o + i) % n] += v * gain

    t = 0.0
    for m, d in MELODY:
        put(tone(note(m + 12), min(1.6, d * BEAT + 0.6), 0.45, BELL), t, 0.30)     # music box an octave up
        put(tone(note(m), d * BEAT * 0.95 + 0.15, 0.25, PLUCK), t, 0.22)          # warm pluck doubling
        t += d * BEAT
    for b, name in enumerate(BARS):
        bass, triad = CHORD[name]
        t0 = b * 4 * BEAT
        for k in (0, 2):
            put(tone(note(bass if k == 0 else bass + 7), BEAT * 1.2, 0.3, PLUCK), t0 + k * BEAT, 0.42)
        for k in (1, 3):
            for m in triad:
                put(tone(note(m), BEAT * 0.6, 0.12, PLUCK), t0 + k * BEAT, 0.07)
    bells = sleigh_bells(beats * BEAT, density=4)
    put(bells, 0.0, 0.10)
    for k in range(int(beats * 2)):   # soft shaker on every eighth note
        put(make_sfx.highpass(make_sfx.noise(0.05), 6000), k * BEAT / 2, 0.05 if k % 2 else 0.09)
    out = lowpass(out, 9000)
    peak = max(abs(v) for v in out)
    return [v / peak * 0.6 for v in out]


if __name__ == "__main__":
    if len(sys.argv) > 1:
        make_sfx.OUT = sys.argv[1]
    os.makedirs(make_sfx.OUT, exist_ok=True)
    s = build()
    write("music_festive", s)
    print(f"music_festive.wav  {len(s) / SR:.2f}s")
