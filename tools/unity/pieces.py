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
    P_ = lambda *q: [(x * Q, y * Q) for x, y in q]; B_ = lambda *v: [x * Q for x in v]
    # ---- what a monster does with its hands, and with what it carries
    im, d = new(); d.ellipse(B_(36, 58, 92, 116), fill=255); [sweep(d, q, (9, 7.5, 3.4)) for q in ([(44, 74), (16, 46), (36, 18)], [(56, 64), (42, 26), (60, 6)], [(72, 64), (80, 26), (72, 8)], [(84, 74), (108, 44), (92, 22)], [(88, 96), (120, 86), (116, 56)])]; done('IconGrab', im)
    im, d = new(); d.ellipse(B_(6, 78, 48, 120), fill=255); sweep(d, [(40, 66), (62, -2), (100, 62)], (2.5, 7, 9)); d.polygon(P_((80, 56), (122, 50), (106, 94)), fill=255); [sweep(d, q, (.8, 3.2, .8)) for q in ([(56, 112), (66, 104), (72, 90)], [(70, 122), (84, 112), (90, 98)])]; done('IconThrow', im)
    im, d = new(); d.rounded_rectangle(B_(26, 40, 88, 104), 13 * Q, fill=255); [d.rounded_rectangle(B_(76, y, 100, y + 15), 6 * Q, fill=255) for y in (40, 56, 72, 88)]; [d.line(P_((62, y), (101, y)), fill=0, width=3 * Q) for y in (55.5, 71.5, 87.5)]; d.rounded_rectangle(B_(38, 82, 74, 98), 8 * Q, fill=0); d.rounded_rectangle(B_(41, 85, 78, 95), 5 * Q, fill=255); [sweep(d, [(a, b), ((a + e) / 2, (b + f) / 2), (e, f)], (1, 4, 1)) for a, b, e, f in ((104, 34), (122, 18)) and [(104, 32, 122, 14), (108, 72, 127, 72), (104, 112, 122, 126)]]; [sweep(d, [(2, y), (12, y), (20, y)], (.8, 3.6, 2.4)) for y in (54, 72, 90)]; done('IconPunch', im)
    im, d = new(); d.polygon(P_((36, 80), (48, 92), (116, 32), (124, 4), (96, 12)), fill=255); d.line(P_((46, 80), (108, 20)), fill=0, width=int(2.6 * Q)); d.polygon(P_((22, 70), (30, 62), (66, 98), (58, 106)), fill=255); d.polygon(P_((38, 82), (46, 90), (22, 114), (14, 106)), fill=255); d.ellipse(B_(5, 101, 25, 121), fill=255); done('IconBlade', im)
    im, d = new(); d.pieslice(B_(-14, -8, 122, 128), 278, 60, fill=255); d.pieslice(B_(-30, -14, 104, 120), 260, 80, fill=0); sweep(d, [(16, 116), (92, 104), (112, 22)], (.8, 6, .8)); [d.polygon(P_((x, y - 15 * k), (x + 8 * k, y + 2 * k), (x - 8 * k, y + 2 * k)), fill=255) or d.ellipse(B_(x - 8 * k, y - 6 * k, x + 8 * k, y + 10 * k), fill=255) for x, y, k in ((34, 48, 1.25), (58, 76, .9), (18, 82, .8))]; done('IconCut', im)
    im, d = new(); d.pieslice([v * Q for v in (16, -34, 112, 62)], 0, 180, fill=255); d.pieslice([v * Q for v in (16, -34, 112, 118)], 0, 180, fill=255); d.rectangle([v * Q for v in (0, 0, 128, 14)], fill=0); [d.ellipse([v * Q for v in b], fill=0) for b in ((30, 34, 56, 54), (72, 34, 98, 54))]; [sweep(d, q, (1, 5, 1), 0) for q in ([(44, 84), (64, 100), (84, 84)], )]; d.line([(q[0] * Q, q[1] * Q) for q in ((84, 12), (74, 30), (90, 58), (78, 76), (88, 104))], fill=0, width=5 * Q, joint='curve'); done('IconMask', im)
    # ---- the party games: two hands in the air, a traffic light, a flame over a wave, something with a burning fuse, and a die
    im, d = new(); [(d.ellipse(B_(x - 17, 8, x + 17, 44), fill=255), sweep(d, [(x, 34), (x + s * 4, 78), (64 + s * 14, 118)], (8, 9, 12))) for x, s in ((26, -1), (102, 1))]; d.ellipse(B_(47, 44, 81, 82), fill=255); d.pieslice(B_(40, 84, 88, 156), 180, 360, fill=255); done('IconHands', im)
    im, d = new(); d.rounded_rectangle(B_(36, 4, 92, 124), 18 * Q, fill=255); [d.ellipse(B_(49, y - 15, 79, y + 15), fill=0) for y in (27, 64, 101)]; d.ellipse(B_(53, 16, 75, 38), fill=255); [d.polygon(P_((36 if s < 0 else 92, y), (36 + s * 20 if s < 0 else 92 + 20, y), (36 if s < 0 else 92, y + 22)), fill=255) for s in (-1, 1) for y in (18, 55)]; done('IconLight', im)
    im, d = new(); d.ellipse(B_(34, 34, 94, 98), fill=255); d.polygon(P_((36, 58), (44, 34), (62, 2), (70, 26), (82, 22), (92, 54)), fill=255); d.ellipse(B_(50, 56, 78, 94), fill=0); d.polygon(P_((51, 70), (64, 42), (77, 70)), fill=0); [d.pieslice(B_(x, 92, x + 44, 136), 180, 360, fill=255) for x in (-8, 24, 56, 88)]; d.rectangle(B_(0, 114, 128, 126), fill=255); done('IconLava', im)
    im, d = new(); d.ellipse(B_(10, 40, 92, 122), fill=255); d.polygon(P_((62, 44), (76, 30), (92, 46), (78, 60)), fill=255); sweep(d, [(82, 38), (92, 14), (108, 24)], (3.4, 3.4, 3.4)); [d.line(P_((108 + 7 * a, 24 + 7 * b), (108 + 17 * a, 24 + 17 * b)), fill=255, width=4 * Q) for a, b in ((1, 0), (0, -1), (.7, -.7), (.7, .7), (0, 1), (-.7, -.7))]; d.ellipse(B_(24, 56, 48, 78), fill=0); d.ellipse(B_(28, 60, 54, 84), fill=255); done('IconPotato', im)
    im, d = new(); d.rounded_rectangle(B_(14, 14, 114, 114), 20 * Q, fill=255); [d.ellipse(B_(x - 10, y - 10, x + 10, y + 10), fill=0) for x, y in ((38, 38), (90, 38), (64, 64), (38, 90), (90, 90))]; done('IconDie', im)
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
    for f, n in (('lobby', 'MapLobby'), ('sanctuary', 'MapSanctuary'), ('harvest', 'MapHollowHarvest'), ('hunt1', 'HuntOne'), ('hunt2', 'HuntTwo'), ('hunt3', 'HuntInfection'), ('hunt4', 'HuntShapeshifter'), ('beast1', 'BeastHowler'), ('beast2', 'BeastSkulk')): put(Image.open(f'{here}/{f}.jpg'), f'{UI}/Pictures/{n}', wrap=1, aniso=2, android=49, sprite=True)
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
def bed(L, w, x, z):
    """How much water stands over each of these places: the highest ground under the surface, read from what players stand on."""
    P, I, _, _ = L.col(); T = P[I]; y = w['y']; N = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); lo, hi = T.min(1), T.max(1); ok = (np.abs(N[:, 1]) > .25 * np.linalg.norm(N, axis=1)) & (hi[:, 0] > x.min() - 1) & (lo[:, 0] < x.max() + 1) & (hi[:, 2] > z.min() - 1) & (lo[:, 2] < z.max() + 1) & (lo[:, 1] < y + .5); g = np.full(x.shape, y - 4.)
    for a, b, c in T[ok]:
        d = (b[0] - a[0]) * (c[2] - a[2]) - (c[0] - a[0]) * (b[2] - a[2])
        if abs(d) < 1e-9: continue
        u = ((x - a[0]) * (c[2] - a[2]) - (c[0] - a[0]) * (z - a[2])) / d; v = ((b[0] - a[0]) * (z - a[2]) - (x - a[0]) * (b[2] - a[2])) / d; q = (u > -1e-4) & (v > -1e-4) & (u + v < 1.0001); h = a[1] + u * (b[1] - a[1]) + v * (c[1] - a[1]); q &= h < y + .5; g[q] = np.maximum(g[q], h[q])
    return np.clip(y - g, 0, 4)
def grid(F, name, w, d, n, m, basin=False, deep=None):
    """A flat sheet of water that knows how deep it is under every corner (red, 1 is four metres). In a round basin the square is drawn in to a disc."""
    x, z = np.meshgrid(np.linspace(-w / 2, w / 2, n + 1), np.linspace(-d / 2, d / 2, m + 1))
    if basin: a, c = x / w * 2, z / d * 2; x, z = 1.015 * x * np.sqrt(1 - c * c / 2), 1.015 * z * np.sqrt(1 - a * a / 2)
    P = np.stack([x, x * 0, z], -1).reshape(-1, 3); I = []; k = deep(x, z) if deep else np.full(x.shape, .02); C = np.zeros((len(P), 4), 'u1'); C[:, 0] = np.clip(np.round(k.reshape(-1) / 4 * 255), 0, 255); C[:, 3] = 255
    for j in range(m):
        for i in range(n): a = j * (n + 1) + i; b = a + n + 1; I += [a, b, a + 1, a + 1, b, b + 1]
    return F.add(name, {POS: (F32, P, 0), NRM: (F32, np.tile([0, 1., 0], (len(P), 1)), 0), COL: (UN8, C, 0)}, I)
def dome(F, n=40, m=14):
    """The night sky: a dome of radius 60, seen from inside. The shader puts it as far away as can be."""
    P, I = [], []
    for j in range(m + 1):
        a = np.pi * (.5 + .08 - .58 * j / m)
        for i in range(n): b = 2 * np.pi * i / n; P.append([60 * np.sin(a) * np.cos(b), 60 * np.cos(a), 60 * np.sin(a) * np.sin(b)])
    for j in range(m):
        for i in range(n): a, b = j * n + i, j * n + (i + 1) % n; I += [a, b, a + n, b, b + n, a + n]
    P = np.array(P); return flat(F, 'Sky Dome', P, -P / 60, np.zeros((len(P), 2)), I)
def shapes():
    d = json.load(open(PICS + '/shapes.json')); F = MeshFile(f'{G}/Shapes.asset'); r = {}
    q = [[-.5, -.5, 0], [.5, -.5, 0], [-.5, .5, 0], [.5, .5, 0]]; u = [[0, 0], [1, 0], [0, 1], [1, 1]]
    r['wall'] = flat(F, 'Wall Quad', q, [[0, 0, -1]] * 4, u, [0, 2, 1, 1, 2, 3], readable=1)                                     # seen from -Z, like Unity's UI
    r['floor'] = flat(F, 'Floor Quad', [[a, 0, b] for a, b, _ in q], [[0, 1, 0]] * 4, u, [0, 2, 1, 1, 2, 3])                    # seen from above
    r['foot'] = flat(F, 'Standing Quad', [[a, b + .5, 0] for a, b, _ in q], [[0, 0, -1]] * 4, u, [0, 2, 1, 1, 2, 3])            # pivot at its feet
    red = [255, 70, 14, 255]; e = np.array([[c + a * .085, b * .085, .03] for c in (-.0407, .0407) for a, b, _ in q])
    r['eyes'] = F.add('Eyeshine', {POS: (F32, e, 0), NRM: (F32, np.tile([0, 0, 1.], (8, 1)), 0), COL: (UN8, np.tile(red, (8, 1)), 0), UV0: (F32, np.array(u * 2, 'f8'), 0)}, [0, 1, 2, 1, 3, 2, 4, 5, 6, 5, 7, 6])          # two points of light, seen from the front
    r['warm'] = F.add('Warm Quad', {POS: (F32, np.array([[a, 0, b] for a, b, _ in q], 'f8'), 0), NRM: (F32, np.tile([0, 1., 0], (4, 1)), 0), COL: (UN8, np.tile([255, 120, 34, 120], (4, 1)), 0), UV0: (F32, np.array(u, 'f8'), 0)}, [0, 2, 1, 1, 2, 3])
    n, m = 24, 16; P, I = [], []                                                                                                 # a ball seen from inside
    for j in range(m + 1):
        for i in range(n): a, b = np.pi * j / m, 2 * np.pi * i / n; P.append([.6 * np.sin(a) * np.cos(b), .6 * np.cos(a), .6 * np.sin(a) * np.sin(b)])
    for j in range(m):
        for i in range(n): a, b = j * n + i, j * n + (i + 1) % n; I += [a, a + n, b, b, a + n, b + n]
    r['ball'] = flat(F, 'Veil Ball', P, -np.array(P) / .6, np.zeros((len(P), 2)), I); r['caps'] = from_web(F, 'Keycaps', d['caps'], readable=1); r['leaf'] = {k: from_web(F, f'Lift Door {LEVELS[k]}', v) for k, v in d['leaf'].items()}; w = {**d['leaf']['baths']}; w['p'] = [q * (1.93 / 1.97 if i % 3 == 0 else 1) for i, q in enumerate(w['p'])]; r['leaf']['sanctuary'] = r['leaf']['harvest'] = from_web(F, 'Lift Door Sanctuary', w); r['sky'] = dome(F)
    r['water'] = {}
    for k in LEVELS:
        L = Lvl(k)
        for i, w in enumerate(L.h['water']):
            sx, sz = w['x1'] - w['x0'], w['z1'] - w['z0']; one = w['kind'] == 'puddle'; n, m = (1, 1) if one else [int(np.clip(round(v / .42), 12, 48)) for v in (sx, sz)]; cx, cz = (w['x0'] + w['x1']) / 2, L.D - (w['z0'] + w['z1']) / 2
            r['water'][k, i] = grid(F, f'Water {LEVELS[k]} {i + 1}', sx, sz, n, m, w['kind'] == 'pond', None if one else lambda x, z, w=w, cx=cx, cz=cz: bed(L, w, x + cx, z + cz))
    F.save(); return r, d

SIDES = [((0, 0, -1), (1, 0, 0), (0, 1, 0)), ((1, 0, 0), (0, 0, 1), (0, 1, 0)), ((0, 0, 1), (-1, 0, 0), (0, 1, 0)), ((-1, 0, 0), (0, 0, -1), (0, 1, 0)), ((0, 1, 0), (1, 0, 0), (0, 0, 1)), ((0, -1, 0), (1, 0, 0), (0, 0, -1))]
def loading():
    """The places you can stand in while the game loads. Returns {map: (shell mesh, shell material, figure material, header)}."""
    F = MeshFile(f'{G}/LoadingRooms.asset'); r = {}
    for k, U in LEVELS.items():
        at = next((d for d in (f'{WEB}/load', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'loading')) if os.path.exists(f'{d}/{k}.bin')), None)      # the farm only exists in this game, so its place is kept with the generator
        if not at: continue
        b = open(f'{at}/{k}.bin', 'rb').read(); n = struct.unpack('<I', b[:4])[0]; h = json.loads(b[4:4 + n]); o = 4 + n; nv = sum(s[0] for s in h['sides']); ni = sum(s[1] for s in h['sides']); src = np.frombuffer(b, '<u2', nv * 3, o).reshape(-1, 3).astype('f8'); tri = np.frombuffer(b, '<u2', ni, o + nv * 6).astype('i8'); P, R, C, I = [], [], [], []; v = t = 0
        for s, (f, rt, up) in enumerate(SIDES):
            f, rt, up = map(np.array, (f, rt, up)); c, l = h['sides'][s]; q = src[v:v + c]; a, e = q[:, 0] / h['n'] * 2 - 1, q[:, 1] / h['n'] * 2 - 1; D = f + a[:, None] * rt + e[:, None] * up; D = D / np.linalg.norm(D, axis=1)[:, None] * (h['near'] / np.maximum(1e-4, q[:, 2] / 65535))[:, None]; w = D @ f
            P.append(D * [1, 1, -1]); R.append(np.c_[.5 * a * w / h['k'], .5 * e * w / h['k'], w]); C.append(np.tile([s % 3 + .5, 1.5 - s // 3], (c, 1))); I.append(tri[t:t + l] + v); v += c; t += l
        P, R, C = map(np.concatenate, (P, R, C)); I = np.concatenate(I).reshape(-1, 3)[:, ::-1]; mesh = F.add(U, {POS: (F32, P, 0), UV0: (F32, R, 0), UV1: (F32, C, 0)}, I)
        room = put(Image.open(f'{at}/{k}.webp'), f'{T}/Loading/{U}', quality=93, mips=0, wrap=1, aniso=1, android=50); who = put(Image.open(f'{at}/{k}_who.webp'), f'{T}/Loading/{U}Figure', wrap=1, aniso=1, android=48, png=True)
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
    r['bead'] = material(f'{M}/Effects/Blood.mat', shader('Particle'), dict(_BaseMap=tex(put(shape(np.clip((1 - d) * 7, 0, 1)), f'{T}/Effects/Bead', wrap=1, aniso=1, android=48, png=True))), dict(_Additive=0, _Gain=1, _Bead=1)); return r

def stains():
    """Sixteen shapes that blood can take, four by four, as one mask: how much is there (edge at a quarter), then how thick it lies.
    Row by row from the top: splashes and a pool; streaks that go to the right; stains that run down a wall; specks, a left hand, a smear.
    Everything liquid is built from distances to rounded drops that flow into each other, so it has the crisp raised edge and the level top of a real one."""
    n = 512; g = np.mgrid[0:n, 0:n].astype('f8'); y, x = g[0] / n * 2 - 1, g[1] / n * 2 - 1; r = np.random.default_rng(23); z = np.full((n, n), -9.0); cells = []
    def noise(f, seed): q = np.random.default_rng(seed).random((f + 3, f + 3)); im = Image.fromarray((q * 255).astype('u1')).resize((n + 200, n + 200), Image.BICUBIC); return np.asarray(im)[60:60 + n, 60:60 + n] / 255.0 - .5
    wob = [(noise(5, 40 + k) * .5 + noise(11, 60 + k) * .3 + noise(31, 80 + k) * .13, noise(5, 140 + k) * .5 + noise(11, 160 + k) * .3 + noise(31, 180 + k) * .13) for k in range(16)]
    def blob(f, cx, cy, a, b=None, turn=0, k=0, w=.16): dx, dy = x - cx + wob[k][0] * w, y - cy + wob[k][1] * w; c, s_ = np.cos(turn), np.sin(turn); u, v = (dx * c + dy * s_) / a, (-dx * s_ + dy * c) / (b or a); return np.maximum(f, 1 - np.sqrt(u * u + v * v))
    def join(a, b, k): h = np.maximum(k - np.abs(a - b), 0) / k; return np.maximum(a, b) + h * h * k * .25
    def tear(f, cx, cy, r0, r1, dx=1., dy=0., l=0., k=.004, w=.03, c=0):        # a drop, or a drawn-out one: round where it is, thinner the further it was carried
        m = max(r0, r1) + .07 + k; x0, x1 = sorted((cx, cx + dx * l)); y0, y1 = sorted((cy, cy + dy * l)); a, b = (max(0, int((v - m + 1) / 2 * n)) for v in (y0, x0)); e, d = (min(n, int((v + m + 1) / 2 * n) + 1) for v in (y1, x1))
        if e <= a or d <= b: return f
        s_ = np.s_[a:e, b:d]; px, py = x[s_] - cx + wob[c][0][s_] * w, y[s_] - cy + wob[c][1][s_] * w; t = np.clip((px * dx + py * dy) / max(l, 1e-6), 0, 1) if l > 0 else 0.; f = f.copy(); f[s_] = join(f[s_], r0 + (r1 - r0) * t - np.hypot(px - dx * l * t, py - dy * l * t), k); return f
    def few(lo, hi, p=4.): return lo + (hi - lo) * r.random() ** p              # many small ones, hardly any big ones
    def body(f, R, m, k, sx=1., sy=1., at=(0, 0)):                              # what lies in the middle: lobes that have run together
        f = tear(f, *at, R * .72 * min(sx, sy), 0, k=.10, w=.30, c=k)
        for i in range(m): a = (i + r.random() * .7) / m * 6.283; d = R * r.uniform(.42, .74); f = tear(f, at[0] + np.cos(a) * d * sx, at[1] + np.sin(a) * d * sy, R * r.uniform(.20, .46) * min(sx, sy) ** .5, 0, k=.09, w=.30, c=k)
        return f
    def rays(f, R, m, k, far=1.):                                               # it reaches out in arms, and each arm lets go of its last drops
        for i in range(m):
            a = (i + r.random() * .9) / m * 6.283; c, s_ = np.cos(a), np.sin(a); l = R * few(.25, .95, 1.6) * far; w = r.uniform(.012, .034); f = tear(f, c * R * .72, s_ * R * .72, w * 1.7, w * .55, c, s_, l + R * .2, k=.05, w=.03, c=k); d = R * .92 + l
            for q in range(r.integers(1, 5)): d += r.uniform(.025, .09); w *= r.uniform(.60, .95); f = tear(f, c * d, s_ * d, w * 1.15, w * .4, c, s_, w * r.uniform(.4, 3.2), c=k); d += w * 2
        return f
    def fine(f, m, r0, r1, big, k, at=(0, 0)):                                  # and all round it the fine ones, drawn out the way they flew
        for _ in range(m):
            a = r.random() * 6.283; d = r0 + (r1 - r0) * r.random() ** 1.25; s_ = few(.0045, big) * (1.1 - d * .45); c, q = np.cos(a), np.sin(a); f = tear(f, at[0] + c * d, at[1] + q * d, s_, s_ * .45, c, q, s_ * r.uniform(0, 1 + 3.5 * d), w=.012, c=k)
        return f
    cells.append(fine(rays(body(z, .30, 9, 0), .30, 15, 0), 170, .32, .95, .040, 0)); cells.append(fine(rays(body(z, .23, 8, 1, 1.25, .9), .25, 19, 1, 1.25), 210, .26, .95, .034, 1)); cells.append(fine(rays(body(z, .44, 11, 2), .44, 12, 2, .7), 120, .48, .94, .030, 2)); cells.append(fine(body(body(z, .60, 12, 3), .34, 6, 3, at=(.36, .26)), 60, .74, .93, .020, 3))
    for q in range(4):                                                          # thrown: thick where it hit first, then longer and thinner drops
        k = 4 + q; wide, m, head = ((.15, 120, .17), (.07, 80, .12), (.27, 170, .10), (.05, 54, .20))[q]; f = body(z, head, 7, k, 1.5, .8, (-.66, 0))
        for _ in range(int(9 + 40 * wide)): a = r.normal() * wide * .7; c, s_ = np.cos(a), np.sin(a); w = r.uniform(.010, .030); f = tear(f, -.62, a * .2, w * 1.5, w * .35, c, s_, head + few(.15, 1.05, 1.5), k=.03, w=.03, c=k)
        for _ in range(m): d = .25 + r.random() ** .9 * 1.28; a = r.normal() * wide; s_ = few(.0045, .034, 3) * (1.15 - d * .4); c, e = np.cos(a), np.sin(a); f = tear(f, -.68 + c * d, e * d, s_, s_ * .3, c, e, s_ * r.uniform(1.5, 3 + d * 5), w=.012, c=k)
        cells.append(f)
    for q in range(4):                                                          # it runs down a wall: the body of it high up, the runs below, each with a bead at its foot
        k = 8 + q; a, b, m, lo, hi = ((.42, .20, 15, .25, 1.28), (.26, .24, 9, .3, 1.32), (.56, .15, 20, .15, .95), (.20, .17, 7, .45, 1.38))[q]; f = body(z, max(a, b) * .9, 9, k, min(1, a / b) if a < b else 1, min(1, b / a) * 1.2, (0, -.55)); f = fine(f, 90, .15, .75, .022, k, (0, -.45))
        for _ in range(m): cx = r.uniform(-.88, .88) * a; l = few(lo, hi, 1.7) * (1 - abs(cx) * .6); w = r.uniform(.007, .019); f = tear(f, cx, -.56, w * 1.5, w * .9, r.normal() * .012, 1., l, k=.05, w=.035, c=k); f = tear(f, cx, -.56 + l - w, w * 1.7, w * 1.25, 0, 1., w * 2, k=.02, w=.035, c=k)
        cells.append(f)
    cells.append(fine(z, 300, .0, .95, .036, 12)); f = body(z, .11, 5, 13); cells.append(fine(rays(f, .11, 9, 13, 2.2), 130, .1, .85, .034, 13)); wet = len(cells)
    f = blob(z, -.02, .36, .40, .36, .15, 14, .10); f = blob(f, .04, .10, .38, .20, 0, 14, .08)             # a left hand: thumb to the right, fingers up
    for bx, by, tx, ty, w in ((-.30, .02, -.50, -.50, .085), (-.12, -.06, -.20, -.76, .095), (.07, -.06, .10, -.80, .097), (.25, -.01, .39, -.62, .092), (.36, .36, .74, .08, .105)):
        for u in np.linspace(.12, 1, 9): f = blob(f, bx + (tx - bx) * u, by + (ty - by) * u, w * (1.05 if u > .9 else .92), None, 0, 14, .035)
    f = np.where(noise(34, 700) + noise(80, 701) * .7 > .27, np.minimum(f, -.02), f); hands = [f]
    f = z                                                                       # dragged: it lies in lines, ragged at both ends, some of which give out early
    for i in range(74): cy = r.normal() * .21; e = 1 - min(1, abs(cy) / .62); a = -.86 + (1 - e) * .5 * r.random() + r.random() ** 2 * .45; l = r.uniform(.25, 1.55) * (.35 + .65 * e); w = r.uniform(.005, .028); f = tear(f, a, cy, w * 1.1, w * .2, np.cos(cy * .15), np.sin(cy * .15), min(l, .9 - a), k=.02, w=.06, c=15)
    hands.append(np.where(noise(60, 900) * (x + 1) * .5 + noise(130, 901) * (x + .9) * .4 > .13, np.minimum(f, -.02), f))
    cells += hands; out = np.zeros((n * 4, n * 4))
    for i, f in enumerate(cells):
        level = noise(7, 520 + i) * .30 + noise(19, 500 + i) * .10
        if i < wet or i == 15: edge = np.clip(.25 + f / .0135 * .25, 0, .5); thick = np.clip((1 - np.exp(-np.maximum(f, 0) / .030)) * (.80 + level), 0, 1)   # the edge stands up steeply, and then it lies level
        else: edge = np.clip(.25 + f * 5.5, 0, .5); thick = np.clip(f * 1.5 + level * 1.5, 0, 1)
        a = edge + (edge >= .5) * thick * .5; rim = np.clip((1 - np.maximum(np.abs(x), np.abs(y))) * 14, 0, 1); out[i // 4 * n:(i // 4 + 1) * n, i % 4 * n:(i % 4 + 1) * n] = a * rim
    return shape(out)
def gore():
    """Where blood shows first on fur and skin, and where last. It repeats, and every brightness covers the same amount."""
    n = 512; r = np.random.default_rng(77); a = np.zeros((n, n))
    for f, w in ((4, 1.), (9, .8), (19, .5), (43, .32), (97, .20)): q = r.random((f, f)); im = Image.fromarray((np.tile(q, (3, 3)) * 255).astype('u1')).resize((n * 3, n * 3), Image.BICUBIC); a += (np.asarray(im)[n:2 * n, n:2 * n] / 255.0 - .5) * w
    y, x = np.mgrid[0:n, 0:n]
    for _ in range(420): cx, cy = r.random(2) * n; s_ = 1.6 + r.random() ** 5 * 13; t = r.normal() * .5; dx, dy = (x - cx + n / 2) % n - n / 2, (y - cy + n / 2) % n - n / 2; u, v = dx * np.cos(t) - dy * np.sin(t), dx * np.sin(t) + dy * np.cos(t); a = np.maximum(a, a + 1.5 * np.clip(1.15 - np.hypot(u, v / np.where(v > 0, 1 + r.random() * 2.4, 1)) / s_, 0, .6))   # specks, some of which have started to run
    o = np.argsort(np.argsort(a, axis=None)).reshape(n, n) / (n * n - 1.0); return Image.fromarray(np.dstack([np.round(o * 255).astype('u1')] * 3), 'RGB')
def flow():
    """Blood running down, as seen from straight on. It repeats. Red: how thick it is, with every value covering the same area. Green, blue: which way its surface leans, to the side and down."""
    n = 512; r = np.random.default_rng(91); a = np.zeros((n, n)); y, x = np.mgrid[0:n, 0:n].astype('f8')
    def noise(fx, fy): q = np.tile(r.random((fy, fx)), (3, 3)); im = Image.fromarray((q * 255).astype('u1')).resize((n * 3, n * 3), Image.BICUBIC); return np.asarray(im)[n:2 * n, n:2 * n] / 255.0 - .5
    bend = noise(3, 4) * 46 + noise(6, 9) * 16                              # the runs wander a little on their way
    def bent(q): i = (x + bend) % n; k = i.astype(int) % n; t = i - np.floor(i); j = y.astype(int); return q[j, k] * (1 - t) + q[j, (k + 1) % n] * t
    for fx, fy, w in ((5, 2, .9), (12, 2, 1.), (25, 3, .62), (52, 7, .22)): a += bent(noise(fx, fy)) * w
    for _ in range(54):                                                     # fat drops on their way down: round in front, a long thin tail behind
        cx, cy = r.random(2) * n; w = 5 + r.random() ** 2 * 13; l = w * r.uniform(5, 13); dx, dy = (x + bend - cx + n / 2) % n - n / 2, (y - cy + n * .75) % n - n * .75; u = np.where(dy > 0, dy / w, -dy / l); taper = np.where(dy > 0, 1, np.clip(1 + dy / l, .12, 1)); q = np.sqrt(np.clip(1 - (dx / (w * taper)) ** 2 - u ** 2, 0, 1)); a = np.where(q > 0, np.maximum(a, a * .5 + .85 * q), a)
    q = np.exp(-2 * (np.pi * 1.6 * np.fft.fftfreq(n)) ** 2); a = np.fft.ifft2(np.fft.fft2(a) * q * q[:, None]).real; o = np.argsort(np.argsort(a, axis=None)).reshape(n, n) / (n * n - 1.0)
    gx, gy = (np.roll(o, -1, 1) - np.roll(o, 1, 1)) * 5.5, (np.roll(o, -1, 0) - np.roll(o, 1, 0)) * 5.5; return Image.fromarray(np.round(np.clip(np.dstack([o, gx + .5, gy + .5]), 0, 1) * 255).astype('u1'), 'RGB')
def materials():
    """Single materials. Colours marked [HDR] in a shader are plain light; all others go through screen()."""
    r = {}; E = M + '/Effects/'
    r['shadow'] = material(E + 'ContactShadow.mat', shader('ContactShadow'), floats=dict(_Strength=.55)); r['deskshadow'] = material(E + 'DeskShadow.mat', shader('ContactShadow'), floats=dict(_Strength=.62)); r['veil'] = material(E + 'Veil.mat', shader('Veil'), floats=dict(_Vignette=0, _Fade=0, _Hurt=0, _Spirit=0, _Beast=0, _Spatter=0)); r['overlay'] = material(f'{M}/UI/Overlay.mat', shader('Overlay')); r['mirror'] = material(f'{M}/Lobby/Mirror.mat', shader('Mirror'), dict(_MacroMap=tex(X.find(T + '/Surfaces/Macro'))), dict(_Live=0)); r['tone'] = material(E + 'TonePad.mat', shader('TonePad'), floats=dict(_Glow=.12, _Dots=1), colors=dict(_Tint=(1, 1, 1, 1)))
    leg = tex(put(Image.open(PICS + '/legends.png'), f'{T}/Characters/Keycaps', wrap=1, aniso=8, android=48)); r['caps'] = material(f'{M}/Characters/Keycaps.mat', shader('Character'), dict(_BaseMap=leg), dict(_RoughnessOffset=-.537, _MetallicOffset=-1), dict(_BaseColor=(1, 1, 1, 1), _EmissionColor=(0, 0, 0, 1)))
    r['splat'] = material(E + 'Splat.mat', shader('Splat'), dict(_BaseMap=tex(put(stains(), f'{T}/Effects/Stains', wrap=1, aniso=4, android=50, png=True))), dict(_Shine=1), dict(_Color=(.46, .021, .017, 1), _Dry=(.27, .060, .040, 1))); r['sense'] = material(E + 'Sense.mat', shader('Sense'), colors=dict(_Color=(1.4, .05, .02, 1)))
    s = tex(put(Image.open(PICS + '/scrawls.png'), f'{T}/Characters/Scrawls', wrap=1, aniso=6, android=48)); r['scrawl'] = material(f'{M}/Props/Scrawl.mat', shader('Character'), dict(_BaseMap=s), dict(_MetallicOffset=-1, _AlphaBlend=1, _SrcBlend=5, _DstBlend=10, _ZWrite=0), dict(_BaseColor=(1, 1, 1, 1), _EmissionColor=(0, 0, 0, 1)), keywords=['_ALPHABLEND'], queue=2960)
    r['sky'] = material(E + 'NightSky.mat', shader('Sky'), dict(_MacroMap=tex(X.find(T + '/Surfaces/Macro'))), dict(_Strength=1, _Trees=.10), dict(_Moon=(.42, .62, .66, .030), _MoonColor=(.95, .98, 1, 1), _High=(.05, .08, .14, 1), _Low=(.12, .16, .22, 1)))
    r['fogsky'] = material(E + 'FogSky.mat', shader('Sky'), dict(_MacroMap=tex(X.find(T + '/Surfaces/Macro'))), dict(_Strength=1, _Trees=.10, _Veil=1), dict(_Moon=(-.423, .698, .550, .034), _MoonColor=(.95, .98, 1, 1), _High=(.05, .08, .14, 1), _Low=(.12, .16, .22, 1)))
    r['door'] = material(f'{M}/Props/LiftDoor.mat', shader('Character'), tex3(T + '/Surfaces/PaintMetal'), dict(_RoughnessOffset=-.1, _MetallicOffset=.35), dict(_BaseColor=screen((.78, .8, .79)), _EmissionColor=(0, 0, 0, 1)))
    # what it looks like where it is thin and where it is deep, how high it waves, how much a metre hides, how much light dances on the floor, foam
    look = dict(blood=('3c0503', '0e0101', .26, 7.0, .02, .0), puddle=('1d1a0c', '070603', .22, 5, 0, 0), dark=('0a2a30', '010a0c', .7, 1.5, .35, .25), lake=('123034', '020b0e', .85, 1.1, .45, .35), pond=('1c3a28', '040d08', .3, 1.5, .3, .35)); look = {('sandbox', 'pool'): ('35a8ac', '0a5562', .8, .20, .9, .2), ('sandbox', 'pond'): ('2c7a62', '08301f', .55, .75, .9, .8), **{(k, n): v for n, v in look.items() for k in LEVELS if (k, n) != ('sandbox', 'pond')}}; r['water'] = {}
    for k, U in LEVELS.items():
        L = Lvl(k); h = L.h; g = h['probes']; B = L.a(g['o'], 'u1', g['nx'] * g['nz'] * len(g['ys']) * 18).reshape(-1, 18)[::7, 6:9] / 255.0; B = B[B.sum(1) >= .02]; light = (B ** 2).mean(0) * h['lmScale'] if len(B) else np.zeros(3)
        air = L.a(g['o'], 'u1', g['nx'] * g['nz'] * len(g['ys']) * 18).reshape(len(g['ys']), g['nz'], g['nx'], 18)[..., 6:9] / 255.0; st = g['step']
        for i, w in enumerate(h['water']):
            box = air[:3, int(w['z0'] / st):max(int(w['z0'] / st) + 1, int(w['z1'] / st)), int(w['x0'] / st):max(int(w['x0'] / st) + 1, int(w['x1'] / st))].reshape(3, -1, 3); own = max(((q ** 2).mean(0) for q in box), key=sum) * h['lmScale']; light = own if own.sum() > .02 else light      # each water has the light of its own room
            s, d, a, b, c, f = look.get((k, w['kind']), ('2c746a', '0a3f3b', .7, .40, .85, .35)); r['water'][k, i] = material(f'{M}/{U}/Water{X.pascal(w["kind"])}{i + 1}.mat', shader('Water'), floats=dict(_Waves=a, _Murk=b, _Dance=c, _Foam=f), colors=dict(_Shallow=hexc(s), _Deep=hexc(d), _RoomLight=list(light * ((.55, .06, .05) if w['kind'] == 'blood' else 1))))
    return r
def physics():
    """PhysicsMaterials for the few things that move by themselves."""
    r = {}
    for n, f, b in (('Item', .62, .12), ('Bouncy', .5, .85), ('Slick', 0, 0)):
        p = f'{BASE}/Settings/Physics/{n}.physicMaterial'; write(p, HEAD + f'--- !u!134 &13400000\nPhysicsMaterial:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_Name: {n}\n  serializedVersion: 2\n  m_DynamicFriction: {f}\n  m_StaticFriction: {f}\n  m_Bounciness: {b}\n  m_FrictionCombine: {2 if n == "Slick" else 0}\n  m_BounceCombine: {3 if n == "Bouncy" else 2 if n == "Slick" else 0}\n'); meta_native(p, 13400000); r[n] = Ref(13400000, guid(p), 2)
    return r
def build(): signs(); sprites(); s, d = shapes(); return dict(shapes=s, data=d, loading=loading(), particles=particles(), mats=materials(), physics=physics())
if __name__ == '__main__': build(); print(len(written), 'files')
