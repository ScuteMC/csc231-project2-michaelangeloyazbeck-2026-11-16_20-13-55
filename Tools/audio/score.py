"""Render the campaign scores and one-shots from original note and envelope data.
Run python Tools/audio/score.py from the repository root with numpy and imageio-ffmpeg.
Provide clip names as arguments for a partial render. No external samples are used.
"""
from functools import lru_cache
from pathlib import Path
import subprocess
import sys

import imageio_ffmpeg
import numpy as np

RATE = 32000
TAU = np.pi * 2
OUT = Path("Assets/Resources/Sound")
FFMPEG = imageio_ffmpeg.get_ffmpeg_exe()


def seconds(duration):
    return np.arange(round(RATE * duration)) / RATE


def arc(t, attack=.004, release=.05):
    return np.minimum(1, t / attack) * np.clip((t[-1] - t) / release, 0, 1)


def hz(note):
    return 440 * 2 ** ((note - 69) / 12)


def sine(cycles):
    return np.sin(TAU * cycles)


def noise(t, lo, hi, salt=0):
    gen = np.random.default_rng(77 + salt)
    bins = np.fft.rfftfreq(len(t), 1 / RATE)
    random = gen.normal(size=len(bins)) + 1j * gen.normal(size=len(bins))
    gain = (bins / lo)**3 / (1 + (bins / lo)**3) / (1 + (bins / hi)**5)
    wave = np.fft.irfft(random * gain, len(t))
    return wave / np.std(wave)


@lru_cache(maxsize=160)
def tone(kind, note, length):
    t = seconds(length)
    f = hz(note)
    z = t * f
    if kind in ("glass", "harp", "copper"):
        partials = {"glass": (1, 2.005, 3.98, 5.37, 7.11),
                    "harp": (1, 2, 3.002, 4.01, 5.02, 6.03),
                    "copper": (1, 1.502, 2.43, 3.85, 5.7, 9.9)}[kind]
        a = 1.8 if kind == "glass" else 4 if kind == "harp" else 2.8
        y = sum(sine(m*z) * np.exp(-t * (1+i*.31)*a) * .58**i
                for i, m in enumerate(partials) if f*m < 14600)
        y += .12 * noise(t, 1300, 5400) * np.exp(-112*t)
        return (y * arc(t, .0015, .13)).astype("f")
    if kind == "bass":
        y = np.tanh(1.6 * (sine(z) + .39*sine(2*z) + .24*sine(3*z)))
        return (y * arc(t, .012, .07) * (.66+.34*np.exp(-14*t))).astype("f")
    if kind == "choir":
        y = 0
        for m in range(1, min(35, int(6500/f))):
            vowels = sum(v*np.exp(-((m*f-center)/width)**2)
                         for center, width, v in [(550,170,.9),(1100,160,.54),(2540,250,.28)])
            y += (.52 / m + vowels*.4) * sine(m*(z+.027*sine(4.6*t)))
        return (arc(t,.28,.42) * y * .6).astype("f")
    if kind == "flute":
        p = z + .047*sine(4.97*t)*np.minimum(1, t*4) + .28*np.exp(-60*t)
        y = sine(p) + .18*sine(2*p) + .13*sine(3*p) + .028*noise(t,700,3500)
        return (y*arc(t,.078,.15)*(.83+.13*sine(t*5.1))).astype("f")
    # A bowed ensemble with independent vibrato and a more percussive bow for short articulations.
    short = kind == "spiccato"
    y = 0
    for i, detune in enumerate([.996, 1, 1.003]):
        p = z * detune + .029*np.minimum(1, t*5)*sine(t*(4.72+i*.31)+i*.41)
        y += sum(sine(m*p+i*.08) / m**1.2 for m in range(1,min(18,int(7300/f))))
    y = y*.37 + .024*noise(t,800,4200)
    env = arc(t,.018,.04)*np.exp(-4*t) if short else arc(t,min(.135,length*.24),.16)
    return (y*env).astype("f")


@lru_cache(maxsize=16)
def drum(kind):
    if kind == "thump":
        t = seconds(.62)
        return arc(t,.001) * (sine(49*t+2.6*(1-np.exp(-48*t))) * np.exp(-8*t)
                              + noise(t,1200,4500)*.28*np.exp(-88*t))
    if kind == "frame":
        t = seconds(.52)
        return arc(t,.001) * (sine(146*t+.8*(1-np.exp(-86*t)))*np.exp(-20*t)
                              + .57*noise(t,550,7000)*np.exp(-11*t))
    if kind == "brass":
        t = seconds(.16)
        return arc(t,.0008) * noise(t,5800,11500)*np.exp(-43*t)
    if kind == "gears":
        t = seconds(.14)
        return arc(t,.0004) * (noise(t,2400,7500)+sine(t*1610)*.45) * np.exp(-63*t)
    t = seconds(2.4)
    return arc(t,.002,.21)*noise(t,2600,9800)*np.exp(-2.47*t)


class Mix:
    def __init__(self, duration, beat=1, loop=False):
        self.beat, self.loop = beat, loop
        self.wave = np.zeros((round(duration*RATE),2), dtype="f")

    def add(self, beat, sound, gain=1, pan=0):
        start = round(beat*self.beat*RATE)
        n = len(self.wave)
        if self.loop:
            start %= n
        data = (sound*gain)[:,None] * np.sqrt([1-pan, 1+pan])
        count = min(n-start,len(data))
        self.wave[start:start+count] += data[:count]
        if self.loop and count < len(data):
            self.wave[:len(data)-count] += data[count:]

    def note(self, beat, voice, pitch, length, level, pan=0):
        self.add(beat, tone(voice, pitch, round(length*self.beat,5)), level, pan)

    def hit(self, beat, kind, level, pan=0):
        self.add(beat, drum(kind), level, pan)

    def room(self, amount):
        # Wrap the reverb tail back to the first samples on looping clips.
        dry = self.wave.copy()
        for i in range(25):
            shift = round(RATE*(.029+i*.025+i*i*.0021))
            delay = np.roll(dry[:,::-1] if i % 2 else dry, shift, axis=0)
            if not self.loop:
                delay[:shift] = 0
            # Offset the right reflections slightly for width while keeping a
            # coherent mono sum on phones and single-speaker playback.
            d = round(RATE * (.005 + .00043*i))
            delay[:,1] = np.roll(delay[:,1], d)
            if not self.loop:
                delay[:d,1] = 0
            self.wave += delay * (amount*np.exp(-.11*i)*(-1)**(i//3))

    def finish(self, name, target=.145, room=.108):
        self.room(room)
        x = self.wave
        x -= x.mean(axis=0)
        x *= target / np.sqrt(np.mean(x*x))
        x = .84*np.tanh(x/.84)
        if not self.loop:
            x *= arc(seconds(len(x)/RATE), .001, .08)[:, None]
        dst = OUT / (name + ".ogg")
        subprocess.run([FFMPEG, "-v","error","-y","-f","f32le","-ar",str(RATE),"-ac","2",
                        "-i","pipe:0","-c:a","libvorbis","-q:a","6",str(dst)], input=x.astype("<f4").tobytes(),
                       check=True)
        # Inspect decoded levels, not just source floats. Catch encoder or mix defects.
        raw = subprocess.check_output([FFMPEG, "-v","error","-i",str(dst),"-f","f32le","pipe:1"])
        y = np.frombuffer(raw, dtype="<f4").reshape(-1,2)
        rms = np.sqrt(np.mean(y*y))
        peak = np.abs(y).max()
        assert .04 < rms < .25 and peak < 1 and abs(len(y)-len(x)) <= (0 if self.loop else 1024), name
        jump = max(abs(y[0]-y[-1]))
        if self.loop:
            assert jump < .08, (name,jump)
        print(f"{name} {len(y)/RATE:.2f}s peak {peak:.3f} RMS {20*np.log10(rms):.1f}dBFS "
              f"edge {jump:.4f}, {dst.stat().st_size//1024} KiB", flush=True)


# Each chord has a sub-bass and a close-position voicing. A common D minor
# melody changes meter from a 5/4 mechanism to a 6/8 flight and a 4/4 chase.
HARMONY = {
    "D": (38, (50,57,62,65)), "Bb": (34, (50,53,58,65)),
    "F": (41, (48,53,57,65)), "A": (33, (49,52,57,64)),
    "G": (31, (50,55,58,62)), "C": (36, (48,55,60,64)),
    "E": (40, (52,55,58,62)), "Eb": (39, (51,55,58,63)),
    "Dm9": (38, (53,57,60,64)), "Am": (33, (48,52,57,64)),
}


def strings(m, at, key, beats, gain, voice="strings"):
    _, notes = HARMONY[key]
    for i, pitch in enumerate(notes):
        m.note(at+i*.013,voice,pitch,beats+.23,gain,[.53,-.67,.21,-.27][i])


def melody(m, at, notes, voice, gain, pan, shift=0):
    for delta, pitch, span in notes:
        m.note(at+delta,voice,pitch+shift,span+.06,gain,pan)


def tideglass():
    m = Mix(120*60/108,60/108,True)
    chords = "D Bb G A D F Eb A D C Bb A G Bb E A Dm9 C G Am Bb G Eb A"
    lines = [
        [(0,74,1.5),(1.5,77,.5),(2,76,1),(3,69,1.4)],
        [(.5,70,.9),(1.5,74,.5),(2,77,1),(3,81,1),(4,79,.8)],
        [(0,79,1.8),(2,77,.5),(2.5,76,.5),(3,74,1.6)],
        [(0,73,2.4),(3,69,.8),(4,73,.8)]]
    for b,key in enumerate(chords.split()):
        k = b*5
        bass, chord = HARMONY[key]
        strings(m,k,key,5,.074 if b<8 else .096,"choir" if b%8<4 else "strings")
        m.note(k,"bass",bass,2.75,.25)
        m.note(k+3,"bass",bass+7 if b%2 else bass,1.48,.19)
        shape = [0,2,3,1,2,3,0,1,3,2] if b%2 else [1,2,0,2,3,1,0,3,1,2]
        for i,j in enumerate(shape):
            if b<4 and i%3==1: continue
            m.note(k+i/2+.015*(i%2),"harp",chord[j]+(12 if i%3==1 else 0),
                   1.4,.127 if i%3==0 else .084,.55*(-1)**j)
            m.hit(k+i/2+.008,"gears",.028+.032*(i in (0,6)),.67*(-1)**i)
        if b%4==0:
            m.note(k,"copper",chord[2],4.5,.105,-.3)
            m.hit(k,"air",.032)
        if b>=4 and b<20:
            m.hit(k,"thump",.42)
            m.hit(k+3,"frame",.124,-.16)
            if b>=8: m.hit(k+2.5,"thump",.23)
        if b<4 or b>=20:
            melody(m,k,lines[b%4],"glass",.145,.16)
        elif b>=8 and b<16:
            melody(m,k,lines[b%4],"flute",.165,-.11)
            melody(m,k+.06,lines[b%4],"glass",.085,.44,12)
        else:
            m.note(k+.5,"glass",chord[3]+12,3,.146,.32)
            m.note(k+3,"glass",chord[2]+12,2,.098,-.39)
        for i in range(3):
            t = seconds(.36)
            x = sine((260+i*50)*t+480*t*t)*np.exp(-22*t)*arc(t)*.05
            m.add(k+(i*1.23+b*.732)%5,x,1,.48*(-1)**i)
    m.finish("Tideglass",.154,.123)


def above_the_bells():
    m = Mix(60,60/144,True)
    progressions = [
        "D Bb F C G Bb C A", "D F Bb C G Bb E A", "Bb C D F Bb G Am A",
        "G Bb D Am G Bb Eb A", "D Bb F C G Bb C A", "G Bb F C Bb G E A"]
    verse = [
        [(0,69,.8),(1,74,.5),(1.5,77,1.3)], [(0,79,.5),(.5,77,1),(1.5,74,1.3)],
        [(0,72,1), (1,69,.5),(1.5,72,.5),(2,77,1)], [(0,76,1.5),(1.5,79,1.4)],
        [(0,82,1),(1,81,.5),(1.5,79,1.4)], [(0,77,1.4),(1.5,74,1.2)],
        [(0,72,.5),(.5,74,1),(1.5,76,1.45)], [(0,73,2),(2,69,.75)]]
    chorus = [
        [(0,81,1.5),(1.5,79,.5),(2,77,1)],[(0,76,1),(1,79,.5),(1.5,84,1.35)],
        [(0,86,1),(1,84,.5),(1.5,81,1.4)], [(0,77,1.4),(1.5,81,1.4)],
        [(0,82,1),(1,81,.5),(1.5,77,1.4)], [(0,79,1.4),(1.5,74,1.4)],
        [(0,76,1.45),(1.5,72,1.4)],[(0,73,1),(1,76,.5),(1.5,81,1.4)]]
    for b,key in enumerate(" ".join(progressions).split()):
        k = b*3
        bass, chord = HARMONY[key]
        drop = b in range(24,30)
        m.note(k,"bass",bass,2.84,.22 if drop else .285)
        strings(m,k,key,3,.082,"choir" if drop or b>=40 else "strings")
        if b%8==0:
            m.hit(k,"air",.063,.29)
            m.note(k,"copper",chord[2]+12,4.5,.09,-.48)
        for i,j in enumerate([0,2,3,1,2,3] if b%2==0 else [0,1,3,2,1,2]):
            m.note(k+i*.5,"harp",chord[j]+12,1.15,.118 if i%3==0 else .069,.57*(-1)**i)
            if not drop:
                m.note(k+i*.5,"spiccato",chord[(i%2)*2],.46,.144 if i%3==0 else .076,-.33)
                m.hit(k+i*.5,"brass",.036 if i%3 else .063,.54)
        if not drop:
            m.hit(k,"thump",.47)
            m.hit(k+1.5,"frame",.21,-.15)
            if b%4==3 or b>=32: m.hit(k+2,"thump",.29)
            if b%8==7:
                for j in range(4): m.hit(k+2+j*.25,"frame",.104+j*.041,.62-.34*j)
        phrase = (chorus if 16<=b<24 or b>=40 else verse)[b%8]
        melody(m,k,phrase,"flute" if b<24 else "strings",.183 if not drop else .136,.09,-12 if drop else 0)
        if 16<=b<24 or b>=32:
            melody(m,k+.023,phrase,"strings" if b<24 else "flute",.096,-.34,-12)
        if b%4==3:
            m.add(k+1.65,drum("air")[::-1],.04,.5)
    m.finish("AboveTheBells",.161,.087)


def escapement():
    # 7/8 in 2+2+3. The long final pulse is the catch in the clockwork.
    m = Mix(40, 60/126,True)
    chords = "D Dm9 Bb A D F Eb A G Bb D C G Bb E A D Eb D A Bb G Eb A"
    for b,key in enumerate(chords.split()):
        k = b*3.5
        bass, chord = HARMONY[key]
        strings(m,k,key,3.5,.081,"choir" if b<8 else "strings")
        m.note(k,"bass",bass,1.85,.29)
        m.note(k+2,"bass",bass+7,1.4,.26)
        if b%4==0:
            m.hit(k,"air",.054,.37)
            m.note(k,"copper",chord[0],3.5,.15,-.33)
        for i,j in enumerate([0,2,1,2,3,2,1] if b%2==0 else [1,2,0,2,3,1,0]):
            m.hit(k+i*.5,"gears",.1 if i%2==0 else .055,.6*(-1)**i)
            m.note(k+i*.5,"spiccato",chord[j],.48,.14 if i in (0,2,4) else .092,-.22)
            if b>=8:
                m.note(k+i*.5+.025,"harp",chord[3-j]+12,1.15,.096,.48)
        for i,p in enumerate([2,3,1] if b%4<2 else [3,2,0]):
            m.note(k+i,"glass",chord[p]+12,1.8,.13,.35*(-1)**i)
            if b>=16: m.note(k+i,"strings",chord[p],1.25,.105,-.38)
        m.hit(k,"thump",.47)
        m.hit(k+1,"frame",.165,.25)
        m.hit(k+2,"thump",.39)
        m.hit(k+3,"frame",.12,-.42)
        if b%4==3:
            m.hit(k+2.75,"frame",.138,-.19)
            m.hit(k+3.25,"frame",.18,.37)
    m.finish("Escapement",.162,.091)


def black_meridian():
    m = Mix(54,60/160,True)
    chords = ("D Eb D A D Bb G A D F Eb A Bb G E A "
              "D Eb D Eb Bb G Eb A D Bb F C G Bb E A D Eb G A").split()
    calls = [
        [(0,74,1.3),(1.5,77,.5),(2,76,1),(3,69,.8)],
        [(0,70,1),(1,67,.5),(1.5,70,.5),(2,75,1.75)],
        [(0,74,.75),(1,69,.5),(1.5,74,1.25),(3,77,.7)],
        [(0,76,1),(1,73,.5),(1.5,69,1),(3,73,.8)]]
    for b,key in enumerate(chords):
        k = 4*b
        bass, chord = HARMONY[key]
        breakbeat = 16<=b<20
        strings(m,k,key,4,.096,"choir" if 8<=b<24 else "strings")
        m.note(k,"bass",bass,3.91,.31)
        m.note(k,"copper",chord[0],3.6,.116,.05)
        if b%4==0:
            m.hit(k,"air",.073)
            m.note(k,"copper",chord[3]+12,4.5,.11,.47)
        if not breakbeat:
            for i in range(8):
                accent = i in (0,3,6)
                idx = (0,2,0,3,1,0,2,1)[i]
                m.note(k+i*.5,"spiccato",chord[idx]-12,.48,.152 if accent else .095,-.44)
                m.note(k+i*.5+.014,"spiccato",chord[idx],.46,.119 if accent else .063,.45)
                m.hit(k+i*.5,"brass",.079 if accent else .034,.62)
                if b >= 24:
                    m.note(k+i*.5+.25,"harp",chord[3-i%3]+12,.95,.089,.25*(-1)**i)
        for i in ([0,3.5] if breakbeat else [0,.75,1.5,2.5,3.5] if b%2 else [0,1.5,2,3.25]):
            m.hit(k+i,"thump",.56 if i==0 else .43)
        for i in ([2] if breakbeat else [1,3]):
            m.hit(k+i,"frame",.27,-.17)
        if b%4==3:
            for j in range(4): m.hit(k+3+j*.25,"frame",.13+j*.045,-.51+.26*j)
        if breakbeat:
            melody(m,k,calls[b%4],"glass",.19,.19)
        elif b<4 or 20<=b<24 or b>=32:
            melody(m,k,calls[b%4],"strings",.204,.11)
            melody(m,k+.022,calls[b%4],"flute",.118,-.28,-12)
        else:
            for j,idx in enumerate([2,3,1,2] if b%2 else [1,2,3,2]):
                m.note(k+j,"strings",chord[idx]+12,1.21,.164,-.07)
                m.note(k+j+.03,"glass",chord[idx]+12,1.63,.095,.34)
    m.finish("BlackMeridian",.168,.085)


def effects():
    # Directional wind through a narrow aperture, then a bright harmonic snap.
    m = Mix(.87)
    t = seconds(.65)
    for i in [-1,1]:
        m.add(.018, noise(t,540,3100,i)*np.exp(-((t-.13)/.087)**2),.24,i*.68)
    m.add(0,sine(85*t+6*(1-np.exp(-20*t))) * arc(t) * np.exp(-8*t),.54)
    m.add(0,sine(92*t+840*t*t)*np.exp(-((t-.127)/.078)**2),.36)
    m.note(.17,"glass",81,.63,.27,.48)
    m.finish("Surge",.119,.073)

    m = Mix(1.52)
    for i,n in enumerate([62,69,74,81,86]):
        m.note(i*.049,"glass",n,1.28,.21-i*.024,.57*(-1)**i)
    m.hit(0,"thump",.23)
    m.finish("Resonance",.097)

    m = Mix(.79)
    m.note(0,"harp",74,.66,.36,-.13)
    m.note(.055,"glass",81,.68,.25,.15)
    m.hit(.01,"gears",.075)
    m.finish("Shard",.104,.068)

    m = Mix(.93)
    t = seconds(.58)
    m.add(0,sine(1300*t/(1+5*t))*np.exp(-19*t)*arc(t),.62)
    m.hit(.065,"thump",.54)
    for j,n in enumerate([86,93,98]): m.note(.085+j*.021,"copper",n,.75,.18,.45*(-1)**j)
    m.finish("Stitch",.132,.072)

    m = Mix(.54)
    t = seconds(.36)
    for start, f in [(0,398),(.13,567)]:
        m.add(start, (sine(f*t+220*t*t)+.23*sine(2*f*t))*arc(t,.018)*np.exp(-15*t),.45)
    m.finish("Warning",.132,.033)

    m = Mix(2.71)
    m.hit(.02,"thump",1.15)
    m.hit(.05,"air",.13)
    t = seconds(2.55)
    m.add(.025, noise(t,44,196)*arc(t,.014)*np.exp(-2.1*t),.41)
    m.add(.025, (sine(49*t+4.3*(1-np.exp(-14*t)))+.41*sine(96*t))*arc(t)*np.exp(-2*t),.62)
    for j,n in enumerate([50,57,62,66,69,74,81]):
        m.note(.06+j*.056,"glass",n,2.25,.22,.55*(-1)**j)
    m.finish("Rupture",.116,.097)

    m = Mix(1.83)
    t = seconds(1.6)
    m.add(0,noise(t,120,720)*arc(t,.032,.54)*np.exp(-1.22*t),.17)
    for j,n in enumerate([38,45,50,57]):
        m.note(.055*j,"choir",n,1.51,.5,.38*(-1)**j)
        m.note(.055*j,"strings",n,1.53,.36,-.41*(-1)**j)
    m.hit(0,"thump",.97)
    m.finish("Awakening",.147)

    m = Mix(1.01)
    m.hit(0,"frame",.55)
    m.hit(.035,"thump",.77)
    for j,n in enumerate([90,98,89,84,103,98,83]):
        m.note(.015*j,"glass",n,.69,.14,.62*(-1)**j)
    m.finish("Fracture",.128,.081)

    m = Mix(.74)
    t = seconds(.61)
    for i in [-1,1]:
        m.add(0,noise(t,710,4600,i)*np.exp(-((t-.171)/.139)**2)*arc(t,.065),.12,.76*i)
    m.add(0,sine(315*t+70*t*t)*np.exp(-((t-.21)/.14)**2)*arc(t,.084),.064)
    m.finish("Silk",.078,.078)

    m = Mix(.41)
    t = seconds(.37)
    m.add(0,sine(130*t+12*(1-np.exp(-69*t))) * arc(t,.0005) * np.exp(-19*t),.52)
    m.add(0,noise(t,530,5300)*arc(t,.0006)*np.exp(-25*t),.23)
    m.finish("Bolt",.098,.04)


def ambience():
    # These beds drift across the musical meter. Water drops sit in the
    # foreground, with diffuse steam and slow hydraulic strokes behind them.
    m = Mix(19,loop=True)
    gen = np.random.default_rng(42)
    t = seconds(19)
    for side in [-1,1]:
        swell = .085+.027*sine(3*t/19+side*.15)+.012*sine(11*t/19)
        m.add(0,noise(t,92,370,side)*swell,1,.74*side)
        m.add(0,noise(t,500,3600,side*17)*swell,.45,-.77*side)
    drop = seconds(.21)
    for i in range(120):
        f = gen.uniform(530,1900)
        bubble = sine(f*drop*(1+2.3*drop))*np.exp(-37*drop)*arc(drop,.003)
        m.add(gen.uniform(0,19),bubble,gen.uniform(.046,.21),gen.uniform(-.96,.96))
    for i in range(8):
        at = i*19/8
        m.hit(at,"gears",.17,.53)
        m.note(at+.08,"copper",38 if i%2==0 else 45,1.35,.26,-.34)
        m.add(at+.14,drum("air"),.029,.36)
    m.finish("Cistern",.103,.12)

    m = Mix(23,loop=True)
    t = seconds(23)
    for side in [-1,1]:
        gust = .09+.053*sine(4*t/23+side*.06)+.025*sine(7*t/23)
        m.add(0,noise(t,78,560,side+36)*gust,1,.65*side)
        m.add(0,noise(t,730,2600,side+43)*gust,.34,-.72*side)
    for i in range(7):
        m.note(i*3+.38,"glass",[81,86,89,81,74,81,86][i],2.2,.057,(-1)**i*.81)
        v = seconds(3)
        m.add(i*3+.28,sine(440*v+1.8*sine(v*.45))*arc(v,.95,1.1),.016,-.65*(-1)**i)
    m.finish("Aerie",.107,.094)


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True, parents=True)
    for name, render in [("Tideglass", tideglass), ("AboveTheBells", above_the_bells),
                         ("Escapement", escapement), ("BlackMeridian", black_meridian), ("effects", effects), ("ambience", ambience)]:
        if len(sys.argv) == 1 or name in sys.argv[1:]:
            render()
