"""Everything that is neither a map nor a sculpt: signs, icons, loading rooms, keycaps, lift doors, water, particles and their materials.

ART_PICS is the folder tools/unity/pictures.mjs wrote to.
"""
import json, os, struct, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from uy import *
import textures as X
from levels import LEVELS, Lvl, shader, screen, tex3
PICS = os.environ.get('ART_PICS', os.path.join(ROOT, 'tools', 'art', 'out', 'pics')); WEB = os.path.join(ROOT, 'client', 'public', 'assets')
T, M, G, UI = X.T, BASE + '/Art/Materials', BASE + '/Art/Meshes', BASE + '/Art/UI'
WEAR = ['hardhat', 'fisher', 'beanie', 'tophat', 'crown', 'cap', 'gasmask', 'specs', 'phones', 'bowtie', 'scarf', 'medal', 'backpack', 'lifebuoy']
def hexc(h): h = h.lstrip('#'); return [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
def put(im, path, quality=92, **k):
    """Save a picture (JPEG when it has no see-through part) and its import settings."""
    a = X.has_alpha(im); path += '.png' if k.pop('png', False) or a else '.jpg'; p = full(path); os.makedirs(os.path.dirname(p), exist_ok=True); im.convert('RGBA' if a else 'RGB').save(p, **(dict(optimize=True) if path.endswith('png') else dict(quality=quality, subsampling=0, optimize=True))); written.add(path); meta_tex(path, size=2 ** int(np.ceil(np.log2(max(im.size)))), alpha=a, **k); return path

def signs():
    for f in sorted(os.listdir(PICS + '/signs')): put(Image.open(f'{PICS}/signs/{f}'), f'{T}/Signs/{X.pascal(f[:-4])}', png=True, wrap=1, aniso=8, android=48)
    import signs as SG
    for n, im in SG.draw().items(): put(im, f'{T}/Signs/{X.pascal(n)}', png=True, wrap=1, aniso=8, android=48)
def drawn():
    """The icons of the hunts, drawn here: they never were in the browser game. White on nothing, 128 px."""
    from PIL import ImageDraw; o = {}; Q = 8; S_ = 128 * Q
    def new(): im = Image.new('L', (S_, S_), 0); return im, ImageDraw.Draw(im)
    def done(n, im): a = im.resize((128, 128), Image.LANCZOS); o[n] = Image.merge('RGBA', [Image.new('L', (128, 128), 255)] * 3 + [a])
    def sweep(d, pts, w, fill=255):     # a stroke whose width changes along a curve
        p = np.array(pts, 'f8'); n = 90; t = np.linspace(0, 1, n)[:, None]; c = (1 - t) ** 2 * p[0] + 2 * (1 - t) * t * p[1] + t ** 2 * p[2]
        for k in range(n): v = np.interp(k / (n - 1), np.linspace(0, 1, len(w)), w) * Q; x, y = c[k] * Q; d.ellipse((x - v, y - v, x + v, y + v), fill=fill)
    im, d = new(); [sweep(d, [(34 + 27 * i, 12 + 5 * abs(i - 1)), (52 + 23 * i, 60), (22 + 27 * i, 118 - 7 * abs(i - 1))], (1, 7.5, 8, 5, .8)) for i in range(3)]; done('IconClaw', im)
    im, d = new(); sweep(d, [(16, 92), (44, -22), (92, 74)], (3, 6, 8, 8)); d.polygon([(q[0] * Q, q[1] * Q) for q in ((70, 72), (118, 62), (100, 106))], fill=255); [d.rounded_rectangle([v * Q for v in b], 4 * Q, fill=255) for b in ((8, 110, 50, 118), (62, 110, 120, 118))]; done('IconLeap', im)
    im, d = new(); d.polygon([(q[0] * Q, q[1] * Q) for q in ((8, 48), (28, 48), (58, 20), (58, 108), (28, 80), (8, 80))], fill=255); [d.arc([v * Q for v in (52 - r_, 64 - r_, 52 + r_, 64 + r_)], -42, 42, fill=255, width=9 * Q) for r_ in (28, 46, 64)]; done('IconHowl', im)
    im, d = new(); d.ellipse([v * Q for v in (30, 8, 98, 76)], fill=255); d.polygon([(q[0] * Q, q[1] * Q) for q in ((42, 66), (86, 66), (80, 92), (48, 92))], fill=255); [d.rounded_rectangle([v * Q for v in b], 3 * Q, fill=255) for b in ((48, 97, 80, 104), (52, 109, 76, 116))]; sweep(d, [(16, 112), (64, 64), (112, 12)], (9, 9, 9), 0); sweep(d, [(16, 112), (64, 64), (112, 12)], (4.5, 4.5, 4.5)); done('IconDark', im)
    im, d = new(); d.pieslice([v * Q for v in (16, -34, 112, 62)], 0, 180, fill=255); d.pieslice([v * Q for v in (16, -34, 112, 118)], 0, 180, fill=255); d.rectangle([v * Q for v in (0, 0, 128, 14)], fill=0); [d.ellipse([v * Q for v in b], fill=0) for b in ((30, 34, 56, 54), (72, 34, 98, 54))]; [sweep(d, q, (1, 5, 1), 0) for q in ([(44, 84), (64, 100), (84, 84)], )]; d.line([(q[0] * Q, q[1] * Q) for q in ((84, 12), (74, 30), (90, 58), (78, 76), (88, 104))], fill=0, width=5 * Q, joint='curve'); done('IconMask', im)
    return o
def sprites():
    """Icons and nine-slice boxes, then the photographs the menus show."""
    # One picture for everything small, so a whole screen costs a handful of draw calls: icons on the left, shop pictures on the right.
    A = Image.new('RGBA', (2048, 1024)); cuts = []
    def cell(n, im, x, y, border=0, solid=0): A.paste(im, (x, y)); cuts.append((n, x + solid, 1024 - y - im.height + solid, im.width - 2 * solid, im.height - 2 * solid, border))
    for i, (n, im) in enumerate([(X.pascal(f[:-4]), Image.open(f'{PICS}/ui/{f}').convert('RGBA')) for f in sorted(os.listdir(PICS + '/ui'))] + sorted(drawn().items())):
        x, y = 16 + i % 6 * 164, 16 + i // 6 * 164
        if n == 'White': im = Image.new('RGBA', (64, 64), 'white')
        cell(n, im, x, y, 34 if n[:3] in ('Box', 'Edg') else 0, 24 if n == 'White' else 0)
    w = Image.open(WEB + '/ui/wear.webp').convert('RGBA'); s = w.width // 5
    for i, n in enumerate(WEAR): cell('Wear' + X.pascal(n), w.crop((i % 5 * s, i // 5 * s, i % 5 * s + s, i // 5 * s + s)).resize((248, 248), Image.LANCZOS), 1028 + i % 4 * 255, 4 + i // 4 * 255)
    p = SHEET; os.makedirs(os.path.dirname(full(p)), exist_ok=True); A.save(full(p), optimize=True); written.add(p); meta_tex(p, 'color', wrap=1, aniso=2, android=48, sprite=True, alpha=True, sheet=cuts); CUT.update({c[0] for c in cuts})
    for f, names in (('maps', ['MapYellowHalls', 'MapPipeworks', 'MapDrownedBaths']), ('moves', ['MovePush', 'MoveJump', 'MoveClimb', 'MoveLamp'])):
        w = Image.open(f'{WEB}/ui/{f}.webp'); s = w.width // len(names)
        for i, n in enumerate(names): put(w.crop((i * s, 0, i * s + s, w.height)), f'{UI}/Pictures/{n}', wrap=1, aniso=2, android=49, sprite=True)
    here = os.path.dirname(os.path.abspath(__file__))
    for f, n in (('lobby', 'MapLobby'), ('hunt1', 'HuntOne'), ('hunt2', 'HuntTwo'), ('hunt3', 'HuntInfection'), ('hunt4', 'HuntShapeshifter')): put(Image.open(f'{here}/{f}.jpg'), f'{UI}/Pictures/{n}', wrap=1, aniso=2, android=49, sprite=True)
SHEET, CUT = UI + '/Interface.png', set()
def icon(n):
    n = X.pascal(n); assert n in CUT, n; return cut(SHEET, n)
def picture(n):
    if n in CUT: return cut(SHEET, n)
    for e in ('.jpg', '.png'):
        if os.path.exists(full(f'{UI}/Pictures/{n}{e}')): return sprite(f'{UI}/Pictures/{n}{e}')
    raise FileNotFoundError(n)

# ---- meshes
def flat(F, name, P, N, U, I, **k): return F.add(name, {POS: (F32, np.asarray(P, 'f8'), 0), NRM: (F32, np.asarray(N, 'f8'), 0), UV0: (F32, np.asarray(U, 'f8'), 0)}, I, **k)
def from_web(F, name, d, **k):
    """A mesh exported by pictures.mjs: mirror z, reverse the triangles, flip v."""
    P, N, U = (np.array(d[q], 'f8').reshape(-1, c) for q, c in (('p', 3), ('n', 3), ('u', 2))); I = np.array(d['i']).reshape(-1, 3)[:, ::-1]; return flat(F, name, P * [1, 1, -1], N * [1, 1, -1], U, I, **k)
def grid(F, name, w, d, n, m):
    x, z = np.meshgrid(np.linspace(-w / 2, w / 2, n + 1), np.linspace(-d / 2, d / 2, m + 1)); P = np.stack([x, x * 0, z], -1).reshape(-1, 3); U = np.stack([x / w + .5, z / d + .5], -1).reshape(-1, 2); I = []
    for j in range(m):
        for i in range(n): a = j * (n + 1) + i; b = a + n + 1; I += [a, b, a + 1, a + 1, b, b + 1]
    return flat(F, name, P, np.tile([0, 1, 0], (len(P), 1)), U, I)
def shapes():
    d = json.load(open(PICS + '/shapes.json')); F = MeshFile(f'{G}/Shapes.asset'); r = {}
    q = [[-.5, -.5, 0], [.5, -.5, 0], [-.5, .5, 0], [.5, .5, 0]]; u = [[0, 0], [1, 0], [0, 1], [1, 1]]
    r['wall'] = flat(F, 'Wall Quad', q, [[0, 0, -1]] * 4, u, [0, 2, 1, 1, 2, 3], readable=1)                                     # seen from -Z, like Unity's UI
    r['floor'] = flat(F, 'Floor Quad', [[a, 0, b] for a, b, _ in q], [[0, 1, 0]] * 4, u, [0, 2, 1, 1, 2, 3])                    # seen from above
    r['foot'] = flat(F, 'Standing Quad', [[a, b + .5, 0] for a, b, _ in q], [[0, 0, -1]] * 4, u, [0, 2, 1, 1, 2, 3])            # pivot at its feet
    red = [255, 70, 14, 255]; e = np.array([[c + a * .085, b * .085, .03] for c in (-.0407, .0407) for a, b, _ in q])
    r['eyes'] = F.add('Eyeshine', {POS: (F32, e, 0), NRM: (F32, np.tile([0, 0, 1.], (8, 1)), 0), COL: (UN8, np.tile(red, (8, 1)), 0), UV0: (F32, np.array(u * 2, 'f8'), 0)}, [0, 1, 2, 1, 3, 2, 4, 5, 6, 5, 7, 6])          # two points of light, seen from the front
    r['warm'] = F.add('Warm Quad', {POS: (F32, np.array([[a, 0, b] for a, b, _ in q], 'f8'), 0), NRM: (F32, np.tile([0, 1., 0], (4, 1)), 0), COL: (UN8, np.tile([255, 120, 34, 120], (4, 1)), 0), UV0: (F32, np.array(u, 'f8'), 0)}, [0, 2, 1, 1, 2, 3])
    r['pool'] = F.add('Pool', {POS: (F32, np.array([[a, 0, b] for a, b, _ in q], 'f8'), 0), NRM: (F32, np.tile([0, 1., 0], (4, 1)), 0), COL: (UN8, np.full((4, 4), 255), 0), UV0: (F32, np.array(u, 'f8') * [.25, .5] + [.75, .5], 0)}, [0, 2, 1, 1, 2, 3])           # the last of the eight stains, lying down
    n, m = 24, 16; P, I = [], []                                                                                                 # a ball seen from inside
    for j in range(m + 1):
        for i in range(n): a, b = np.pi * j / m, 2 * np.pi * i / n; P.append([.6 * np.sin(a) * np.cos(b), .6 * np.cos(a), .6 * np.sin(a) * np.sin(b)])
    for j in range(m):
        for i in range(n): a, b = j * n + i, j * n + (i + 1) % n; I += [a, a + n, b, b, a + n, b + n]
    r['ball'] = flat(F, 'Veil Ball', P, -np.array(P) / .6, np.zeros((len(P), 2)), I); r['caps'] = from_web(F, 'Keycaps', d['caps'], readable=1); r['leaf'] = {k: from_web(F, f'Lift Door {LEVELS[k]}', v) for k, v in d['leaf'].items()}
    r['water'] = {}
    for k in LEVELS:
        for i, w in enumerate(Lvl(k).h['water']): s = 1 if w['kind'] == 'puddle' else 24; r['water'][k, i] = grid(F, f'Water {LEVELS[k]} {i + 1}', w['x1'] - w['x0'], w['z1'] - w['z0'], s, s)
    F.save(); return r, d

SIDES = [((0, 0, -1), (1, 0, 0), (0, 1, 0)), ((1, 0, 0), (0, 0, 1), (0, 1, 0)), ((0, 0, 1), (-1, 0, 0), (0, 1, 0)), ((-1, 0, 0), (0, 0, -1), (0, 1, 0)), ((0, 1, 0), (1, 0, 0), (0, 0, 1)), ((0, -1, 0), (1, 0, 0), (0, 0, -1))]
def loading():
    """The three places you can stand in while the game loads. Returns {map: (shell mesh, shell material, figure material, header)}."""
    F = MeshFile(f'{G}/LoadingRooms.asset'); r = {}
    for k, U in LEVELS.items():
        if k == 'lobby': continue
        b = open(f'{WEB}/load/{k}.bin', 'rb').read(); n = struct.unpack('<I', b[:4])[0]; h = json.loads(b[4:4 + n]); o = 4 + n; nv = sum(s[0] for s in h['sides']); ni = sum(s[1] for s in h['sides']); src = np.frombuffer(b, '<u2', nv * 3, o).reshape(-1, 3).astype('f8'); tri = np.frombuffer(b, '<u2', ni, o + nv * 6).astype('i8'); P, R, C, I = [], [], [], []; v = t = 0
        for s, (f, rt, up) in enumerate(SIDES):
            f, rt, up = map(np.array, (f, rt, up)); c, l = h['sides'][s]; q = src[v:v + c]; a, e = q[:, 0] / h['n'] * 2 - 1, q[:, 1] / h['n'] * 2 - 1; D = f + a[:, None] * rt + e[:, None] * up; D = D / np.linalg.norm(D, axis=1)[:, None] * (h['near'] / np.maximum(1e-4, q[:, 2] / 65535))[:, None]; w = D @ f
            P.append(D * [1, 1, -1]); R.append(np.c_[.5 * a * w / h['k'], .5 * e * w / h['k'], w]); C.append(np.tile([s % 3 + .5, 1.5 - s // 3], (c, 1))); I.append(tri[t:t + l] + v); v += c; t += l
        P, R, C = map(np.concatenate, (P, R, C)); I = np.concatenate(I).reshape(-1, 3)[:, ::-1]; mesh = F.add(U, {POS: (F32, P, 0), UV0: (F32, R, 0), UV1: (F32, C, 0)}, I)
        room = put(Image.open(f'{WEB}/load/{k}.webp'), f'{T}/Loading/{U}', quality=93, mips=0, wrap=1, aniso=1, android=50); who = put(Image.open(f'{WEB}/load/{k}_who.webp'), f'{T}/Loading/{U}Figure', wrap=1, aniso=1, android=48, png=True)
        r[k] = (mesh, material(f'{M}/Loading/{U}.mat', shader('LoadingRoom'), dict(_BaseMap=tex(room)), dict(_Power=1, _Fade=1)), material(f'{M}/Loading/{U}Figure.mat', shader('LoadingFigure'), dict(_BaseMap=tex(who)), dict(_Power=1, _Fade=1)), h)
    F.save(); return r

# ---- particles
def radial(n, r): y, x = np.mgrid[0:n, 0:n]; c = (n - 1) / 2; return np.hypot(x - c, y - c) / (n * r)
def stops(d, *s): return np.interp(d, [a for a, _ in s], [b for _, b in s])
def shape(a): a = np.clip(a, 0, 1); return Image.fromarray(np.dstack([np.full(a.shape + (3,), 255, 'u1'), np.round(a * 255).astype('u1')]), 'RGBA')
def particles():
    rnd = np.random.default_rng(11); n = 256; y, x = np.mgrid[0:n, 0:n] / 2.0; keep = np.ones((n, n))
    for _ in range(46): a, r, s = rnd.random() * 6.28, rnd.random() * 30, 10 + rnd.random() * 22; keep *= 1 - .13 * np.clip(1 - np.hypot(x - 64 - np.cos(a) * r, y - 64 - np.sin(a) * r) / s, 0, 1)
    puff = (1 - keep) * np.clip((62 - np.hypot(x - 63.75, y - 63.75)) / 8, 0, 1); q = np.hypot((x - 63.75), (y - 63.75) / .22) / 58; spark = stops(q, (0, 1), (.35, .7), (1, 0)); d = np.hypot(x - 63.75, y - 63.75) / 40; hi = np.hypot(x - 54, y - 52) / 40; drop = np.where(d < 1, np.maximum(stops(hi, (0, 1), (.5, .35), (1, .35)), stops(d, (0, 0), (.5, .35), (.86, .55), (1, 0))), 0) * np.clip((1 - d) * 20, 0, 1)
    big = Image.new('L', (1024, 1024)); ImageDraw.Draw(big).polygon([(26 * 8, 28 * 8), (94 * 8, 50 * 8), (78 * 8, 96 * 8), (40 * 8, 84 * 8)], fill=255); chip = np.asarray(big.resize((n, n), Image.LANCZOS)) / 255.0; glow = np.clip(1 - radial(n, .5), 0, 1) ** 2.2 + .6 * np.clip(1 - radial(n, .12), 0, 1); r = {}
    for k, a, add in (('Puff', puff, 0), ('Spark', spark, 1), ('Drop', drop, .3), ('Chip', chip, 0), ('Glow', glow, 1)): r[k.lower()] = material(f'{M}/Effects/{k}.mat', shader('Particle'), dict(_BaseMap=tex(put(shape(a), f'{T}/Effects/{k}', wrap=1, aniso=1, android=48, png=True))), dict(_Additive=add, _Gain=1))
    return r

def stains():
    """Eight stains, four across and two down, as one mask: how much is there (edge at a quarter), then how thick it lies."""
    n = 512; g = np.mgrid[0:n, 0:n].astype('f8'); y, x = g[0] / n * 2 - 1, g[1] / n * 2 - 1; r = np.random.default_rng(23); cells = []
    def noise(f, seed): q = np.random.default_rng(seed).random((f + 3, f + 3)); im = Image.fromarray((q * 255).astype('u1')).resize((n + 200, n + 200), Image.BICUBIC); return np.asarray(im)[60:60 + n, 60:60 + n] / 255.0 - .5
    wob = [(noise(5, 40 + k) * .5 + noise(11, 60 + k) * .3 + noise(31, 80 + k) * .13, noise(5, 140 + k) * .5 + noise(11, 160 + k) * .3 + noise(31, 180 + k) * .13) for k in range(8)]
    def blob(f, cx, cy, a, b=None, turn=0, k=0, w=.16): dx, dy = x - cx + wob[k][0] * w, y - cy + wob[k][1] * w; c, s_ = np.cos(turn), np.sin(turn); u, v = (dx * c + dy * s_) / a, (-dx * s_ + dy * c) / (b or a); return np.maximum(f, 1 - np.sqrt(u * u + v * v))
    def drops(f, m, r0, r1, size, k, cone=None):       # flung outwards: longer the further they went
        for _ in range(m): a = r.random() * 6.283 if cone is None else cone[0] + r.normal() * cone[1]; d = r0 + (r1 - r0) * r.random() ** .7; s_ = size * (.35 + r.random() ** 2) * (1.15 - d * .7); f = blob(f, np.cos(a) * d, np.sin(a) * d, s_ * (1 + d * 1.6), s_, a, k, .035)
        return f
    z = np.full((n, n), -9.0)
    f = blob(z, 0, 0, .44, k=0, w=.5); f = drops(f, 90, .3, .93, .075, 0); cells.append(f)
    f = blob(z, -.62, .02, .30, .2, 0, 1, .3); f = drops(f, 130, .05, 1.45, .06, 1, (0, .2)) if False else f
    for _ in range(120): d = r.random() ** .8 * 1.5; a = r.normal() * .19; s_ = .062 * (.3 + r.random() ** 2) * (1.2 - d * .45); f = blob(f, -.68 + np.cos(a) * d, np.sin(a) * d, s_ * (1.4 + d * 1.8), s_, a, 1, .03)
    cells.append(f)
    f = blob(z, 0, -.55, .5, .27, 0, 2, .4)             # it runs down a wall
    for _ in range(11): cx = r.uniform(-.40, .40); l = r.uniform(.3, 1.25) * (1 - abs(cx) * .8); w = r.uniform(.016, .042); f = np.maximum(f, np.where((y > -.6) & (y < -.55 + l), 1 - np.abs(x - cx + wob[2][0] * .05) / (w * 1.35), -9)); f = blob(f, cx, -.55 + l, w * 1.7, w * 2.6, 0, 2, .02)
    f = drops(f, 30, .3, .8, .045, 2); cells.append(f)
    f = z                                              # dragged by a hand
    for i in range(5): cx = -.42 + i * .2; e = np.clip((x + .85) / 1.7, 0, 1); c = cx + .16 * np.sin(e * 2.2 + i * .3); f = np.maximum(f, np.where(np.abs(x) < .88 - .07 * abs(i - 2), 1 - np.abs(y - c + wob[3][1] * .05) / (.088 * (1 - e * .72)) - (noise(47, 300 + i) + .12) * e * 1.5, -9))
    f = blob(f, -.76, 0, .2, .46, 0, 3, .2); cells.append(f)
    f = blob(z, -.1, .1, .30, k=4, w=.5); f = blob(f, .28, -.22, .22, k=4, w=.4); f = drops(f, 150, .2, .97, .052, 4); cells.append(f)
    f = drops(z, 210, .0, .95, .05, 5); cells.append(f)
    f = z                                              # four claws
    for i in range(4): c = -.5 + i * .33 + .14 * np.sin((x + 1) * 1.3); w = .075 * np.clip(1 - np.abs(x + .05 * i) / (.9 - .08 * abs(i - 1.5)), 0, 1) ** .6 + 1e-4; f = np.maximum(f, 1 - np.abs(y - c - x * .25 + wob[6][0] * .035) / (w * 1.4))
    f = drops(f, 40, .2, .9, .03, 6); cells.append(f)
    f = blob(z, 0, 0, .74, .66, .4, 7, .55); f = blob(f, .52, .34, .24, k=7, w=.3); f = blob(f, -.55, -.38, .2, k=7, w=.3); f = drops(f, 26, .72, .93, .05, 7); cells.append(f)
    out = np.zeros((n * 2, n * 4))
    for i, f in enumerate(cells):
        edge = np.clip(.25 + f * 5.5, 0, .5); thick = np.clip(f * 1.5 + noise(23, 500 + i) * .55 + noise(9, 520 + i) * .4, 0, 1); a = edge + (edge >= .5) * thick * .5; rim = np.clip((1 - np.maximum(np.abs(x), np.abs(y))) * 14, 0, 1); row, col = 1 - i // 4, i % 4; out[row * n:(row + 1) * n, col * n:(col + 1) * n] = a * rim
    return shape(out)
def materials():
    """Single materials. Colours marked [HDR] in a shader are plain light; all others go through screen()."""
    r = {}; E = M + '/Effects/'
    r['shadow'] = material(E + 'ContactShadow.mat', shader('ContactShadow'), floats=dict(_Strength=.55)); r['deskshadow'] = material(E + 'DeskShadow.mat', shader('ContactShadow'), floats=dict(_Strength=.62)); r['veil'] = material(E + 'Veil.mat', shader('Veil'), floats=dict(_Vignette=0, _Fade=0, _Hurt=0, _Spirit=0, _Beast=0)); r['overlay'] = material(f'{M}/UI/Overlay.mat', shader('Overlay')); r['mirror'] = material(f'{M}/Lobby/Mirror.mat', shader('Mirror'), dict(_MacroMap=tex(X.find(T + '/Surfaces/Macro'))), dict(_Live=0)); r['tone'] = material(E + 'TonePad.mat', shader('TonePad'), floats=dict(_Glow=.12, _Dots=1), colors=dict(_Tint=(1, 1, 1, 1)))
    leg = tex(put(Image.open(PICS + '/legends.png'), f'{T}/Characters/Keycaps', wrap=1, aniso=8, android=48)); r['caps'] = material(f'{M}/Characters/Keycaps.mat', shader('Character'), dict(_BaseMap=leg), dict(_RoughnessOffset=-.537, _MetallicOffset=-1), dict(_BaseColor=(1, 1, 1, 1), _EmissionColor=(0, 0, 0, 1)))
    r['splat'] = material(E + 'Splat.mat', shader('Splat'), dict(_BaseMap=tex(put(stains(), f'{T}/Effects/Stains', wrap=1, aniso=4, android=50, png=True))), dict(_Fade=1), dict(_Color=(.40, .045, .035, 1))); r['sense'] = material(E + 'Sense.mat', shader('Sense'), colors=dict(_Color=(1.4, .05, .02, 1)))
    s = tex(put(Image.open(PICS + '/scrawls.png'), f'{T}/Characters/Scrawls', wrap=1, aniso=6, android=48)); r['scrawl'] = material(f'{M}/Props/Scrawl.mat', shader('Character'), dict(_BaseMap=s), dict(_MetallicOffset=-1, _AlphaBlend=1, _SrcBlend=5, _DstBlend=10, _ZWrite=0), dict(_BaseColor=(1, 1, 1, 1), _EmissionColor=(0, 0, 0, 1)), keywords=['_ALPHABLEND'], queue=2960)
    r['door'] = material(f'{M}/Props/LiftDoor.mat', shader('Character'), tex3(T + '/Surfaces/PaintMetal'), dict(_RoughnessOffset=-.1, _MetallicOffset=.35), dict(_BaseColor=screen((.78, .8, .79)), _EmissionColor=(0, 0, 0, 1)))
    look = dict(puddle=('3a3216', '14110a', .25, .32), dark=('05161a', '010607', .7, .8)); r['water'] = {}
    for k, U in LEVELS.items():
        L = Lvl(k); h = L.h; g = h['probes']; B = L.a(g['o'], 'u1', g['nx'] * g['nz'] * len(g['ys']) * 18).reshape(-1, 18)[::7, 6:9] / 255.0; B = B[B.sum(1) >= .02]; light = (B ** 2).mean(0) * h['lmScale'] if len(B) else np.zeros(3)
        for w in h['water']:
            s, d, a, b = look.get(w['kind'], ('35a7a4', '07444c', 1, .42)); r['water'][k, w['kind']] = material(f'{M}/{U}/Water{X.pascal(w["kind"])}.mat', shader('Water'), floats=dict(_Waves=a, _Body=b), colors=dict(_Shallow=hexc(s), _Deep=hexc(d), _RoomLight=list(light)))
    return r
def physics():
    """PhysicsMaterials for the few things that move by themselves."""
    r = {}
    for n, f, b in (('Item', .62, .12), ('Bouncy', .5, .85), ('Slick', 0, 0)):
        p = f'{BASE}/Settings/Physics/{n}.physicMaterial'; write(p, HEAD + f'--- !u!134 &13400000\nPhysicsMaterial:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_Name: {n}\n  serializedVersion: 2\n  m_DynamicFriction: {f}\n  m_StaticFriction: {f}\n  m_Bounciness: {b}\n  m_FrictionCombine: {2 if n == "Slick" else 0}\n  m_BounceCombine: {3 if n == "Bouncy" else 2 if n == "Slick" else 0}\n'); meta_native(p, 13400000); r[n] = Ref(13400000, guid(p), 2)
    return r
def build(): signs(); sprites(); s, d = shapes(); return dict(shapes=s, data=d, loading=loading(), particles=particles(), mats=materials(), physics=physics())
if __name__ == '__main__': build(); print(len(written), 'files')
