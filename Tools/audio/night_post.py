"""Original Vesper music and foley. Render with python Tools/audio/night_post.py."""
from functools import lru_cache

import numpy as np

from score import Mix, arc, hz, noise, seconds, sine


@lru_cache(maxsize=64)
def felt(pitch, length=3.4):
    """Two slightly detuned strings, a felt attack and a sympathetic octave."""
    t = seconds(length)
    z = hz(pitch) * t
    y = np.zeros_like(t)
    for n, volume in enumerate((1, .47, .23, .18, .055, .04, .021), start=1):
        partial = n * (1 + .00016 * n * n)
        wave = sine(z * partial) + .65 * sine(z * partial * 1.0014)
        y += wave * volume * np.exp(-(1.16 + .26 * n) * t)
    y += .17 * noise(t, 720, 3500, pitch) * np.exp(-82 * t)
    y += .18 * sine(2 * z) * np.exp(-.9 * t) * (1 - np.exp(-8 * t))
    return (y * arc(t, .006, .42)).astype("f")


def knock(note, salt):
    t = seconds(.25)
    wood = sum(sine(t * hz(note) * n) * gain * np.exp(-t * decay)
               for n, gain, decay in ((1, 1, 33), (1.71, .58, 41), (2.82, .35, 53)))
    wood += .68 * noise(t, 310, 2950, salt) * np.exp(-126 * t)
    return (wood * arc(t, .0018, .03)).astype("f")


def tap_pair(m, at, gain, pan):
    m.add(at, knock(52, 1), gain, pan)
    m.add(at + .216 / m.beat, knock(55, 8), gain * .95, pan + .13)


# The two repeated notes address the window. Night ends in a suspended A and
# morning resolves the same tune upward, with the F natural replaced by F sharp.
night = [
    (38, 50, 57, 62, 65), (34, 50, 53, 58, 62), (41, 48, 57, 60, 65), (36, 48, 55, 60, 64),
    (38, 50, 57, 62, 65), (43, 50, 55, 58, 62), (34, 50, 53, 60, 65), (33, 52, 57, 61, 64),
]
day = [
    (38, 50, 57, 62, 66), (43, 50, 55, 59, 62), (35, 50, 54, 59, 62), (33, 52, 57, 62, 64),
    (43, 50, 55, 59, 62), (40, 52, 55, 59, 64), (33, 52, 57, 61, 64), (38, 50, 57, 62, 66),
]
tune = [
    [(0, 69), (.5, 69), (1, 74), (2.5, 76)], [(0, 77), (2, 74)], [(0, 72), (1.5, 69), (2, 67)],
    [(0, 64), (2, 67)], [(0, 69), (.5, 69), (1, 74), (2.5, 81)], [(0, 79), (1, 77), (2, 74)],
    [(0, 72), (.75, 70), (1.5, 69), (2, 65)], [(0, 64), (1, 61), (2.5, 64)],
]
answer = [
    [(0, 69), (.5, 69), (1, 74), (2.5, 76)], [(0, 79), (1.5, 78), (2.25, 76)],
    [(0, 74), (1.5, 71), (2.5, 69)], [(0, 64), (2, 69)], [(0, 71), (1.5, 74), (2, 79)],
    [(0, 76), (1, 71), (1.75, 67), (2.5, 64)], [(0, 69), (.5, 69), (1.5, 73)], [(0, 74)]
]


def song(morning):
    beat = .875 if morning else .75
    m = Mix(beat * 48, beat, True)
    for bar in range(16):
        i = bar % 8
        at = 3 * bar
        bass, a, b, c, d = (day if morning else night)[i]
        wide = .16 + .34 * (i % 2)
        m.add(at, felt(bass), .29, -.1)
        for j, (when, pitch) in enumerate(((0, a), (.54, b), (1.05, d), (1.55, c), (2, b), (2.54, c))):
            if morning and (bar < 8 and j in (2, 3, 5) or bar > 13 and j > 2):
                continue
            m.note(at + when, "harp", pitch, 1.9, .125 if j else .20, wide * (-1)**j)
        if not morning:
            m.note(at, "strings", bass + 12, 3.4, .26, -.21)
            m.note(at + .14, "choir", d, 3.1, .22, .3)
            if bar >= 8:
                m.note(at + .045, "strings", b, 2.8, .16, .22)
                m.note(at + 1.14, "glass", d + 12, 2.32, .055, .5)
        elif 4 <= bar < 13:
            m.note(at + .20, "choir", c, 3.05, .18, -.24)
        for k, (offset, pitch) in enumerate((answer if morning else tune)[i]):
            if morning and bar == 0:
                offset += .33
            pan = -.14 + .17 * (k % 2)
            m.add(at + offset, felt(pitch), .25 if k == 0 else .213, pan)
            if not morning and bar >= 8 and k == 0:
                m.note(at + offset + .025, "flute", pitch, 1.08, .16, -.31)
            if bar in (0, 4, 8, 12) and k < 2:
                m.note(at + offset, "glass", pitch + 12, 1.12, .086, .36)
        if bar in (3, 11):
            tap_pair(m, at + 2.35, .075, -.4)
    m.finish("Homeward" if morning else "NightPost", .119 if morning else .133, .158)


def letters():
    m = Mix(2.4)
    tap_pair(m, 0, .42, -.12)
    for j, (when, note) in enumerate(((.04, 69), (.26, 69), (.44, 74), (.7, 81))):
        m.note(when, "glass", note, 1.4, .3, -.26 + j * .17)
        m.add(when, felt(note - 12), .16)
    m.finish("Postmark", .118, .125)
    m = Mix(1.35)
    tap_pair(m, .03, .56, .04)
    m.finish("TwoKnocks", .105, .14)
    m = Mix(.73)
    t = seconds(.6)
    y = .35 * noise(t, 860, 5300, 42) * np.exp(-((t - .12) / .09)**2)
    y += .36 * sine(t * (230 + 520 * t)) * np.exp(-6*t)
    m.add(0, (y * arc(t, .013, .08)).astype("f"), .84, -.09)
    m.note(.074, "copper", 76, .55, .32, .18)
    m.note(.134, "glass", 81, .55, .19, .28)
    m.finish("Latch", .109, .072)


if __name__ == "__main__":
    song(False)
    song(True)
    letters()
