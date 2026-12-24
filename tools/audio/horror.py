"""The sounds of the Unity game that the browser version never had: footsteps on every surface, kills, the monsters players become, and what each map does when
nobody is looking. Runs inside make.py's namespace (see tools/unity/audio.py), so every helper there is at hand and R is the generator of the sound being made."""
N = lambda d: int(d * SR + 1e-6)
def box(d): return np.zeros(N(d))
def bell(d, a=0., b=1.): return np.sin(np.pi * np.clip((T(d) / d - a) / (b - a), 0, 1))
def grains(d, n, f, spread=1., g=(.2, 1), at=0.):
    o = box(d); [put(o, f(), at + R.uniform(0, 1) ** spread * (d - at) * .8, R.uniform(*g)) for _ in range(n)]; return o
def loud(x, k=1.6, p=.92): return norm(shape(norm(x, 1), k), p)
def stereo(x, w=260): return np.stack([x, np.roll(x, w)], 1)
def close(x, rt, mix, hi=5000, end=.25, p=.92): return norm(fade(verb(x, rt, mix, hi), .001, end), p)

# ---------------------------------------------------------------------------------------------- walking on hands: a palm, then the fingers
def heel(f, k, d=.34): t = T(d); return np.sin(TAU * osc(f * (1 + .9 * np.exp(-t * 60)))) * env(d, .0016, k)
def roll(d, lo, hi, at, k=26, a=.012): o = box(d); put(o, noise(d - at, lo, hi) * env(d - at, a, k), at); return o
def step_wall(i, h): d = .34; return heel(118 + 9 * i, 30) * (.7 + .3 * h) + noise(d, 260, 2600 + 1400 * h) * env(d, .001, 62) * (.42 + .3 * h) + roll(d, 700, 3800, .075, 34) * .16
def step_carpet(i, h): d = .36; return heel(84 + 6 * i, 24, d) * .95 + noise(d, 140, 1300 + 700 * h) * env(d, .003, 40) * .55 + roll(d, 900, 4200, .060, 20, .02) * (.20 + .10 * h) * (1 + .5 * slow(d, 70))
def step_concrete(i, h):
    d = .36; x = heel(104 + 7 * i, 38, d) * .75 + noise(d, 500, 6000 + 2500 * h) * env(d, .0009, 74) * (.55 + .3 * h) + roll(d, 1500, 8500, .070, 30) * .20
    return x + grains(d, 9 + 8 * h, lambda: noise(.012, 1800, 9000) * env(.012, .0006, 260), 1.6, (.06, .26), .02)
def step_metal(i, h):
    d = .75; f = np.array([188, 327, 495, 742, 1130, 1675, 2380]) * (1 + .045 * i); x = modal(d, f, [13, 15, 18, 22, 27, 34, 42], [1, .75, .6, .45, .34, .22, .14]) * (.45 + .2 * h); x[:N(.34)] += heel(92, 26) * .7 + noise(.34, 600, 5200) * env(.34, .0008, 80) * .4
    put(x, modal(.2, [R.uniform(900, 1500), R.uniform(2300, 3300)], [40, 60], [1, .5]), .085 + .02 * R.random(), .10 + .10 * h); return x
def step_tile(i, h):
    d = .7; x = box(d); x[:N(.34)] = heel(150 + 12 * i, 52) * .55 + noise(.34, 1100, 8500) * env(.34, .0006, 95) * (.7 + .3 * h); put(x, modal(.09, [1750 + 130 * i, 3420], [70, 110], [1, .5]), .001, .28); put(x, noise(.05, 1500, 9000) * env(.05, .001, 90), .066, .22); return verb(x, .8, .20 + .05 * h, 7500, 260)[:N(d)].mean(1)
def step_wood(i, h):
    d = .42; x = modal(d, np.array([112, 196, 318, 540, 860]) * (1 + .05 * i), [21, 25, 34, 48, 66], [1, .85, .55, .3, .18]) + noise(d, 500, 4200) * env(d, .001, 80) * (.3 + .3 * h); f = 260 + 40 * i + 90 * slow(d, 18); return x + shape(sine(f) + .5 * sine(f * 2.03), 2) * bell(d, .25, .9) * np.abs(slow(d, 40)) * (.05 + .07 * R.random())
def step_wet(i, h):
    d = .55; x = heel(96 + 8 * i, 30, d) * .55 + noise(d, 500, 6500) * env(d, .002, 34 - 10 * h) * .62; f = np.linspace(900 + 240 * R.random(), 330, N(.12)); put(x, np.sin(TAU * osc(f)) * env(.12, .02, 22), .075, .22)
    return x + grains(d, 7 + 9 * h, lambda: np.sin(TAU * osc(np.linspace(R.uniform(600, 1600), R.uniform(1500, 3200), N(.035)))) * env(.035, .003, 70), 1.3, (.05, .22), .06) + roll(d, 1500, 9000, .09, 12, .03) * .12
def step_glass(i, h): d = .42; return modal(d, np.array([610, 1320, 2190, 3620]) * (1 + .05 * i), [24, 30, 40, 55], [1, .6, .4, .2]) * .55 + noise(d, 1800, 9000) * env(d, .0006, 120) * .45 + np.pad(heel(140, 40), (0, N(d) - N(.34))) * .5
def step_leaf(i, h): d = .5; return grains(d, 22 + 14 * h, lambda: noise(.045, 1600, 10500) * env(.045, .002, 90), 1.7, (.2, 1)) + np.pad(heel(78, 26), (0, N(d) - N(.34))) * .55
for _k, _f in dict(wall=step_wall, carpet=step_carpet, concrete=step_concrete, metal=step_metal, tile=step_tile, wood=step_wood, wet=step_wet, glass=step_glass, leaf=step_leaf).items():
    _q = dict(tile=2.4, metal=1.6, concrete=1.6, wet=1.4).get(_k, 1)     # sharp clicks need more help to be heard over a room
    sfx('step_' + _k, 4)(lambda i, f=_f, q=_q: norm(fade(filt(loud(f(i, 0), 1.7 * q), 45, 7500), .0008, .08), .82)); sfx('run_' + _k, 4)(lambda i, f=_f, q=_q: norm(fade(filt(loud(f(i, 1), 2.4 * q), 45, 12000), .0006, .08), .95))
@sfx('jump', 3)
def _(i): d = .42; x = filt(noise(d), 260, 2100) * bell(d, 0, .8) ** 2 * .55; x += form(noise(d), [520, 1180, 2500], .25, (1, .5, .25)) * env(d, .02, 11) * .45; put(x, heel(120 - 10 * i, 26), 0, .55); return norm(fade(x, .002, .1), .85)
@sfx('land_soft', 3)
def _(i): d = .5; x = noise(d, 70, 1300) * env(d, .002, 22) * .6; put(x, heel(66 + 5 * i, 15, .5), 0, 1); put(x, heel(88, 24), .055, .5); return norm(fade(loud(x, 1.8)), .92)
@sfx('land_hard', 3)
def _(i): d = .9; x = noise(d, 50, 2600) * env(d, .0012, 15) * .7; put(x, heel(48 + 4 * i, 8, .9), 0, 1.3); put(x, heel(74, 18), .045, .8); put(x, form(noise(.3), [480, 1050, 2300], .25) * env(.3, .02, 13), .11, .5); return norm(fade(loud(x, 2.6), .001, .3), .96)
@sfx('swish', 3)
def _(i): d = .30; return norm(fade(filt(noise(d), 300 + 80 * i, 1500 + 350 * i) * bell(d) ** 3, .01, .08), .5)

# ---------------------------------------------------------------------------------------------- being killed
def tear(d, n, k=2.):
    """Cloth and gristle: hundreds of tiny snaps running together, with something wet under them."""
    x = grains(d, int(n), lambda: noise(.014, 700, 7500) * env(.014, .0005, 210), 1.2, (.15, 1)); w = noise(d, 180, 1500) * (.5 + .5 * np.abs(slow(d, 45))) * env(d, .01, 5); s = filt(noise(d), 900, 4200) * (slow(d, 90) > .1) * env(d, .006, 6); return shape(x * .8 + w * .8 + s * .5, k)
def squelch(d, n=9): return grains(d, n, lambda: np.sin(TAU * osc(np.linspace(R.uniform(500, 1100), R.uniform(140, 320), N(.09)))) * env(.09, .010, 24) + noise(.09, 300, 2600) * env(.09, .008, 30) * .8, 1, (.3, 1))
def crack(): f = R.uniform(700, 1900); return modal(.09, [f, f * 1.7, f * 2.9], [70, 95, 140], [1, .7, .4]) + noise(.09, 900, 8000) * env(.09, .0004, 150) * 1.2
@sfx('flesh', 3)
def _(i): d = .95; x = tear(d, 130 + 40 * i) * .8 + squelch(d, 10) * .5; put(x, heel(62 + 8 * i, 12, .6), 0, 1.2); put(x, noise(.2, 120, 3500) * env(.2, .001, 34), 0, .8); return close(loud(x, 2.2), .5, .10)
@sfx('bones')
def _(i): d = 1.3; x = box(d); [put(x, crack(), a, g) for a, g in ((0, 1), (.045, .6), (.10, .8), (.30, .5), (.36, 1), (.41, .7), (.62, .4))]; x += tear(d, 90) * .25; put(x, heel(70, 14, .6), 0, .8); return close(loud(x, 2), .6, .14)
@sfx('bite', 2)
def _(i): d = 1.5; x = box(d); put(x, crack(), 0, 1); put(x, crack(), .02, 1); put(x, slap(60, 3400, [54, 88], [9, 14], 20, 6000, .5, .3, .9), 0, 1.3); x += tear(d, 230) * .55 * np.minimum(1, T(d) / .05); x += np.pad(squelch(1.1, 14), (N(.3), N(d) - N(.3) - N(1.1))) * .7; [put(x, crack(), a, .5) for a in (.42, .47, .71)]; return close(loud(x, 2.6), .7, .14)
@sfx('chew', 3)
def _(i): d = .6; x = squelch(d, 8) + tear(d, 40) * .3; put(x, crack(), .12 + .1 * i, .35); return norm(fade(filt(x, 90, 4200)), .75)
@sfx('scream', 3)
def _(i):
    # an ape: starts high, breaks, and is cut short by the last bite
    d = 2.2; t = T(d); f = (470 + 110 * i) * (1 + .75 * np.sin(np.pi * np.clip(t / 1.9, 0, 1)) ** .7 + .10 * slow(d, 16) + .05 * np.sin(TAU * (9 + i) * t)); s = saw(f) + .6 * saw(f * 1.007) + noise(d) * (.5 + .4 * np.abs(slow(d, 12))); x = form(s, [980 + 90 * i, 1650, 2900, 3900], .22, (1, .8, .55, .3)); rough = 1 + .55 * np.sign(np.sin(TAU * osc(f / 3))) * np.clip(slow(d, 5) + .3, 0, 1)
    e = np.minimum(1, t / .05) * (1 - .55 * np.clip(-slow(d, 4), 0, 1)) * (t < 2.06) * np.exp(-np.maximum(0, t - 1.5) * .8); return norm(fade(verb(shape(x * rough * e * 1.4, 3), 1.9, .22, 5500), .002, .6), .95)
def maw(f0, forms, i=0, d=3.0, grit=1.0, k=5): t = T(d); hit = sum(np.exp(-np.maximum(0, t - b) * 2.6) * (t > b - .12) * np.clip((t - b + .12) / .10, 0, 1) for b in (.18, .82, 1.42, 2.08)); f = f0 * (1 + .55 * np.clip(hit, 0, 1.2) + .12 * slow(d, 26)); x = throat(f, d, forms, grit, k) * (.25 + .85 * np.clip(hit, 0, 1.15)); return x * np.minimum(1, t / .03) * np.exp(-np.maximum(0, t - 2.5) * 5)
@sfx('maul_lank')
def _(i): x = maw(66, [430, 930, 2100, 3100]); d = len(x) / SR; x += grains(d, 26, crack, 1, (.05, .30)); return close(loud(x, 1.8), 1.8, .22, 5000, .6, .96)
@sfx('maul_hark')
def _(i): d = 3.; x = maw(150, [760, 1600, 3000, 4300], grit=1.4); f = 900 * (1 + .5 * slow(d, 34)); x += shape(sine(f + 380 * sine(f * .51)), 3) * .30 * np.clip(slow(d, 6) + .2, 0, 1) * (T(d) < 2.4); return close(loud(x, 1.8), 1.8, .22, 6500, .6, .96)
@sfx('maul_bather')
def _(i): d = 3.; t = T(d); x = maw(98, [520, 1240, 2600, 3500], grit=.8, k=4) * .8; x += sum(sine(f * (1 + .02 * slow(d, 14) + .01 * np.sin(TAU * 6 * t))) for f in (932, 988, 1480)) * .10 * np.minimum(1, t / .4) * (t < 2.2); x += grains(d, 30, lambda: modal(.2, [R.uniform(1900, 5200), R.uniform(3500, 9000)], [30, 45], [1, .5]), 1, (.03, .16)); return close(loud(x, 1.7), 2.6, .30, 6000, .8, .96)
@sfx('maul_beast')
def _(i): x = maw(78, [500, 1080, 2350, 3300], grit=1.1); y = maw(39, [220, 480, 900], grit=.4, k=3); return close(loud(x + y * .8, 2), 1.4, .18, 5200, .5, .97)
@sfx('dying')
def _(i):
    # heard from the inside: everything goes dull, the heart stumbles and stops
    d = 5.; t = T(d); x = np.zeros((N(d), 2)); [put(x, pan(SF('heart'), 0), a, g) for a, g in ((0, 1.2), (.62, 1.), (1.45, .8), (2.6, .55))]; ring = sum(sine(f, d) for f in (3150, 3162)) * .05 * np.minimum(1, t / .1) * np.exp(-t * .9); low = sum(np.sin(TAU * f * t * (1 - .03 * t / d)) for f in (41, 43.6, 61.7)) * .16 * np.minimum(1, t / .5) * np.exp(-np.maximum(0, t - 2) * .9)
    b = form(noise(d), [420, 1100, 2200], .25, (1, .5, .2)) * (bell(d, 0, .16) ** 2 + .8 * bell(d, .22, .42) ** 2) * .5; return norm(fade(verb(x + stereo(ring + low + b), 3.4, .35, 1800), .002, 1.2), .9)
@sfx('remains')
def _(i): d = 1.7; x = box(d); put(x, SF('land_soft', 0), 0, 1); put(x, squelch(.9, 12), .03, .8); put(x, tear(.5, 40), .02, .3); [put(x, modal(.12, [R.uniform(500, 1100), R.uniform(1400, 2600)], [48, 70], [1, .5]), a, g) for a, g in ((.34, .5), (.46, .35), (.55, .3), (.86, .22))]; put(x, squelch(.6, 6), .8, .35); return close(loud(x, 1.7), .8, .16)

# ---------------------------------------------------------------------------------------------- being taken apart
def grab(i, f, wet): d = .6; x = noise(d, 130, 2400) * env(d, .0012, 30) * .8; put(x, heel(f, 20, .45), 0, 1.1); put(x, heel(f * 1.5, 34, .3), .032, .5); return x + tear(d, 30) * .18 + squelch(d, 4) * wet
@sfx('grab_head')
def _(i): x = grab(i, 128, .12); put(x, modal(.10, [620, 1450], [60, 90], [1, .5]), .006, .35); put(x, form(noise(.3), [560, 1240, 2500], .24) * bell(.3, 0, .8) ** 1.5, .05, .45); return close(loud(x, 2), .4, .10)
@sfx('grab_arm', 2)
def _(i): return close(loud(grab(i, 104 + 14 * i, .08), 2), .4, .10)
@sfx('grab_body', 2)
def _(i): x = grab(i, 72 + 8 * i, .06); put(x, form(noise(.34), [430, 980, 2200], .25) * bell(.34, 0, .7) ** 1.4, .035, .7); return close(loud(x, 2.2), .45, .12)
@sfx('strain', 3)
def _(i):
    # leather and gristle under tension: a creak that climbs, with the first threads going
    d = .85; t = T(d); f = (74 + 16 * i) * (1 + .9 * (t / d) ** 1.6); teeth = np.clip(np.sin(TAU * osc(f * (1 + .22 * slow(d, 30)))), 0, 1) ** 9; x = form(teeth * (.6 + .4 * noise(d)), [340 + 60 * i, 900, 1850, 3100], .16, (1, .8, .5, .3)) * 1.5; x += grains(d, 16 + 6 * i, lambda: noise(.012, 900, 8000) * env(.012, .0004, 260), .7, (.1, .6)) + noise(d, 160, 900) * .10; return close(loud(x * np.minimum(1, t / .06) * np.minimum(1, (d - t) / .12), 2), .4, .10)
def rip(d, n, low, snaps): x = tear(d, n) * .8 + squelch(d, 9) * .45; put(x, heel(low, 11, .7), 0, 1.3); put(x, noise(.2, 110, 3800) * env(.2, .0008, 32), 0, .9); [put(x, crack(), a, g) for a, g in snaps]; return x
def spray(d, n, at): return grains(d, n, lambda: noise(.022, 1500, 8500) * env(.022, .001, 170) + np.sin(TAU * osc(np.linspace(R.uniform(900, 1900), R.uniform(300, 600), N(.022)))) * env(.022, .001, 120) * .5, .9, (.04, .22), at)
@sfx('tear_head')
def _(i): x = rip(1.4, 150, 74, ((0, 1), (.03, .9), (.075, .6))); y = noise(.35, 900, 5200) * bell(.35, 0, .5) ** 1.5; put(x, y, .05, .35); return close(loud(x + spray(1.4, 34, .12), 2.4), .6, .12, p=.95)
@sfx('tear_arm', 2)
def _(i): x = rip(1.2, 120 + 40 * i, 84 + 6 * i, ((0, 1.1), (.05, .7))); return close(loud(x + spray(1.2, 24, .12), 2.4), .55, .12, p=.95)
@sfx('tear_waist')
def _(i): x = rip(1.7, 260, 52, ((0, .9), (.06, 1), (.10, .7), (.19, .8), (.33, .4))); put(x, squelch(.9, 13), .16, .8); return close(loud(x + spray(1.7, 40, .15), 2.5), .7, .13, p=.96)
@sfx('tear_split')
def _(i): d = 1.8; x = rip(d, 320, 48, [(k * .034 + .006 * R.random(), 1 - k * .07) for k in range(9)]); put(x, squelch(.9, 12), .24, .7); return close(loud(x + spray(d, 46, .15), 2.6), .7, .13, p=.96)
@sfx('slam_body', 2)
def _(i): d = 1.2; x = noise(d, 45, 2200) * env(d, .0012, 16) * .75; put(x, heel(44 + 4 * i, 8, 1.1), 0, 1.5); put(x, heel(80, 20), .05, .7); put(x, crack(), .004, .7); put(x, squelch(.4, 5), .02, .5); put(x, SF('land_soft', i), .20, .35); return close(loud(x, 2.6), .7, .14, 4600, .4, .96)
@sfx('splat', 4)
def _(i): d = .34; f = np.linspace(R.uniform(520, 760), R.uniform(150, 210), N(.08)); x = noise(d, 260, 4200) * env(d, .0012, 42) * .8; put(x, np.sin(TAU * osc(f)) * env(.08, .003, 34), 0, .8); put(x, heel(96 + 14 * i, 40), 0, .4); return norm(fade(loud(x + spray(d, 7, .03), 1.7), .001, .08), .8)
@sfx('drip', 3)
def _(i): d = .2; x = box(d); put(x, np.sin(TAU * osc(np.linspace(760 + 170 * i, 1500 + 260 * i, N(.045)))) * env(.045, .002, 62), .006, .7); put(x, noise(.05, 700, 5000) * env(.05, .0008, 130), 0, .5); return norm(fade(x, .0008, .05), .6)
@sfx('flop', 3)
def _(i): d = .7; x = noise(d, 90, 1900) * env(d, .0016, 30) * .7; put(x, heel(88 + 10 * i, 22, .5), 0, 1); put(x, heel(120, 34), .085 + .02 * i, .45); put(x, noise(.12, 200, 2600) * env(.12, .001, 50), .085 + .02 * i, .35); return close(loud(x + squelch(d, 4) * .2, 2), .4, .10)
@sfx('thud_hollow')
def _(i): d = .9; x = modal(d, [172, 298, 505, 880], [22, 30, 42, 60], [1, .7, .4, .2]); put(x, noise(.12, 200, 3400) * env(.12, .0008, 60), 0, .6); put(x, modal(.3, [180, 310, 520], [30, 40, 55], [1, .7, .4]), .17, .5); put(x, modal(.2, [186, 325], [38, 50], [1, .6]), .29, .28); put(x, squelch(.2, 2), .02, .3); return close(loud(x, 1.9), .45, .10)
@sfx('print', 2)
def _(i): d = .28; x = noise(d, 200, 3000) * env(d, .0016, 46) * .7; put(x, np.sin(TAU * osc(np.linspace(300 + 60 * i, 620, N(.07)))) * env(.07, .012, 40), .07, .4); return norm(fade(x, .001, .06), .6)
@loop('flies', 8)
def _(d): t = T(d); x = np.zeros(len(t)); [x.__iadd__(shape(saw(np.full(len(t), 1.) * per(f, d) * (1 + .035 * wrapslow(d, 1.6))), 1.5) * np.clip(wrapslow(d, .8) + .15, 0, 1) ** 1.3) for f in (163, 188, 206, 231)]; return norm(filt(np.tile(x, 2), 150, 3200)[len(x):], .5)
@sfx('return')
def _(i): d = 2.6; t = T(d); x = np.zeros((N(d), 2)); put(x, pan(filt(noise(1.1), 200, 3200) * (T(1.1) / 1.1) ** 3, 0), 0, .8); put(x, pan(SF('heart'), 0), .95, 1.); put(x, chord([220, 330, 440, 554], .05, 1.4, 2.2, 2.4), 1.0, .8); put(x, pan(form(noise(.7), [600, 1300, 2600], .25) * bell(.7) ** 1.4, 0), 1.02, .55); return norm(fade(x, .01, .6), .85)

# ---------------------------------------------------------------------------------------------- being the monster
def roar(d, f0, forms, up=.6, grit=1., k=4.5, at=.12, rel=3.): t = T(d); f = f0 * (1 + up * np.sin(np.pi * np.clip(t / (d * .7), 0, 1)) ** 1.3 + .10 * slow(d, 20)); return (throat(f, d, forms, grit, k) + .7 * throat(f * .5, d, [q * .5 for q in forms], grit * .5, 3)) * np.minimum(1, t / at) * np.exp(-np.maximum(0, t - d * .55) * rel)
@sfx('beast_roar', 2)
def _(i): return close(loud(roar(2.6, 82 - 10 * i, [520, 1100, 2300, 3300]), 2.2), 2.4, .28, 5000, .9, .97)
@sfx('beast_step', 4)
def _(i): d = .55; x = noise(d, 45, 900) * env(d, .0015, 20) * .6; put(x, heel(46 + 4 * i, 11, .55), 0, 1.3); [put(x, noise(.03, 1500, 8000) * env(.03, .0006, 150), .010 + .014 * k + R.uniform(0, .006), .28) for k in range(4)]; return norm(fade(loud(x, 2.2)), .95)
@loop('beast_breath', 5.6)
def _(d):
    t = T(d); a = np.maximum(0, np.sin(TAU * t / 2.8)) ** 1.3; b = np.maximum(0, -np.sin(TAU * t / 2.8)) ** 1.6; x = form(wrapnoise(d, 120, 6000), [340, 980, 2100], .28, (1, .55, .25)) * a * .9 + form(wrapnoise(d, 120, 6000), [240, 700, 1500], .30, (1, .6, .2)) * b * 1.2; g = shape(saw(np.full(len(t), per(37, d)) * 1.) * (1 + .4 * wrapslow(d, 9)), 2); return norm(x + filt(np.tile(g, 2), 60, 900)[len(g):] * b * .30, .7)
@sfx('loose')
def _(i): d = 5.; x = np.zeros((N(d), 2)); [put(x, pan(SF('slap_metal', k), (k - 1.5) * .3), .0 + k * .10, 1.1) for k in range(4)]; put(x, pan(tear(.8, 60), 0), .1, .5); put(x, pan(SF('hark_slam', 0).mean(1), 0), .42, 1.1); put(x, pan(roar(3., 64, [430, 950, 2000, 3000]), 0), .8, 1.1); return norm(fade(verb(shape(x, 1.8), 5.5, .50, 3600), .002, 1.6), .96)
@sfx('turn')
def _(i): d = 2.4; t = T(d); x = box(d); [put(x, crack(), a, g) for a, g in ((.02, .7), (.13, .9), (.2, .5), (.46, 1), (.52, .8), (.80, .6), (.93, 1), (1.18, .7))]; x += tear(d, 220) * .45 * bell(d, 0, .75); f = 160 * np.exp(-t * .7) * (1 + .3 * slow(d, 22)); x += throat(f, d, [700, 1400, 2700], .9, 4) * np.minimum(1, t / .5) * np.exp(-np.maximum(0, t - 1.6) * 4) * .7; return close(loud(x, 1.9), 1.2, .2, 5500, .5, .95)
@sfx('reveal')
def _(i): d = 3.2; x = np.zeros((N(d), 2)); y = box(d); put(y, tear(.8, 260), 0, 1); [put(y, crack(), a, .9) for a in (.05, .11, .19, .33, .38)]; put(y, roar(2.2, 92, [600, 1250, 2600, 3500], .9, 1.2, 5, .02, 3), .32, 1.2); x += stereo(loud(y, 2.2), 300); x += stereo(sum(saw(f, d) for f in (466, 494, 523, 988)) * env(d, .002, 1.4), 500) * .05; return norm(fade(verb(x, 2.2, .25, 6000), .001, .9), .97)
@sfx('eyes')
def _(i): d = 1.6; t = T(d); x = sum(sine(f * (1 + .006 * np.sin(TAU * 7 * t)), None) for f in (np.full(N(d), 1244.), np.full(N(d), 1318.), np.full(N(d), 1864.))) * bell(d, 0, .8) * .3 + form(noise(d), [900, 2400], .2) * bell(d, 0, .5) * .4; return norm(fade(verb(x, 1.6, .4), .02, .5), .7)
@sfx('rise')
def _(i): d = 3.6; t = T(d); x = box(d); x += squelch(d, 26) * .5; [put(x, crack(), .2 + 1.6 * R.random(), .3 + .6 * R.random()) for _ in range(11)]; x += form(noise(d), [260, 760, 1600], .3) * (t / d) ** 2 * (t < 2.) * 1.2; put(x, roar(1.6, 70, [460, 1000, 2100, 3000], .8, 1.1, 4.5, .05, 3), 1.9, 1.4); return close(loud(x, 2), 2, .26, 4800, .8, .96)
@sfx('role_beast')
def _(i):
    d = 5.; t = T(d); x = np.zeros((N(d), 2)); [put(x, pan(SF('heart'), 0), a, .9) for a in (0, 1.1, 2.1)]; dr = sum(np.sin(TAU * f * t) * (1 + .5 * slow(d, .8)) for f in (32.7, 34.6, 49, 65.4)) * np.minimum(1, t / 2) * np.exp(-np.maximum(0, t - 3) * 1.4); x += stereo(dr, 900) * .22; put(x, pan(form(saw(np.full(N(3.), 41.) * (1 + .1 * slow(3., 8))) + noise(3.) * .6, [300, 820, 1900], .25) * bell(3.) ** 1.3, 0), .9, .8); return norm(fade(verb(x, 3, .35, 2400), .01, 1.4), .9)
@sfx('role_prey')
def _(i): d = 4.6; t = T(d); x = np.zeros((N(d), 2)); s = sum(saw(f * (1 + .002 * slow(d, 6))) for f in (np.full(N(d), q) for q in (277.2, 293.7, 415.3, 587.3))) * (t / 2.6) ** 2 * (t < 2.6); x += stereo(filt(s, 200, 4200), 700) * .16; put(x, pan(SF('knock').mean(1), .3), .2, .4); put(x, pan(SF('blackout').mean(1), 0), 2.58, .8); return norm(fade(verb(x, 3, .35, 4200), .01, 1.4), .88)

# ---------------------------------------------------------------------------------------------- the Skulk: dry, thin and close
def nails(d, n, at=0., gap=.016, g=.5): o = box(d); [put(o, noise(.022, 2200, 9500) * env(.022, .0004, 260) + modal(.022, [R.uniform(2400, 3800)], [240], [.7]), at + gap * k + R.uniform(0, .005), g * R.uniform(.6, 1)) for k in range(n)]; return o
@sfx('skulk_step', 4)
def _(i): d = .30; x = nails(d, 4, .004, .013 + .002 * i, .9) + noise(d, 200, 1500) * env(d, .003, 60) * .22; put(x, heel(128 + 9 * i, 52, .25), 0, .30); return norm(fade(x, .0008, .06), .78)
@loop('skulk_breath', 5.2)
def _(d):     # drawn in through teeth, with a rattle at the bottom of it
    t = T(d); a = np.maximum(0, np.sin(TAU * t / 2.6)) ** 1.1; b = np.maximum(0, -np.sin(TAU * t / 2.6)) ** 2; r = (np.sin(TAU * per(23, d) * t) > .55) * 1.; x = form(wrapnoise(d, 700, 9000), [1500, 3100, 5200], .28, (1, .7, .4)) * a * .8 + form(wrapnoise(d, 200, 6000), [620, 1500, 2900], .30, (1, .6, .3)) * b * (.35 + .9 * filt(np.tile(r, 2), 8, 300)[len(r):]); return norm(x, .62)
@sfx('skulk_roar', 2)
def _(i):     # a hiss that tears into a shriek
    d = 2.4; t = T(d); u = np.clip(t / 1.9, 0, 1); f = (330 + 60 * i) * (1 + 1.5 * u ** 1.6) * (1 + .09 * slow(d, 31)); x = form(noise(d), [1900, 3600, 6200], .25, (1, .8, .5)) * bell(d, 0, .92) ** .7 * .9; x += throat(f, d, [900, 2100, 3600, 4800], 1.1, 5) * np.clip((t - .22) / .25, 0, 1) * np.clip((2. - t) / .4, 0, 1) * .8; x += form(saw(f * 2.02 + 60 * slow(d, 47)), [2600, 4300], .2) * bell(d, .15, .85) * .35; return close(loud(x, 2), 1.8, .24, 8000, .5, .95)
@sfx('vanish')
def _(i): d = 1.9; t = T(d); f = np.linspace(1, .32, N(d)); x = sum(sine(q * f) for q in (523., 554., 831., 1109.)) * bell(d, 0, .9) * .10; n = noise(d); x += filt(n, 300, 6000) * env(d, .10, 3.4) * .6 + form(noise(d), [800, 2300], .3) * bell(d, .1, .9) ** 2 * .7; return close(x, 2, .4, 6000, .5, .78)
# ---------------------------------------------------------------------------------------------- the Goliath: weight, and a furnace
@sfx('goliath_step', 4)
def _(i): d = 1.15; x = heel(33 + 3 * i, 6.5, d) * 1.4 + noise(d, 40, 420) * env(d, .002, 11) * .7 + noise(d, 300, 3200) * env(d, .0012, 34) * .35; put(x, heel(52, 14, .7), .055, .8); x += grains(d, 26, lambda: noise(.03, 900, 6500) * env(.03, .0008, 150), 1.8, (.05, .28), .05); [put(x, modal(.35, [R.uniform(1300, 2100), R.uniform(2700, 3900)], [17, 26], [1, .5]), a, .09) for a in (.09, .16, .21)]; return norm(fade(loud(x, 2.4), .001, .3), .97)
@loop('goliath_breath', 6.4)
def _(d):     # bellows, with something burning at the back of them
    t = T(d); a = np.maximum(0, np.sin(TAU * t / 3.2)) ** 1.2; b = np.maximum(0, -np.sin(TAU * t / 3.2)) ** 1.4; g = shape(saw(np.full(len(t), per(27, d)) * 1.) * (1 + .5 * wrapslow(d, 7)), 2.4); x = form(wrapnoise(d, 60, 3600), [190, 520, 1250], .30, (1, .6, .25)) * a + form(wrapnoise(d, 60, 3000), [150, 430, 980], .32, (1, .7, .25)) * b * 1.4 + filt(np.tile(g, 2), 40, 520)[len(g):] * b * .55
    c = box(d); [put(c, noise(.02, 1200, 8000) * env(.02, .0004, 260), R.uniform(0, d - .05), R.uniform(.05, .3)) for _ in range(46)]; return norm(x + c * .5, .74)
@sfx('goliath_roar', 2)
def _(i): d = 3.6; x = roar(3.4, 50 - 5 * i, [300, 680, 1500, 2500], .5, 1.1, 5, .10, 2.2); x += filt(R.normal(size=len(x)), 40, 260) * np.minimum(1, np.arange(len(x)) / SR / .15) * np.exp(-np.arange(len(x)) / SR * .9) * .5; return close(loud(x, 2.6), 3.4, .32, 4200, 1.2, .98)
@sfx('shaken')
def _(i): d = 2.2; t = T(d); x = np.zeros((N(d), 2)); put(x, pan(SF('land_hard', 1), 0), 0, 1); x += stereo(sum(np.sin(TAU * f * t) for f in (2950, 3105)) * env(d, .03, 1.9), 300) * .10; x += stereo(filt(noise(d), 60, 420) * env(d, .01, 3), 260) * .8; return norm(fade(x, .001, .4), .85)
@sfx('unlock')
def _(i):     # a new monster in the Den: a chain, a door, and something waking up behind it
    d = 5.6; x = np.zeros((N(d), 2)); [put(x, pan(SF('slap_metal', k % 3), (-.5, .4, -.2, .5)[k]), .0 + .13 * k, .45) for k in range(4)]; put(x, pan(SF('clunk', 1), 0), .62, 1); put(x, pan(SF('goliath_roar', 0), 0)[:N(d) - N(1.)], 1.0, .55); c = SF('level'); put(x, (c if c.ndim > 1 else pan(c, 0))[:N(d) - N(1.6)], 1.6, .75); return norm(fade(verb(x, 2.6, .22, 5200), .002, 1.2), .9)

# ---------------------------------------------------------------------------------------------- the Den in the lobby
@loop('den_breath', 8.4)
def _(d): t = T(d); a = np.maximum(0, np.sin(TAU * t / 4.2)) ** 1.2; b = np.maximum(0, -np.sin(TAU * t / 4.2)) ** 1.5; x = form(wrapnoise(d, 60, 3000), [150, 420, 980], .35, (1, .6, .25)) * (a * .8 + b); return norm(wrapverb(x, 3., .4, 1500).mean(1), .7)
@sfx('den_enter')
def _(i): d = 3.4; x = roar(2.8, 44, [260, 600, 1400], .3, .5, 3, .5, 2.4); return close(x, 4, .5, 1500, 1.2, .8)
@sfx('den_pick')
def _(i): d = .8; x = box(d); put(x, SF('slap_wood', 0), 0, 1); [put(x, noise(.12, 1600, 8000) * env(.12, .004, 26), .015 + .03 * k, .3) for k in range(4)]; put(x, heel(52, 9, .7), 0, .9); return close(loud(x, 1.6), .7, .15, 5000, .2, .85)

# ---------------------------------------------------------------------------------------------- what the maps do by themselves. All of it is far away.
def distant(x, rt, mix=.62, hi=2400, p=.8): return norm(fade(verb(filt(x, None, hi), rt, mix, hi, 70), .004, rt * .4), p)
@sfx('yellow_hum')
def _(i): d = 4.4; t = T(d); s = np.clip(np.minimum(t / 1.2, (3.8 - t) / 1.), 0, 1); x = shape(sum(np.sin(TAU * f * t) * a for f, a in ((120, 1), (240, .7), (361, .5), (479, .3), (1190, .08))) * (1 + .7 * np.sign(slow(d, 15))), 2) * s; return distant(x, 1.2, .35, 3800, .6)
@sfx('yellow_step', 2)
def _(i): x = box(4.2); [put(x, filt(SF('land_soft', k % 3), None, 420), k * (.58 - .05 * i) + R.uniform(-.03, .03), .7 + .05 * k) for k in range(6 + i)]; return distant(x, 1.4, .4, 600, .8)      # on the floor above, where there is no floor
@sfx('yellow_door')
def _(i): d = 2.6; f = 210 + 130 * slow(d, 5) + 160 * (T(d) / d); x = shape(sine(f) + .6 * sine(f * 2.01) + .4 * sine(f * 3.02), 3) * np.abs(slow(d, 24)) * bell(d, 0, .75) * .4; put(x, SF('slap_wood', 1), 2.05, 1.6); return distant(x, 2, .5, 2600)
@sfx('yellow_scratch')
def _(i): d = 2.8; x = box(d); [put(x, noise(.28, 900, 5200) * np.abs(slow(.28, 70)) * bell(.28) ** .7, a, g) for a, g in ((0, .6), (.34, .8), (.66, .7), (1.25, 1), (1.56, .9), (1.84, 1))]; return distant(x, .8, .3, 3600, .6)
@sfx('pipes_bang', 2)
def _(i): x = box(3.2); [put(x, modal(1.1, np.array([98, 171, 263, 402, 655]) * (1 + .06 * i), [4, 6, 8, 11, 16], [1, .8, .6, .4, .2]) + noise(1.1, 200, 2500) * env(1.1, .001, 50) * .4, a, g) for a, g in (((0, 1), (.52, .8), (1.04, .9)) if i else ((0, 1), (.19, .5)))]; return distant(x, 4.2, .6, 2200, .9)
@sfx('pipes_scrape')
def _(i): d = 4.; f = 340 + 160 * slow(d, 2.4); x = shape(sine(f) + .7 * sine(f * 1.52) + .4 * sine(f * 2.7) + noise(d, 500, 3000) * .5, 2.4) * np.abs(slow(d, 18)) * bell(d) ** .8; return distant(x, 4, .6, 2600)
@sfx('pipes_rumble')
def _(i): d = 5.; x = noise(d, 26, 130) * bell(d) ** 1.2 * (1 + .5 * slow(d, 4)); put(x, grains(3., 16, lambda: SF('clunk', R.integers(3)), 1, (.05, .3)), 1., .5); return distant(shape(norm(x, 1), 1.8), 3.4, .4, 1500, .85)
@sfx('pipes_valve')
def _(i): d = 3.; x = box(d); [put(x, SF('valve_turn', k % 3), k * .62, .8 + .1 * k) for k in range(4)]; return distant(x, 3.6, .6, 2600, .65)
@sfx('pipes_moan', 2)
def _(i): d = 5.; t = T(d); f = (52 + 9 * i) * (1 + .5 * np.sin(np.pi * np.clip(t / 4.4, 0, 1)) + .05 * slow(d, 3)); x = form(saw(f) + noise(d) * .4, [150, 310, 640, 1200], .25, (1, .8, .4, .2)) * bell(d, 0, .92) ** 1.2; return distant(x, 6, .7, 1300, .85)
@sfx('pool_drip', 6)
def _(i): d = .5; f0 = 480 + 210 * i; x = np.sin(TAU * osc(np.linspace(f0, f0 * 2.1, N(.10)))) * env(.10, .0015, 38); y = box(d); put(y, x, 0, 1); put(y, noise(.03, 1500, 7000) * env(.03, .001, 160), 0, .25); put(y, np.sin(TAU * osc(np.linspace(f0 * 1.5, f0 * 2.7, N(.06)))) * env(.06, .002, 60), .085, .3); return norm(fade(verb(y, 3.2, .42, 5200, 250), .0006, 1.2), .8)
@sfx('pool_drop')
def _(i): d = 2.4; x = box(d); put(x, SF('splash_big', 0), 0, .9); [put(x, np.sin(TAU * osc(np.linspace(180 + 90 * R.random(), 420 + 200 * R.random(), N(.14)))) * env(.14, .02, 18), .2 + 1.4 * R.random(), .35) for _ in range(9)]; return distant(x, 7.5, .72, 2600, .85)
@sfx('pool_far', 2)
def _(i): x = box(3.6); [put(x, SF('splash_small', k % 3), .55 * k + R.uniform(-.06, .06), .5 + .1 * k) for k in range(4 + i)]; return distant(x, 7, .75, 2400, .75)    # somebody wading, a long way off
@sfx('pool_tile')
def _(i): x = box(1.9); [put(x, modal(.16, [R.uniform(1500, 2500), R.uniform(3300, 5200)], [36, 60], [1, .5]) + noise(.16, 1500, 9000) * env(.16, .0006, 120) * .5, a, g) for a, g in ((0, 1), (.21, .6), (.33, .4), (.41, .25), (.46, .15))]; put(x, SF('splash_small', 1), .62, .35); return distant(x, 6, .62, 5200, .75)
@sfx('pool_gurgle')
def _(i): d = 4.; x = grains(d, 34, lambda: np.sin(TAU * osc(np.linspace(R.uniform(90, 190), R.uniform(240, 520), N(.15)))) * env(.15, .02, 15), 1, (.3, 1)); return distant(x + noise(d, 90, 420) * bell(d) * .4, 5, .55, 1700, .75)
@sfx('pool_moan', 2)
def _(i): d = 6.; t = T(d); f = (87 + 23 * i) * (1 + .16 * slow(d, 1.1) + .008 * np.sin(TAU * 4.6 * t)); x = form(saw(f) + .7 * saw(f * 1.006) + noise(d) * .3, [310, 620, 1350], .22, (1, .7, .3)) * bell(d) ** 1.4; return distant(x, 9, .82, 1500, .8)
@sfx('pool_song', 2)
def _(i):
    # a few notes of what the Bather hums, from the far end of the water
    d = 7.; t = T(d); x = np.zeros(N(d)); L = (((523, 0, 1.3), (622, 1.5, .7), (587, 2.3, .7), (466, 3.1, 2.)), ((587, 0, .8), (523, 1., .8), (466, 2., 1.2), (392, 3.5, 2.2)))[i]
    for f, s, l in L: e = np.clip((t - s) * 4, 0, 1) * np.clip((s + l + .4 - t) * 2.4, 0, 1); v = f * (1 + .009 * np.sin(TAU * 4.8 * t)); x += (sine(v) + .16 * sine(v * 2) + .10 * noise(d, f * .9, f * 1.1)) * e
    return distant(x, 9, .82, 1900, .6)
@loop('a_pool', 26)
def _(d):
    # the hall itself: air a hundred metres wide, water touching the edge, and now and then something under it
    w = lambda lo, hi, sp, p: wrapnoise(d, lo, hi, -.35) * (.12 + .88 * np.abs(wrapslow(d, sp))) ** p; air = st(wrapnoise(d, 45, 260, -.8), wrapnoise(d, 45, 260, -.8)) * .55; lap = st(w(260, 1500, .7, 2.2), w(260, 1500, .7, 2.2)) * .50; hush = st(w(1800, 6500, .35, 2.), w(1800, 6500, .35, 2.)) * .035
    lick = scatter(d, 34, lambda: np.sin(TAU * osc(np.linspace(R.uniform(180, 320), R.uniform(420, 760), N(.11)))) * env(.11, .02, 20), (.05, .30)); dr = scatter(d, 12, drip, (.05, .35)); t = T(d); deep = sum(np.sin(TAU * per(f, d) * t + k) * np.clip(wrapslow(d, .22), 0, 1) for k, f in enumerate((41.2, 43.7, 61.7))) * .16
    return norm(wrapverb((lap + lick * .9 + dr) * .8, 7.5, .62, 4200) + air * .6 + hush + st(deep, np.roll(deep, 5000)), .68)
@loop('a_vast', 22)
def _(d): t = T(d); w = lambda: wrapnoise(d, 50, 420, -.7) * (.5 + .5 * np.abs(wrapslow(d, .3))); y = sum(np.sin(TAU * per(f, d) * t + 2 * wrapslow(d, .5)) * np.clip(wrapslow(d, .28), 0, 1) for f in (98, 116.5, 146.8, 155.6)) * .10; return norm(wrapverb(st(w(), w()) * .7 + st(y, np.roll(y, 9000)), 8, .55, 2400), .55)

# ---------------------------------------------------------------------------------------------- doors and machines, heavier than before
@sfx('doors')
def _(i):
    d = 3.2; t = T(d); x = box(d); put(x, SF('slap_metal', 0), 0, .9); put(x, noise(.35, 400, 7000) * env(.35, .01, 11), .02, .6); f = 78 + 30 * slow(d, 6); g = shape(saw(f) + .6 * saw(f * 1.5) + noise(d, 90, 1500) * 1.1, 2.2) * bell(d, .06, .74) ** .5; x += filt(g, 60, 2600) * .5; [put(x, SF('clunk', k % 3), .28 + k * .24, .30) for k in range(8)]; put(x, shape(sine(640 + 220 * slow(1.1, 13)), 3) * np.abs(slow(1.1, 30)) * bell(1.1), .7, .16); put(x, SF('hark_slam', 0).mean(1)[:N(.8)], 2.32, .9); put(x, SF('slap_metal', 1), 2.34, 1.); return close(loud(x, 1.6), 2.2, .24, 5200, .7, .95)
@sfx('clunk', 3)
def _(i): d = .7; x = modal(d, np.array([112, 196, 341, 566, 930]) * (1 + .07 * i), [12, 16, 22, 32, 48], [1, .8, .55, .35, .2]); put(x, noise(.3, 300, 4500) * env(.3, .001, 60), 0, .7); put(x, heel(60, 16), 0, .7); put(x, modal(.2, [R.uniform(700, 1200)], [44], [1]), .06, .18); return norm(fade(loud(x, 1.7)), .9)
for _k in ('cage_open', 'cage_shut', 'caught'): SFX.pop(_k, None)
# Whatever comes from a place in the world is one channel: the game puts it in the room, and half the memory is enough.
def single(f): return lambda i: (lambda x: x if x.ndim == 1 else norm(x.mean(1), np.abs(x).max()))(f(i))
for _k in list(SFX):
    if SFX[_k][0].__code__.co_filename == 'horror.py' and _k not in ('dying', 'role_beast', 'role_prey', 'return', 'shaken', 'unlock'): SFX[_k] = (single(SFX[_k][0]), *SFX[_k][1:])

# ---------------------------------------------------------------------------------------------- throwing people, and what is left of them
@sfx('hurl', 2)
def _(i): d = .95; f = 190 + 40 * i; x = filt(noise(d), f, 2300) * bell(d, 0, .75) ** 1.6 * 1.1 + filt(noise(d), 60, 420) * bell(d, 0, .6) ** 2 * .9; flap = (.55 + .45 * np.sin(TAU * osc(np.linspace(15, 8, N(d))))); x *= flap; put(x, heel(74, 20, .4), 0, .7); return close(loud(x, 1.8), .4, .10, p=.9)
@sfx('splat_big', 3)
def _(i):
    d = 1.5; x = noise(d, 38, 2600) * env(d, .0010, 13) * .9; put(x, heel(40 + 4 * i, 7, 1.2), 0, 1.6); [put(x, crack(), a, g) for a, g in ((0, 1.1), (.012, .9), (.05, .6))]; put(x, squelch(.9, 16), .015, 1.1); put(x, tear(.4, 120), .01, .5); f = np.linspace(820, 170, N(.12)); put(x, np.sin(TAU * osc(f)) * env(.12, .003, 24), .01, .9)
    [put(x, SF('splat', k % 4), .26 + .11 * k + .05 * R.random(), .34 - .05 * k) for k in range(5)]; return close(loud(x, 2.8), .8, .14, p=.97)
@sfx('squish', 3)
def _(i): d = .42; x = squelch(d, 7 + 2 * i) + noise(d, 200, 1800) * bell(d, 0, .7) ** 1.4 * .5; put(x, np.sin(TAU * osc(np.linspace(260 + 40 * i, 720 + 90 * i, N(.11)))) * env(.11, .02, 26), .05, .7); put(x, noise(.12, 900, 6000) * env(.12, .004, 40), .12, .35); return norm(fade(loud(x, 1.9), .002, .1), .85)
@sfx('crunch', 3)
def _(i): d = .8; x = box(d); [put(x, crack(), .02 * k * R.uniform(.5, 1.6), 1 - .09 * k) for k in range(8)]; put(x, heel(66 + 9 * i, 15, .5), 0, 1.2); x += tear(d, 90) * .3 * env(d, .002, 9); put(x, squelch(.4, 6), .05, .6); return close(loud(x, 2.4), .5, .10, p=.95)
@sfx('warm')
def _(i): d = 1.1; t = T(d); return norm(fade(sum(sine(f * (1 + .004 * np.sin(TAU * 5 * t)), None) * g for f, g in ((np.full(N(d), 220.), 1), (np.full(N(d), 330.), .7), (np.full(N(d), 440.), .5))) * bell(d) ** 1.4, .05, .3), .5)
@sfx('cheer', 2)
def _(i):
    d = 1.3; x = np.zeros((N(d), 2)); y = box(d); put(y, slap(70, 2600, [62, 98], [11, 16], 22, 5000, .5, .3, .8), 0, 1); put(x, stereo(y), 0, .8)
    for k, f in enumerate((233.1, 349.2, 466.2, 554.4)[:3 + i]): t = T(.9); put(x, stereo(shape(saw(np.full(N(.9), f)) + .7 * saw(np.full(N(.9), f * 1.006)), 1.6) * env(.9, .004, 5.5), 180 + 40 * k), .045 * k, .22)
    return norm(fade(verb(x, 1.1, .16, 5200), .001, .3), .9)
@sfx('press_go')
def _(i): d = 1.6; t = T(d); x = form(noise(d), [240, 620, 1500], .3) * np.minimum(1, t / .08) * (t < 1.25) * .8 + np.sin(TAU * osc(np.linspace(58, 44, N(d)))) * np.minimum(1, t / .05) * (t < 1.3) * .7; put(x, SF('slap_metal', 0), 0, .8); return close(loud(x, 1.8), .9, .16)
@sfx('press_hit')
def _(i): d = 2.4; x = modal(d, [41, 66, 118, 203, 341, 577], [3.2, 4, 6, 9, 13, 20], [1.4, 1, .8, .5, .35, .2]); put(x, noise(.6, 40, 3200) * env(.6, .0009, 14), 0, 1.3); put(x, modal(1.2, [880, 1470, 2310], [9, 12, 18], [.5, .3, .2]), .004, .5); return close(loud(x, 2.5), 1.8, .22, 5000, .6, .98)
@sfx('cannon')
def _(i): d = 2.6; t = T(d); x = np.sin(TAU * osc(28 + 120 * np.exp(-t * 26))) * env(d, .0008, 4.2) * 1.5 + noise(d, 40, 5200) * env(d, .0006, 11) * 1.2 + noise(d, 60, 700) * env(d, .01, 3) * .5; return close(loud(x, 2.8), 2.2, .24, 4600, .8, .98)
@sfx('pad')
def _(i): d = .9; t = T(d); x = np.sin(TAU * osc(90 + 420 * np.clip(t / .16, 0, 1) ** .6 * np.exp(-t * 3) + 26 * np.sin(TAU * 21 * t) * np.exp(-t * 5))) * env(d, .002, 6); put(x, noise(.3, 200, 2400) * env(.3, .001, 24), 0, .7); return close(loud(x, 1.7), .5, .10)
@sfx('popin')
def _(i): d = .8; x = box(d); put(x, np.sin(TAU * osc(np.linspace(140, 620, N(.10)))) * env(.10, .01, 18), 0, 1); put(x, noise(.5, 300, 3600) * bell(.5) ** 2, 0, .4); put(x, heel(90, 22), .09, .8); return close(loud(x, 1.5), .5, .10, p=.8)

# ---------------------------------------------------------------------------------------------- things that go for your nerves
def spook(x, rt, mix, a=.004, b=.5, p=.9, hi=3200): return norm(fade(verb(x, rt, mix, hi), a, b), p)
@sfx('bone', 2)
def _(i): d = .5; x = box(d); [put(x, crack() * (.7 + .3 * R.random()), a, g) for a, g in ((0, .8), (.05 + .02 * i, 1), (.13, .45), (.17 + .05 * i, .3))]; return norm(fade(filt(x, 300, 5200), .0008, .1), .6)
@sfx('pound', 3)
def _(i): d = 1.5; x = modal(d, np.array([46, 71, 118, 196, 303]) * (1 + .05 * i), [7, 9, 12, 18, 27], [1.5, 1.1, .8, .5, .3]); put(x, noise(.4, 40, 1500) * env(.4, .001, 24), 0, 1.2); [put(x, modal(.2, [R.uniform(240, 520), R.uniform(700, 1500)], [40, 60], [1, .5]), .02 + .07 * k * R.random(), .16) for k in range(5)]; return spook(loud(x, 2.4), 2.0, .30, .0008, .5, .97, 2600)
@sfx('nails')
def _(i): d = 1.4; f = 210 + 120 * slow(d, 9); x = shape(sine(f) + .6 * sine(f * 2.03) + .4 * sine(f * 3.4), 3) * (np.abs(slow(d, 44)) ** 1.5) * bell(d, 0, .7) * .6; [put(x, crack(), a, .5) for a in (.3, .52, .61)]; return spook(x, 1.6, .3)
@sfx('near_breath', 2)
def _(i):
    # drawn in slowly, held, and let go against the back of your neck
    d = 3.0; a = form(noise(d), [360 + 50 * i, 1050, 2350, 3600], .24, (1, .7, .5, .3)); t = T(d); e = .55 * np.sin(np.pi * np.clip(t / 1.15, 0, 1)) ** 1.6 + np.sin(np.pi * np.clip((t - 1.45) / 1.35, 0, 1)) ** .8 * (t > 1.45); g = throat(np.full(N(d), 52. + 6 * i) * (1 + .1 * slow(d, 12)), d, [330, 820, 2100], .9, 3) * np.sin(np.pi * np.clip((t - 1.5) / 1.3, 0, 1)) * (t > 1.5) * .5
    x = norm(a * e + g * .7, 1); [put(x, noise(.02, 1200, 5000) * env(.02, .001, 160), R.uniform(1.5, 2.7), .10) for _ in range(9)]; return norm(fade(x, .02, .2), .85)
@sfx('sting', 2)
def _(i):
    # every string in the room at once, and something hitting the floor under them
    d = 2.6; t = T(d); f = (1244, 1318, 1397, 1480, 1865) if i else (932, 988, 1047, 1109, 1568); x = sum(saw(np.full(N(d), q) * (1 + .010 * slow(d, 11) + .02 * np.exp(-t * 14))) for q in f) * .2 * np.minimum(1, t / .006) * np.exp(-t * 2.6); x = filt(x, 500, 9000); put(x, np.sin(TAU * osc(36 + 90 * np.exp(-T(1.4) * 18))) * env(1.4, .001, 3.4), 0, 1.7); put(x, noise(.5, 60, 6000) * env(.5, .0008, 16), 0, .9); return spook(loud(x, 2.6), 2.4, .26, .0006, .8, .98, 6500)
@sfx('skitter', 2)
def _(i):
    # far too many hands, far too fast
    d = 1.5; x = box(d); a = 0.02
    while a < 1.15: put(x, step_concrete(int(R.integers(4)), 1) if i else step_wet(int(R.integers(4)), 1), a, .45 + .5 * np.sin(np.pi * a / 1.15)); a += .062 + .02 * R.random()
    return spook(loud(x, 1.8), 1.4, .28, .001, .3, .9, 4200)
@sfx('printslap', 3)
def _(i): d = .5; x = noise(d, 420, 5200) * env(d, .001, 40) * .8; put(x, heel(120 + 14 * i, 30), 0, .8); put(x, squelch(.3, 5), .04, .5); return spook(x, 1.0, .18, .0008, .15, .85, 5200)
@sfx('tv_face')
def _(i): d = 2.6; t = T(d); x = noise(d, 900, 12000) * (.35 + .65 * (slow(d, 24) > -.2)) * .5; f = 96 * (1 + .3 * slow(d, 7)); x += throat(f, d, [540, 1080, 2500], 1., 5) * bell(d, .05, .95) * .8 * (.5 + .5 * np.sign(slow(d, 30))); x += sine(np.full(N(d), 15600.)) * .02; return norm(fade(filt(shape(x, 2.4), 260, 5200), .002, .05), .85)
@sfx('gloom')
def _(i): d = 7.5; t = T(d); w = bell(d) ** 1.1; f = 31 + 4 * slow(d, .7); x = shape(saw(f) + saw(f * 1.506) * .5 + sine(f * 2), 2.4) * w + noise(d, 40, 320) * w * .8 + form(noise(d), [300, 720, 1500], .2, (1, .5, .3)) * w * np.abs(slow(d, 2.2)) * .5; [put(x, modal(.7, [R.uniform(300, 1200), R.uniform(1300, 2600)], [7, 11], [1, .4]), a, .05) for a in np.sort(R.uniform(.8, 6, 9))]; return spook(x, 2.8, .35, .3, 1.2, .95, 2200)
@sfx('lamp_die', 2)
def _(i): d = .7; x = box(d); put(x, modal(.5, [1900 + 260 * i, 3150, 4720], [16, 24, 36], [1, .6, .3]), .0, .5); put(x, noise(.03, 1400, 9000) * env(.03, .0005, 160), 0, .9); g = (slow(d, 34) > .1).astype(float); return norm(fade(x + shape(sine(120, d) + .5 * sine(360, d), 4) * filt(g, None, 220) * env(d, .002, 9) * .5, .0006, .1), .6)
@sfx('gone')
def _(i): d = 1.6; x = noise(d, 220, 2600) * np.linspace(0, 1, N(d)) ** 3 * (T(d) < .95); put(x, np.sin(TAU * osc(44 + 30 * np.exp(-T(.6) * 20))) * env(.6, .002, 9), .95, 1.2); return spook(x, 1.8, .3, .05, .4, .8)
@loop('lamp_buzz', 4)
def _(d): t = T(d); return norm(shape(sum(np.sin(TAU * per(f, d) * t) * a for f, a in ((100, 1), (200, .7), (300, .5), (700, .16), (1100, .10))), 3) * (.7 + .3 * np.abs(wrapslow(d, 9))) + wrapnoise(d, 2400, 9000) * (wrapslow(d, 13) > .35) * .35, .45)
@loop('siren', 12)
def _(d):
    # an old hand-cranked one, a long way off, that has been going for years
    t = T(d); u = t / d * 2 % 1; k = np.sin(np.pi * u) ** 2; f = 150 + 260 * k; f *= round(np.sum(f) / SR) / (np.sum(f) / SR); p = np.cumsum(f) / SR; x = shape(np.sin(TAU * p) + .6 * np.sin(TAU * 2 * p) + .4 * np.sin(TAU * 3 * p), 2.2) * (.35 + .65 * k); return norm(wrapverb(filt(x, 120, 1500) + wrapnoise(d, 60, 260, -.4) * .10, 4.2, .6, 1600), .6)
@loop('whispers', 14)
def _(d):
    x = np.zeros((N(d), 2)); [x.__iadd__(pan(np.roll(np.pad(q, (0, N(d) - len(q))) if len(q) < N(d) else q[:N(d)], int(R.uniform(0, d) * SR)), R.uniform(-.9, .9)) * R.uniform(.3, .9)) for q in (speak(w, .115) for w in ('kam bak', 'its behaind iu', 'wi si iu', 'stei uith as', 'dont luk', 'it nos iur neim', 'dount liv', 'hi is hir'))]; return norm(wrapverb(filt(x, 380, 6500), 2.2, .45, 5200), .5)

# ---------------------------------------------------------------------------------------------- hands, a blade and a hook
def whoosh(d, lo, hi, p=2.4, at=.45): t = T(d) / d; u = np.clip(np.where(t < at, t / at, (1 - t) / (1 - at)), 0, 1) ** p; f = lo + (hi - lo) * u; n = noise(d); return (filt(n, lo, hi * .5) * .6 + filt(n, hi * .35, hi) * u) * u
def steel(d, f, k=(3.2, 4.1, 5.0, 6.4, 8.2, 11.)): return modal(d, np.array([1, 1.51, 2.07, 2.74, 3.66, 4.83]) * f, list(k), [1, .8, .62, .5, .34, .22], .002)
def rattle(d, n, lo=1400, hi=5200, spread=1.): return grains(d, n, lambda: modal(.10, [R.uniform(lo, hi), R.uniform(lo, hi) * 1.62], [46, 70], [1, .55]) + noise(.10, 1800, 8000) * env(.10, .0004, 190) * .4, spread, (.18, 1))
@sfx('punch', 2)
def _(i): d = .62; x = noise(d, 60, 2400) * env(d, .0012, 26) * .9; put(x, heel(72 + 9 * i, 15, .5), 0, 1.5); put(x, noise(.05, 1200, 6500) * env(.05, .0005, 90), .001, .55); put(x, form(noise(.26), [430, 980, 2200], .22) * env(.26, .02, 15), .05, .55); return close(loud(x, 2.8), .28, .06)
@sfx('punch_head')
def _(i): d = .8; x = noise(d, 90, 4200) * env(d, .001, 30); put(x, heel(96, 18, .5), 0, 1.2); put(x, crack(), .004, .9); put(x, crack(), .030, .45); put(x, modal(.4, [410, 676, 1120], [14, 19, 28], [1, .6, .35]), .002, .35); return close(loud(x, 2.6), .32, .07)
@sfx('punch_wall')
def _(i): d = 1.1; x = noise(d, 45, 1900) * env(d, .001, 15); put(x, heel(52, 9, .9), 0, 1.5); put(x, grains(.8, 26, lambda: noise(.03, 900, 7000) * env(.03, .0008, 120), 1.8, (.1, .7)), .02, .8); return close(loud(x, 2.4), .55, .12)
@sfx('shove')
def _(i): d = .42; x = noise(d, 90, 1500) * env(d, .006, 20) * .8; put(x, heel(84, 22, .36), 0, .9); put(x, whoosh(.3, 200, 1500), .04, .4); return norm(fade(loud(x, 1.7), .002, .1), .8)
@sfx('swing', 2)
def _(i): d = .40 + .05 * i; x = whoosh(d, 420 - 60 * i, 5200 - 700 * i, 2.8, .52); x += sine(1900 + 260 * i, d) * bell(d) ** 6 * .06; return norm(fade(x, .008, .08), .72)
@sfx('cut', 2)
def _(i): d = .85; x = whoosh(.16, 900, 9000, 1.6, .8); x = np.pad(x, (0, N(d) - len(x))) * .7; put(x, noise(.12, 1800, 11000) * env(.12, .001, 42), .07, .9); put(x, tear(.4, 90 + 30 * i), .08, .75); put(x, squelch(.5, 7), .12, .6); put(x, heel(88 + 8 * i, 20, .4), .075, .8); put(x, steel(.5, 1480 + 190 * i) * env(.5, .001, 7), .07, .10); return close(loud(x, 2), .3, .07, 9000)
@sfx('draw')
def _(i): d = 1.25; t = T(d); u = np.clip(t / .42, 0, 1); x = filt(noise(d), 1700, 9500) * bell(d, 0, .36) ** .7 * (.5 + .5 * np.abs(slow(d, 60))) * .45; x += sine(1500 + 1500 * u ** 1.6) * bell(d, .02, .36) * .08; put(x, steel(.95, 1610) * env(.95, .003, 3.2), .30, .55); return close(x, .8, .14, 9000)
@sfx('sheath')
def _(i): d = .7; x = filt(noise(d), 1200, 6500) * bell(d, 0, .5) ** .8 * (.5 + .5 * np.abs(slow(d, 55))) * .5; put(x, slap(200, 3800, [180, 420], [30, 44], 50, 5200, .4, .3, .3), .32, .8); put(x, steel(.3, 1240) * env(.3, .001, 16), .32, .22); return norm(fade(x, .004, .12), .6)
@sfx('clang')
def _(i): d = 1.5; x = steel(d, 1190); x += modal(d, [420, 690, 960], [9, 12, 16], [.5, .4, .3]); x[:N(.05)] += noise(.05, 1500, 11000) * env(.05, .0004, 100) * 1.6; return close(loud(x, 1.6), .9, .16, 9000)
@sfx('scrape')
def _(i): d = .55; g = np.abs(slow(d, 85)); x = filt(noise(d), 1600, 8800) * (.35 + .65 * g) * bell(d, 0, 1) ** .6; x += form(noise(d), [2350, 3710, 5240], .02, (1, .8, .5)) * g * 1.6 * bell(d); return norm(fade(x, .006, .1), .6)
@sfx('ringing')
def _(i): d = 2.4; t = T(d); x = (sine(3120, d) + .6 * sine(3178, d) + .25 * sine(4410, d)) * np.minimum(1, t / .05) * np.exp(-t * 1.7) * .30; put(x, noise(.5, 60, 420) * env(.5, .004, 10), 0, .9); return norm(fade(x, .002, .5), .6)
@sfx('hook_throw')
def _(i): d = 1.0; x = np.pad(whoosh(.5, 160, 2600, 2, .4), (0, N(d) - N(.5))) * .9; x += rattle(d, 46, 1100, 4200, .8) * .5 * np.minimum(1, T(d) / .05); put(x, form(noise(.4), [190, 460, 1200], .24) * env(.4, .03, 9), 0, .9); return close(loud(x, 1.8), .6, .12)
@sfx('hook_hit')
def _(i): d = 1.2; x = np.pad(SF('cut', 1)[:N(.6)], (0, N(d) - N(.6))) if SF('cut', 1).ndim == 1 else np.pad(SF('cut', 1).mean(1)[:N(.6)], (0, N(d) - N(.6))); put(x, rattle(.7, 22, 900, 3600), .04, .7); put(x, heel(58, 12, .8), .02, 1.2); put(x, steel(.8, 640) * env(.8, .001, 6), .02, .4); return close(loud(x, 1.9), .5, .12)
@sfx('hook_stick')
def _(i): d = 1.4; x = steel(d, 720) * .7; x[:N(.09)] += noise(.09, 500, 9000) * env(.09, .0005, 60) * 1.5; put(x, heel(64, 11, .8), 0, 1.1); put(x, grains(.6, 16, lambda: noise(.03, 900, 7000) * env(.03, .0008, 120), 1.6, (.1, .6)), .02, .7); put(x, rattle(.8, 18, 900, 3600), .10, .5); return close(loud(x, 1.8), .8, .16)
@sfx('chain_idle')
def _(i): d = .6; return norm(fade(rattle(d, 13, 1500, 4800), .002, .15), .5)
@sfx('chain_back')
def _(i): d = .75; x = rattle(d, 60, 1100, 4600, .9) * (.4 + .6 * T(d) / d); put(x, steel(.3, 820) * env(.3, .001, 15), .42, .5); put(x, heel(90, 24, .3), .42, .7); return close(loud(x, 1.6), .4, .08)
@sfx('chain_pull')
def _(i): d = 1.0; x = rattle(d, 34, 800, 3400, 1.6) * .8; f = 170 + 90 * np.minimum(1, T(d) / .2); x += shape(sine(f) + .6 * sine(f * 2.76) + .4 * sine(f * 4.1), 2) * env(d, .02, 6) * .45; put(x, form(noise(.6), [150, 380, 1050], .24) * env(.6, .05, 6), 0, 1.1); return close(loud(x, 1.9), .6, .12)
@sfx('chain_snap')
def _(i): d = 1.2; x = steel(d, 980) * .5; x[:N(.05)] += noise(.05, 900, 11000) * env(.05, .0004, 90) * 1.5; put(x, rattle(1., 26, 1200, 4800, 1.4), .05, .7); return close(loud(x, 1.7), .6, .12)
@loop('chain_run', 2.4)
def _(d): x = np.zeros(N(d)); [np.add.at(x, (np.arange(N(.10)) + int(k * SR * .0261)) % len(x), (modal(.10, [R.uniform(1200, 4400), R.uniform(2400, 6400)], [50, 75], [1, .5]) + noise(.10, 1500, 7000) * env(.10, .0004, 170) * .5) * R.uniform(.4, 1)) for k in range(int(d / .0261))]; return norm(x, .6)

# ---------------------------------------------------------------------------------------------- the Sanctuary: doors, boards, fuse boxes, what is heavy, and the park at night
def creak(d, lo, hi, rough=24): f = lo + (hi - lo) * bell(d, 0, 1.2) + 34 * slow(d, 9); return shape(sine(f) + .6 * sine(f * 2.02) + .35 * sine(f * 3.4), 3) * np.abs(slow(d, rough)) ** .7
def snap_(): f = R.uniform(420, 1300); return modal(.14, [f, f * 1.6, f * 2.7], [38, 60, 95], [1, .6, .35]) + noise(.14, 700, 7000) * env(.14, .0005, 95) * 1.3
def latch(g=1.): x = modal(.12, [1180 + 200 * R.random(), 2650, 4100], [55, 80, 110], [1, .6, .3]); put(x, modal(.06, [1700, 3600], [90, 130], [1, .5]), .045, .7); return x * g
def panel(k=1.): return modal(.7, [71, 118, 187, 296, 455], [9, 12, 17, 26, 40], [1, .9, .55, .35, .2]) * k      # a big wooden leaf ringing in its frame
@sfx('door_open', 2)
def _(i): d = 1.5; x = box(d); put(x, latch(), 0, .8); put(x, creak(1.05, 170 + 50 * i, 330 + 60 * i) * bell(1.05), .10, .34); put(x, noise(.9, 120, 900) * bell(.9) ** 2, .10, .10); put(x, panel(), 1.12, .28); return close(x, .5, .14, 5200, .2, .8)
@sfx('door_shut', 2)
def _(i): d = 1.3; x = box(d); put(x, creak(.26, 230, 300) * bell(.26), 0, .20); put(x, panel(), .20, 1); put(x, heel(66 + 6 * i, 17, .5), .20, 1.2); put(x, noise(.12, 200, 4200) * env(.12, .0008, 44), .20, .9); put(x, latch(), .225, .5); put(x, panel(.4), .29, .5); return close(loud(x, 2.2), .6, .16, 5000, .2, .92)
@sfx('door_stuck')
def _(i): d = .7; x = box(d); [(put(x, latch(), a, .6), put(x, panel(.5), a + .02, .5)) for a in (0, .17, .31)]; return close(x, .4, .10, 5000, .15, .7)
@sfx('door_hit', 3)
def _(i): d = 1.4; x = box(d); put(x, panel(), 0, 1.2); put(x, heel(48 + 5 * i, 10, .8), 0, 1.5); put(x, noise(.16, 90, 3200) * env(.16, .0008, 30), 0, 1.1); [put(x, snap_(), .01 + R.uniform(0, .16), R.uniform(.25, .7)) for _ in range(3 + i)]; put(x, latch(), .05, .5); return close(loud(x, 2.8), .8, .18, 5000, .3, .95)
@sfx('door_break')
def _(i):
    d = 2.6; x = box(d); put(x, panel(), 0, 1.3); put(x, heel(44, 7, .9), 0, 1.6); put(x, noise(.3, 80, 5200) * env(.3, .0008, 17), 0, 1.2); [put(x, snap_(), R.uniform(0, 1) ** 2 * .7, R.uniform(.3, 1)) for _ in range(17)]
    for _ in range(9): a = .35 + R.uniform(0, 1.3); f = R.uniform(230, 620); put(x, modal(.22, [f, f * 1.62, f * 2.6], [26, 36, 52], [1, .6, .3]) + noise(.22, 500, 4000) * env(.22, .001, 70) * .4, a, R.uniform(.12, .42) * (1.6 - a) + .05)      # the pieces landing
    return close(loud(x, 2.6), .9, .18, 5600, .4, .97)
@sfx('box_rip')
def _(i):
    d = 2.4; x = box(d); put(x, SF('slap_metal', 2), 0, 1); f = np.linspace(520, 190, N(.7)) + 60 * slow(.7, 30); put(x, shape(sine(f) + .7 * sine(f * 2.7) + .5 * sine(f * 4.1), 3) * bell(.7) * (.5 + .5 * np.abs(slow(.7, 40))), .05, .55); put(x, SF('slap_metal', 0), .62, 1.2)
    b = lambda q: shape(sum(np.sin(TAU * 100 * k * T(q)) / k for k in range(1, 9)), 3) * (slow(q, 45) > -.15) + noise(q, 2500, 12000) * .8; [put(x, b(q) * env(q, .001, 9), a, g) for a, q, g in ((.60, .28, 1), (.94, .16, .6), (1.18, .34, .8), (1.62, .10, .4))]; put(x, sine(np.linspace(120, 26, N(1.2))) * env(1.2, .01, 2.6), .7, .4); return close(loud(x, 2.4), .8, .16, 7000, .4, .96)
@sfx('heavy_land', 2)
def _(i): d = 1.3; x = box(d); put(x, heel(46 + 6 * i, 9, .9), 0, 1.6); put(x, noise(.2, 70, 2600) * env(.2, .001, 26), 0, 1); put(x, modal(1.1, np.array([96, 173, 281, 437, 660]) * (1 + .09 * i), [7, 9, 12, 18, 26], [1, .8, .5, .3, .2]), 0, .55); put(x, heel(60, 16, .4), .19, .6); put(x, noise(.4, 300, 4200) * env(.4, .01, 12), .06, .16); return close(loud(x, 2.4), .7, .15, 4800, .3, .95)
@sfx('ratchet', 3)
def _(i): d = .42; x = box(d); [put(x, modal(.05, [1500 + 170 * i, 3300, 5200], [95, 130, 170], [1, .6, .3]), .02 + k * .036, .5 + .08 * k) for k in range(6)]; put(x, creak(.24, 300 + 30 * i, 420) * bell(.24), 0, .12); put(x, SF('slap_metal', i), .24, .35); return norm(fade(x, .001, .1), .72)
@sfx('heave')
def _(i): d = .9; t = T(d); f = 78 * (1 + .25 * bell(d, 0, .6)); x = throat(f, d, [430, 900, 2200], .8, 3) * bell(d, 0, .85) ** 1.4 * .7; put(x, noise(.3, 150, 1600) * bell(.3), 0, .3); put(x, creak(.4, 140, 220) * bell(.4), .12, .15); return close(x, .5, .12, 4000, .2, .8)
@sfx('park_howl')
def _(i): d = 5.2; t = T(d); f = 250 * (1 + .62 * np.clip(t / .9, 0, 1) ** .7 - .30 * np.clip((t - 2.4) / 2, 0, 1)) * (1 + .012 * np.sin(TAU * 5.1 * t) + .010 * slow(d, 7)); x = shape(sine(f) + .42 * sine(f * 2) + .20 * sine(f * 3) + .05 * noise(d, 500, 2600), 1.4) * np.minimum(1, t / .5) * np.exp(-np.maximum(0, t - 2.7) * 1.5); return distant(x, 3.6, .72, 2200)
@sfx('park_branch')
def _(i): d = 2.4; x = box(d); [put(x, snap_(), a, g) for a, g in ((0, 1), (.03, .6), (.21, .35))]; x += grains(d, 60, lambda: noise(.05, 1400, 8000) * env(.05, .003, 80), 1.6, (.05, .35), .1); put(x, heel(74, 18, .4), .85, .5); return distant(x, 1.3, .42, 4200)
@sfx('park_owl')
def _(i): d = 3.4; x = box(d); [put(x, sine(np.linspace(f * 1.04, f, N(q)) * (1 + .006 * np.sin(TAU * 6 * T(q)))) * bell(q) ** .7, a, g) for a, q, f, g in ((0, .24, 392, .6), (.42, .15, 384, .7), (.62, .15, 384, .7), (1.05, .62, 372, 1))]; x += noise(d, 300, 700) * np.abs(filt(np.abs(x), None, 20)) * .25; return distant(x, 2.8, .62, 1900)
@sfx('park_fence')
def _(i): d = 2.8; x = box(d); [put(x, modal(.5, [R.uniform(1500, 2600), R.uniform(3100, 5200), R.uniform(5600, 8000)], [16, 24, 36], [1, .7, .4]), R.uniform(0, 1) ** 1.5 * 1.7, R.uniform(.1, .55)) for _ in range(48)]; put(x, heel(82, 14, .5), 0, .8); return distant(x, 1.6, .42, 4600)
@sfx('park_leaves')
def _(i): d = 3.; x = grains(d, 230, lambda: noise(.05, 1500, 9500) * env(.05, .004, 75), .8, (.1, .8)) * (.4 + .6 * np.abs(slow(d, 3))) * bell(d) ** .6; [put(x, heel(80, 24), a, .28) for a in (.5, .92, 1.31, 1.66)]; return distant(x, 1., .30, 5200)
@loop('a_night', 26)
def _(d):
    # wind in the tops of the trees, crickets that fall silent now and then, and far too few birds
    gust = .30 + .70 * np.abs(wrapslow(d, .16)) ** 1.3; w = lambda: wrapnoise(d, 220, 1500, -.35) * gust * .55 + wrapnoise(d, 2200, 9000, -.1) * gust ** 2.2 * .20 + wrapnoise(d, 45, 170, -.4) * .22
    def cricket(f, rate): t = T(d); n = round(rate * d); p = (t * n / d) % 1; chirp = (np.sin(np.pi * np.clip(p / .42, 0, 1)) ** .5) * (np.sin(TAU * per(31, d) * t) > -.2); return np.sin(TAU * per(f, d) * t) * filt(chirp * 1., None, 240) * np.clip(wrapslow(d, .22) * 1.6 + .55, 0, 1)
    x = st(w(), w()); [x.__iadd__(pan(cricket(f, r), p) * g) for f, r, p, g in ((4310, 1.31, -.7, .050), (3890, 1.77, .55, .042), (4720, 1.08, .1, .026))]; return norm(wrapverb(x, 1.6, .16, 6000) + wrapverb(scatter(d, 5, lambda: modal(.9, [R.uniform(150, 260), R.uniform(300, 520)], [9, 14], [1, .5]), (.05, .20)), 2.8, .7, 1200), .55)
