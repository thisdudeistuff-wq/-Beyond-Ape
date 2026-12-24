"""What the monsters carry: the Skulk's blade, and the Goliath's hook and chain. Modelled and painted here, in Unity's own space, along their own up."""
import numpy as np
from PIL import Image
from ub import *
from levels import shader
from machines import Form
import pieces as PC, textures as X
F = None

# ================================================================================================ painted surfaces
def cloud(w, h, cells, seed, octaves=4, stretch=(1, 1)):
    """Soft noise from 0 to 1 that repeats at the borders."""
    r = np.random.default_rng(seed); o = np.zeros((h, w)); a = 1.
    for k in range(octaves):
        cx, cy = max(1, int(cells * 2 ** k / stretch[0])), max(1, int(cells * 2 ** k * h / w / stretch[1])); g = r.random((cy, cx)); y, x = (np.arange(h) + .5) / h * cy, (np.arange(w) + .5) / w * cx; i, j = y.astype(int), x.astype(int); fy, fx = y - i, x - j; fy, fx = (fy * fy * (3 - 2 * fy))[:, None], (fx * fx * (3 - 2 * fx))[None]
        A, B, C_, D = (g[np.ix_((i + p) % cy, (j + q) % cx)] for p, q in ((0, 0), (0, 1), (1, 0), (1, 1))); o += a * ((A * (1 - fx) + B * fx) * (1 - fy) + (C_ * (1 - fx) + D * fx) * fy); a *= .5
    return (o - o.min()) / (o.max() - o.min())
def scratches(w, h, n, seed, ang, length, wrap=1):
    from PIL import ImageDraw
    im = Image.new('L', (w * 2, h * 2), 0); d = ImageDraw.Draw(im); r = np.random.default_rng(seed)
    for _ in range(n):
        a = ang[0] + r.normal() * ang[1]; l = r.uniform(*length) * 2; x, y = r.random() * w * 2, r.random() * h * 2; v = int(r.uniform(60, 255)); e = (np.cos(a) * l, np.sin(a) * l)
        for ox in (-2 * w, 0, 2 * w) if wrap else (0,):
            for oy in (-2 * h, 0, 2 * h) if wrap else (0,): d.line((x + ox, y + oy, x + e[0] + ox, y + e[1] + oy), fill=v, width=int(r.integers(1, 4)))
    return np.asarray(im.resize((w, h), Image.LANCZOS), 'f8') / 255
def normals(H, k):
    """A height picture, in pixels, as a normal map."""
    dy, dx = (np.roll(H, -1, 0) - np.roll(H, 1, 0)) / 2 * k, (np.roll(H, -1, 1) - np.roll(H, 1, 1)) / 2 * k; n = np.stack([-dx, dy, np.ones_like(H)], -1); return n / np.linalg.norm(n, axis=-1, keepdims=True)
def pic(a): return Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('u1'))
def surface(name, col, H, depth, ao, rough, metal, wrap=0):
    """Colour, relief and finish of one surface, saved as the three pictures every material here has."""
    d = f'{X.T}/Arms/{name}'; c = PC.put(pic(col), d + 'Color', wrap=wrap, aniso=4, android=50); n = PC.put(pic(normals(H, depth) * .5 + .5), d + 'Normal', wrap=wrap, aniso=4, android=49, kind='normal'); m = PC.put(pic(np.stack([ao, rough, metal], -1)), d + 'Mask', wrap=wrap, aniso=2, android=51, kind='data'); return dict(_BaseMap=tex(c), _BumpMap=tex(n), _MaskMap=tex(m))
mix = lambda a, b, k: np.asarray(a) * (1 - k[..., None]) + np.asarray(b) * k[..., None]
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def iron():
    """Forged by hand, then left out in the rain."""
    n = 512; big, fine = cloud(n, n, 5, 1), cloud(n, n, 34, 2, 3); dents = cloud(n, n, 9, 3, 2); s = scratches(n, n, 150, 4, (.4, 1.2), (14, 80)); rust = step(.52, .74, big * .7 + fine * .42); worn = step(.60, .82, dents * .8 + fine * .25) * (1 - rust)
    col = mix(mix(mix((.115, .112, .115), (.17, .165, .165), fine), (.30, .125, .055), rust * (.45 + .55 * fine)), (.40, .39, .38), np.clip(worn * .55 + s * .5 * (1 - rust), 0, 1)); H = dents * 5 + fine * 1.4 * (.4 + rust) - s * .8; return surface('Iron', col, H, .9, .72 + .28 * dents, np.clip(.50 + .34 * rust - .20 * worn + .08 * fine, 0, 1), np.clip(.92 - .75 * rust, 0, 1))
def wrap():
    """Strips of hide wound round a handle. One turn is a quarter of the picture."""
    n = 256; y, x = (np.mgrid[0:n, 0:n] + .5) / n; t = (y * 4 + x) % 1; lay = np.minimum(1, np.minimum(t, 1 - t) * 6); g = cloud(n, n, 8, 7, 4); f = cloud(n, n, 40, 8, 2, (6, 1)); col = mix((.050, .026, .016), (.205, .115, .066), np.clip(lay * (.45 + .6 * g), 0, 1)) * (.75 + .5 * f)[..., None]; col = mix(col, (.12, .012, .010), step(.62, .85, cloud(n, n, 4, 9, 3)) * .8); return surface('Wrap', col, lay * 5 + f * 1.2 + g * 1.5, .8, .45 + .55 * lay, .62 + .25 * g, g * 0)
def steel():
    """Left to right from the back of the blade to its edge, bottom to top from the guard to the point."""
    from PIL import ImageDraw
    w, h = 512, 1024; Y, U = np.mgrid[0:h, 0:w]; u, v = (U + .5) / w, 1 - (Y + .5) / h; big, fine = cloud(w, h, 4, 11), cloud(w, h, 30, 12, 3); hammer = cloud(w, h, 10, 13, 2); long = scratches(w, h, 170, 14, (0, .35), (16, 120), 0); grind = scratches(w, h, 900, 15, (.12, .10), (18, 70), 0)
    ground = step(.585, .605, u); groove = np.exp(-((u - .27) / .052) ** 2 * 1.6) * step(.02, .06, v) * (1 - step(.66, .72, v)); rust = step(.50, .78, big * .62 + fine * .34 + .26 * (1 - v) + .20 * groove - .10) * (1 - ground * .75)
    # What it has done, in fives, near the guard.
    im = Image.new('L', (w * 2, h * 2), 0); d = ImageDraw.Draw(im); r = np.random.default_rng(3)
    for k in range(4):
        y0 = 2 * h - 210 - k * 118; [d.line((420 + r.integers(-5, 5), y0 - i * 20 + r.integers(-4, 4), 585 + r.integers(-12, 12), y0 - i * 20 + r.integers(-6, 6)), fill=255, width=7) for i in range(4 if k < 3 else 2)]
        if k < 3: d.line((428, y0 + 12, 578, y0 - 76), fill=255, width=7)
    tally = np.asarray(im.resize((w, h), Image.LANCZOS), 'f8') / 255 * (1 - ground)
    dark = mix((.105, .108, .118), (.185, .188, .200), np.clip(hammer * .7 + fine * .4, 0, 1)); bright = mix((.44, .455, .475), (.70, .715, .735), np.clip(grind * .8 + fine * .35, 0, 1)); col = mix(dark, bright, ground); col = mix(col, (.42, .42, .43), long * .55 * (1 - ground)); col = mix(col, (.235, .092, .040), rust * (.5 + .5 * fine)); col = mix(col, (.36, .35, .34), tally * .7); lip = np.exp(-((u - .985) / .02) ** 2); col = mix(col, (.86, .87, .88), lip * .7); burn = step(.60, .80, cloud(w, h, 5, 17, 3) * .8 + (1 - v) * .2) * .45; col = mix(col, (.055, .012, .012), burn * (1 - ground * .8))
    H = hammer * 7 * (1 - ground) + fine * 1.3 * (.35 + rust) - long * 1.2 - grind * .7 * ground - groove * 13 - tally * 5; return surface('Steel', col, H, .75, np.clip(1 - .35 * groove - .3 * tally, 0, 1), np.clip(mix_(.46, .24, ground) + .36 * rust + .10 * fine + .1 * burn, 0, 1), np.clip(.95 - .8 * rust - .3 * burn, 0, 1), 1)
def mix_(a, b, k): return a * (1 - k) + b * k
# ================================================================================================ shapes
def tube(s, P, r, seg=10, k=.5, up=(1, 0, 0), closed=0):
    """A round bar along a curve, as thick as r says at every point."""
    P = np.asarray(P, 'f8'); n = len(P); r = np.broadcast_to(np.asarray(r, 'f8'), n); T = (np.roll(P, -1, 0) - np.roll(P, 1, 0)) if closed else np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1)[:, None]; L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; a = np.linspace(0, 2 * np.pi, seg + 1); rings = []
    for i in range(n): u = np.asarray(up, 'f8'); u = u - T[i] * (u @ T[i]); u /= np.linalg.norm(u); rings.append(np.cos(a)[:, None] * u + np.sin(a)[:, None] * np.cross(T[i], u))
    idx = list(range(n)) + ([0] if closed else []); L = np.r_[L, L[-1] + np.linalg.norm(P[0] - P[-1])] if closed else L; Q = np.concatenate([P[i] + rings[i] * r[i] for i in idx]); N = np.concatenate([rings[i] for i in idx]); U = np.concatenate([np.c_[a / (2 * np.pi) * max(.15, 2 * np.pi * r.max() / k), np.full(seg + 1, L[j] / k)] for j in range(len(idx))]); w = seg + 1
    I = [t for j in range(len(idx) - 1) for i in range(seg) for t in ((j * w + i, j * w + i + 1, j * w + w + i), (j * w + i + 1, j * w + w + i + 1, j * w + w + i))]; s.tri(Q, N, U, I); return s
def blade_mesh():
    y0, y1, n = .088, .865, 72; y = np.linspace(y0, y1, n); t = (y - y0) / (y1 - y0); back = -.030 - .018 * step(0, .75, t); edge = .034 + .052 * step(.05, .80, t); tip = step(.80, 1, t); back = back + (.050 - back) * np.clip((t - .80) / .20, 0, 1) ** 1.35; edge = edge - (edge - .052) * np.clip((t - .90) / .10, 0, 1) ** 2.2
    for at, d, w in ((.21, .010, .020), (.335, .006, .012), (.47, .015, .024), (.60, .005, .010), (.735, .011, .018)): edge = edge - d * np.clip(1 - abs(t - at) / w, 0, 1)      # it has met bone, and a pipe or two
    saw = (t > .48) & (t < .78); back = back + np.where(saw, .013 * (((t - .48) / .30 * 6) % 1), 0); thick = (.0135 - .0065 * t) * (1 - .55 * tip); bev = edge - (edge - back) * .40; f = Form()
    def strip(a, b, ua, ub, sg):
        for i in range(n - 1):
            q = np.array([a[i], b[i], a[i + 1], b[i + 1]]); m = np.cross(q[1] - q[0], q[2] - q[0]); m = m / max(np.linalg.norm(m), 1e-9); m = m if m @ sg > 0 else -m; f.tri(q, [m] * 4, [(ua, t[i]), (ub, t[i]), (ua, t[i + 1]), (ub, t[i + 1])], [(0, 1, 2), (1, 3, 2)])
    c = lambda x, z: np.c_[x, y, z]; h = thick / 2
    for sg in (-1, 1): strip(c(sg * h, back), c(sg * h, bev), .01, .595, np.array([sg, 0, 0])); strip(c(sg * h, bev), c(sg * h * 0, edge), .605, .99, np.array([sg, 0, .4]))
    strip(c(-h, back), c(h, back), .01, .04, np.array([0, .1, -1])); return f.ref('Blade')
def hilt():
    a = Form(.5).box((0, .084, .002), (.040, .026, .165), .007).box((0, .098, .080), (.026, .050, .022), .006, None).box((0, .098, -.076), (.026, .050, .022), .006).turn((0, -.155, 0), (0, 1, 0), [(0, -.022), (.017, -.020), (.027, -.008), (.028, .006), (.020, .020), (.016, .026), (0, .026)], 14).turn((0, -.118, 0), (0, 1, 0), [(.0175, 0), (.0215, .003), (.0215, .012), (.0175, .015)], 14); g = Form(.12).turn((0, -.132, 0), (0, 1, 0), [(.0165, 0), (.0185, .03), (.0172, .09), (.0190, .15), (.0165, .206)], 14, wide=1)
    ring = [(0, -.190 + .020 * np.cos(q), .020 * np.sin(q)) for q in np.linspace(0, 2 * np.pi, 13)[:-1]]; tube(a, ring, .0042, 6, .3, closed=1); return a.ref('Blade Guard'), g.ref('Blade Grip')
def hook_mesh():
    """Its middle is where it bites. The eye the chain goes through is EYE back from there."""
    q = np.linspace(np.pi, -.42 * np.pi, 22); arc = np.c_[0 * q, .115 * np.sin(q), .115 + .115 * np.cos(q)]; shank = np.c_[np.zeros(6), np.linspace(-.235, -.02, 6), np.zeros(6)]; P = np.r_[shank, arc]; m = len(P); r = np.interp(np.arange(m), [0, 3, 8, 16, m - 5, m - 1], [.021, .023, .030, .031, .024, .001]); f = tube(Form(), P, r, 12, .5); e = P[-5]; d = P[-1] - P[-5]; d /= np.linalg.norm(d); s = np.cross((1, 0, 0), d); s = s if s @ (np.array([0, 0, .115]) - e) > 0 else -s; B = np.array([e + s * .010, e + s * .062 - d * .058]); tube(f, np.linspace(B[0], B[1], 5), np.linspace(.017, .001, 5), 8, .5)
    tube(f, [(.0, -.275 + .040 * np.cos(a), .040 * np.sin(a)) for a in np.linspace(0, 2 * np.pi, 19)[:-1]], .0135, 9, .5, closed=1); f.turn((0, -.236, 0), (0, 1, 0), [(.020, -.004), (.030, 0), (.030, .020), (.022, .026)], 12); return f.ref('Hook')
def loop(half=.050, wide=.031, n=5):
    a = np.linspace(0, np.pi, n); return np.r_[np.c_[wide * np.cos(a), half + wide * np.sin(a), 0 * a], np.c_[wide * np.cos(a + np.pi), -half + wide * np.sin(a + np.pi), 0 * a]]
def link_mesh(): return tube(Form(), loop(), .0125, 4, .3, (0, 0, 1), closed=1).ref('Chain Link')
def coil():
    """Spare chain, wound round and round, hanging by its top."""
    f = Form(); n = 44; q = np.linspace(0, 3 * 2 * np.pi, n + 1); C_ = np.c_[.020 * np.sin(q * .37) + np.linspace(-.05, .05, n + 1), -.19 + (.175 + .02 * np.sin(q * .5)) * np.cos(q), .115 * np.sin(q)]; base = loop()
    for i in range(n): d = C_[i + 1] - C_[i]; l = np.linalg.norm(d); d /= l; s = np.array([1., 0, 0]) - d * d[0]; s /= np.linalg.norm(s); u = np.cross(d, s); s, u = (s, u) if i % 2 else (u, s); p = (C_[i] + C_[i + 1]) / 2 + base[:, :1] * s + base[:, 1:2] * d * (l / .135); tube(f, p, .0115, 4, .3, u, closed=1)
    return f.ref('Spare Chain')
def build():
    """Everything a monster carries: meshes and materials."""
    global F; import machines as MC; keep = MC.F; F = MC.F = MeshFile(f'{BASE}/Art/Meshes/Arms.asset'); m = lambda n, t: material(f'{BASE}/Art/Materials/Arms/{n}.mat', shader('Character'), t, dict(_Rim=.15), dict(_BaseColor=(1, 1, 1, 1), _EmissionColor=(0, 0, 0, 1)))
    r = dict(blade=blade_mesh(), hook=hook_mesh(), link=link_mesh(), coil=coil()); r['guard'], r['grip'] = hilt(); F.save(); MC.F = keep; r.update(steel=m('Steel', steel()), iron=m('Iron', iron()), wrap=m('Wrap', wrap())); return r
