"""The Hollow Harvest: a scarecrow that is mostly rope, wood and dry straw, and a field that never quite stops moving.
Runs inside make.py's namespace, after dread.py."""
def swell_(d, a=0., b=1.): return np.sin(np.pi * np.clip((T(d) / d - a) / (b - a), 0, 1))
def straw(d, n, k=1., hi=9500): return grains(d, n, lambda: noise(.040, 1500, hi) * env(.040, .003, 85), k, (.15, 1))
def rope_(d, lo, hi): return creak(d, lo, hi, 34) * swell_(d, 0, 1) ** .6 + grains(d, 26, lambda: modal(.05, [R.uniform(900, 1700), R.uniform(2200, 3600)], [90, 130], [1, .5]), 1, (.05, .3))
def dry_(d, f, forms, g=1.3): return shape(throat(f, d, forms, g, 3) * .55 + form(noise(d), [1400, 2600, 4300], .22, (1, .8, .5)) * .8, 1.8)      # a voice with nothing wet left in it
@sfx('husk_step', 3)
def _(i): d = .7; x = box(d); put(x, heel(74 + 6 * i, 20, .4), 0, .9); put(x, modal(.2, [212 + 18 * i, 391, 655], [26, 36, 52], [1, .6, .35]), .004, .5); put(x, straw(.42, 46, 1.3), .05, .55); put(x, filt(noise(.34), 300, 2100) * swell_(.34) ** 1.4, .16, .20); put(x, creak(.2, 260 + 40 * i, 340) * swell_(.2), .22, .10); return norm(fade(x, .001, .1), .85)
@sfx('husk_rustle', 3)
def _(i): d = 2.1; x = straw(d, 210, .9) * (.25 + .75 * np.abs(slow(d, 5))) * swell_(d) ** .5; put(x, rope_(.8, 150 + 20 * i, 260), .5 + .2 * i, .22); [put(x, snap_(), a, .16) for a in (.2, .9 + .2 * i, 1.5)]; return distant(x, .7, .22, 7000, .75)
@sfx('rope_creak', 3)
def _(i): d = 1.5; x = box(d); put(x, rope_(1.2, 96 + 14 * i, 150 + 20 * i), .05, .8); put(x, modal(.5, [410 + 30 * i, 1130, 1870], [14, 22, 30], [.5, .35, .2]), .02, .22); return norm(fade(x, .01, .3), .7)
@sfx('husk_wake', 2)
def _(i):      # the ropes take the weight, then let it go
    d = 2.6; x = box(d); put(x, rope_(1.3, 118 + 14 * i, 300), 0, .75); [put(x, snap_(), a, g) for a, g in ((.72, .5), (.98, .8), (1.10, 1), (1.17, .7))]; put(x, straw(1.3, 190, 1.1), .9, .8); put(x, heel(52, 9, .8), 1.34, 1.3); put(x, noise(.2, 90, 2200) * env(.2, .001, 24), 1.34, .6); t = .95; b = dry_(t, np.linspace(58, 96, N(t)), [480, 1150, 2500]) * swell_(t) ** .8; put(x, b, 1.5, .5)
    return close(loud(x, 1.8), .9, .18, 7000, .4, .92)
@sfx('husk_scream', 2)
def _(i):
    d = 2.9; t = T(d); f = np.interp(t, [0, .10, .5, 1.9, d], [150, 420 + 50 * i, 560 + 40 * i, 470, 180]) * (1 + .05 * slow(d, 28) + .03 * slow(d, 90)); e = np.interp(t, [0, .05, 1.7, d], [0, 1, .8, 0]); x = shriek_(d, 220, 520 + 50 * i, [980, 1980, 3150, 4400], 1.5) * e; x += dry_(d, f, [1120, 2240, 3600], 1.6) * e * .9; x += (sine(f * 2.02) * .25 + sine(f * 2.97) * .18) * e; x[:N(d)] += straw(d, 260, .8)[:N(d)] * e * .35
    return close(loud(x, 2.6), 1.7, .24, 9000, .5, .97)
@sfx('husk_lost')
def _(i): d = 2.8; t = T(d); x = dry_(d, 62 * (1 - .22 * t / d) * (1 + .05 * slow(d, 13)), [410, 930, 2200]) * np.sin(np.pi * np.clip(t / 1.9, 0, 1)) ** .8 * .6; put(x, straw(.9, 90), 1.7, .4); put(x, rope_(.7, 130, 190), 1.9, .2); return close(x, 1.4, .30, 5000, .5, .8)
@sfx('husk_grab')
def _(i):
    d = 2.4; x = shriek_(d, 300, 690, [900, 1850, 3000, 4300], 1.7) * np.interp(T(d), [0, .008, 1.2, d], [0, 1, .75, 0]); put(x, grab(0, 74, .1), 0, 1.3); put(x, straw(1.2, 260, 1.6), 0, 1); [put(x, snap_(), .02 + R.uniform(0, .3), R.uniform(.3, .9)) for _ in range(7)]; return close(loud(x, 3), .9, .16, 9500, .4, .98)
@sfx('maul_husk')
def _(i):      # splinters and rope, and somebody in the middle of it
    d = 4.2; x = dry_(d, np.interp(T(d), [0, .3, 2.8, d], [130, 210, 150, 60]) * (1 + .09 * slow(d, 24)), [620, 1400, 2900], 1.8) * np.interp(T(d), [0, .04, 2.9, d], [0, .8, .7, 0])
    for a in (.10, .62, 1.05, 1.55, 2.2): put(x, tear(.6, 120), a, .8); put(x, straw(.5, 90, 1.5), a, .7); [put(x, snap_(), a + R.uniform(0, .2), R.uniform(.4, 1)) for _ in range(4)]; put(x, heel(R.uniform(48, 64), 11, .6), a, .9)
    put(x, squelch(1.4, 12), 1.0, .5); return close(loud(x, 2.4), .8, .14, 8000, .5, .97)
@loop('husk_breath', 7.2)
def _(d): t = T(d); b = np.maximum(0, np.sin(TAU * t / 3.6)) ** 1.5 + .55 * np.maximum(0, -np.sin(TAU * t / 3.6)) ** 2.4; x = (wrapnoise(d, 900, 4200, -.2) * .7 + wrapnoise(d, 250, 640, -.2) * .5) * b; x += scatter(d, 90, lambda: noise(.04, 1600, 9000) * env(.04, .003, 90), (.05, .35)).mean(1) * 1.1; c = creak(1.1, 120, 180) * swell_(1.1); i = N(2.4); x[i:i + len(c)] += c * .14; return norm(x, .7)
@sfx('arrive5')
def _(i): d = 6.5; t = T(d); x = shriek_(3.6, 170, 430, [820, 1700, 2800], 1.1) * np.interp(T(3.6), [0, .5, 2.2, 3.6], [0, 1, .8, 0]); o = box(d); put(o, x, .3, 1); [put(o, cw, a, .55) for a, cw in ((2.9, caw(0)), (3.35, caw(1)), (3.8, caw(0)), (4.5, caw(1)))]; put(o, straw(2.4, 150, 1), 3.0, .3); return distant(o, 3.8, .74, 2600, .85)
# ---------------------------------------------------------------------------------------------- the field
def caw(i): d = .34; f = np.interp(T(d), [0, .05, .22, d], [470, 640, 590, 430]) * (1 + .06 * i); return form(shape(saw(f) * (1 + .8 * saw(np.full(N(d), 88.))) + noise(d, 900, 6000) * .5, 2.4), [1150, 1900, 3100], .2, (1, .9, .5)) * swell_(d, 0, 1) ** .5
@sfx('crow', 2)
def _(i): n = (3, 2)[i]; d = .55 * n + 1.6; x = box(d); [put(x, caw(i), k * (.46 + .07 * i), 1 - .12 * k) for k in range(n)]; [put(x, filt(noise(.10), 300, 2400) * swell_(.10), .5 * n + .09 * k, .5 * (1 - k / 9)) for k in range(8)]; return distant(x, 2.0, .50, 4200, .8)
@sfx('corn_rustle', 3)
def _(i): d = 2.6; x = straw(d, 260, .8, 8000) * (.2 + .8 * np.abs(slow(d, 4))) * swell_(d) ** .7; x += filt(noise(d), 700, 5200) * np.abs(slow(d, 3)) * swell_(d) * .25; return distant(x, .8, .30, 5600, .7)
@sfx('corn_run', 2)
def _(i):      # straight through the rows, and not slowing down for them
    d = 2.9; x = box(d); k = 0; a = .05
    while a < 2.3: g = .35 + .65 * np.sin(np.pi * a / 2.5); put(x, straw(.36, 60, 1.6, 8500), a, g); put(x, filt(noise(.16), 500, 4200) * env(.16, .004, 20), a, .5 * g); put(x, heel(66 + 8 * (k % 2), 20, .3), a + .02, .8 * g); (k % 3 == 1) and put(x, snap_(), a + .03, .35 * g); a += .185 + R.uniform(-.02, .03); k += 1
    return distant(x, .9, .30, 5600, .85)
@sfx('mill_creak', 2)
def _(i): d = 4.4; x = box(d); put(x, creak(1.9, 84 + 12 * i, 150, 20) * swell_(1.9), .1, .8); put(x, creak(1.5, 120, 74 + 10 * i, 26) * swell_(1.5), 2.1, .7); [put(x, heel(58, 10, .7), a, .5) for a in (1.95, 3.5)]; put(x, modal(.6, [143, 231, 372], [12, 17, 25], [1, .6, .3]), 1.96, .4); return distant(x, 2.4, .52, 2600, .8)
@sfx('church_bell')
def _(i): d = 8.5; f = 146.8; t = T(d); x = modal(d, np.array([.5, 1, 1.19, 1.5, 2, 2.53, 2.66, 3.01, 4.16, 5.4]) * f, [.40, .50, .8, 1.0, .9, 1.5, 1.8, 2.2, 3.4, 5.0], [.8, 1, .95, .35, .7, .35, .3, .28, .2, .12]) * (1 + .13 * np.sin(TAU * 1.1 * t)) * (1 - .012 * slow(d, 2)); put(x, noise(.03, 700, 8000) * env(.03, .0004, 160), 0, .5); put(x, rope_(.9, 190, 320), .2, .10); return close(loud(x, 1.3), 3.0, .30, 5000, 1.2, .92)
@loop('a_corn', 24)
def _(d):
    # a whole field of dry leaves, moved by a wind that comes in long breaths. Nothing that lives makes a sound here
    gust = .22 + .78 * np.abs(wrapslow(d, .21)) ** 1.4
    def side(): g = np.roll(gust, int(R.uniform(0, .9) * SR)); return wrapnoise(d, 1700, 8200, -.25) * g ** 1.7 * .42 + wrapnoise(d, 240, 1300, -.4) * g * .40 + wrapnoise(d, 40, 150, -.4) * .30
    x = st(side(), side()); leaves = scatter(d, 900, lambda: noise(.035, 1800, 8500) * env(.035, .002, 95), (.03, .22)); x = x + leaves * (.25 + .75 * gust[:, None]); far = scatter(d, 4, lambda: creak(1.8, R.uniform(80, 110), R.uniform(130, 170), 20) * swell_(1.8), (.05, .11)); tone = np.sin(TAU * per(49, d) * T(d)) * .10 * (.5 + .5 * wrapslow(d, .2)); return norm(x + wrapverb(far, 3.0, .7, 1400) + st(tone, np.roll(tone, 900)), .5)
