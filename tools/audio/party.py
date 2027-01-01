# Party games: the one who gives the orders, the one who turns round, lava, a fuse, and the small sounds that say right or wrong.
# The words are spoken by a machine (espeak-ng) and then made to come out of something much bigger. They are kept in voice/, so nobody needs that program to build the game.
VOICES = os.path.join(os.path.dirname(__file__), 'voice')
def said(key, text, voice='en-us+m3', speed=130, pitch=30):
    """The bare voice, without silence around it."""
    p = os.path.join(VOICES, key + '.flac')
    if not os.path.exists(p):
        os.makedirs(VOICES, exist_ok=True); w = subprocess.run(['espeak-ng', '-v', voice, '-s', str(speed), '-p', str(pitch), '-a', '170', '--stdout', text], stdout=subprocess.PIPE, check=True).stdout
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', '-', '-ac', '1', '-map_metadata', '-1', '-fflags', '+bitexact', '-flags:a', '+bitexact', p], input=w, check=True)
    x = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', p, '-ac', '1', '-ar', str(SR), '-f', 'f32le', '-'], stdout=subprocess.PIPE, check=True).stdout, '<f4').astype('f8'); e = np.where(np.abs(x) > np.abs(x).max() * .02)[0]; return x[max(0, e[0] - 200):e[-1] + 1200]
def slower(x, r): n = int(len(x) / r); return np.interp(np.arange(n) * r, np.arange(len(x)), x)
def giant(key, text, speed=165, pitch=42):
    """Simon. The same words three times at once: a big chest, the voice itself, and breath on top."""
    a = slower(said(key, text, speed=speed, pitch=pitch), .80); n = len(a); breath = np.abs(filt(a, 90, 5000)); k = int(.006 * SR); breath = np.convolve(breath, np.ones(k) / k, 'same'); t = np.arange(n) / SR
    low = shape(filt(a * np.sin(TAU * 41 * t), 40, 420), 2.5); air = filt(R.normal(size=n), 2200, 8500) * breath; x = shape(norm(filt(a, 110, 7500)), 1.6) + .34 * norm(low) + .16 * norm(air); x = x + .45 * filt(x, 1500, 4200)   # the last part keeps the words clear from across the room
    return norm(fade(verb(np.r_[x, np.zeros(int(.1 * SR))], 1.5, .24, 4200, 160), .002, .5), .95)
ORDERS = dict(handsup='hands up', leftup='left hand up', rightup='right hand up', clap='clap your hands', wide='arms out wide', onhead='hands on your head', jump='jump', lookup='look up', turn='turn around', ring='get in the ring', outofring='get out of the ring', floor='touch the floor', freeze='freeze')
for _k, _w in ORDERS.items(): sfx('simon_' + _k)(lambda i, k=_k, w=_w: giant('simon_' + k, f'Simon says, {w}!'))
for _k in ('handsup', 'leftup', 'rightup', 'clap', 'wide', 'onhead', 'jump'): sfx('trick_' + _k)(lambda i, k=_k: giant('trick_' + k, ORDERS[k].capitalize() + '!', 160, 46))
@sfx('red_light')
def _(i):
    a = slower(said('red_light', 'Red light!', 'en-us+f4', 150, 74), .93); n = len(a); t = np.arange(n) / SR; x = norm(filt(a, 180, 9000)); x = x + .5 * norm(slower(a, .5)[:n] * np.linspace(0, 1, n)) + .3 * filt(x, 1800, 4800); x = shape(norm(x), 1.5)
    o = box(len(x) / SR + .9); put(o, x, .16, 1); [put(o, cc('creak1.mp3', r, 180, 5000), at, g) for r, at, g in ((1.5, 0, .9), (1.9, .10, .6))]; put(o, noise(.05, 700, 6000) * env(.05, .0006, 90), .13, .9); return norm(fade(verb(o, 2.0, .28, 4600, 160), .001, .6), .95)
@loop('musicbox', 12.8)
def _(d):
    # A waltz of its own, eight bars long, on a comb with two teeth that are a little out of tune.
    x = np.zeros(int(d * SR + 1e-6)); b = d / 24; A4 = 440.; f = lambda n: A4 * 2 ** (n / 12); tune = [(0, 12), (2, 15), (3, 19), (5, 17), (6, 15), (8, 14), (9, 12), (11, 10), (12, 8), (14, 12), (15, 15), (17, 14), (18, 12), (19, 11), (20, 14), (21, 12)]; bass = [(0, 0), (3, -4), (6, -5), (9, 0), (12, -4), (15, 3), (18, -5), (21, 0)]
    def tooth(n, g, at):
        w = 1.9; p = f(n) * (1.006 if n in (14, 8) else 1); s = modal(w, [p, p * 2.01, p * 5.3, p * 9.1], [2.6, 4.4, 14, 30], [1, .32, .16, .06]) * g + noise(w, 3000, 9000) * env(w, .0004, 260) * .10 * g; m = int(at * SR); k = np.arange(len(s)) + m; np.add.at(x, k % len(x), s)
    for q, n in tune: tooth(n, 1, q * b)
    for q, n in bass: tooth(n, .7, q * b); tooth(n + 7, .34, (q + 1) * b); tooth(n + 12, .34, (q + 2) * b)
    ratchet = np.zeros(len(x)); [put(ratchet, noise(.012, 2500, 9000) * env(.012, .0003, 420), k * b / 2, .05 + .02 * (k % 2)) for k in range(48)]; return norm(wrapverb(x + ratchet * 3, 1.8, .3, 5200), .8)
# ---- right and wrong
def ding_(f, d, k): return modal(d, [f, f * 2, f * 3.01, f * 5.2], [k, k * 1.8, k * 3, k * 6], [1, .4, .18, .08])
@sfx('right')
def _(i): x = box(1.1); put(x, ding_(784, .8, 6), 0, .8); put(x, ding_(1175, 1, 5), .085, 1); put(x, noise(.03, 3000, 9000) * env(.03, .0005, 160), 0, .2); return norm(fade(verb(x, .7, .16), .001, .3), .8)
@sfx('strike')
def _(i):
    d = .9; t = T(d); x = shape(saw(np.full(len(t), 118.) * (1 - .10 * np.minimum(1, t / .5))) + .8 * saw(np.full(len(t), 125.)), 2) * np.minimum(1, t / .004) * np.exp(-np.maximum(0, t - .34) * 16); x = filt(x, 90, 2600)
    o = box(1.3); put(o, x, 0, .8); put(o, heel(70, 22, .3), 0, 1.1); put(o, cc('impactMetal_heavy_000.mp3', .7, 90, 3000) if os.path.exists(os.path.join(os.path.dirname(__file__), 'cc0', 'impactMetal_heavy_000.mp3')) else noise(.2, 200, 2000) * env(.2, .001, 30), 0, .5); return norm(fade(verb(o, .9, .18, 3000), .001, .3), .92)
# ---- the potato
@sfx('tick', 2)
def _(i): x = box(.22); put(x, modal(.12, [2350 - 420 * i, 3900 - 600 * i, 6100], [70, 110, 180], [1, .5, .25]), 0, .8); put(x, noise(.01, 1500, 11000) * env(.01, .0002, 600), 0, 1.2); put(x, modal(.14, [310 - 40 * i, 720], [42, 70], [1, .4]), .001, .7); return norm(fade(verb(x, .25, .10), .0004, .08), .9)
@loop('fuse_burn', 5.0)
def _(d):
    n = int(d * SR + 1e-6); x = noise(d, 2600, 12000) * (.45 + .3 * np.abs(wrapslow(d, 23))) + .5 * noise(d, 900, 2600) * (.4 + .4 * np.abs(wrapslow(d, 11)))
    for _q in range(130): s = noise(.018, 1800, 12000) * env(.018, .0003, R.uniform(180, 420)); k = (np.arange(len(s)) + R.integers(n)) % n; np.add.at(x, k, s * R.uniform(.5, 2.4))
    return norm(x, .7)
@sfx('potato_pass')
def _(i): return norm(fade(verb(lay(.9, (cc('slap-1.mp3', 1.15, 200, 6000), 0, 1), (noise(.34, 500, 5200) * np.hanning(int(.34 * SR + 1e-6)), .02, .5), (ding_(392, .5, 9), .03, .20), (ding_(523, .5, 9), .10, .22)), .5, .14), .0006, .25), .92)
# ---- lava
def blob(f, d=.34): t = T(d); return np.sin(TAU * osc(f * (.7 + 1.5 * (t / d) ** 2))) * np.minimum(1, t / .02) * np.exp(-t * 11) + filt(R.normal(size=len(t)), 120, 900) * np.exp(-t * 26) * .5
@loop('lava_boil', 9.0)
def _(d):
    n = int(d * SR + 1e-6); x = .55 * filt(noise(d, 28, 190), None, 190) * (.7 + .3 * wrapslow(d, 1.4)) * 3 + .05 * noise(d, 900, 5000) * (.4 + .6 * np.abs(wrapslow(d, 6)))
    for _q in range(46): s = blob(R.uniform(52, 170), R.uniform(.22, .5)); k = (np.arange(len(s)) + R.integers(n)) % n; np.add.at(x, k, s * R.uniform(.2, .9))
    for _q in range(60): s = noise(.03, 900, 7000) * env(.03, .0006, R.uniform(90, 240)); k = (np.arange(len(s)) + R.integers(n)) % n; np.add.at(x, k, s * R.uniform(.1, .5))
    return norm(shape(norm(x), 1.4), .85)
@sfx('lava_rise')
def _(i): d = 3.4; t = T(d); up = np.minimum(1, t / 1.6); x = noise(d, 26, 240) * (.3 + up) * 2 + np.sin(TAU * osc(34 + 26 * up)) * up * .8 + noise(d, 600, 4200) * .16 * up; x = x * np.minimum(1, t / .5) * np.clip((d - t) / 1.2, 0, 1); o = box(d); put(o, x, 0, 1); [put(o, blob(R.uniform(60, 150), .4), R.uniform(.4, 2.6), R.uniform(.5, 1)) for _ in range(14)]; return norm(fade(verb(shape(norm(o), 1.8), 1.8, .2, 3000, 60), .01, .8), .95)
@sfx('lava_warn')
def _(i):
    x = box(2.6); t = T(.62); horn = lambda f: filt(shape(saw(np.full(len(t), f)) + .8 * saw(np.full(len(t), f * 1.5)) + .5 * saw(np.full(len(t), f * 1.007)), 2.2), 140, 2600) * np.minimum(1, t / .02) * np.clip((.62 - t) / .08, 0, 1); put(x, horn(196), 0, .8); put(x, horn(196), .82, .9); return norm(fade(verb(x, 1.9, .28, 3200, 120), .002, .7), .92)
@sfx('lava_burn')
def _(i): d = 1.5; t = T(d); x = noise(d, 1400, 9500) * env(d, .006, 3.4) * (.6 + .4 * np.abs(slow(d, 34))) + .8 * noise(d, 200, 1500) * env(d, .004, 7); o = box(1.7); put(o, x, 0, 1); [put(o, blob(R.uniform(90, 200), .3), R.uniform(0, .5), .7) for _ in range(6)]; put(o, heel(64, 18, .35), 0, 1); return norm(fade(verb(o, .9, .16, 5200), .001, .4), .95)
# ---- the music of the Party Room: a waltz on a fairground organ that has been playing by itself for years
@loop('m_party', 38.4)
def _(d):
    n = int(d * SR + 1e-6); L, Q = np.zeros((n, 2)), d / 96; f = lambda m: 440 * 2 ** ((m - 69) / 12); lame = {74: 1.011, 81: .988, 69: 1.006, 65: .993}      # some pipes have gone out of tune
    def add(x, at, g, p): k = (np.arange(len(x)) + int(at * SR)) % n; y = pan(x, p) * g; np.add.at(L, k, y)
    def pipe(m, w, bright=1.):
        t = T(w); h = f(m) * lame.get(m, 1) * (1 + .0045 * np.sin(TAU * 5.6 * t + m)); p = TAU * np.cumsum(h) / SR; e = np.minimum(1, t / .028) * np.minimum(1, (w - t) / .07); return (np.sin(p) + .42 * bright * np.sin(2 * p) + .20 * bright * np.sin(3 * p) + .07 * np.sin(4 * p)) * e + noise(w, 1200, 5200) * np.exp(-t * 42) * .16 + noise(w, f(m) * 1.6, f(m) * 3.4) * e * .035
    # 32 bars: a tune in a minor key that tries to be a happy one, then the same an octave up with one hand missing
    H = [(50, 57, 62, 65), (50, 57, 62, 65), (45, 57, 61, 64), (45, 57, 61, 64), (43, 58, 62, 67), (50, 57, 62, 65), (45, 55, 61, 64), (50, 57, 62, 65), (53, 57, 60, 65), (48, 58, 60, 64), (53, 57, 60, 65), (46, 58, 62, 65), (43, 58, 62, 67), (50, 57, 62, 65), (45, 55, 61, 64), (50, 57, 62, 65)]
    M = [(0, 74, 2), (2, 77, 1), (3, 81, 2), (5, 77, 1), (6, 76, 2), (8, 73, 1), (9, 69, 3), (12, 79, 2), (14, 82, 1), (15, 81, 2), (17, 77, 1), (18, 76, 1), (19, 77, 1), (20, 73, 1), (21, 74, 3), (24, 81, 2), (26, 84, 1), (27, 82, 1), (28, 81, 1), (29, 79, 1), (30, 81, 2), (32, 77, 1), (33, 74, 3), (36, 82, 1), (37, 81, 1), (38, 79, 1), (39, 77, 2), (41, 74, 1), (42, 76, 1), (43, 73, 1), (44, 76, 1), (45, 74, 3)]
    for r in (0, 1):
        for b, c in enumerate(H):
            at = (r * 48 + b * 3) * Q; add(pipe(c[0] - 12, Q * .95, .5), at, .62, -.1); add(np.sin(TAU * osc(52 + 60 * np.exp(-T(.3) * 34))) * env(.3, .002, 15), at, .42, 0)
            for k in (1, 2):
                for j, m in enumerate(c[1:]): add(pipe(m, Q * .46, .6), at + k * Q, .17, -.5 + j * .15)
                add(noise(.10, 3500, 11000) * env(.10, .001, 48), at + k * Q, .10, .45)
        for b, m, l in M:
            if r and b in (15, 17, 39, 41): continue      # it forgets these
            at = (r * 48 + b) * Q; add(pipe(m + 12 * r, l * Q * .93), at, .36 if r else .46, .25)
            if r: add(modal(1.1, [f(m), f(m) * 2.76, f(m) * 5.4], [4.5, 9, 18], [1, .4, .15]), at, .22, .55)
    x = np.stack([filt(L[:, k], 110, 6200) for k in (0, 1)], 1); w = 1 + .05 * wrapslow(d, .5)[:, None]; return norm(wrapverb(np.tanh(x * w * .9), 2.2, .30, 4200), .55)
# ---- the music of the Night House: something big walks in a circle behind the wall, in six eight, and the cages answer it
@loop('m_lair', 38.4)
def _(d):
    n = int(d * SR + 1e-6); L, B = np.zeros((n, 2)), d / 16; E6 = B / 6; f = lambda m: 440 * 2 ** ((m - 69) / 12)
    def add(x, at, g, p): k = (np.arange(len(x)) + int(at * SR)) % n; np.add.at(L, k, pan(x, p) * g)
    skin = lambda lo, w, k: (np.sin(TAU * osc(lo + lo * 1.3 * np.exp(-T(w) * 26))) + .30 * noise(w, 90, 700) * env(w, .002, 20)) * env(w, .003, k)
    bow = lambda m, w: filt(shape(saw(f(m) * (1 + .006 * np.sin(TAU * 4.3 * T(w) + m))) + .7 * saw(np.full(len(T(w)), f(m) * .503)), 1.6), 60, 900) * np.minimum(1, T(w) / (w * .35)) * np.minimum(1, (w - T(w)) / (w * .3))
    for b in range(16):
        q = b * B; add(skin(41, 1.1, 5), q, .95, 0); add(skin(52, .7, 8), q + 3 * E6, .55, -.15); add(skin(47, .6, 9), q + 4.5 * E6, .34, .2)
        for k in (1, 2, 4, 5): add(skin(118 + 16 * (k % 2), .22, 24), q + k * E6 + R.uniform(-.008, .008), .13 + .05 * (b % 4 == 3), (-.5, .5)[k % 2])
        if b % 4 == 3: [add(skin(92, .2, 22), q + (4 + j / 2) * E6, .12 + .06 * j, .35 - .2 * j) for j in range(4)]
        if b % 2: add(modal(2.2, [143, 311, 487, 902, 1510], [3.5, 5, 7, 11, 18], [1, .7, .5, .3, .16]), q + 3 * E6, .17, .62 if b % 4 == 1 else -.62)      # a cage door, two rooms away
    for b, m in enumerate((38, 38, 39, 38, 38, 41, 39, 37)): add(bow(m, 2 * B * 1.04), b * 2 * B, .30, -.2 + .05 * b)
    for at, m, l in ((4, 62, 1.6), (5.5, 63, .8), (6.3, 61, 1.7), (12, 62, 1.2), (13.1, 65, .9), (13.9, 63, .9), (14.7, 61, 1.3)):       # a voice without words. It is not singing to you
        w = l * B; t = T(w); h = f(m) * (1 + .012 * np.sin(TAU * 5.1 * t) * np.minimum(1, t / .8) - .03 * np.exp(-t * 5)); v = shape(saw(h), 1.2); v = filt(v, 480, 760) + .7 * filt(v, 980, 1260) + .05 * noise(w, 900, 3500); add(v * np.minimum(1, t / .25) * np.minimum(1, (w - t) / .5), at * B, .22, .3)
    for at, p in ((2.5, -.8), (7.6, .8), (10.4, .5)): w = 1.5; t = T(w); g = filt(shape(saw(64 + 26 * np.sin(np.pi * t / w) + 7 * slow(w, 22)) + .6 * noise(w, 100, 900), 3), 70, 1100) * np.sin(np.pi * t / w) ** 1.4; add(g, at * B, .13, p)       # and something breathing out
    x = np.stack([filt(L[:, k], 32, 6800) for k in (0, 1)], 1); return norm(wrapverb(np.tanh(x * .85), 2.6, .34, 3400), .58)
