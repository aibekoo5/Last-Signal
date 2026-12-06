"""Synthesises every sound of the game from plain waves and noise (no samples).

Run from the project root:  python Tools/gen_audio.py     (needs numpy and scipy)
"""
import os
import wave
import numpy as np
from scipy.signal import butter, lfilter

SR = 44100
OUT = "Assets/_Game/Audio"
rng = np.random.default_rng(7)


def osc(phase, shape):
    cycle = (phase / (2 * np.pi)) % 1.0
    return {"sine": np.sin(phase), "square": np.where(cycle < .5, 1., -1.),
            "pulse": np.where(cycle < .25, 1., -1.), "tri": 4 * np.abs(cycle - .5) - 1}[shape]


def sweep(f0, f1, sec, shape="square"):
    f = np.linspace(f0, f1, int(sec * SR))
    return osc(2 * np.pi * np.cumsum(f) / SR, shape)


def filt(x, hz, kind="low"):
    b, a = butter(2, hz / (SR / 2), kind)
    return lfilter(b, a, x)


def decay(x, power=1.5, attack=.004):
    n, a = len(x), int(attack * SR)
    env = np.linspace(1, 0, n) ** power
    env[:a] *= np.linspace(0, 1, a)
    return x * env


def noise(sec):
    return rng.uniform(-1, 1, int(sec * SR))


def hz(midi):
    return 440 * 2 ** ((midi - 69) / 12)


def note(midi, sec, shape="square", power=1.2):
    return decay(osc(2 * np.pi * hz(midi) * np.arange(int(sec * SR)) / SR, shape), power)


def seq(notes, shape="square"):
    return np.concatenate([note(m, s, shape) for m, s in notes])


def write(name, x, peak):
    x = x / np.max(np.abs(x)) * peak
    os.makedirs(OUT, exist_ok=True)
    with wave.open(f"{OUT}/{name}.wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())


def music(bpm, chords, lead, drums):
    """One bar per chord (root, minor?), then the lead line. The tail wraps to the start, so it loops."""
    step = 60 / bpm / 4
    total = int(len(chords) * 16 * step * SR)
    mix = np.zeros(total + SR * 2)

    def put(sound, at, gain):
        i = int(at * step * SR)
        mix[i:i + len(sound)] += sound * gain

    for bar, (root, minor) in enumerate(chords):
        s = bar * 16
        chord = [root, root + (3 if minor else 4), root + 7, root + 12]
        for k in (0, 6, 8, 14):
            put(filt(note(root - 12, step * 3, "tri", .7), 1500), s + k, .5)
        for k in range(0, 16, 2):
            put(filt(note(chord[(0, 2, 1, 3, 2, 1, 3, 2)[k // 2]] + 12, step * 2.5, "pulse", 1.8), 3500), s + k, .13)
        if drums:
            for k in (0, 8):
                put(decay(sweep(140, 45, .16, "sine"), 2), s + k, .7)
            for k in (4, 12):
                put(decay(filt(noise(.13), 1500, "high"), 3), s + k, .2)
            for k in range(2, 16, 4):
                put(decay(filt(noise(.04), 7000, "high"), 3), s + k, .14)
    for midi, at, length in lead:
        put(filt(note(midi, length * step, "square", .6), 2600), at, .17)
    loop = mix[:total]
    loop[:SR * 2] += mix[total:]
    return loop


def main():
    write("shoot", filt(decay(sweep(1250, 380, .11, "pulse"), 1.5), 5000), .35)
    write("hit", decay(sweep(420, 260, .07, "square"), 2) * .5 + decay(filt(noise(.07), 4000), 3), .45)
    write("explode", decay(filt(noise(.45), 1100), 2) + .6 * decay(sweep(150, 40, .45, "sine"), 2), .75)
    write("hurt", filt(decay(sweep(520, 130, .28, "square"), 1), 2500), .6)
    write("part", seq([(84, .05), (91, .11)]), .35)
    write("battery", seq([(76, .07), (81, .07), (85, .07), (88, .22)]), .45)
    write("tool", seq([(67, .08), (74, .08), (79, .25)]), .5)
    write("medkit", seq([(72, .09), (79, .2)], "tri"), .6)
    write("click", decay(sweep(900, 700, .05, "sine"), 2), .5)
    write("enemyshoot", filt(decay(sweep(700, 250, .16, "square"), 1.5), 2500), .35)
    write("dash", filt(decay(sweep(260, 780, .3, "pulse"), .8), 2500), .4)
    write("repair", np.concatenate([decay(filt(noise(.09), 2500, "high"), 3) + .5 * note(m, .09, "tri") for m in (84, 79) * 8]) * .8, .45)
    write("win", seq([(72, .12), (76, .12), (79, .12), (84, .2), (79, .1), (84, .6)]), .55)
    write("lose", filt(seq([(67, .2), (63, .2), (60, .2), (55, .7)]), 2500), .55)
    write("music_menu", music(84, [(57, 1), (53, 0), (48, 0), (55, 0)] * 2,
                              [(76, 0, 8), (72, 8, 8), (69, 16, 12), (72, 32, 8), (76, 40, 8), (74, 48, 14),
                               (81, 64, 8), (79, 72, 8), (77, 80, 12), (76, 96, 8), (72, 104, 8), (71, 112, 14)], False), .5)
    lead = [(69, 0, 4), (72, 4, 4), (76, 8, 6), (74, 14, 2), (72, 16, 4), (69, 20, 4), (65, 24, 8),
            (67, 32, 4), (72, 36, 4), (76, 40, 8), (74, 48, 6), (71, 54, 2), (67, 56, 8)]
    high = [(m + (12 if i % 3 == 0 else 0), a + 128, n) for i, (m, a, n) in enumerate(lead)]
    write("music_level", music(118, [(57, 1), (53, 0), (48, 0), (55, 0)] * 4,
                               [(m, a + 64, n) for m, a, n in lead] + high, True), .5)


if __name__ == "__main__":
    main()
