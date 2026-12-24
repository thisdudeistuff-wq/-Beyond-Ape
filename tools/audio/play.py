# The playground: toys, kegs, the climb, the shaft, the waterfall and the jungle. And stone underfoot. Read by tools/unity/audio.py after mine.py.
def boing(d, a, b, k, wob=0): t = T(d); f = b + (a - b) * np.exp(-t * 22); return np.sin(TAU * osc(f * (1 + wob * np.sin(TAU * 31 * t) * np.exp(-t * 9)))) * env(d, .0015, k)
@sfx('toy_ball', 3)
def _(i): d = .55; x = box(d); f = [142, 158, 131][i]; put(x, boing(.5, f * 2.3, f, 11, .05), 0, .9); put(x, modal(.3, np.array([f * 3.1, f * 4.6, f * 7.3]), [26, 34, 48], [1, .6, .35]), .001, .35); put(x, noise(.03, 700, 5200) * env(.03, .0008, 160), 0, .8); return norm(fade(x, .0006, .08), .8)
@sfx('squeak', 3)
def _(i):
    d = .46; t = T(d); f0 = [860, 960, 790][i]; f = f0 * (1 + .55 * np.minimum(1, t / .05)) * np.where(t < .20, 1, 1 - .30 * np.clip((t - .20) / .16, 0, 1)); p = np.sin(TAU * osc(f)); y = shape(p + .6 * np.sin(TAU * osc(f * 2.01)) + .32 * np.sin(TAU * osc(f * 3.02)), 1.5)
    a = np.clip(t / .012, 0, 1) * np.where(t < .20, 1, .62) * np.clip((.40 - t) / .07, 0, 1) * (1 - .75 * np.exp(-((t - .205) / .016) ** 2)); return norm(fade(filt(y * a * .6 + noise(d, 2500, 9000) * a * .10, 500, 9500), .001, .05), .7)
@sfx('quack')
def _(i): d = 1.5; x = box(d); [put(x, SF('squeak', k), a, g) for k, a, g in ((1, 0, .9), (0, .17, 1))]; [put(x, modal(.9, [f, f * 2.01, f * 3.9], [7, 11, 18], [1, .4, .2]), .30 + k * .075, .30) for k, f in enumerate((1046, 1318, 1568, 2093))]; return close(x, .6, .2, 9000, .3, .8)
@sfx('toy_tyre', 2)
def _(i): d = .5; x = box(d); f = [86, 97][i]; put(x, boing(.42, f * 1.7, f, 15), 0, 1); put(x, noise(.09, 180, 1500) * env(.09, .001, 46), 0, .8); put(x, modal(.2, [f * 2.9, f * 4.4], [30, 44], [1, .5]), .002, .3); return norm(fade(loud(x, 1.3), .0008, .08), .8)
@sfx('toy_block', 3)
def _(i): d = .42; x = box(d); f = np.array([238, 421, 690, 1080, 1610]) * [1, 1.09, .92][i]; put(x, modal(.34, f, [26, 32, 42, 58, 76], [1, .8, .55, .35, .2]), 0, .9); put(x, noise(.02, 900, 7000) * env(.02, .0005, 220), 0, .7); put(x, heel(110, 36, .2), 0, .5); return norm(fade(loud(x, 1.4), .0005, .06), .82)
@sfx('toy_keg', 2)
def _(i): d = 1.1; x = box(d); f = np.array([96, 171, 262, 398, 611, 905]) * [1, 1.07][i]; put(x, modal(1.0, f, [6, 8, 11, 15, 21, 29], [1, .8, .6, .45, .3, .2]), 0, .8); put(x, noise(.05, 300, 4500) * env(.05, .0006, 90), 0, .8); y = noise(.6, 160, 900) * bell(.6) * np.abs(np.sin(TAU * 4.1 * T(.6))); put(x, y, .10, .25); return norm(fade(loud(x, 1.4), .0006, .15), .85)
@sfx('toy_melon', 2)
def _(i): d = .35; x = box(d); f = [118, 131][i]; put(x, modal(.3, [f, f * 1.9, f * 3.1], [24, 34, 50], [1, .5, .25]), 0, 1); put(x, noise(.05, 200, 1800) * env(.05, .001, 80), 0, .5); return norm(fade(x, .0008, .06), .8)
@sfx('melon')
def _(i): d = 1.2; x = box(d); put(x, noise(.05, 700, 6000) * env(.05, .0006, 90), 0, 1); put(x, heel(92, 22, .3), 0, .8); put(x, grains(.9, 46, lambda: np.sin(TAU * osc(np.linspace(R.uniform(500, 1300), R.uniform(240, 600), N(.05)))) * env(.05, .003, 60), 1.8, (.08, .45), .01), 0, .8); put(x, noise(.4, 300, 2600) * env(.4, .004, 13), .01, .7); return close(loud(x, 1.6), .4, .12, 6000, .2, .9)
@sfx('fuse_fizz', 3)
def _(i): d = .7; x = noise(d, 2600, 11000) * bell(d) ** .7 * (.7 + .3 * np.abs(slow(d, 40))) * .5; put(x, grains(d, 24, lambda: noise(.006, 3000, 12000) * env(.006, .0004, 500), 1, (.2, .8)), 0, .8); return norm(fade(x, .02, .12), .42)
@sfx('boom')
def _(i):
    d = 3.6; x = box(d); t = T(1.6); put(x, np.sin(TAU * osc(32 + 96 * np.exp(-t * 9))) * env(1.6, .001, 2.6), 0, 1.7); put(x, noise(.5, 40, 9000) * env(.5, .0006, 12), 0, 1.5); put(x, noise(2.4, 30, 700) * env(2.4, .004, 2.3), .02, 1.4); put(x, noise(.012, 1500, 15000) * env(.012, .0002, 500), 0, 2)
    put(x, grains(1.8, 60, lambda: noise(.03, R.uniform(500, 1600), 7000) * env(.03, .0008, R.uniform(90, 230)), 1.5, (.05, .4), .2), .1, .7); [put(x, SF('step_metal', k), a, g) for k, a, g in ((0, .62, .35), (2, .95, .28), (1, 1.32, .2))]; return close(loud(x, 3.2), 1.6, .28, 4200, .6, .98)
@sfx('ring')
def _(i): d = 1.1; x = box(d); put(x, modal(1.0, [659, 1318, 1980, 2640], [6, 9, 13, 18], [1, .45, .25, .15]), 0, .7); put(x, modal(.8, [988, 1976], [7, 11], [1, .3]), .06, .5); put(x, noise(.14, 2200, 9000) * bell(.14), 0, .10); return close(x, .5, .16, 9000, .25, .75)
@sfx('lap')
def _(i): d = 2.6; x = box(d); [put(x, modal(1.6, [f, f * 2, f * 3.01], [4.5, 7, 11], [1, .4, .2]), a, .5) for a, f in ((0, 659), (.10, 784), (.20, 988), (.32, 1318), (.32, 1568))]; put(x, noise(.9, 3000, 12000) * bell(.9) ** 2, .28, .10); return close(x, 1.0, .25, 9000, .5, .9)
@sfx('score')
def _(i): d = .9; x = box(d); put(x, noise(.24, 900, 5200) * bell(.24) ** 1.4, 0, .9); put(x, grains(.24, 16, lambda: noise(.014, 1800, 8000) * env(.014, .001, 260), 1, (.1, .5)), .02, .6); put(x, modal(.6, [784, 1568], [8, 13], [1, .35]), .16, .35); put(x, modal(.6, [1175, 2350], [8, 13], [1, .35]), .24, .35); return norm(fade(x, .004, .12), .8)
@sfx('great_bell')
def _(i): d = 7.5; f = 174.6; t = T(d); x = modal(d, np.array([.5, 1, 1.19, 1.5, 2, 2.51, 2.67, 3.01, 4.1, 5.4]) * f, [.45, .55, .9, 1.1, .95, 1.7, 1.9, 2.4, 3.6, 5.2], [.7, 1, .7, .4, .75, .35, .3, .3, .2, .12]) * (1 + .10 * np.sin(TAU * 1.7 * t)); put(x, noise(.03, 800, 9000) * env(.03, .0004, 170), 0, .6); return close(loud(x, 1.3), 2.6, .25, 6000, 1.0, .92)
@loop('gale', 14)
def _(d): t = T(d); r = lambda f: np.sin(TAU * per(f, d) * t); w = lambda lo, hi, s: wrapnoise(d, lo, hi, -.2) * (.65 + .35 * wrapslow(d, s)); hum = (r(58) + .6 * r(116) + .35 * r(174.5) + .2 * r(291)) * (.75 + .25 * r(6.0)) * .16; return norm(st(w(140, 900, .8) * .8 + w(900, 5200, 1.2) * .22, w(140, 900, .8) * .8 + w(900, 5200, 1.2) * .22) + st(hum + wrapnoise(d, 35, 140, -.4) * .7, hum + wrapnoise(d, 35, 140, -.4) * .7), .72)
@loop('falls', 12)
def _(d):
    w = lambda: wrapnoise(d, 260, 7800, -.42) * (.86 + .14 * wrapslow(d, 2.2)) + wrapnoise(d, 60, 320, -.3) * .55; pl = scatter(d, 150, lambda: np.sin(TAU * osc(np.linspace(R.uniform(300, 900), R.uniform(700, 1900), N(.06)))) * env(.06, .008, 44), (.03, .20)); return norm(st(w(), w()) + pl * .7, .70)
@loop('a_under', 14)
def _(d):
    # with the head under water: the blood in your ears, the weight of the pool, and strings of bubbles going up past you
    t = T(d); r = lambda f: np.sin(TAU * per(f, d) * t); hum = r(41) * .5 + r(62) * .3 * (1 + r(.3)) + r(93) * .12
    def rise():
        n = int(R.integers(4, 12)); x = box(1.3); f = R.uniform(260, 620); a = 0
        for j in range(n): l = R.uniform(.03, .07); q = np.linspace(f * R.uniform(.85, 1.15), f * 1.7, N(l)); put(x, np.sin(TAU * osc(q)) * bell(l), a, R.uniform(.4, 1)); a += R.uniform(.03, .12)
        return x
    w = st(wrapnoise(d, 40, 420, -.7) * (.6 + .4 * wrapslow(d, .5)), wrapnoise(d, 40, 420, -.7) * (.6 + .4 * wrapslow(d, .4))); return norm(w * .8 + st(hum, hum) * .35 + wrapverb(scatter(d, 8, rise, (.05, .20)), 1.2, .3, 1400), .7)
@loop('a_jungle', 30)
def _(d):
    # a hall of glass with a forest in it: insects that never stop, leaves, water somewhere, and birds that were never seen
    t = T(d); r = lambda f: np.sin(TAU * per(f, d) * t); ch = lambda f, p, k: r(f) * np.clip(r(p), 0, 1) ** 3 * np.clip(.35 + wrapslow(d, k), 0, 1); bug = st(ch(4310, 13.0, .11) + .7 * ch(5120, 17.3, .09), ch(4570, 14.6, .10) + .7 * ch(3980, 11.2, .13)) * .045
    def bird():
        k = int(R.integers(3)); f = R.uniform(900, 2300); n = int(R.integers(2, 6)); x = box(1.5)
        for j in range(n): l = R.uniform(.07, .18); q = np.linspace(f * R.uniform(.9, 1.1), f * [1.5, .7, 1.05][k], N(l)); put(x, np.sin(TAU * osc(q)) * bell(l) ** .8, j * R.uniform(.13, .22), R.uniform(.5, 1))
        return x
    leaf = st(wrapnoise(d, 1200, 7000, -.2) * np.clip(wrapslow(d, .35), 0, 1) ** 2, wrapnoise(d, 1200, 7000, -.2) * np.clip(wrapslow(d, .3), 0, 1) ** 2) * .10; air = st(wrapnoise(d, 50, 300, -.5), wrapnoise(d, 50, 300, -.5)) * .35; dr = scatter(d, 14, drip, (.03, .16)); return norm(wrapverb(scatter(d, 9, bird, (.05, .22)) * .8 + dr, 2.8, .45, 5200) + bug + leaf + air, .60)
def step_rock(i, h):
    d = .5; x = heel(92 + 6 * i, 30, d) * .9 + noise(d, 320, 3800 + 2200 * h) * env(d, .0008, 58) * (.55 + .3 * h) + roll(d, 900, 5200, .080, 24) * .22; return x + grains(d, 18 + 14 * h, lambda: noise(.018, 900, 6200) * env(.018, .0008, 190), 1.4, (.08, .40), .015)
sfx('step_rock', 4)(lambda i: norm(fade(filt(loud(step_rock(i, 0), 2.6), 45, 7500), .0008, .08), .82)); sfx('run_rock', 4)(lambda i: norm(fade(filt(loud(step_rock(i, 1), 3.6), 45, 11000), .0006, .08), .95)); sfx('slap_rock', 3)(lambda i: norm(fade(loud(step_rock(i, 1) + np.pad(SF('slap_concrete', i), (0, N(.5)))[:N(.5)] * .6, 2), .0006, .08), .9))
