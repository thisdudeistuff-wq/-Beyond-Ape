"""What comes before, during and after: the power failing, the moment you notice something in the fog, and what it sounds like from ten centimetres away.
Runs inside make.py's namespace, after horror.py."""
def ramp_(d, k=2.2): return (T(d) / d) ** k
def wrongs_(d, notes, wob=7, drift=.006):     # a handful of players who were told to hold a wrong note
    t = T(d); return sum(saw(np.full(N(d), f) * (1 + drift * slow(d, wob) + .003 * np.sin(TAU * R.uniform(4.5, 7) * t + R.uniform(0, 6)))) * R.uniform(.6, 1) for f in notes)
def shriek_(d, f0, f1, forms, grit=1.):        # a scream: a voice pushed until it breaks into several
    t = T(d); f = np.interp(t, [0, .05, d * .55, d], [f0, f1, f1 * .92, f0 * .8]) * (1 + .05 * slow(d, 26) + .02 * slow(d, 90)); x = shape(saw(f) + .7 * saw(f * .501) + .5 * saw(f * 1.497) + grit * noise(d, 700, 7000) * (.6 + .4 * np.sign(np.sin(TAU * osc(f * .25)))), 2.2); return form(x, forms, .16) + x * .10
@sfx('outage')
def _(i):
    # breakers letting go one after another, closer each time, then a whole building running down
    d = 9.5; x = np.zeros((N(d), 2)); t = T(d); at = [.0, .62, 1.18, 1.66, 2.08, 2.42]
    for k, a in enumerate(at): q = (k + 1) / len(at); c = modal(1.3, [64, 118, 203, 371, 790], [5, 7, 10, 16, 26], [1, .9, .7, .4, .25]) * .8; c += noise(1.3, 60, 900 + 3200 * q) * env(1.3, .001, 9); put(c, noise(.10, 1500, 9000) * env(.10, .0006, 70), .01, .5 * q); put(x, pan(verb(c, 2.6, .75 - .45 * q, 1400 + 3600 * q)[:N(3.0)].mean(1), (-.7, .6, -.4, .35, -.15, 0)[k]), a, .30 + .75 * q)
    down = np.interp(t, [0, 2.45, 7.4, d], [1, 1, .10, .06]); hum = shape(sine(100 * down) + .55 * sine(200 * down) + .35 * saw(50 * down), 1.5) * np.interp(t, [0, .2, 2.45, 7.2, d], [0, .34, .40, .05, 0]); x += st(hum, np.roll(hum, 190)); put(x, SF('groan')[:N(4)], 4.4, .30)
    return norm(fade(verb(x.mean(1), 2.4, .20, 3800)[:N(d)] * .5 + x, .002, 1.2), .97)
@sfx('restored')
def _(i):
    d = 4.2; t = T(d); x = np.zeros((N(d), 2)); up = np.interp(t, [0, .5, 2.2, d], [.15, .3, 1, 1]); hum = shape(sine(100 * up) + .6 * sine(200 * up) + .3 * saw(50 * up), 1.4) * np.interp(t, [0, .3, 2.0, 3.2, d], [0, .2, .5, .22, 0]); x += st(hum, np.roll(hum, 210))
    for k, a in enumerate((.35, .9, 1.35, 1.7, 1.95)): put(x, pan(modal(.9, [96, 171, 322, 700], [7, 10, 15, 24], [1, .8, .5, .3]) + noise(.9, 200, 4200) * env(.9, .0008, 22) * .6, (.6, -.5, .3, -.2, 0)[k]), a, .4 + .12 * k)
    [put(x, pan(noise(.05, 2500, 9500) * env(.05, .001, 60), R.uniform(-.8, .8)), R.uniform(1.2, 2.6), R.uniform(.05, .22)) for _ in range(16)]; return norm(fade(x, .004, .8), .9)
@sfx('dread', 3)
def _(i):
    # the moment you understand that the shape in the fog is not furniture
    d = 4.4; t = T(d); base = (196., 185., 207.65)[i]; s = wrongs_(d, [base, base * 1.059, base * 1.498, base * 1.587, base * 2.119, base * 2.997], 8); s = filt(s, 140, 5200) * np.interp(t, [0, .9, 1.35, 1.6, d], [0, .35, 1, .55, 0]) ** 1.3
    hi = sum(sine(np.full(N(d), f) * (1 + .004 * np.sin(TAU * 6.3 * t + f))) for f in (base * 8.1, base * 8.6, base * 9.7)) * np.interp(t, [0, 1.2, 1.4, d], [0, .25, .7, 0]) * .12
    x = s * .30 + hi; put(x, heel(36, 2.6, 2.6) + .6 * heel(54, 5, 2.6), 1.30, 1.9); put(x, noise(1.6, 60, 700) * env(1.6, .004, 4), 1.30, .5); back = shriek_(1.3, 120, 210, [420, 980, 2200], .5)[::-1] * ramp_(1.3); put(x, back, .05, .35); return norm(fade(verb(shape(x, 1.2), 2.6, .28, 4200)[:N(d)], .01, 1.2), .96)
@loop('near', 12)
def _(d):
    # felt more than heard: pressure, a tone the ear makes up, something wet that could be your own
    t = T(d); a = wrapnoise(d, 28, 78, -.3) * 1.1 + np.sin(TAU * per(41, d) * t) * (.5 + .3 * wrapslow(d, .5)) + np.sin(TAU * per(43.2, d) * t) * .45; ring = np.sin(TAU * per(6230, d) * t) * .016 * (.6 + .4 * wrapslow(d, .8)) + np.sin(TAU * per(5870, d) * t) * .011
    b = wrapnoise(d, 300, 900, -.2) * np.clip(wrapslow(d, .35), 0, 1) ** 2 * .22; return norm(st(a + b + ring, np.roll(a, 420) + np.roll(b, 2100) + ring), .72)
@sfx('loom', 2)
def _(i):
    # it draws itself up: joints, one after another, and a breath that does not end
    d = 1.9; x = box(d); [put(x, crack(), a, g) for a, g in ((.03, .5), (.12, .8), (.19, .6), (.33, 1), (.37, .7), (.50, .9), (.66, .5), (.71, 1.1), (.90, .6))]; t = T(d); b = form(noise(d), [380 + 60 * i, 1150, 2600], .22, (1, .6, .3)) * np.interp(t, [0, .2, 1.15, 1.3, d], [0, .25, 1, 0, 0]) * 1.5; x += b; put(x, heel(44, 7, 1.0), .33, .8); return norm(fade(verb(x, .9, .14, 5200)[:N(d)], .002, .2), .9)
@sfx('scream_close', 3)
def _(i):
    # from so near that there is no room in it at all
    d = 2.1; t = T(d); f = (330, 250, 410)[i]; a = shriek_(d, f * .6, f, [(880, 1750, 3100, 4200), (700, 1400, 2700, 3900), (980, 2050, 3400, 4600)][i], 1.5); b = shriek_(d, 58, 92, [310, 760, 1700], .8); x = a * .9 + b * 1.1; x *= np.interp(t, [0, .008, .5, 1.3, d], [0, 1, .95, .6, 0]); put(x, heel(40, 5, 1.6) * 1.5, 0, 1.6); put(x, noise(.4, 80, 7000) * env(.4, .0008, 14), 0, .9); put(x, squelch(1.4, 20), .2, .35)
    y = np.stack([x, np.roll(x, 37) * .96 + .25 * shriek_(d, f * .62, f * 1.03, [900, 1800, 3000], 1.2)], 1); return norm(fade(shape(y, 2.4), .0006, .5), .985)
@sfx('maw_shut')
def _(i): d = 1.6; x = box(d); [put(x, crack() * 1.2, a, 1) for a in (0, .012, .030, .05, .10)]; put(x, heel(46, 7, 1.2), 0, 1.7); put(x, tear(.7, 160), .02, .7); put(x, squelch(1.3, 24), .10, .9); put(x, noise(.25, 90, 5000) * env(.25, .0006, 20), 0, .9); return norm(fade(shape(x, 2.4), .0006, .3), .97)
@sfx('double_turn', 2)
def _(i):
    # a neck going round further than it can, and somebody's voice being put back where it came from
    d = 2.5; t = T(d); x = box(d); [put(x, crack(), a, .5 + .6 * (k % 3 == 0)) for k, a in enumerate((.10, .28, .40, .47, .62, .70, .76, .81, .85, .88, .93, .95))]; v = shriek_(1.2, 180, 260 - 30 * i, [640, 1180, 2500], .25)[::-1] * ramp_(1.2, 1.6); put(x, v, .12, .55); put(x, shriek_(1.1, 150, 300, [520, 1900, 3300], 1.) * np.interp(T(1.1), [0, .03, .7, 1.1], [0, 1, .7, 0]), 1.34, .9); put(x, heel(50, 6, 1.1), 1.34, 1.2); x += squelch(d, 14) * .25; return norm(fade(verb(x, 1.1, .14, 6000)[:N(d)], .002, .4), .95)
@sfx('double_grab')
def _(i): d = 1.8; x = shriek_(d, 210, 430, [860, 1700, 2900, 4100], 1.) * np.interp(T(d), [0, .01, .9, d], [0, 1, .7, 0]); put(x, grab(0, 96, .1), 0, 1); [put(x, crack(), .05 * k, .5) for k in range(5)]; return norm(fade(shape(x, 1.8), .001, .4), .96)
@sfx('double_gone')
def _(i): d = 2.2; x = filt(noise(d), 120, 3000) * ramp_(d, 1.2)[::-1] ** 2.4; put(x, shriek_(.9, 300, 190, [600, 1300, 2600], .6)[::-1] * ramp_(.9), 0, .5); put(x, heel(58, 8, .9), .85, 1); return norm(fade(verb(x, 2.2, .35, 3800)[:N(d)], .01, .8), .8)
@sfx('maul_double')
def _(i): x = maw(176, [720, 1380, 2700, 3900], grit=1.3, k=4); d = len(x) / SR; x = x + .7 * shriek_(d, 120, 240, [560, 1900, 3200], 1.) * np.interp(T(d), [0, .05, d * .7, d], [0, 1, .6, 0]); return close(loud(x, 2), .8, .12, 6000)
