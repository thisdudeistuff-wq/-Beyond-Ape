"""Synthesise every sound in the game. usage: make.py  -> client/public/assets/audio/{sfx,loops}.pack
Loops carry a quarter second of wrap-around on both sides, so the player can loop them exactly whatever the codec's delay is."""
import io, json, os, struct, subprocess, sys, zlib
from multiprocessing import Pool
import numpy as np
from scipy.signal import butter, sosfilt, sosfiltfilt, fftconvolve
SR = 44100; OUT = os.path.join(os.path.dirname(__file__), '../../client/public/assets/audio'); TAU = 2 * np.pi
SFX, LOOPS = {}, {}
def sfx(name, n=1, br=80): return lambda f: SFX.update({name + (str(i) if n > 1 else ''): (f, i, br) for i in range(n)}) or f
def loop(name, d, br=112): return lambda f: LOOPS.update({name: (f, d, br)}) or f
R = np.random.default_rng(1)
T = lambda d: np.arange(int(d * SR + 1e-6)) / SR
def filt(x, lo=None, hi=None, o=2):
    if lo and hi: s = butter(o, [lo, min(hi, SR * .49)], 'band', fs=SR, output='sos')
    elif lo: s = butter(o, lo, 'high', fs=SR, output='sos')
    else: s = butter(o, min(hi, SR * .49), 'low', fs=SR, output='sos')
    return sosfilt(s, x, axis=0)
def noise(d, lo=None, hi=None, o=2): x = R.normal(size=int(d * SR + 1e-6)); return filt(x, lo, hi, o) if lo or hi else x
def brown(d): x = filt(np.cumsum(R.normal(size=int(d * SR + 1e-6))), 12); return x / np.abs(x).max()
def slow(d, f, seed=None):
    """Smooth random control signal, -1..1."""
    n = max(4, int(d * f) + 4); g = np.random.default_rng(seed) if seed is not None else R; p = g.uniform(-1, 1, n); x = np.linspace(0, n - 3, int(d * SR + 1e-6)); i = x.astype(int); u = x - i; u = u * u * (3 - 2 * u); return p[i] * (1 - u) + p[i + 1] * u
def env(d, a=.003, k=6., hold=0.): t = T(d); return np.minimum(1, t / a) * np.exp(-np.maximum(0, t - a - hold) * k)
def fade(x, a=.005, b=.05): n, m = min(int(a * SR + 1e-6), len(x) // 4), min(int(b * SR + 1e-6), len(x) // 2); x = x.copy(); s = (slice(None),) + (None,) * (x.ndim - 1); x[:n] *= np.linspace(0, 1, n)[s]; x[-m:] *= np.linspace(1, 0, m)[s]; return x
def modal(d, fs, ds, am, jit=.0): t = T(d); return sum(a * np.exp(-t * k) * np.sin(TAU * f * (1 + jit * R.uniform(-1, 1)) * t + R.uniform(0, 6)) for f, k, a in zip(fs, ds, am))
def osc(f, d=None): p = np.cumsum(np.broadcast_to(f, int(d * SR + 1e-6)) if d else f) / SR; return p
sine = lambda f, d=None: np.sin(TAU * osc(f, d)); saw = lambda f, d=None: 2 * (osc(f, d) % 1) - 1
def ir(rt, lo=120, hi=6000, pre=.01, w=1.0): d = rt * 1.2; n = int(d * SR + 1e-6); x = R.normal(size=(n, 2)) * np.exp(-6.9 * np.arange(n) / SR / rt)[:, None]; x = filt(x, lo, hi); x[:int(pre * SR + 1e-6)] = 0; m = x.mean(1, keepdims=True); x = m + (x - m) * w; return x / np.sqrt((x ** 2).sum(0)).max()
def verb(x, rt=1.2, mix=.3, hi=6000, lo=120, tail=True, pre=.012):
    st = x if x.ndim == 2 else np.stack([x, x], 1); h = ir(rt, lo, hi, pre); w = np.stack([fftconvolve(st[:, c], h[:, c]) for c in (0, 1)], 1); w = w if tail else w[:len(st)]; o = np.zeros_like(w); o[:len(st)] = st * (1 - mix); return o + w * mix
def shape(x, k): return np.tanh(x * k) / np.tanh(k)
def norm(x, p=.9): return x / max(np.abs(x).max(), 1e-9) * p
def put(o, x, at, g=1.): i = max(0, int(at * SR + 1e-6)); n = min(len(x), len(o) - i); o[i:i + n] += x[:n] * g if x.ndim == o.ndim else (x[:n, None] * g if o.ndim == 2 else x[:n].mean(1) * g); return o
def form(x, fs, bw=.09, g=None): return sum((g[i] if g else 1) * filt(x, f * (1 - bw), f * (1 + bw)) for i, f in enumerate(fs))
def pan(x, p): a = (p + 1) * np.pi / 4; return np.stack([x * np.cos(a), x * np.sin(a)], 1)

# ---------------------------------------------------------------------------------------------- hands and bodies
def slap(lo, hi, body, bk, nk, nh, mix=.55, click=.0, d=.32):
    x = noise(d, lo, hi) * env(d, .0012, nk) * mix; x /= max(np.abs(x).max(), 1e-9); b = sum(np.sin(TAU * f * (T(d) + .012 * (1 - np.exp(-T(d) * 40)))) * np.exp(-T(d) * k) for f, k in zip(body, bk)); b /= max(np.abs(b).max(), 1e-9); o = x * mix + b * (1 - mix)
    if click: o += noise(d, 2500, 9000) * env(d, .0004, 220) * click
    return norm(fade(filt(o, None, nh)))
@sfx('slap_carpet', 4)
def _(i): return slap(90, 1500, [95 + i * 7, 160], [34, 50], 55, 2600, .5)
@sfx('slap_wall', 4)
def _(i): return slap(200, 3200, [140 + i * 9, 265, 410], [30, 42, 60], 60, 5200, .45, .10)
@sfx('slap_concrete', 4)
def _(i): return slap(500, 6500, [120 + i * 8], [55], 75, 9000, .72, .35)
@sfx('slap_metal', 4)
def _(i): x = modal(.9, np.array([212, 371, 548, 804, 1177, 1690, 2410]) * (1 + i * .035), [9, 11, 14, 17, 22, 28, 36], [1, .8, .65, .5, .4, .25, .16]); return norm(fade(x * .55 + np.pad(slap(300, 5000, [110], [40], 70, 9000, .6, .3), (0, len(x) - int(.32 * SR + 1e-6))) * .7))
@sfx('slap_tile', 4)
def _(i): x = verb(slap(900, 7500, [230 + i * 14], [70], 95, 12000, .75, .5), .9, .22).mean(1); return norm(fade(x[:int(.9 * SR + 1e-6)], .001, .3))
@sfx('slap_wood', 4)
def _(i): return norm(fade(modal(.4, np.array([148, 236, 402, 655, 980]) * (1 + i * .04), [24, 28, 36, 50, 70], [1, .8, .55, .3, .2]) + noise(.4, 700, 5000) * env(.4, .001, 95) * .5))
@sfx('slap_wet', 4)
def _(i): x = slap(600, 6000, [130 + i * 10], [50], 45, 8000, .8, .2, .4); s = noise(.4, 1800, 9000) * env(.4, .02, 14) * (.5 + .5 * slow(.4, 60)); return norm(fade(x + s * .25))
@sfx('slap_glass', 2)
def _(i): return norm(fade(modal(.6, np.array([640, 1390, 2280, 3710]) * (1 + i * .06), [18, 22, 30, 40], [1, .6, .4, .2]) + noise(.6, 2000, 9000) * env(.6, .0006, 140) * .5))
@sfx('slap_leaf', 3)
def _(i): d = .55; x = np.zeros(int(d * SR + 1e-6)); [put(x, noise(.05, 2200, 10000) * env(.05, .002, 90), R.uniform(0, .4) ** 1.4, R.uniform(.2, 1)) for _ in range(26)]; return norm(fade(x), .7)
@sfx('slap_climb', 3)
def _(i): return norm(fade(modal(.5, np.array([180, 305, 512, 866, 1430]) * (1 + i * .05), [14, 17, 24, 32, 44], [1, .8, .5, .35, .2]) + noise(.5, 300, 2500) * env(.5, .002, 60) * .7))
@sfx('bounce')
def _(i): d = .5; f = 95 + 180 * np.exp(-T(d) * 9) + 30 * np.sin(TAU * 17 * T(d)) * np.exp(-T(d) * 6); return norm(fade(np.sin(TAU * osc(f)) * env(d, .004, 8) + noise(d, 200, 900) * env(d, .002, 40) * .2))
@sfx('land', 3)
def _(i): return slap(60, 900, [62 + i * 6, 110], [18, 26], 30, 1500, .45, 0, .5)
@sfx('splash_small', 3)
def _(i): d = .7; x = noise(d, 700, 7000) * env(d, .006, 11) * (.6 + .4 * slow(d, 40)); [put(x, np.sin(TAU * osc(np.linspace(500, 1500 + 500 * R.random(), int(.05 * SR + 1e-6)))) * env(.05, .004, 50), R.uniform(.05, .5), .4) for _ in range(9)]; return norm(fade(x))
@sfx('splash_big', 2)
def _(i): d = 1.6; x = noise(d, 180, 5000) * env(d, .012, 4.5) + noise(d, 60, 260) * env(d, .01, 9) * 1.4; [put(x, np.sin(TAU * osc(np.linspace(300 + 300 * R.random(), 1200, int(.07 * SR + 1e-6)))) * env(.07, .005, 40), R.uniform(.2, 1.4), .35) for _ in range(22)]; return norm(fade(x))
@sfx('grab')
def _(i): return norm(fade(noise(.12, 300, 3000) * env(.12, .004, 45) + modal(.12, [190], [40], [.8])), .6)
@sfx('throw')
def _(i): d = .3; return norm(fade(filt(noise(d), 350, 1900) * np.sin(np.pi * np.minimum(1, T(d) / .26)) ** 2, .01, .08), .45)
# ---------------------------------------------------------------------------------------------- interface
def blip(f, d=.09, k=38, h=(1, .35, .12)): return norm(fade(modal(d, [f, f * 2, f * 3.01], [k, k * 1.4, k * 2], h)), .55)
@sfx('ui_click')
def _(i): return norm(fade(blip(880, .09, 60) + np.pad(noise(.02, 1500, 6000) * env(.02, .0005, 250), (0, int(.09 * SR + 1e-6) - int(.02 * SR + 1e-6))) * .3), .5)
@sfx('ui_hover')
def _(i): return blip(1320, .04, 110) * .4
def chord(fs, gap, d, k=5.5, r=1.4): x = np.zeros(int((d + gap * len(fs)) * SR + 1e-6)); [put(x, modal(d, [f, f * 2, f * 3, f * 4.2], [k, k * 1.6, k * 2.4, k * 4], [1, .4, .15, .1]), n * gap) for n, f in enumerate(fs)]; return norm(fade(verb(x, r, .28), .002, .3), .6)
@sfx('ui_good')
def _(i): return chord([523, 659, 988], .07, .5)
@sfx('ui_bad')
def _(i): return norm(fade(shape(sine(174, .22) + sine(164, .22), 1.4) * env(.22, .006, 12)), .5)
@sfx('ui_info')
def _(i): return chord([740, 988], .08, .35)
@sfx('buy')
def _(i): x = np.zeros(int(1.2 * SR + 1e-6)); [put(x, modal(.5, [2100 * r, 3320 * r, 5100 * r], [11, 15, 22], [1, .6, .4]), t, g) for t, r, g in ((0, 1, .8), (.07, 1.12, 1), (.13, .94, .7), (.21, 1.26, .8))]; put(x, chord([659, 988, 1318], .06, .6).mean(1), .1, .7); return norm(fade(x), .7)
@sfx('count')
def _(i): return norm(fade(modal(.35, [392, 784, 1180], [12, 16, 24], [1, .4, .15])), .6)
@sfx('count_last')
def _(i): return norm(fade(modal(.55, [523, 1046, 1569, 2092], [7, 10, 16, 24], [1, .45, .2, .1])), .75)
@sfx('ui_open')
def _(i): d = .26; x = noise(d, 300, 2600) * np.sin(np.pi * T(d) / d) ** 2 * .22; put(x, blip(660, .1, 45), .03, .5); put(x, blip(990, .12, 40), .1, .6); return norm(fade(x, .01), .45)
@sfx('ui_close')
def _(i): d = .24; x = noise(d, 200, 1800) * np.sin(np.pi * T(d) / d) ** 2 * .22; put(x, blip(880, .1, 45), .02, .5); put(x, blip(587, .12, 40), .09, .6); return norm(fade(x, .01), .45)
@sfx('key', 3)
def _(i): d = .09; x = noise(d, 1800, 7500) * env(d, .0004, 190); put(x, modal(.07, [310 + 26 * i, 1450 + 90 * i, 3100], [60, 90, 140], [1, .5, .25]), .002, .9); put(x, noise(.03, 900, 5000) * env(.03, .0005, 220), .045 + .004 * i, .35); return norm(fade(x, .0005, .02), .6)
@sfx('depart')
def _(i): x = chord([392, 523, 659, 784], .16, 1.6, 2.6, 2.6); d = len(x) / SR; return norm(x + pan(filt(noise(d), 80, 500) * np.minimum(1, T(d) / 1.2) ** 2 * np.exp(-np.maximum(0, T(d) - 1.2) * 3) * .5, 0)[:len(x)], .8)
@sfx('shard')
def _(i): return norm(fade(verb(modal(.9, [1568, 2349, 3140, 4710], [6, 8, 12, 18], [1, .6, .35, .15]) + np.pad(modal(.7, [2093, 3136], [7, 10], [.8, .4]), (int(.08 * SR + 1e-6), int(.9 * SR + 1e-6) - int(.7 * SR + 1e-6) - int(.08 * SR + 1e-6))), 1.2, .3), .001, .3), .6)
@sfx('secret')
def _(i): return chord([392, 494, 587, 740, 988], .11, 1.4, 3, 2.4)
@sfx('level')
def _(i): return chord([523, 659, 784, 1046, 1318], .09, 1.3, 3.2, 2)
@sfx('torch')
def _(i): x = np.zeros(int(.14 * SR + 1e-6)); put(x, noise(.03, 1200, 7000) * env(.03, .0004, 190), 0); put(x, noise(.03, 900, 5000) * env(.03, .0004, 170), .055, .7); return norm(fade(x), .55)
# ---------------------------------------------------------------------------------------------- machinery
@sfx('insert')
def _(i): x = np.zeros(int(.8 * SR + 1e-6)); put(x, SF('slap_metal', 1), 0, .8); put(x, noise(.05, 700, 5000) * env(.05, .001, 90), .11, .8); put(x, modal(.5, [96, 192], [9, 14], [1, .4]) * .7, .12); return norm(fade(x))
def SF(n, i=0): return SFX[n + (str(i) if n + str(i) in SFX else '')][0](i)
@sfx('ready')
def _(i): d = 1.6; f = 58 + 30 * np.minimum(1, T(d)); return norm(fade(shape(saw(f) * .5 + sine(f * 2), 2) * np.minimum(1, T(d) / .8) * env(d, .3, 1.4) + np.pad(chord([784, 988], .1, .5).mean(1)[:int(.9 * SR + 1e-6)], (int(.6 * SR + 1e-6), int(d * SR + 1e-6) - int(.6 * SR + 1e-6) - int(.9 * SR + 1e-6))) * .4))
@sfx('powerup')
def _(i): d = 4.; t = T(d); f = 24 + 76 * (1 - np.exp(-t * 1.1)); x = shape(saw(f) + saw(f * 1.004) + .6 * sine(f * 2), 1.8) * np.minimum(1, t / 1.8); x = filt(x, 30, 1400) + filt(noise(d), 1500, 7000) * np.minimum(1, t / 2.5) * .05; o = np.zeros(int(d * SR + 1e-6)); [put(o, SF('slap_metal', k % 4), .15 + k * .42, .9) for k in range(6)]; put(o, noise(.35, 60, 700) * env(.35, .002, 14), 0, 1.6); return norm(fade(verb(o * .6 + x * .55, 2.6, .35), .002, 1.4))
@sfx('keytone', 10)
def _(i): r = [697, 770, 852, 941][(i // 3) % 4]; c = [1209, 1336, 1477][i % 3]; d = .13; return norm(fade((sine(r, d) + sine(c, d)) * .5 + noise(d, 1500, 6000) * env(d, .0005, 200) * .3, .003, .03), .5)
@sfx('denied')
def _(i): x = np.zeros(int(.75 * SR + 1e-6)); [put(x, shape(saw(146, .2) + saw(110, .2), 2) * fade(np.ones(int(.2 * SR + 1e-6)), .004, .03), .0 + k * .25) for k in (0, 1, 2)]; return norm(filt(x, 90, 3200), .75)
@sfx('valve_turn', 3)
def _(i): d = .5; f = 620 + 160 * i + 220 * slow(d, 14); s = shape(sine(f) + .5 * sine(f * 2.02) + .3 * sine(f * 3.1), 3) * (.4 + .6 * np.abs(slow(d, 32))) * np.sin(np.pi * T(d) / d); return norm(fade(s * .4 + noise(d, 200, 1600) * .25 * np.abs(slow(d, 24)), .02, .08), .5)
@sfx('valve_done')
def _(i): x = np.zeros(int(1.8 * SR + 1e-6)); put(x, SF('slap_metal', 0), 0, 1); put(x, filt(noise(1.6), 700, 9000) * np.exp(-T(1.6) * 2.2), .08, .35); put(x, modal(1.4, [74, 149], [3, 5], [1, .5]), .02, .6); return norm(fade(x))
@sfx('burst')
def _(i): d = 2.6; x = noise(d, 500, 11000) * env(d, .004, 1.5) + noise(d, 60, 400) * env(d, .003, 5) * 1.5; x += modal(d, [310, 505, 890], [4, 6, 8], [.5, .4, .3]); return norm(fade(verb(shape(x, 1.6), 1.6, .25), .001, .5), .95)
@sfx('lever')
def _(i): x = np.zeros(int(1. * SR + 1e-6)); put(x, SF('valve_turn', 0)[:int(.22 * SR + 1e-6)], 0, .4); put(x, SF('slap_metal', 2), .2, 1.2); put(x, noise(.2, 60, 500) * env(.2, .002, 20), .2, 1); return norm(fade(x))
@sfx('release')
def _(i): x = np.zeros(int(.9 * SR + 1e-6)); [put(x, noise(.03, 1200, 6000) * env(.03, .0008, 140), k * .055, .5) for k in range(7)]; put(x, SF('slap_metal', 3), .42, 1); return norm(fade(x), .8)
@sfx('tone', 4)
def _(i): f = [196, 247, 311, 392][i]; d = 2.4; t = T(d); x = sum(a * np.exp(-t * k) * np.sin(TAU * f * m * t) * (1 + .15 * np.sin(TAU * (.7 + .3 * n) * t)) for n, (m, k, a) in enumerate(((1, 1.5, 1), (1.003, 1.5, .7), (2.76, 3, .4), (5.4, 5, .18), (8.9, 9, .08)))); v = form(saw(f * (1 + .006 * np.sin(TAU * 5 * t))) + noise(d) * .05, [620, 1100, 2500], .12) * np.minimum(1, t / .08) * np.exp(-t * 1.6); return norm(fade(verb(norm(x) * .7 + norm(v) * .35, 3, .4), .003, .8), .8)
@sfx('chime')
def _(i): return chord([392, 494, 622, 784], .13, 1.8, 2.2, 3)
@sfx('yourturn')
def _(i): return chord([622, 622], .18, .7, 5, 2.4)
@sfx('drain')
def _(i): d = 6.; t = T(d); x = filt(noise(d), 120, 900) * np.minimum(1, t / 1.5) * np.exp(-np.maximum(0, t - 3.5) * 1.2); g = np.zeros(int(d * SR + 1e-6)); [put(g, np.sin(TAU * osc(np.linspace(110 + 60 * R.random(), 320 + 200 * R.random(), int(.16 * SR + 1e-6)))) * env(.16, .02, 18), R.uniform(.4, 5.4), .8) for _ in range(46)]; return norm(fade(verb(x * .5 + g * .7, 3, .4), .05, 1.5))
@sfx('lift')
def _(i): d = 5.; t = T(d); f = 52 + 8 * slow(d, .8); x = shape(saw(f) + saw(f * 1.5) * .4, 2) * .4 + noise(d, 100, 700) * .15; o = np.zeros(int(d * SR + 1e-6)); [put(o, SF('slap_metal', k % 4), .1 + k * .61, .5) for k in range(8)]; return norm(fade(verb(filt(x, 40, 1500) * np.minimum(1, t / .6) + o, 2.6, .4), .02, 1.5))
@sfx('doors')
def _(i): d = 2.4; t = T(d); x = noise(d, 90, 1100) * np.sin(np.pi * np.clip(t / 1.7, 0, 1)) ** .6 * .5; o = x; put(o, SF('slap_metal', 1), 1.62, 1.1); put(o, SF('valve_turn', 1), .3, .3); put(o, chord([784, 622], .3, 1.0, 4).mean(1), .0, .9); return norm(fade(verb(o, 1.6, .25), .01, .4))
@sfx('bell')
def _(i): x = np.zeros(int(1.6 * SR + 1e-6)); [put(x, modal(.8, [988, 1976, 2964], [5, 8, 12], [1, .5, .3]), k * .24) for k in range(3)]; return norm(fade(x), .65)
@sfx('shatter', 2)
def _(i): d = 1.1; x = noise(d, 2500, 14000) * env(d, .0008, 26); [put(x, modal(.35, [R.uniform(2200, 7500), R.uniform(4000, 11000)], [R.uniform(12, 34)] * 2, [1, .5]), R.uniform(0, .5) ** 1.8, R.uniform(.1, .5)) for _ in range(38)]; return norm(fade(x))
@sfx('clunk', 3)
def _(i): return norm(fade(modal(.4, np.array([165, 290, 470, 910]) * (1 + .08 * i), [20, 26, 34, 50], [1, .7, .5, .3]) + noise(.4, 400, 4000) * env(.4, .001, 80) * .6), .8)
@sfx('tape_get')
def _(i): x = np.zeros(int(.9 * SR + 1e-6)); put(x, SF('torch'), 0, 1); put(x, noise(.6, 1500, 7000) * env(.6, .1, 5), .15, .15); put(x, chord([494, 740], .1, .5).mean(1), .1, .5); return norm(fade(x), .7)
@sfx('cage_open')
def _(i): x = np.zeros(int(1.9 * SR + 1e-6)); put(x, SF('slap_metal', 0), 0, 1); put(x, SF('valve_turn', 1), .12, .9); put(x, SF('valve_turn', 2), .5, .9); put(x, SF('slap_metal', 3), 1.0, 1); return norm(fade(verb(x, 1.2, .2), .002, .4))
@sfx('cage_shut')
def _(i): x = np.zeros(int(2.2 * SR + 1e-6)); put(x, SF('valve_turn', 0), 0, .7); [put(x, SF('slap_metal', k), .34 + k * .012, 1.1) for k in range(4)]; put(x, modal(1.6, [83, 171, 266], [2.6, 4, 6], [1, .7, .5]), .35, .8); return norm(fade(verb(x, 2, .3), .002, .5), .95)
@sfx('freed')
def _(i): return chord([330, 440, 554, 659], .08, 1., 4, 1.6)
@sfx('smack', 2)
def _(i): return norm(fade(shape(slap(150, 5000, [92, 150], [20, 32], 42, 7000, .55, .4, .4), 2.2)), .95)
@sfx('scald')
def _(i): d = 1.3; return norm(fade(noise(d, 2500, 13000) * env(d, .01, 3.5) * (.6 + .4 * slow(d, 50))), .7)
@sfx('heart')
def _(i): x = np.zeros(int(.9 * SR + 1e-6)); [put(x, np.sin(TAU * osc(42 + 45 * np.exp(-T(.3) * 28))) * env(.3, .006, 14), a, g) for a, g in ((0, 1), (.27, .75))]; return norm(fade(filt(x, None, 180)))
@sfx('phone')
def _(i): d = 1.9; t = T(d); r = (np.sin(TAU * 20 * t) > 0) * 1.; x = sum(modal(d, [f], [.3], [1]) for f in (1430, 1790, 2860)) * filt(r, None, 90); return norm(fade(verb(x * (t < 1.7), 1.6, .3), .004, .3), .7)
@sfx('fuse_buzz', 2)
def _(i): d = .5 + .2 * i; t = T(d); g = (slow(d, 26) > -.1).astype(float); x = shape(saw(120, d) + .6 * saw(240.6, d), 3) * filt(g, None, 200); return norm(fade(filt(x, 200, 7000) + noise(d, 3000, 11000) * filt(g, None, 300) * .2), .6)
@sfx('blackout')
def _(i): d = 2.8; t = T(d); x = noise(d, 50, 500) * env(d, .002, 9) * 1.4 + modal(d, [58, 91], [2.2, 3.5], [1, .6]); w = shape(sine(120 * np.exp(-t * .9) + 12), 2) * np.exp(-t * 1.4) * .5; return norm(fade(verb(x + w, 3.2, .4), .002, 1))
@sfx('relight')
def _(i): x = np.zeros(int(1.5 * SR + 1e-6)); [put(x, SF('fuse_buzz', k % 2), a, .6) for k, a in enumerate((0, .25, .62))]; put(x, modal(.8, [120, 240, 360], [2, 3, 4], [1, .6, .4]), .7, .5); return norm(fade(x), .6)
# ---------------------------------------------------------------------------------------------- voices of the place
VOW = dict(a=(730, 1090, 2440), e=(530, 1840, 2480), i=(270, 2290, 3010), o=(570, 840, 2410), u=(300, 870, 2240), s=(5200, 7400, 9000), f=(1400, 4200, 8200), h=(500, 1500, 2500), n=(280, 1150, 2300), r=(420, 1300, 1600), l=(360, 1300, 2700), m=(260, 1000, 2100), t=(3800, 5400, 7600), k=(1700, 2600, 4400))
def speak(text, rate=.10, whisper=True, f0=95):
    parts = []
    for ch in text:
        if ch == ' ': parts.append(np.zeros(int(rate * SR + 1e-6))); continue
        d = rate * (1.35 if ch in 'aeiou' else .8 if ch in 'sf' else .45) * R.uniform(.85, 1.2); src = noise(d) if whisper or ch in 'sfhtk' else saw(f0 * (1 + .05 * slow(d, 9)), d) + noise(d) * .06; y = form(src, VOW.get(ch, VOW['h']), .11, (1, .75, .4)); y = y / max(np.sqrt((y ** 2).mean()), 1e-9) * (.5 if ch in 'sftk' else 1); parts.append(fade(y, .018, .028))
    return np.concatenate(parts)
@sfx('whisper', 4)
def _(i): x = speak(['its behaind iu', 'wai did iu kam bak', 'dont luk ap', 'fifti uan lais'][i], .105); d = len(x) / SR; w = np.stack([x, np.roll(x, 300)], 1); return norm(fade(verb(w, .7, .25, 9000, 300), .02, .3), .7)
@sfx('tannoy', 4)
def _(i): x = speak(['uil thi oner of a smol eip plis kam tu risepshen', 'thi puls ar nau klosd thi puls haf olueis bin klosd', 'uan ov iu is not on thi list', 'thi eksit is behaind iu thi eksit uos behaind iu'][i], .085, False, 118 - i * 9); x = shape(filt(norm(x), 420, 2900), 5); o = np.zeros(len(x) + int(1.6 * SR + 1e-6)); put(o, chord([659, 523], .35, .7, 4).mean(1), 0, .7); put(o, norm(x), 1.25, .6); d = len(o) / SR; o = o * (1 + .3 * slow(d, 3)) + noise(d, 500, 3000) * .012; return norm(fade(verb(filt(o, 380, 3200), 3.4, .5, 3500), .01, 1.2), .75)
@sfx('knock')
def _(i): x = np.zeros(int(1.6 * SR + 1e-6)); [put(x, modal(.3, [118, 190, 330], [22, 28, 40], [1, .7, .4]), a, g) for a, g in ((0, .8), (.33, 1), (.66, .9))]; return norm(fade(verb(x, 2.4, .5, 2400), .002, .6), .8)
@sfx('drag')
def _(i): d = 3.4; x = noise(d, 90, 1500) * np.clip(slow(d, 1.6) + .35, 0, 1) * (.6 + .4 * np.abs(slow(d, 30))); return norm(fade(verb(x, 2.4, .5, 2600), .1, 1), .7)
@sfx('footsteps')
def _(i): x = np.zeros(int(3.2 * SR + 1e-6)); [put(x, slap(80, 1300, [70, 120], [26, 40], 46, 2200, .5), k * .46 + R.uniform(-.03, .03), .6 + .07 * k) for k in range(6)]; return norm(fade(verb(x, 1.8, .45, 2500), .002, .5), .7)
@sfx('groan', 2)
def _(i): d = 4.2; t = T(d); f = (68 + 14 * i) * (1 + .22 * slow(d, .9)); x = shape(sine(f) + .6 * sine(f * 2.03) + .5 * sine(f * 3.4), 2.5) * (.4 + .6 * np.abs(slow(d, 3))); return norm(fade(verb(filt(x + noise(d, 200, 700) * .2, 50, 1400), 4, .55, 2200), .6, 1.4), .8)
@sfx('arrive', 3)
def _(i):
    d = 5.; t = T(d); b = np.sin(np.pi * np.clip(t / 3.6, 0, 1)) ** 1.4
    if i == 0: f = 190 + 160 * np.sin(np.pi * np.clip(t / 3.2, 0, 1)) ** 2 + 12 * slow(d, 7); x = form(saw(f) + saw(f * 1.012) + noise(d) * .3, [520, 1150, 2350], .15) * b
    elif i == 1: x = np.zeros(int(d * SR + 1e-6)); [put(x, noise(.03, 900, 5200) * env(.03, .0006, 160), .3 + (k ** .8) * .16, 1 - k / 26) for k in range(24)]; x += form(noise(d), [300, 700], .2) * b * .6
    else: x = sum(sine(f * (1 + .006 * np.sin(TAU * 4.7 * t))) * np.clip((t - s) * 3, 0, 1) * np.exp(-np.maximum(0, t - s - .5) * 2.6) for f, s in ((523, 0), (622, .6), (587, 1.2), (466, 1.8), (523, 2.6))) + noise(d, 500, 900) * .02
    return norm(fade(verb(x, 5, .75, 2600), .05, 2), .8)
@sfx('phantom')
def _(i): d = 2.6; t = T(d); x = sum(saw(f * (1 + .002 * slow(d, 5)), d) for f in (233, 247, 466, 494, 932)) * np.minimum(1, t / .9) ** 2 * (t < 1.1) + noise(d, 60, 260) * env(d, .002, 3) * 0; return norm(fade(verb(filt(x, 200, 5000), 2.6, .55), .01, 1), .75)
# ---------------------------------------------------------------------------------------------- the Lank
def throat(f, d, forms, grit=.35, k=2.2): s = saw(f) * (1 + .5 * np.sign(np.sin(TAU * osc(f / 2)))) + noise(d) * grit; return shape(form(s, forms, .16, (1, .8, .5, .35)[:len(forms)]) * 1.2, k)
@sfx('lank_notice')
def _(i): d = 1.8; t = T(d); x = np.zeros(int(d * SR + 1e-6)); [put(x, modal(.12, [R.uniform(260, 420), R.uniform(700, 1200)], [44, 60], [1, .5]), a, g) for a, g in ((0, .5), (.09, .8), (.16, .5), (.31, 1), (.36, .6), (.72, .4))]; x += throat(np.full(int(d * SR + 1e-6), 48.) * (1 + .1 * slow(d, 5)), d, [240, 640], .5, 1) * np.sin(np.pi * t / d) * .18; return norm(fade(verb(x, 1.4, .35), .002, .5), .7)
@sfx('lank_withdraw')
def _(i): d = 1.4; t = T(d); x = form(noise(d), [400, 1500, 2700], .2) * np.sin(np.pi * np.clip(t / 1.1, 0, 1)) ** 1.5; return norm(fade(verb(x, 1.6, .4), .02, .4), .55)
@sfx('lank_charge', 2)
def _(i): d = 2.4; t = T(d); f = (118 + 26 * i) * (1 + .9 * np.sin(np.pi * np.clip(t / 1.5, 0, 1)) ** 1.5 + .08 * slow(d, 24)); x = throat(f, d, [640, 1250, 2600, 3800], .7, 4) * np.minimum(1, t / .07) * np.exp(-np.maximum(0, t - 1.3) * 3.5); x += norm(sine(f * 4.03 + 70 * slow(d, 40)) * np.minimum(1, t / .2) * np.exp(-np.maximum(0, t - 1.) * 4)) * .3; return norm(fade(verb(x, 1.8, .28), .004, .6), .97)
@sfx('lank_grab')
def _(i): d = 2.6; t = T(d); f = 74 * (1 + .5 * np.exp(-t * 2) + .16 * slow(d, 30)); x = throat(f, d, [500, 980, 2200, 3300], 1., 5) * np.minimum(1, t / .03) * np.exp(-np.maximum(0, t - 1.8) * 4); s = noise(d, 1800, 9000) * env(d, .01, 2.6) * .4; return norm(fade(x + s, .003, .3), .98)
@sfx('lank_step', 3)
def _(i): return norm(fade(slap(60, 1100, [58 + 5 * i, 98], [17, 28], 34, 2000, .4, .05, .45) + np.pad(modal(.1, [900, 1500], [60, 80], [.2, .1]), (int(.05 * SR + 1e-6), int(.45 * SR + 1e-6) - int(.15 * SR + 1e-6)))), .85)
@sfx('lank_lost')
def _(i): d = 2.; t = T(d); f = 92 * (1 - .25 * t / d) * (1 + .05 * slow(d, 14)); return norm(fade(verb(throat(f, d, [420, 900, 2300], .6, 2) * np.sin(np.pi * np.clip(t / 1.5, 0, 1)), 1.8, .35), .02, .5), .7)
@loop('lank_breath', 6.4)
def _(d): t = T(d); b = np.maximum(0, np.sin(TAU * t / 3.2)) ** 1.2 + .7 * np.maximum(0, -np.sin(TAU * t / 3.2)) ** 2; x = form(noise(d), [380, 1150, 2300], .22, (1, .6, .3)) * b; return norm(x + throat(np.full(len(t), 41.) * (1 + .06 * np.sin(TAU * t / 1.6)), d, [190, 520], .3, 1) * .18 * b, .7)
# ---------------------------------------------------------------------------------------------- the Hark
@sfx('hark_screech', 2)
def _(i): d = 2.; t = T(d); f = (720 + 160 * i) * (1 + .55 * np.exp(-t * 3) + .12 * slow(d, 38)); x = shape(sine(f + 260 * sine(f * .503)) + .5 * saw(f * .5) + noise(d, 1500, 9000) * .6, 3) * np.minimum(1, t / .025) * np.exp(-np.maximum(0, t - .9) * 4); return norm(fade(verb(filt(x, 250, 10000), 1.6, .28), .002, .5), .97)
@sfx('hark_listen')
def _(i): d = 1.6; x = np.zeros(int(d * SR + 1e-6)); [put(x, np.sin(TAU * osc(np.linspace(R.uniform(150, 300), R.uniform(350, 800), int(.07 * SR + 1e-6)))) * env(.07, .008, 34) + noise(.07, 400, 3000) * env(.07, .006, 50) * .6, R.uniform(0, 1.2), R.uniform(.3, 1)) for _ in range(22)]; return norm(fade(verb(x, 1.2, .25), .002, .3), .7)
@sfx('hark_slam')
def _(i): return norm(fade(verb(shape(slap(60, 3000, [48, 82, 130], [10, 14, 20], 18, 5000, .5, .3, .8), 2.2), 1.8, .3), .001, .5), .95)
@sfx('hark_step', 3)
def _(i): x = slap(120, 2600, [84 + 9 * i, 150], [28, 40], 50, 5000, .5, .12, .3); [put(x, modal(.06, [R.uniform(1500, 3200)], [90], [.25]), .012 * k) for k in range(1, 4)]; return norm(fade(x), .75)
@sfx('hark_grab')
def _(i): d = 2.4; t = T(d); f = 210 * (1 + 1.4 * np.exp(-t * 2.4) + .2 * slow(d, 45)); return norm(fade(shape(throat(f, d, [800, 1700, 3100], 1.2, 5) + noise(d, 700, 8000) * .5 * (.5 + .5 * slow(d, 30)), 1.5) * np.minimum(1, t / .015) * np.exp(-np.maximum(0, t - 1.6) * 4), .002, .3), .98)
@loop('hark_click', 5.0)
def _(d): x = np.zeros(int(d * SR + 1e-6)); [put(x, modal(.05, [R.uniform(1600, 2400), R.uniform(3000, 4400)], [90, 130], [1, .5]) + noise(.05, 1000, 5000) * env(.05, .0008, 120) * .5, a, g) for a, g in ((.2, .7), (.27, .8), (.34, .9), (.40, 1), (.46, .8), (2.1, .5), (2.17, .6), (3.4, .7), (3.46, .8), (3.52, .9), (3.58, .6))]; t = T(d); return norm(x + form(noise(d), [230, 610], .3) * (.12 + .10 * np.sin(TAU * t / 2.5)), .7)
@sfx('hiss', 3)
def _(i): d = .5; return norm(fade(noise(d, 1800, 11000) * env(d, .03, 9)), .5)
# ---------------------------------------------------------------------------------------------- the Bather
@sfx('bather_freeze', 3)
def _(i): d = .9; x = np.zeros(int(d * SR + 1e-6)); [put(x, modal(.25, [R.uniform(1800, 5200), R.uniform(3500, 9000)], [R.uniform(24, 50)] * 2, [1, .6]), R.uniform(0, .16) + (.2 * R.random() if k > 7 else 0), R.uniform(.3, 1)) for k in range(12)]; return norm(fade(verb(x, 1.6, .35), .0005, .4), .7)
@sfx('bather_step', 3)
def _(i): return norm(fade(modal(.25, np.array([1240, 2310, 3900]) * (1 + i * .07), [30, 42, 60], [1, .6, .3]) + noise(.25, 700, 5000) * env(.25, .001, 80) * .4), .55)
@sfx('bather_grab')
def _(i): d = 3.; t = T(d); x = np.zeros(int(d * SR + 1e-6)); put(x, SF('shatter', 0), 0, .8); s = sum(sine(f * (1 + .012 * np.sin(TAU * 6.3 * t) + .02 * slow(d, 20))) for f in (932, 988, 1397, 1480)) * np.minimum(1, t / .05) * np.exp(-np.maximum(0, t - 1.6) * 3); w = form(noise(d), [900, 2100, 3400], .2) * np.minimum(1, t / .05) * np.exp(-t * 1.1); return norm(fade(verb(x + shape(s * .4, 2) * .6 + w * .5, 2.6, .35), .001, .6), .97)
@loop('bather_hum', 14.4)
def _(d):
    t = T(d); x = np.zeros(len(t)); N = [(523, 0, 1.6), (622, 1.8, .8), (587, 2.7, .8), (466, 3.6, 2.4), (523, 7.2, 1.6), (698, 9, .8), (622, 9.9, .8), (587, 10.8, 2.6)]
    for f, s, l in N: e = np.clip((t - s) * 5, 0, 1) * np.clip((s + l + .3 - t) * 3, 0, 1); v = f * (1 + .007 * np.sin(TAU * 4.9 * t)); x += (sine(v) + .22 * sine(v * 2) + .05 * noise(d, f * .9, f * 1.1)) * e
    return norm(wrapverb(x, 3.4, .55, 2400), .6)
@loop('bather_scrape', 4.0)
def _(d): return norm(noise(d, 1100, 6500) * (.4 + .6 * np.abs(wrapslow(d, 7))) + noise(d, 200, 700) * .4, .5)
@sfx('stun')
def _(i): d = 1.8; t = T(d); f = 330 * np.exp(-t * .9) * (1 + .3 * slow(d, 18)); return norm(fade(verb(throat(f, d, [600, 1300, 2500], .8, 3.5) * np.minimum(1, t / .02) * np.exp(-t * 1.6), 1.4, .25), .002, .4), .92)
@sfx('caught')
def _(i): d = 3.4; t = T(d); x = np.sin(TAU * osc(38 + 60 * np.exp(-t * 5))) * env(d, .003, 1.8) * 1.4 + sum(saw(f, d) for f in (55, 58.3, 82.4)) * .12 * np.exp(-t * 1.1); return norm(fade(verb(shape(x, 1.6), 3, .4, 1800), .002, 1), .95)
# ---------------------------------------------------------------------------------------------- loops
def wrapslow(d, f): n = max(4, int(d * f)); p = R.uniform(-1, 1, n); x = np.arange(int(d * SR + 1e-6)) / (d * SR + 1e-6) * n; i = x.astype(int); u = x - i; u = u * u * (3 - 2 * u); return p[i % n] * (1 - u) + p[(i + 1) % n] * u
def wrapnoise(d, lo, hi, slope=0):
    """Band noise that repeats exactly every d seconds."""
    n = int(d * SR + 1e-6); F = np.fft.rfftfreq(n, 1 / SR); w = ((F > lo) & (F < hi)) * 1.; w = np.exp(-np.maximum(0, np.log2(np.maximum(F, 1) / hi)) * 4) * np.exp(-np.maximum(0, np.log2(lo / np.maximum(F, 1))) * 4) * np.maximum(F, 20) ** slope; x = np.fft.irfft(w * np.exp(1j * R.uniform(0, TAU, len(F))), n); return x / np.abs(x).max()
def wrapverb(x, rt, mix, hi=5000, lo=100):
    y = verb(x, rt, mix, hi, lo); n = len(x); o = y[:n].copy(); r = y[n:]
    while len(r): k = min(n, len(r)); o[:k] += r[:k]; r = r[n:]
    return o
per = lambda f, d: round(f * d) / d
def scatter(d, n, f, g=(.3, 1), ln=.6):
    x = np.zeros((int(d * SR + 1e-6), 2)); N = len(x)
    for _ in range(n): y = pan(f(), R.uniform(-.9, .9)) * R.uniform(*g); i = R.integers(N); ix = (i + np.arange(len(y))) % N; np.add.at(x, ix, y)
    return x
def st(a, b): return np.stack([a, b], 1)
def drip(): f = R.uniform(700, 1900); d = .12; return np.sin(TAU * osc(np.linspace(f, f * R.uniform(1.4, 2.1), int(d * SR + 1e-6)))) * env(d, .002, 42)
@loop('a_hum', 16)
def _(d): t = T(d); h = sum(a * np.sin(TAU * per(f, d) * t + p) for f, a, p in ((60, .35, 0), (120, 1, 1), (240, .45, 2), (360, .30, .4), (480, .12, 3), (600, .10, 1), (840, .05, 2))); L = h * (1 + .10 * wrapslow(d, .7)) + wrapnoise(d, 2500, 6500) * .05; Q = h * (1 + .10 * wrapslow(d, .6)) + wrapnoise(d, 2500, 6500) * .05; return norm(st(L, Q) * .5 + st(wrapnoise(d, 50, 260, -.5), wrapnoise(d, 50, 260, -.5)) * .35, .55)
@loop('a_dark', 20)
def _(d): t = T(d); x = sum(np.sin(TAU * per(f, d) * t + k) * (1 + .6 * wrapslow(d, .25)) for k, f in enumerate((36.7, 38.9, 55, 73.4, 77.8))); return norm(wrapverb(st(x, np.roll(x, 7000)) * .5 + st(wrapnoise(d, 80, 420, -.6), wrapnoise(d, 80, 420, -.6)) * .5 + scatter(d, 5, lambda: modal(.7, [R.uniform(90, 200)], [8], [1]), (.1, .35)), 4, .4, 1500), .6)
@loop('a_red', 16)
def _(d): t = T(d); x = np.zeros(len(t)); [put(x, SF('heart'), k * 2 + .1, .8) for k in range(8)]; p = sum(np.sin(TAU * per(f, d) * t) * (1 + .4 * wrapslow(d, .5)) for f in (49, 51.9, 98, 103.8, 155.6)); return norm(st(x + p * .14, x + np.roll(p, 4000) * .14) + st(wrapnoise(d, 100, 500, -.5), wrapnoise(d, 100, 500, -.5)) * .15, .6)
@loop('a_shaft', 18)
def _(d): w = lambda: wrapnoise(d, 160, 700, -.4) * (.35 + .65 * np.abs(wrapslow(d, .35))) + wrapnoise(d, 700, 1500) * np.abs(wrapslow(d, .5)) ** 2 * .22; return norm(wrapverb(st(w(), w()), 3.5, .35, 3000), .55)
@loop('a_drip', 20)
def _(d): return norm(wrapverb(scatter(d, 38, drip, (.15, .9)) + st(wrapnoise(d, 90, 500, -.5), wrapnoise(d, 90, 500, -.5)) * .10, 2.8, .5, 6000), .6)
@loop('a_machine', 16)
def _(d): t = T(d); m = shape(sum(np.sin(TAU * per(f, d) * t) * a for f, a in ((50, 1), (100, .8), (150, .5), (200, .3), (300, .2))) * (1 + .25 * np.sin(TAU * per(6.25, d) * t)), 1.6); k = np.zeros(len(t)); [put(k, SF('clunk', j % 3), j * 1.0, .22) for j in range(16)]; return norm(st(m * .4 + k, m * .4 + np.roll(k, 2500)) + st(wrapnoise(d, 300, 2500), wrapnoise(d, 300, 2500)) * .10, .55)
@loop('a_pipes', 20)
def _(d): return norm(wrapverb(scatter(d, 9, lambda: modal(1.2, np.array([1, 1.58, 2.41, 3.3]) * R.uniform(140, 420), [5, 7, 9, 13], [1, .6, .4, .2]), (.08, .5)) + scatter(d, 16, drip, (.05, .3)) + st(wrapnoise(d, 60, 340, -.5), wrapnoise(d, 60, 340, -.5)) * .3 + st(wrapnoise(d, 2500, 7000), wrapnoise(d, 2500, 7000)) * .03, 3.4, .5, 3500), .6)
@loop('a_boiler', 16)
def _(d): t = T(d); r = wrapnoise(d, 40, 260, -.5) * (.8 + .2 * wrapslow(d, 5)); r2 = wrapnoise(d, 40, 260, -.5) * (.8 + .2 * wrapslow(d, 5)); return norm(st(r, r2) + scatter(d, 26, lambda: noise(.05, 700, 4000) * env(.05, .001, 90), (.03, .16)) + np.repeat(np.sin(TAU * per(43.6, d) * t)[:, None], 2, 1) * .22, .7)
@loop('a_baths', 20)
def _(d): w = lambda: wrapnoise(d, 250, 1300) * (.25 + .75 * np.abs(wrapslow(d, .9))) ** 1.5; return norm(wrapverb(st(w(), w()) * .35 + scatter(d, 20, drip, (.08, .5)) + scatter(d, 14, lambda: noise(.4, 300, 1400) * np.sin(np.pi * T(.4) / .4) ** 2, (.05, .2)), 4.6, .6, 4200), .6)
@loop('a_steam', 12)
def _(d): return norm(st(wrapnoise(d, 900, 9000), wrapnoise(d, 900, 9000)) * .5 + st(wrapnoise(d, 80, 400, -.4), wrapnoise(d, 80, 400, -.4)) * .4, .5)
@loop('a_nook', 19.2)
def _(d):
    x = np.zeros(int(d * SR + 1e-6)); B = .6
    for k, f in enumerate([523, 659, 784, 1046, 784, 659, 587, 698, 880, 1175, 880, 698, 494, 587, 784, 988, 784, 587, 523, 659, 784, 1046, 1318, 1046, 880, 698, 587, 494, 523, 0, 0, 0]):
        if f: put(x, modal(1.6, [f, f * 2.01, f * 4.1], [3.4, 6, 12], [1, .3, .15]) * (1 + .01 * R.normal()), k * B, 1)
    return norm(wrapverb(x, 1.8, .35, 5000) + st(wrapnoise(d, 2000, 7000), wrapnoise(d, 2000, 7000)) * .015, .5)
@loop('a_lobby', 24)
def _(d): return norm(st(wrapnoise(d, 120, 600, -.6), wrapnoise(d, 120, 600, -.6)) * .30 + wrapverb(scatter(d, 12, lambda: bird(), (.04, .16)) + scatter(d, 10, drip, (.02, .07)), 2.6, .55, 7000) * .9 + st(wrapnoise(d, 1500, 5000), wrapnoise(d, 1500, 5000)) * np.abs(wrapslow(d, .5))[:, None] * .03, .5)
def bird(): n = R.integers(2, 6); x = np.zeros(int(1. * SR + 1e-6)); b = R.uniform(2300, 4200); [put(x, np.sin(TAU * osc(b * (1 + R.uniform(-.2, .35) * np.sin(np.pi * T(.09) / .09)))) * np.sin(np.pi * T(.09) / .09) ** 2, k * R.uniform(.10, .15)) for k in range(n)]; return x
def ep(f, d, k=2.2): t = T(d); return (np.sin(TAU * f * t + 1.4 * np.exp(-t * 6) * np.sin(TAU * f * 14 * t) * .2 + .9 * np.exp(-t * 3) * np.sin(TAU * f * t)) * np.exp(-t * k)) * np.minimum(1, t / .004)
def song(d, B, prog, mel, wet=.35, bass=True, dark=6000):
    x = np.zeros((int((d + 4) * SR + 1e-6), 2)); hz = lambda m: 440 * 2 ** ((m - 69) / 12)
    for k, ch in enumerate(prog):
        for b in (0, 1.5, 2.5) if len(prog) > 4 else (0, 2): [put(x, pan(ep(hz(m), 2.4), (j - 1.5) * .25), (k * 4 + b + j * .02) * B, .20 if b else .28) for j, m in enumerate(ch)]
        if bass: [put(x, pan(np.sin(TAU * hz(ch[0] - 12) * T(1.1)) * env(1.1, .01, 2.4), 0), (k * 4 + b) * B, .5) for b in (0, 2.5)]
    for b, m, g in mel: put(x, pan(modal(1.8, [hz(m), hz(m) * 3.98, hz(m) * 9.2], [3, 8, 16], [1, .25, .06]) * (1 + .12 * np.sin(TAU * 5.2 * T(1.8))), .3), b * B, g * .3)
    n = int(d * SR + 1e-6); o = x[:n].copy(); o[:len(x) - n] += x[n:]; return wrapverb(o, 2.2, wet, dark)
@loop('m_lobby', 38.4)
def _(d): B = .6; return norm(song(d, B, [(53, 57, 60, 64), (50, 57, 60, 65), (46, 58, 62, 65), (48, 58, 62, 64), (53, 57, 60, 67), (50, 57, 62, 65), (55, 58, 62, 65), (48, 58, 60, 64)] * 2, [(b, m, g) for b, m, g in ((2, 72, .8), (3.5, 76, .6), (6, 74, .8), (7, 72, .5), (10, 69, .8), (11.5, 70, .5), (14, 67, .7), (18, 72, .7), (19, 77, .8), (20.5, 76, .6), (24, 74, .8), (26, 70, .6), (29, 72, .7), (34, 81, .5), (36, 79, .6), (38, 76, .5), (42, 74, .7), (43.5, 72, .6), (46, 69, .6), (50, 72, .7), (52, 76, .6), (54, 74, .5), (57, 70, .7), (60, 67, .6))]), .6)
@loop('m_shop', 25.6)
def _(d): B = .4; x = song(d, B, [(48, 64, 67, 71), (45, 64, 67, 72), (50, 65, 69, 72), (43, 65, 69, 71)] * 4, [(b * 2 + (b % 3 == 0) * .5, [76, 79, 77, 74, 72, 71, 74, 67][b % 8] + (12 if b % 11 == 0 else 0), .7) for b in range(31)], .25); h = np.zeros(len(x)); [put(h, noise(.05, 6000, 14000) * env(.05, .001, 80), b * B * .5, .10 if b % 2 else .05) for b in range(127)]; return norm(x + h[:, None], .55)
@loop('radio', 32)
def _(d): B = .5; x = song(d, B, [(45, 60, 64, 67), (50, 60, 65, 69), (43, 59, 62, 65), (48, 59, 64, 67)] * 4, [(b * 1.5, [72, 74, 76, 79, 81, 79, 76, 74, 72, 69][b % 10], .8) for b in range(40)], .2, True).mean(1); x = shape(filt(x / np.abs(x).max(), 320, 3400), 2); return norm(x * (1 + .06 * wrapslow(d, 6)) + wrapnoise(d, 800, 4000) * .03, .6)
@loop('m_tension', 24)
def _(d): t = T(d); x = np.zeros((len(t), 2)); [x.__iadd__(pan(np.sin(TAU * per(f, d) * t + k) * (.5 + .5 * wrapslow(d, .3)) ** 2, ((k * 37) % 19) / 9.5 - 1) * a) for k, (f, a) in enumerate(((55, 1), (58.3, .7), (110, .5), (116.5, .5), (164.8, .35), (174.6, .35), (311, .14), (329.6, .14), (622, .05), (659, .05)))]; return norm(wrapverb(x, 4, .45, 3000), .6)
@loop('m_chase', 9.6)
def _(d):
    x = np.zeros(int(d * SR + 1e-6)); B = .3
    for k in range(32):
        if k % 4 in (0, 3) or k in (6, 14, 22, 29, 30, 31): put(x, np.sin(TAU * osc(46 + 90 * np.exp(-T(.35) * 30))) * env(.35, .002, 12) + noise(.35, 80, 900) * env(.35, .001, 50) * .5, k * B, 1)
        if k % 2: put(x, noise(.08, 1800, 7000) * env(.08, .002, 60), k * B, .16)
        put(x, shape(saw([55, 55, 58.27, 55, 51.9, 55, 65.4, 61.7][k // 4], .26) * env(.26, .004, 9), 2), k * B, .22)
    y = np.zeros(len(x)); t = T(d); y = sum(np.sin(TAU * per(f, d) * t * 1) for f in (466, 494, 932, 988)) * (.3 + .7 * np.abs(wrapslow(d, 6))) * .05; return norm(wrapverb(shape(x, 1.4), 1.2, .18, 4000) + st(y, np.roll(y, 900)), .75)
@loop('m_hold', 16)
def _(d):
    x = np.zeros(int(d * SR + 1e-6)); B = .5
    for k in range(32): put(x, np.sin(TAU * osc(50 + 60 * np.exp(-T(.4) * 24))) * env(.4, .003, 9), k * B, 1 if k % 2 == 0 else .4); put(x, modal(.12, [1900, 2850], [60, 80], [1, .5]), k * B, .06); put(x, shape(saw([73.4, 73.4, 69.3, 77.8][k // 8], .45) * env(.45, .02, 4), 1.5), k * B, .18)
    t = T(d); s = sum(np.sin(TAU * per(f, d) * t) for f in (293.7, 311, 440, 466)) * (.4 + .6 * np.abs(wrapslow(d, 2))) * .05; return norm(wrapverb(x, 1.6, .25, 3500) + st(s, np.roll(s, 1200)), .7)
@sfx('m_win', 1, 128)
def _(i): return norm(chord([294, 370, 440, 587, 740, 880], .17, 3.2, 1.3, 3.4), .75)
@sfx('m_lose', 1, 128)
def _(i): return norm(chord([294, 277, 220, 208, 147], .34, 3., 1.3, 4), .75)
@loop('portal', 10)
def _(d): t = T(d); return norm(wrapverb(sum(np.sin(TAU * per(f, d) * t + 3 * wrapslow(d, 1)) * (1 + .7 * wrapslow(d, .8)) for f in (110, 164.8, 220, 331)) * .3 + wrapnoise(d, 300, 1800) * np.abs(wrapslow(d, 1.2)) * .5, 2, .4, 4000).mean(1), .5)
@loop('steam', 4)
def _(d): return norm(wrapnoise(d, 1200, 10000) * (.85 + .15 * wrapslow(d, 8)) + wrapnoise(d, 100, 500, -.3) * .3, .6)
@loop('wind', 6)
def _(d): return norm(wrapnoise(d, 150, 1400, -.35) * (.8 + .2 * wrapslow(d, 3)), .6)
@loop('slide', 3)
def _(d): return norm(wrapnoise(d, 500, 4500, -.2) * (.7 + .3 * wrapslow(d, 22)), .5)
@loop('water', 8)
def _(d): return norm(wrapnoise(d, 200, 1500, -.2) * (.4 + .6 * np.abs(wrapslow(d, 1.6))) + scatter(d, 26, lambda: np.sin(TAU * osc(np.linspace(300, 900, int(.08 * SR + 1e-6)))) * env(.08, .01, 30), (.05, .3)).mean(1), .55)

def render(job):
    global R
    kind, name = job; R = np.random.default_rng(zlib.crc32(name.encode()))
    if kind == 's': f, i, br = SFX[name]; x = f(i); lead = 0; L = 0
    else: f, d, br = LOOPS[name]; x = f(d); L = int(d * SR + 1e-6); x = x[:L]; q = int(.25 * SR + 1e-6); x = np.concatenate([x[-q:], x, x[:q]])
    x = np.nan_to_num(np.asarray(x, 'f4')); ch = 1 if x.ndim == 1 else 2; pcm = (np.clip(x, -1, 1) * 32767).astype('<i2').tobytes()
    mp3 = subprocess.run(['ffmpeg', '-v', 'error', '-f', 's16le', '-ar', str(SR), '-ac', str(ch), '-i', '-', '-c:a', 'libmp3lame', '-b:a', f'{br if ch == 1 else max(br, 112)}k', '-f', 'mp3', '-'], input=pcm, stdout=subprocess.PIPE, check=True).stdout
    return kind, name, dict(len=L / SR if L else len(x) / SR, ch=ch, rms=round(float(np.sqrt((x ** 2).mean())), 4)), mp3
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); jobs = [('s', n) for n in SFX] + [('l', n) for n in LOOPS]; only = sys.argv[1:]
    with Pool(3) as p: res = list(p.imap_unordered(render, jobs, chunksize=2))
    for kind, fn in (('s', 'sfx'), ('l', 'loops')):
        head, blob = {}, b''
        for k, n, m, b in sorted(res, key=lambda r: r[1]):
            if k == kind: head[n] = dict(m, o=len(blob), n=len(b)); blob += b
        js = json.dumps(head, separators=(',', ':')).encode(); js += b' ' * (-len(js) % 4); open(f'{OUT}/{fn}.pack', 'wb').write(struct.pack('<4sI', b'BAA1', len(js)) + js + blob); print(fn, len(head), 'sounds', round(len(blob) / 1e6, 2), 'MB')
    q = [(n, m['rms']) for _, n, m, _ in res if m['rms'] < .01 or m['rms'] > .5]; print('check levels:', q)
