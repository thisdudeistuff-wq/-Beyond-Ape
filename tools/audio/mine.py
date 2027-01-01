# The mine, the machine at its mouth, the chess tables and the shops. Read by tools/unity/audio.py after horror.py, with everything from make.py at hand.
ring = lambda f, d=.9, k=9, g=(1, .7, .45, .3, .18): modal(d, np.array([1, 1.52, 2.31, 3.37, 4.62]) * f, [k, k * 1.35, k * 1.9, k * 2.7, k * 3.8], g)
stone = lambda d=.3, hi=4200: noise(d, 180, hi) * env(d, .0006, 26) + heel(96, 26, d) * .8
rubble = lambda d, n, a=.0: grains(d, n, lambda: noise(.03, R.uniform(700, 1800), 7000) * env(.03, .0008, R.uniform(110, 260)), 1.7, (.08, .7), a)
@sfx('pick_hit', 3)
def _(i): d = .9; x = box(d); put(x, stone(.28), 0, 1.1); put(x, ring([1180, 1290, 1065][i], .8, 13), .001, .34); put(x, noise(.012, 3000, 14000) * env(.012, .0003, 500), 0, .9); put(x, rubble(.5, 16), .05, .30); return close(loud(x, 1.9), .5, .16, 6500, .3, .92)
@sfx('pick_gem', 3)
def _(i): d = 1.3; x = box(d); f = [1760, 1976, 2217][i]; put(x, stone(.22, 6000), 0, .8); put(x, modal(1.2, [f, f * 1.5, f * 2.51, f * 3.98], [6, 8, 12, 18], [1, .55, .4, .25]), .002, .42); [put(x, modal(.3, [R.uniform(3000, 6200)], [22], [1]), R.uniform(.03, .35), R.uniform(.05, .16)) for _ in range(7)]; return close(loud(x, 1.6), .9, .24, 8500, .3, .9)
@sfx('pick_rock')
def _(i): d = .5; x = box(d); put(x, stone(.2, 3200), 0, .8); put(x, ring(1420, .35, 26), .001, .22); return norm(fade(x, .001, .08), .7)
@sfx('pick_bounce')
def _(i): d = 1.1; x = box(d); put(x, ring(1610, 1.05, 6, (1, .9, .7, .5, .3)), 0, .9); put(x, noise(.02, 2500, 14000) * env(.02, .0003, 300), 0, 1); put(x, ring(1590, .5, 10), .085, .3); put(x, heel(120, 30, .15), 0, .5); return close(loud(x, 1.5), .5, .15, 9000, .3, .88)
@sfx('pick_out')
def _(i): d = .42; x = box(d); put(x, noise(.22, 500, 4200) * bell(.22) ** 1.5, 0, .45); put(x, modal(.2, [240, 410, 820], [30, 42, 60], [1, .6, .3]), .17, .8); put(x, ring(1500, .2, 30), .175, .15); return norm(fade(x, .004, .06), .6)
@sfx('pick_away')
def _(i): d = .4; x = box(d); put(x, modal(.16, [190, 330, 700], [34, 48, 70], [1, .6, .3]), .02, .8); put(x, noise(.25, 400, 2600) * bell(.25) ** 1.5, .08, .35); return norm(fade(x, .004, .06), .5)
@sfx('ore_lump')
def _(i): d = 1.1; x = box(d); put(x, stone(.3), 0, 1); put(x, rubble(.9, 40), .02, .55); [put(x, heel(R.uniform(90, 170), 34, .12), a, .5) for a in (.16, .29, .38)]; return close(loud(x, 1.7), .5, .15, 5600, .3, .9)
@sfx('ore_break')
def _(i): d = 2.2; x = box(d); put(x, heel(52, 9, .9), 0, 1.4); put(x, noise(.35, 90, 4200) * env(.35, .001, 14), 0, 1.1); put(x, rubble(1.8, 130), .04, .75); [put(x, stone(.2, 3000), a, .4) for a in (.18, .33, .55, .82)]; return close(loud(x, 2.2), .9, .2, 5200, .35, .95)
@sfx('ore_back')
def _(i): d = 1.4; x = creak(d, 60, 110) * bell(d) * .5 + rubble(d, 60) * .5; put(x, heel(70, 14, .5), .8, .6); return close(x, .7, .2, 2600, .3, .6)
@sfx('lump')
def _(i): d = .5; x = box(d); put(x, modal(.12, [210, 380], [45, 60], [1, .5]), 0, .7); put(x, noise(.12, 400, 2400) * bell(.12), .01, .25); put(x, modal(.4, [988, 1976], [13, 20], [1, .3]), .06, .42); return norm(fade(x, .002, .06), .72)
@sfx('pack_full')
def _(i): d = .7; x = box(d); [put(x, modal(.3, [f, f * 2], [14, 22], [1, .3]), a, .8) for a, f in ((0, 440), (.16, 349), (.32, 294))]; return norm(fade(x, .003, .08), .7)
@sfx('gate_up')
def _(i):
    d = 3.; x = box(d); put(x, SF('slap_metal', 1), 0, .9); [put(x, modal(.10, [900 + 60 * (k % 3), 2300, 3900], [70, 95, 130], [1, .6, .3]), .25 + k * .085, .35 + .1 * (k % 2)) for k in range(22)]; put(x, creak(1.9, 120, 200) * bell(1.9) ** .5, .25, .3); put(x, noise(1.9, 60, 420) * bell(1.9) ** .4, .25, .35); put(x, SF('slap_metal', 0), 2.2, 1); put(x, heel(48, 9, .7), 2.2, 1); return close(loud(x, 1.8), .9, .2, 5200, .35, .95)
@sfx('gate_locked')
def _(i): d = .6; x = box(d); [put(x, SF('slap_metal', k), a, g) for k, a, g in ((0, 0, .8), (1, .11, .6), (0, .2, .4))]; put(x, modal(.1, [1800, 3400], [80, 110], [1, .5]), .3, .5); return norm(fade(x, .002, .1), .75)
@sfx('crush_start')
def _(i): d = 3.; t = T(d); f = 22 + 38 * (1 - np.exp(-t * 1.6)); x = shape(saw(f) + .6 * sine(f * 2), 1.8) * np.minimum(1, t * 3) * np.exp(-np.maximum(0, t - 1.9) * 2.2) * .5; put(x, SF('slap_metal', 0), 0, .8); put(x, rubble(1.4, 70), .25, .8); [put(x, heel(R.uniform(60, 130), 22, .3), .3 + R.uniform(0, 1), .6) for _ in range(9)]; return close(loud(filt(x, 24, 7000), 1.8), .8, .18, 5000, .35, .95)
@sfx('crush_done')
def _(i): d = 1.8; x = box(d); f = np.linspace(300, 70, N(.8)); put(x, noise(1.2, 900, 9000) * env(1.2, .01, 3.4), 0, .5); put(x, shape(saw(f), 1.5) * env(.8, .01, 4), 0, .25); put(x, SF('slap_metal', 1), .42, .7); [put(x, modal(1.1, [f * 1., f * 2.01, f * 3.02], [5, 8, 13], [1, .4, .2]), a, .6) for a, f in ((.6, 1568), (.6, 1976))]; return close(x, .8, .18, 7500, .3, .9)
@sfx('amber_pour')
def _(i): d = 1.6; x = grains(d, 60, lambda: modal(.18, [R.uniform(1500, 3400), R.uniform(3600, 6400)], [26, 40], [1, .4]), 1.25, (.10, .55), .02); put(x, chord([784, 988, 1318], .06, .9, 4).mean(1) if chord([784], .06, .9, 4).ndim > 1 else chord([784, 988, 1318], .06, .9, 4), .2, .35); return close(x, .6, .14, 8000, .25, .85)
@sfx('coins')
def _(i): d = 1.3; x = grains(d, 34, lambda: modal(.35, [R.uniform(2600, 4200), R.uniform(4700, 7600), R.uniform(8000, 11000)], [13, 18, 26], [1, .7, .35]), 1.4, (.12, .7), .0); return close(x, .5, .12, 11000, .25, .85)
@sfx('chess_put')
def _(i): d = .3; x = box(d); put(x, modal(.2, [310, 640, 1170, 2050], [38, 50, 66, 95], [1, .7, .4, .2]), 0, 1); put(x, noise(.01, 1800, 9000) * env(.01, .0003, 500), 0, .5); return norm(fade(x, .0005, .05), .75)
@sfx('chess_lift')
def _(i): d = .16; return norm(fade(noise(d, 900, 4800) * bell(d) ** 1.4 + modal(d, [420], [60], [.5]), .002, .04), .45)
@sfx('chess_take')
def _(i): d = .5; x = box(d); put(x, SF('chess_put'), 0, .9); put(x, modal(.25, [240, 510, 980], [26, 38, 56], [1, .7, .4]), .09, .8); put(x, modal(.15, [350, 760], [40, 60], [1, .5]), .19, .4); return norm(fade(x, .0005, .06), .8)
@sfx('chess_check')
def _(i): d = .9; x = box(d); [put(x, modal(.7, [f, f * 2, f * 3], [6, 10, 16], [1, .35, .15]), a, .7) for a, f in ((0, 587), (.13, 554))]; return norm(fade(x, .003, .1), .65)
@sfx('chess_end')
def _(i): d = 2.; x = box(d); [put(x, modal(1.5, [f, f * 2, f * 3], [3, 5, 9], [1, .35, .15]), a, .6) for a, f in ((0, 392), (.14, 494), (.28, 587), (.28, 784))]; return close(x, 1.2, .2, 7000, .25, .75)
@sfx('mod_on')
def _(i): d = .42; f = np.linspace(330, 990, N(d)); return norm(fade((sine(f) + .4 * sine(f * 1.5) + .25 * noise(d, 2000, 9000) * bell(d)) * bell(d) ** .7, .004, .08), .55)
@sfx('mod_off')
def _(i): d = .36; f = np.linspace(760, 240, N(d)); return norm(fade((sine(f) + .4 * sine(f * 1.5)) * bell(d) ** .7, .004, .08), .5)
@sfx('step_made')
def _(i): d = .6; x = box(d); f = np.linspace(260, 520, N(.25)); put(x, sine(f) * bell(.25), 0, .5); put(x, modal(.5, [523, 784, 1568], [9, 13, 20], [1, .6, .3]), .05, .6); return norm(fade(x, .003, .08), .6)
@sfx('grapple')
def _(i): d = .8; x = box(d); put(x, noise(.3, 900, 9000) * env(.3, .004, 14), 0, .7); f = np.linspace(1400, 500, N(.3)); put(x, sine(f) * env(.3, .003, 10), 0, .3); put(x, ring(1300, .5, 11), .19, .7); put(x, heel(110, 26, .2), .19, .8); return close(x, .4, .12, 8000, .25, .85)
@sfx('level_up')
def _(i): d = 2.6; x = box(d); [put(x, modal(1.8, [f, f * 2, f * 3.01, f * 4.1], [2.6, 4, 7, 11], [1, .45, .2, .1]), a, .55) for a, f in ((0, 392), (.11, 523), (.22, 659), (.33, 784), (.46, 1046))]; put(x, noise(1.2, 3000, 12000) * bell(1.2) ** 2, .2, .10); return close(x, 1.6, .24, 9000, .3, .85)
@loop('crush_loop', 6)
def _(d):
    # two rolls that grind, a belt with a bad seam, and stone that does not want to
    t = T(d); r = lambda f: np.sin(TAU * per(f, d) * t); x = shape(r(47) + .7 * r(94) + .5 * r(141.2) + .3 * r(235), 2) * .28 + wrapnoise(d, 70, 520, -.2) * (.6 + .4 * r(5.33)) * .8; p = (t * round(1.5 * d) / d) % 1; x += np.exp(-p * 30) * wrapnoise(d, 300, 2600) * 1.1
    x += scatter(d, 46, lambda: noise(.07, 500, 5200) * env(.07, .001, 60), (.15, .8)).mean(1) if scatter(d, 1, lambda: noise(.02, 500, 900), (.1, .2)).ndim > 1 else scatter(d, 46, lambda: noise(.07, 500, 5200) * env(.07, .001, 60), (.15, .8)); return norm(x, .8)
@loop('a_mine', 28)
def _(d):
    # air that comes from far below, water that finds its way, timber that takes the weight, and somebody still working down there
    deep = lambda: wrapnoise(d, 28, 130, -.45) * (.7 + .3 * wrapslow(d, .12)) + wrapnoise(d, 180, 700, -.4) * .16 * np.abs(wrapslow(d, .2)); drip_ = lambda: modal(.18, [R.uniform(900, 2300), R.uniform(2400, 4200)], [30, 44], [1, .4]); beam = lambda: creak(1.2, R.uniform(60, 90), R.uniform(100, 150)) * bell(1.2); far = lambda: filt(ring(R.uniform(900, 1100), .5, 12) + stone(.5, 1500), 200, 1700)
    return norm(st(deep(), deep()) + wrapverb(scatter(d, 26, drip_, (.04, .20)), 2.6, .75, 6000) + wrapverb(scatter(d, 3, beam, (.10, .20)), 2.2, .6, 1500) + wrapverb(scatter(d, 5, far, (.05, .12)), 3.4, .95, 1500), .6)

# ---- a clean hit on the weak spot, and the whole mine waking up
@sfx('pick_clean')
def _(i): d = 1.4; x = box(d); put(x, stone(.18, 7000), 0, .7); put(x, modal(1.3, [1318, 1976, 2637, 3951, 5274], [5, 6.5, 9, 13, 18], [1, .7, .5, .3, .2]), .001, .55); put(x, modal(.9, [2637, 3520], [9, 12], [.6, .5]), .055, .35); put(x, noise(.03, 5000, 15000) * env(.03, .0003, 260), 0, .6); return close(loud(x, 1.5), .9, .22, 10000, .3, .85)
@sfx('ore_rush')
def _(i):
    d = 4.6; x = box(d); t = T(d); x += filt(brown(d), 28, 150) * np.minimum(1, t / .5) * np.exp(-np.maximum(0, t - 2.2) * 1.5) * 1.5; put(x, rubble(3.2, 130, .2), .2, .5)
    for k, f in enumerate((392, 494, 587, 784, 988, 1175, 1568)): put(x, modal(2.2, [f, f * 2, f * 3.01], [2.4, 3.6, 6], [1, .45, .2]), .9 + .13 * k, .34)
    put(x, heel(52, 5, 1.4), .0, 1.2); put(x, modal(2.4, [196, 294, 392], [1.6, 2, 2.6], [1, .7, .5]), 1.85, .7); return close(loud(x, 1.5), 1.6, .28, 8000, .25, .92)

# ---- seven ways to win at chess: each runs along with what Checkmate.cs shows
crackle = lambda d, n, lo=2500, hi=14000, a=.0: grains(d, n, lambda: noise(.008, lo, hi) * env(.008, .0002, R.uniform(300, 900)), 1.0, (.1, .9), a)
def thunder(x, at, g, tail=1.8): put(x, noise(.05, 1500, 15000) * env(.05, .0002, 60), at, 1.3 * g); put(x, noise(.5, 250, 7000) * env(.5, .001, 11), at, .9 * g); put(x, crackle(.5, 60), at + .01, .5 * g); put(x, filt(brown(tail), 30, 260) * env(tail, .01, 2.4), at + .02, 1.6 * g)
def boom(x, at, g, f=44): put(x, sine(f + 90 * np.exp(-T(1.6) * 22)) * env(1.6, .002, 3.2), at, 1.5 * g); put(x, noise(.9, 60, 2600) * env(.9, .001, 6), at, 1.1 * g); put(x, noise(.06, 900, 12000) * env(.06, .0003, 60), at, .9 * g)
@sfx('mate_fall')
def _(i):
    d = 4.2; x = box(d); [put(x, modal(.08, [620 + 40 * (k % 3), 1340], [60, 90], [1, .5]), .1 + .8 * (k / 15) ** .8, .10 + .16 * k / 15) for k in range(16)]; put(x, filt(brown(1.7), 30, 120) * np.linspace(0, 1, int(1.7 * SR + 1e-6)) ** 2, 0, .7); put(x, modal(.5, [180, 420, 910, 1700], [16, 22, 34, 50], [1, .8, .5, .3]), 1.65, 1.3); put(x, heel(58, 6, 1.1), 1.65, 1.2)
    [put(x, modal(.2, [430, 930, 1720], [34, 44, 60], [1, .6, .3]), a, g) for a, g in ((1.93, .5), (2.09, .28), (2.19, .15))]; put(x, modal(2.4, [98, 196, 233, 294, 392], [1.2, 1.5, 1.8, 2.1, 2.8], [1, .8, .5, .4, .3]), 1.67, .55); return close(loud(x, 1.5), 1.8, .28, 6500, .3, .92)
@sfx('mate_storm')
def _(i): d = 5.4; x = box(d); t = T(d); x += filt(brown(d), 30, 190) * np.minimum(1, t / 1.0) * np.exp(-np.maximum(0, t - 3) * 1.4) * 1.1; x += shape(saw(100, d) * .5 + saw(200.7, d) * .3, 2) * np.clip(t / 1.1, 0, 1) ** 2 * (t < 2.35) * (.10 + .08 * slow(d, 22)); thunder(x, 1.15, .55, 1.0); thunder(x, 1.60, .65, 1.1); thunder(x, 2.35, 1.3, 2.4); boom(x, 2.36, .8, 38); put(x, crackle(1.3, 46), 2.7, .22); return close(loud(x, 1.7), 1.7, .26, 9000, .25, .95)
@sfx('mate_frost')
def _(i):
    d = 5.6; x = box(d); t = T(d); [put(x, modal(1.5, [R.uniform(1700, 5200)], [3.5], [1]), a, .05 + .05 * R.random()) for a in np.sort(R.uniform(.15, 2.6, 46))]; x += filt(noise(d), 3000, 11000) * np.clip((t - .1) / 1.6, 0, 1) * (t < 3.1) * .10; x += np.sin(TAU * (523 * t + 6 * np.sin(t * 3))) * np.clip((t - .6) / 2, 0, 1) * (t < 3.1) * .07; put(x, crackle(.75, 60, 1200, 9000, .8), 2.4, .55)
    for k in range(3): put(x, SF('shatter') if 'shatter' in SFX else noise(.5, 2500, 15000) * env(.5, .0005, 9), 3.1 + .02 * k, .8 - .2 * k)
    boom(x, 3.1, .5, 60); [put(x, modal(.7, [R.uniform(2600, 7400)], [R.uniform(7, 14)], [1]), 3.15 + R.random() ** 1.6 * 1.7, .05 + .09 * R.random()) for _ in range(44)]; return close(loud(x, 1.4), 1.8, .3, 12000, .5, .9)
@sfx('mate_crown')
def _(i):
    d = 6.6; x = box(d); t = T(d); horn = lambda f, l: filt(shape(saw(f, l) * .6 + saw(f * 1.004, l) * .5, 1.6), 120, 2600) * np.minimum(1, T(l) / .04) * np.exp(-np.maximum(0, T(l) - l * .6) * 7)
    [put(x, modal(1.2, [f, f * 2.01], [4, 7], [1, .4]), a, .16) for a, f in zip(np.arange(12) * .075, (523, 659, 784, 1046, 1318, 1568, 2093, 2637, 3136, 2637, 3136, 4186))]; put(x, modal(.9, [2100, 3150, 5040], [7, 10, 14], [1, .6, .4]), 2.0, .5); put(x, heel(66, 9, .7), 2.0, .8)
    for a, l, c in ((2.05, .22, (262, 330, 392)), (2.31, .22, (262, 330, 392)), (2.57, .34, (294, 370, 440)), (2.95, 1.9, (330, 392, 523, 659))): [put(x, horn(f, l + .12), a, .26) for f in c]
    put(x, modal(3, [1046, 1318, 1568, 2093], [1.6, 2, 2.4, 3], [1, .7, .6, .4]), 2.97, .22); put(x, filt(noise(2.4), 4000, 14000) * env(2.4, .02, 2.2), 2.95, .16); return close(loud(x, 1.3), 1.6, .26, 9000, .25, .88)
@sfx('mate_claw')
def _(i):
    d = 6.; x = box(d); t = T(d); f = 41 + 9 * slow(d, 2.2) + 16 * np.clip((t - 2.0) / .5, 0, 1) * (t < 3.9); g = filt(shape(saw(f) + .7 * saw(f * 1.49) + .5 * noise(d, 100, 900), 3), 40, 900) * np.clip(t / .8, 0, 1) * np.exp(-np.maximum(0, t - 3.6) * 2.6); x += g * (.55 + .35 * slow(d, 19)); put(x, rubble(.9, 60), .05, .8); put(x, rubble(.7, 60), .95, .9); boom(x, .95, .55, 40)
    [put(x, modal(.14, [900 + 130 * k, 2100 + 90 * k], [40, 60], [1, .6]), 1.15 + .075 * k, .32) for k in range(8)]; put(x, modal(.3, [310, 760, 1500], [20, 30, 46], [1, .7, .4]), 2.3, 1.1); l = .95; s = T(l); scr = filt(shape(saw(360 + 720 * (s / l) ** 2 + 60 * slow(l, 26)) + .6 * noise(l, 800, 6000), 2.4), 500, 5200) * np.clip(s / .1, 0, 1) * (1 - (s / l) ** 6); put(x, scr, 2.9, .55); boom(x, 4.42, 1.1, 36); put(x, rubble(1.1, 50), 4.45, .6); return close(loud(x, 1.8), 1.9, .28, 6500, .25, .95)
@sfx('mate_star')
def _(i): d = 5.8; x = box(d); t = T(d); k = np.clip(t / 1.55, 0, 1); on = (t < 1.56); x += filt(noise(d), 300, 6500) * k ** 3 * on * .9; x += np.sin(TAU * osc(2600 - 1900 * k ** 1.5)) * k ** 2 * on * .30; x += filt(brown(d), 30, 160) * k ** 2 * on * 1.4; boom(x, 1.55, 1.5, 34); boom(x, 1.63, .7, 52); put(x, rubble(1.7, 110), 1.62, .95); fire = filt(noise(3.8), 200, 2600) * np.exp(-T(3.8) * 1.1) * (.5 + .5 * slow(3.8, 12)); put(x, fire, 1.9, .30); put(x, crackle(3.4, 90, 1500, 10000), 2.0, .40); return close(loud(x, 1.9), 1.8, .24, 8000, .22, .96)
@sfx('mate_void')
def _(i):
    d = 6.1; x = box(d); t = T(d); k = np.clip(t / 4.5, 0, 1); on = np.clip((4.72 - t) / .04, 0, 1); f = 36 + 30 * k ** 2; x += shape(sine(f) + .6 * sine(f * 2.01) + .35 * saw(f * 3.02), 1.8) * np.clip(t / .8, 0, 1) * on * .8; x += filt(noise(d), 200, 2400) * (.10 + .32 * k ** 2) * (.5 + .5 * np.sin(TAU * osc(2 + 11 * k ** 2))) * on; u = np.clip((t - 3.4) / 1.3, 0, 1); x += np.sin(TAU * osc(180 + 1900 * u ** 3)) * u ** 2 * on * .30
    boom(x, 4.78, 1.5, 32); put(x, filt(noise(1.2), 1500, 12000) * env(1.2, .001, 5), 4.78, .5); return close(loud(x, 1.7), 2.1, .3, 7500, .2, .96)
@sfx('mate_pop')
def _(i): d = 1.; x = box(d); put(x, heel(120, 16, .3), 0, .9); put(x, noise(.06, 900, 11000) * env(.06, .0003, 70), 0, .8); put(x, crackle(.75, 46, 3000, 14000), .07, .5); return close(loud(x, 1.5), .9, .24, 9000, .3, .8)
@sfx('mate_gulp')
def _(i): d = .5; f = 640 * np.exp(-T(d) * 7) + 60; x = np.sin(TAU * osc(f)) * env(d, .004, 9) + filt(noise(d), 300, 2400) * np.sin(np.pi * np.minimum(1, T(d) / d)) ** 6 * .25; return close(x, .6, .2, 5000, .25, .75)
@sfx('ban_glitch')
def _(i):
    d = 1.5; x = box(d); t = 0.
    while t < d - .2: l = float(R.uniform(.02, .11)); f = float(R.choice([110, 220, 438, 880, 1750, 3300])); g = shape(np.sign(np.sin(TAU * f * T(l))) * .5 + noise(l, 400, 9000) * R.uniform(.1, .9), 1.4) * (1 - .5 * t / d); put(x, g, t, .5 * (R.random() > .18)); t += l
    boom(x, 0, 1.0, 40); put(x, filt(saw(58, d) * .6, 40, 1400) * env(d, .002, 2.6), 0, .8); return close(loud(x, 1.6), .5, .12, 9000, .2, .9)
@sfx('ban_pop', 2)
def _(i): d = .42; x = box(d); f = (392, 370)[i]; put(x, shape(np.sign(np.sin(TAU * f * T(.13))) * .4 + np.sign(np.sin(TAU * f * 1.414 * T(.13))) * .35, 1.2) * env(.13, .001, 5), 0, .5); put(x, heel(70, 20, .2), 0, .9); put(x, noise(.05, 2000, 12000) * env(.05, .0004, 60), 0, .4); return close(loud(x, 1.3), .35, .15, 8000, .2, .8)
@sfx('ban_scream')
def _(i):
    d = 1.9; x = box(d); l = .95; s = T(l); v = shape(saw(210 + 520 * (s / l) ** 1.5 + 50 * slow(l, 30)) * .7 + saw(318 + 800 * (s / l) ** 1.6 + 70 * slow(l, 24)) * .5 + .7 * noise(l, 700, 7000), 2.6); put(x, filt(v, 300, 6500) * np.clip(s / .03, 0, 1) * np.clip((l - s) / .02, 0, 1), 0, 1.0); boom(x, 0, 1.4, 38); put(x, np.sign(np.sin(TAU * 47 * s)) * noise(l, 300, 8000) * .5, 0, .5); boom(x, .96, 1.0, 30); return close(loud(x, 2.0), 1.2, .2, 8000, .2, .97)
