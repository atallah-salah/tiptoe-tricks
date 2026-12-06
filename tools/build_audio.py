#!/usr/bin/env python3
"""Original sound effects + music loop for Tiptoe Tricks, synthesised with numpy (no samples). Writes Assets/Resources/sfx/*.wav"""
import numpy as np, wave, os
SR = 22050; OUT = '/workspace/tiptoe-tricks/Assets/Resources/sfx/'; os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(3)
def T(d): return np.arange(int(d * SR)) / SR
def env(n, a=.01, r=None, curve=2.0):
    t = np.linspace(0, 1, n); e = np.minimum(1, t / max(a, 1e-4)); return e * (1 - t) ** curve
def save(name, x, gain=.8):
    x = np.asarray(x, float); m = np.max(np.abs(x)) + 1e-9; x = x / m * gain
    d = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with wave.open(OUT + name + '.wav', 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())
def lp(x, k):  # one-pole lowpass, k in (0,1]
    y = np.zeros_like(x); a = 0.
    for i in range(len(x)): a += (x[i] - a) * k; y[i] = a
    return y
def bp_noise(n, f, q=6):
    x = rng.standard_normal(n); X = np.fft.rfft(x); fr = np.fft.rfftfreq(n, 1 / SR); X *= np.exp(-((fr - f) / (f / q)) ** 2); return np.fft.irfft(X, n)
def tone(f, d, kind='sin'):
    t = T(d); ph = 2 * np.pi * np.cumsum(np.broadcast_to(f, t.shape)) / SR
    if kind == 'sin': return np.sin(ph)
    if kind == 'tri': return 2 / np.pi * np.arcsin(np.sin(ph))
    if kind == 'saw': return 2 * ((ph / (2 * np.pi)) % 1) - 1
    if kind == 'sq': return np.sign(np.sin(ph))
def pluck(f, d, bright=.5):
    t = T(d); x = np.zeros_like(t)
    for h in range(1, 7): x += np.sin(2 * np.pi * f * h * t) * (bright ** (h - 1)) * np.exp(-t * (3 + h * 2.5))
    return x
# ---------------- UI + player
save('click', tone(1200, .05, 'tri') * env(int(.05 * SR), .002, curve=3), .45)
save('tap', tone(np.linspace(900, 600, int(.06 * SR)), .06) * env(int(.06 * SR), .002), .35)
save('step', lp(rng.standard_normal(int(.07 * SR)), .25) * env(int(.07 * SR), .003, curve=3), .25)
n = int(.35 * SR); save('pickup', (tone(np.where(T(.35) < .12, 660, 990), .35, 'tri') + .4 * tone(np.where(T(.35) < .12, 1320, 1980), .35)) * env(n, .005, curve=1.5), .5)
n = int(.6 * SR); r = rng.standard_normal(n); k = (np.sin(2 * np.pi * 9 * T(.6)) > 0) * 1.0; save('rustle', bp_noise(n, 3000, 2) * k * env(n, .02, curve=1), .35)
n = int(.45 * SR); save('armed', (tone(1320, .45) + .6 * tone(1980, .45) + .3 * tone(2640, .45)) * env(n, .003, curve=2.5), .45)
n = int(.25 * SR); save('nope', tone(np.linspace(300, 220, n), .25, 'sq') * env(n, .005, curve=1.5) * .5, .3)
n = int(.5 * SR); save('hide', bp_noise(n, 900, 1.5) * env(n, .05, curve=2), .35)
# ---------------- neighbour + reactions
def voice(f0s, d, vowel=(700, 1200), vib=6, noise=.08):
    t = T(d); f0 = np.interp(t, np.linspace(0, d, len(f0s)), f0s) * (1 + .02 * np.sin(2 * np.pi * vib * t))
    ph = 2 * np.pi * np.cumsum(f0) / SR; x = np.zeros_like(t)
    for h in range(1, 30):
        fh = f0 * h; a = np.exp(-((fh - vowel[0]) / 160) ** 2) + .6 * np.exp(-((fh - vowel[1]) / 220) ** 2) + .15 / h
        x += a * np.sin(h * ph)
    return x + noise * rng.standard_normal(len(t))
n = int(.55 * SR); save('huh', voice([140, 190], .55, (600, 1000)) * env(n, .03, curve=1.2), .55)
n = int(.7 * SR); save('hey', voice([220, 260, 200], .7, (800, 1700)) * env(n, .02, curve=1), .6)
n = int(.9 * SR); save('grumble', voice([110, 95, 120, 90], .9, (500, 900), vib=11, noise=.2) * env(n, .05, curve=1), .55)
n = int(1.0 * SR); save('yell', voice([260, 330, 300, 240], 1.0, (850, 1500), vib=8) * env(n, .02, curve=1), .65)
n = int(1.1 * SR); save('scream', voice([420, 520, 480, 380], 1.1, (900, 1400), vib=9) * env(n, .02, curve=.8), .6)
n = int(1.1 * SR); f = 90 + 60 * np.abs(np.sin(2 * np.pi * 7 * T(1.1))) * (1 - T(1.1) / 1.1 * .5)
save('whoopee', (lp(tone(f, 1.1, 'saw') + .5 * rng.standard_normal(n), .18)) * env(n, .03, curve=.8), .7)
n = int(.8 * SR); save('splash', (bp_noise(n, 1800, 1.2) + .5 * bp_noise(n, 600, 2)) * env(n, .005, curve=2.5), .6)
n = int(.6 * SR); save('boing', tone(180 + 300 * np.abs(np.sin(T(.6) * 22)) * (1 - T(.6) / .6), .6, 'tri') * env(n, .005, curve=1.5), .55)
n = int(1.0 * SR); save('sizzle', bp_noise(n, 5000, 1.5) * (0.6 + .4 * rng.random(n)) * env(n, .05, curve=1), .4)
n = int(.9 * SR); ah = voice([300, 340], .45, (800, 1300)) * env(int(.45 * SR), .2, curve=.3); choo = bp_noise(int(.45 * SR), 3500, 1) * env(int(.45 * SR), .005, curve=3)
save('sneeze', np.concatenate([ah * .6, choo * 1.4]), .65)
n = int(.7 * SR); save('bleurgh', voice([180, 120, 100], .7, (450, 800), vib=14, noise=.3) * env(n, .03, curve=1), .6)
n = int(.9 * SR); x = lp(rng.standard_normal(n), .08) * env(n, .002, curve=4) * 2 + tone(np.linspace(120, 50, n), .9) * env(n, .002, curve=3)
save('bang', x, .8)
n = int(1.2 * SR); save('honk', (tone(392, 1.2, 'saw') + tone(494, 1.2, 'saw')) * lp(np.ones(n), .01) * (1 - np.linspace(0, 1, n) ** 6), .45)
n = int(1.2 * SR); save('bell', sum(np.sin(2 * np.pi * 1800 * T(1.2) * h) * np.exp(-T(1.2) * (2 + h)) for h in (1, 2.4, 3.9)) * (np.sin(2 * np.pi * 22 * T(1.2)) > 0), .5)
n = int(1.6 * SR); save('bong', sum(np.sin(2 * np.pi * 196 * h * T(1.6)) * np.exp(-T(1.6) * (1 + h)) / h for h in (1, 2, 2.76, 4.1)), .6)
n = int(1.2 * SR); drum = np.zeros(n)
for i, (tt, f0) in enumerate([(0, 180), (.15, 140), (.3, 90)]):
    s0 = int(tt * SR); m = n - s0; drum[s0:] += tone(np.linspace(f0, f0 * .6, m), m / SR) * np.exp(-np.arange(m) / SR * 14)
cy = bp_noise(n - int(.45 * SR), 7000, 1) * np.exp(-np.arange(n - int(.45 * SR)) / SR * 3); drum[int(.45 * SR):] += cy * .8
save('drums', drum, .7)
n = int(.5 * SR); save('quack', voice([520, 380], .5, (1100, 2400), vib=30, noise=.1) * env(n, .01, curve=1), .5)
n = int(1.4 * SR); x = np.zeros(n)
for i in range(10): s0 = int(i * .12 * SR); m = int(.1 * SR); x[s0:s0 + m] += tone(80 + 20 * (i % 3), .1, 'saw')[:min(m, n - s0)] * env(min(m, n - s0), .002)
save('metal', lp(x + .3 * rng.standard_normal(n) * (x != 0), .5), .55)
# ---------------- dog
def bark():
    n = int(.22 * SR); return voice([500, 380], .22, (900, 1800), vib=0, noise=.35) * env(n, .005, curve=1.5)
save('bark', np.concatenate([bark(), np.zeros(int(.08 * SR)), bark() * .8]), .6)
n = int(.6 * SR); save('snore', bp_noise(n, 300, 1.5) * np.sin(np.pi * np.linspace(0, 1, n)) ** 2, .25)
# ---------------- audience + game states
def laugh(d=2.2, voices=7):
    n = int(d * SR); x = np.zeros(n)
    for v in range(voices):
        f0 = rng.uniform(140, 320); rate = rng.uniform(5, 7.5); st = rng.uniform(0, .25); vw = (rng.uniform(650, 900), rng.uniform(1100, 1500))
        tt = T(d); g = (np.sin(2 * np.pi * rate * (tt - st)) > .1) * (tt > st)
        g = lp(g.astype(float), .02)
        x += voice([f0 * 1.1, f0, f0 * .85], d, vw, vib=rate, noise=.25) * g * rng.uniform(.5, 1)
    return x * env(n, .05, curve=1.3)
save('laugh', laugh(), .7)
n = int(2.0 * SR); clap = np.zeros(n)
for i in range(260): s0 = rng.integers(0, n - 800); clap[s0:s0 + 400] += bp_noise(400, rng.uniform(1500, 3500), 2) * np.exp(-np.arange(400) / 60)
save('applause', clap * env(n, .15, curve=1.2), .55)
def arp(notes, d=.12, kind='tri', tail=.5):
    out = []
    for i, f in enumerate(notes):
        dd = d if i < len(notes) - 1 else tail; n = int(dd * SR); out.append((tone(f, dd, kind) + .5 * tone(f * 2, dd)) * env(n, .005, curve=1.5))
    return np.concatenate(out)
save('combo', arp([523, 659, 784, 1047], .08, tail=.35), .5)
save('win', np.concatenate([arp([523, 659, 784], .13), arp([1047, 988, 1047, 1319], .1, tail=.9)]), .55)
save('lose', arp([392, 370, 349, 330], .28, 'saw', tail=.9) * .8, .45)
save('alert', arp([880, 1175], .07, 'sq', tail=.25), .35)
save('star', arp([1319, 1760], .06, tail=.4), .4)
# ---------------- music: sneaky pizzicato bass + vibraphone melody, 108 bpm swing, 16 bars loop
bpm = 108; beat = 60 / bpm; bars = 16; L = int(bars * 4 * beat * SR); mus = np.zeros(L)
def put(x, t0, g=1.):
    s0 = int(t0 * SR); m = min(len(x), L - s0)
    if m > 0: mus[s0:s0 + m] += x[:m] * g
prog = [('Dm', 146.8), ('Dm', 146.8), ('Gm', 196.0), ('A7', 110.0)] * 4
chord = {'Dm': [293.7, 349.2, 440.0], 'Gm': [392.0, 466.2, 587.3], 'A7': [277.2, 329.6, 392.0]}
for b, (c, root) in enumerate(prog):
    t0 = b * 4 * beat
    walk = [root, root * 1.5, root * 2, root * 1.5] if c != 'A7' else [root * 2, root * 1.89, root * 1.68, root * 1.5]
    for i, f in enumerate(walk): put(pluck(f / 2, beat * .9, .35), t0 + i * beat + (beat * .08 if i % 2 else 0), .9)
    for i in (1, 3):  # soft brush + chord stabs on the off-beats
        put(bp_noise(int(.12 * SR), 6000, 1) * env(int(.12 * SR), .005, curve=3), t0 + i * beat + beat * .66, .12)
        for f in chord[c]: put(pluck(f, beat * .5, .25), t0 + i * beat + beat * .66, .16)
mel = [(0, 587.3, 1), (1.66, 698.5, .34), (2, 659.3, 1), (3, 587.3, 1), (4, 523.3, 1.5), (6, 440, 2),
       (8, 466.2, 1), (9.66, 587.3, .34), (10, 523.3, 1), (11, 466.2, 1), (12, 440, 1.5), (13.66, 554.4, 2.34),
       (16, 587.3, .66), (16.66, 587.3, .34), (17, 698.5, 1), (18, 880, 2), (20, 784, .66), (20.66, 698.5, .34), (21, 659.3, 1), (22, 587.3, 2),
       (24, 466.2, 1), (25, 587.3, 1), (26, 698.5, 1), (27, 659.3, 1), (28, 554.4, 2), (30, 440, 2)]
for rep in range(2):
    for (bt, f, d) in mel:
        t0 = (rep * 32 + bt) * beat; dd = d * beat; t = T(dd + .4)
        x = (np.sin(2 * np.pi * f * t) + .25 * np.sin(2 * np.pi * f * 4 * t) * np.exp(-t * 8)) * np.exp(-t * 2.2) * (1 + .15 * np.sin(2 * np.pi * 5.5 * t))
        put(x, t0, .35)
# simple room reverb (comb filters), then make the loop seamless by folding the tail onto the start
tail = int(1.5 * SR); y = np.concatenate([mus, np.zeros(tail)])
rv = np.zeros_like(y)
for dly, g in ((.031, .5), (.047, .45), (.071, .4), (.097, .35)):
    dsm = int(dly * SR); buf = y.copy()
    for k in range(1, 6): rv[dsm * k:] += buf[:len(buf) - dsm * k] * (g ** k)
y = y + rv * .35; y[:tail] += y[L:L + tail]; y = y[:L]
save('music', y, .6)
print('audio ok', len(os.listdir(OUT)))
