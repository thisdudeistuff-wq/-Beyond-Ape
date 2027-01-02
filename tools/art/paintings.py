"""The hotel's art collection: small oil paintings, painted stroke by stroke. usage: paintings.py [preview.png]

Each picture starts as a flat study, then thousands of short strokes that follow the shapes are laid over it, big ones first.
"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as ndi

def grad(w, h, *stops):
    ys = np.linspace(0, 1, h)[:, None]; k = np.array([s[0] for s in stops]); c = np.array([s[1] for s in stops], 'f4'); return Image.fromarray(np.repeat(np.stack([np.interp(ys, k, c[:, i]) for i in range(3)], -1), w, 1).astype('u1'))
def glow(im, x, y, r, col, a=1.0):
    A = np.asarray(im, 'f4'); yy, xx = np.mgrid[0:A.shape[0], 0:A.shape[1]]; t = np.exp(-((xx - x) ** 2 + (yy - y) ** 2) / (2 * r * r))[..., None] * a; return Image.fromarray(np.clip(A * (1 - t) + np.array(col, 'f4') * t, 0, 255).astype('u1'))
def shade(im, draw, blur):
    """Composite a drawing with soft edges."""
    o = Image.new('RGBA', im.size, (0, 0, 0, 0)); draw(ImageDraw.Draw(o)); return Image.alpha_composite(im.convert('RGBA'), o.filter(ImageFilter.GaussianBlur(blur))).convert('RGB')
def E(d, x, y, rx, ry, c): d.ellipse((x - rx, y - ry, x + rx, y + ry), fill=c)

def strokes(im, seed, sizes=((26, 1500), (13, 5200), (6, 15000), (3, 16000)), wild=.5):
    src = np.asarray(im, 'f4'); h, w = src.shape[:2]; rng = np.random.default_rng(seed); out = Image.fromarray((src * .55 + np.array((58, 44, 30)) * .45).astype('u1')); d = ImageDraw.Draw(out)
    for size, n in sizes:
        b = ndi.gaussian_filter(src, (size * .28, size * .28, 0)); g = ndi.gaussian_filter(src.mean(2), size * .55); gy, gx = np.gradient(g); mag = np.hypot(gx, gy); edge = np.abs(ndi.gaussian_filter(src.mean(2), 1.2) - g)
        for _ in range(n):
            x, y = rng.random() * w, rng.random() * h; i, j = int(y), int(x)
            if size < 10 and edge[i, j] < 2.2 and rng.random() < .75: continue      # small strokes go where there is detail
            a = math.atan2(gx[i, j], -gy[i, j]) if mag[i, j] > .15 else .5 + .7 * math.sin(x / w * 5 + seed) * math.cos(y / h * 4); a += rng.normal() * .28 * wild; l = size * rng.uniform(.9, 2.1); dx, dy = math.cos(a) * l / 2, math.sin(a) * l / 2
            c = b[i, j] * rng.normal(1, .055) + rng.normal(0, 4.5, 3); q = tuple(int(v) for v in np.clip(c, 0, 255)); t = max(1, int(size * .42)); d.line((x - dx, y - dy, x + dx, y + dy), fill=q, width=t)
            if size > 4: r = t / 2; d.ellipse((x - dx - r, y - dy - r, x - dx + r, y - dy + r), fill=q); hi = tuple(int(v) for v in np.clip(c * 1.10 + 5, 0, 255)); d.line((x - dx - dy / l * t * .5, y - dy + dx / l * t * .5, x + dx - dy / l * t * .5, y + dy + dx / l * t * .5), fill=hi, width=1)
    A = np.asarray(out, 'f4'); yy, xx = np.mgrid[0:h, 0:w]; weave = 1 + .018 * np.sin(xx * 2.1) * np.sin(yy * 2.1); v = 1 - .34 * np.clip(np.hypot((xx / w - .5) * 1.25, (yy / h - .5) * 1.25) - .35, 0, 1) ; A = A * (weave * v)[..., None] * np.array((1.02, .985, .90)); return Image.fromarray((np.clip(A / 255, 0, 1) ** .74 * 255).astype('u1'))

def founder(w, h):
    im = glow(grad(w, h, (0, (34, 44, 34)), (.6, (58, 62, 42)), (1, (26, 24, 18))), w * .34, h * .30, w * .34, (122, 108, 66), .8); x = w * .5; k = w / 400
    def body(d):
        d.polygon([(x - 190 * k, h), (x - 168 * k, h * .74), (x - 84 * k, h * .60), (x + 84 * k, h * .60), (x + 168 * k, h * .74), (x + 190 * k, h)], fill=(30, 32, 40, 255)); d.polygon([(x - 46 * k, h * .60), (x + 46 * k, h * .60), (x + 6 * k, h * .92), (x - 6 * k, h * .92)], fill=(214, 206, 184, 255))
        d.polygon([(x - 62 * k, h * .58), (x - 12 * k, h * .80), (x - 40 * k, h * .98), (x - 104 * k, h * .66)], fill=(44, 47, 58, 255)); d.polygon([(x + 62 * k, h * .58), (x + 12 * k, h * .80), (x + 40 * k, h * .98), (x + 104 * k, h * .66)], fill=(22, 23, 30, 255)); d.polygon([(x - 26 * k, h * .625), (x + 26 * k, h * .665), (x + 26 * k, h * .625), (x - 26 * k, h * .665)], fill=(132, 26, 28, 255))
    im = shade(im, body, 1.4); y = h * .39
    def head(d):
        E(d, x, y - 26 * k, 88 * k, 104 * k, (38, 28, 22, 255)); E(d, x, y + 20 * k, 96 * k, 82 * k, (42, 31, 24, 255)); E(d, x - 92 * k, y - 6 * k, 20 * k, 26 * k, (74, 50, 38, 255)); E(d, x + 92 * k, y - 6 * k, 20 * k, 26 * k, (46, 32, 25, 255)); E(d, x - 4 * k, y + 6 * k, 66 * k, 60 * k, (92, 66, 50, 255)); E(d, x, y + 48 * k, 58 * k, 42 * k, (112, 82, 62, 255))
    im = shade(im, head, 3)
    def face(d):
        d.chord((x - 74 * k, y - 60 * k, x + 74 * k, y + 14 * k), 185, 355, fill=(36, 26, 20, 255))
        for s in (-1, 1): E(d, x + s * 28 * k, y - 8 * k, 14 * k, 8 * k, (30, 20, 16, 255)); E(d, x + s * 28 * k, y - 8 * k, 7 * k, 6 * k, (176, 116, 44, 255)); E(d, x + s * 28 * k, y - 8 * k, 3 * k, 3.4 * k, (8, 6, 5, 255)); E(d, x + s * 28 * k - 3 * k, y - 11 * k, 2 * k, 2 * k, (246, 240, 220, 255)); E(d, x + s * 13 * k, y + 26 * k, 8 * k, 6 * k, (26, 17, 14, 255))
        d.arc((x - 40 * k, y + 36 * k, x + 40 * k, y + 66 * k), 15, 165, fill=(40, 25, 20, 255), width=int(4 * k))
    im = shade(im, face, .8); return glow(im, x - 50 * k, y - 26 * k, 34 * k, (150, 118, 88), .28)
def guest(w, h):      # a sitter whose face the painter could never finish
    im = glow(grad(w, h, (0, (52, 30, 24)), (.7, (74, 44, 30)), (1, (30, 18, 14))), w * .62, h * .30, w * .30, (142, 92, 52), .7); x = w * .5; k = w / 400
    def body(d): d.polygon([(x - 150 * k, h), (x - 120 * k, h * .72), (x - 40 * k, h * .56), (x + 40 * k, h * .56), (x + 120 * k, h * .72), (x + 150 * k, h)], fill=(18, 17, 20, 255)); d.polygon([(x - 20 * k, h * .40), (x + 20 * k, h * .40), (x + 26 * k, h * .60), (x - 26 * k, h * .60)], fill=(178, 150, 122, 255)); d.arc((x - 60 * k, h * .48, x + 60 * k, h * .68), 20, 160, fill=(206, 198, 176, 255), width=int(9 * k))
    im = shade(im, body, 2)
    def head(d): E(d, x, h * .30, 60 * k, 88 * k, (28, 20, 18, 255)); E(d, x, h * .325, 45 * k, 68 * k, (196, 168, 138, 255)); E(d, x + 16 * k, h * .33, 30 * k, 62 * k, (164, 132, 104, 255))
    im = shade(im, head, 3); A = np.asarray(im, 'f4').copy(); y0, y1, x0, x1 = int(h * .22), int(h * .42), int(x - 46 * k), int(x + 46 * k); P = A[y0:y1, x0:x1]; q = np.arange(P.shape[1]); s = (np.sin(np.arange(P.shape[0]) / 5.5) * 13 * k).astype(int)
    for r in range(P.shape[0]): P[r] = P[r][np.clip(q + s[r], 0, P.shape[1] - 1)]
    A[y0:y1, x0:x1] = ndi.gaussian_filter(P, (1.5, 13, 0)); return Image.fromarray(A.astype('u1'))
def canopy(w, h):
    im = glow(grad(w, h, (0, (196, 212, 208)), (.5, (120, 140, 112)), (1, (58, 52, 34))), w * .5, h * .12, w * .34, (246, 244, 214), .8); rng = np.random.default_rng(3); x = w * .5
    def trunk(d):
        d.polygon([(x - w * .13, h * .92), (x - w * .05, h * .55), (x - w * .04, h * .26), (x + w * .04, h * .26), (x + w * .06, h * .55), (x + w * .15, h * .92)], fill=(66, 44, 30, 255))
        for a, y, l in ((-.9, .42, .34), (.8, .38, .36), (-.5, .33, .28), (.45, .30, .26), (-1.2, .5, .26), (1.15, .5, .28)): d.line((x, h * y, x + math.sin(a) * w * l, h * y - math.cos(a) * h * l * .7), fill=(60, 41, 28, 255), width=int(w * .03))
    im = shade(im, trunk, 1.6)
    def leaves(d):
        for _ in range(620): a = rng.uniform(0, 6.283); r = rng.random() ** .5; c = rng.random(); lx, ly = x + math.cos(a) * r * w * .47, h * .29 + math.sin(a) * r * h * .25; l = 1 - (ly / h) * 1.2; E(d, lx, ly, w * rng.uniform(.015, .036), w * rng.uniform(.010, .024), (int(28 + 78 * c * l), int(62 + 88 * c * l + 14 * l), int(30 + 30 * c), 255))
    im = shade(im, leaves, .8)
    def base(d): E(d, x, h * .93, w * .36, h * .055, (134, 128, 112, 255)); E(d, x, h * .915, w * .33, h * .040, (52, 62, 34, 255)); [d.line((x + o * w, h * .18, x + o * w + 3, h * .88), fill=(48, 56, 34, 255), width=2) for o in (-.22, .19, .31)]
    return shade(im, base, 1)
def doorway(w, h):    # a door standing open in the sea
    im = glow(grad(w, h, (0, (58, 70, 88)), (.36, (190, 128, 92)), (.50, (238, 190, 124)), (.52, (92, 100, 106)), (1, (20, 34, 44))), w * .5, h * .46, w * .20, (255, 226, 164), .9); x = w * .5
    def door(d): d.rectangle((x - w * .070, h * .17, x + w * .070, h * .66), fill=(52, 32, 22, 255)); d.rectangle((x - w * .052, h * .20, x + w * .052, h * .66), fill=(255, 226, 138, 255)); d.polygon([(x + w * .052, h * .20), (x + w * .140, h * .15), (x + w * .140, h * .71), (x + w * .052, h * .66)], fill=(128, 34, 26, 255)); d.polygon([(x - w * .052, h * .66), (x + w * .052, h * .66), (x + w * .16, h), (x - w * .16, h)], fill=(250, 206, 112, 165))
    im = shade(im, door, 1.2); rng = np.random.default_rng(8)
    def waves(d):
        for _ in range(170): t = rng.random() ** .7; y = h * (.54 + .46 * t); l = w * (.02 + .09 * t); cx = rng.random() * w; c = (222, 178, 118, 200) if abs(cx - x) < w * (.05 + .11 * t) else (74, 96, 106, 210) if rng.random() < .5 else (14, 26, 36, 200); d.line((cx - l, y, cx + l, y), fill=c, width=max(1, int(1 + 3 * t)))
    return shade(im, waves, .8)
def bananas(w, h):
    im = glow(grad(w, h, (0, (42, 32, 26)), (.60, (78, 52, 34)), (.62, (112, 70, 40)), (1, (62, 36, 22))), w * .26, h * .40, w * .22, (190, 132, 66), .7); k = w / 500
    def bowl(d):
        E(d, w * .56, h * .84, 150 * k, 15 * k, (34, 20, 14, 220)); d.chord((w * .56 - 132 * k, h * .46, w * .56 + 132 * k, h * .84), 0, 180, fill=(66, 98, 104, 255)); d.chord((w * .56 - 122 * k, h * .47, w * .56 + 60 * k, h * .82), 20, 180, fill=(104, 142, 144, 255)); E(d, w * .56, h * .65, 132 * k, 17 * k, (38, 58, 62, 255))
    im = shade(im, bowl, 1.2)
    def fruit(d):
        for i, (a0, a1, dy, c) in enumerate(((198, 330, 32, (196, 138, 26)), (204, 322, 48, (232, 178, 44)), (210, 314, 64, (248, 208, 78)))): d.arc((w * .56 - 120 * k, h * .34 + dy * k, w * .56 + 116 * k, h * .92 + dy * k), a0, a1, fill=(*c, 255), width=int(27 * k))
        E(d, w * .56 + 92 * k, h * .61, 32 * k, 31 * k, (146, 34, 28, 255)); E(d, w * .56 + 84 * k, h * .585, 10 * k, 8 * k, (228, 138, 110, 255)); d.rectangle((w * .20 - 13 * k, h * .42, w * .20 + 13 * k, h * .78), fill=(226, 214, 184, 255)); E(d, w * .20, h * .79, 40 * k, 10 * k, (150, 108, 48, 255)); E(d, w * .20, h * .355, 8 * k, 21 * k, (255, 224, 140, 255))
    im = shade(im, fruit, 1.2); return glow(im, w * .20, h * .355, 26 * k, (255, 236, 176), .8)
def hallway(w, h):
    im = grad(w, h, (0, (206, 186, 118)), (1, (118, 88, 34))); x, y = w * .5, h * .5
    def rooms(d):
        n = 11
        for i in range(n):
            s, s2 = 1 / (1 + i * .55), 1 / (1 + (i + 1) * .55); f = i / (n - 1); a, b, a2, b2 = w * .62 * s, h * .62 * s, w * .62 * s2, h * .62 * s2; m = lambda c, z: tuple(int(p + (q - p) * f) for p, q in zip(c, z)) + (255,)
            d.polygon([(x - a, y - b), (x + a, y - b), (x + a2, y - b2), (x - a2, y - b2)], fill=m((214, 198, 142), (56, 42, 18))); d.polygon([(x - a, y + b), (x + a, y + b), (x + a2, y + b2), (x - a2, y + b2)], fill=m((142, 104, 44), (30, 21, 9))); d.polygon([(x - a, y - b), (x - a2, y - b2), (x - a2, y + b2), (x - a, y + b)], fill=m((216, 174, 74), (48, 35, 13))); d.polygon([(x + a, y - b), (x + a2, y - b2), (x + a2, y + b2), (x + a, y + b)], fill=m((184, 144, 56), (38, 27, 10)))
            if i % 2 == 0: d.polygon([(x - a * .2, y - b * .93), (x + a * .2, y - b * .93), (x + a2 * .2, y - b2 * 1.02), (x - a2 * .2, y - b2 * 1.02)], fill=(255, 250, 222, 255))
        k = h / 900; E(d, x + 4 * k, y - 34 * k, 9 * k, 14 * k, (8, 6, 4, 255)); d.line((x + 4 * k, y - 26 * k, x + 4 * k, y + 22 * k), fill=(8, 6, 4, 255), width=int(13 * k)); [d.line((x + 4 * k, y - 14 * k, x + 4 * k + s * 19 * k, y + 32 * k), fill=(8, 6, 4, 255), width=max(2, int(5 * k))) or d.line((x + 4 * k, y + 18 * k, x + 4 * k + s * 9 * k, y + 56 * k), fill=(8, 6, 4, 255), width=max(2, int(6 * k))) for s in (-1, 1)]
    return shade(im, rooms, 1)
ART = dict(founder=(founder, 400, 512, 11), guest=(guest, 400, 512, 12), canopy=(canopy, 400, 512, 13), doorway=(doorway, 512, 380, 14), bananas=(bananas, 512, 380, 15), hallway=(hallway, 346, 512, 16))
def run(im, seed, lo=.45, far=.30):
    """Wet paint: below a line that wavers, every column of the picture has slid down the canvas by its own amount."""
    A = np.asarray(im, 'f4'); h, w = A.shape[:2]; rng = np.random.default_rng(seed); n = ndi.gaussian_filter1d(rng.normal(0, 1, w), 2.2, mode='wrap') * 2.6 + ndi.gaussian_filter1d(rng.normal(0, 1, w), 16, mode='wrap') * 5; n = np.clip(n * .5 + .35, 0, 1.3) * far * h; y = np.arange(h)[:, None]; top = (lo + .10 * np.sin(np.arange(w) / w * 9 + seed)) * h; t = np.clip((y - top) / (h - top), 0, 1); src = y - n * t ** .8; src = np.clip(src, 0, h - 1).astype(int); B = A[src, np.arange(w)]
    edge = np.abs(np.roll(n, 1) - n) / h * 9; return Image.fromarray(np.clip(B * (1 - np.clip(edge, 0, .5) * t)[..., None], 0, 255).astype('u1'))
def widow(w, h):      # she sat for it once. The painter says that she still does
    im = glow(grad(w, h, (0, (20, 18, 17)), (.6, (40, 33, 27)), (1, (10, 9, 9))), w * .5, h * .34, w * .38, (74, 66, 54), .8); x = w * .5; k = w / 400
    def body(d): d.polygon([(x - 150 * k, h), (x - 128 * k, h * .76), (x - 54 * k, h * .62), (x + 54 * k, h * .62), (x + 128 * k, h * .76), (x + 150 * k, h)], fill=(9, 9, 11, 255)); E(d, x, h * .36, 92 * k, 128 * k, (7, 7, 8, 255)); d.polygon([(x - 92 * k, h * .36), (x + 92 * k, h * .36), (x + 112 * k, h * .84), (x - 112 * k, h * .84)], fill=(7, 7, 8, 255))
    im = shade(im, body, 2.5)
    def head(d): d.polygon([(x - 20 * k, h * .46), (x + 20 * k, h * .46), (x + 30 * k, h * .66), (x - 30 * k, h * .66)], fill=(150, 142, 128, 255)); E(d, x, h * .365, 55 * k, 82 * k, (206, 200, 186, 255)); E(d, x + 20 * k, h * .38, 34 * k, 72 * k, (160, 152, 138, 255))
    im = shade(im, head, 3)
    def face(d):
        for s in (-1, 1): E(d, x + s * 23 * k, h * .352, 17 * k, 14 * k, (10, 8, 8, 255)); [d.line((x + s * (23 + q) * k, h * .36, x + s * (25 + q * 1.4) * k, h * (.44 + .05 * ((q * 7) % 3))), fill=(12, 10, 10, 255), width=int(4 * k)) for q in (-8, 0, 7)]
        E(d, x, h * .452, 20 * k, 9 * k, (8, 6, 6, 255)); [d.line((x + q * k, h * .452, x + q * 1.2 * k, h * (.50 + .03 * ((q * 5) % 4))), fill=(10, 8, 8, 255), width=int(5 * k)) for q in (-14, -5, 4, 13)]; d.line((x, h * .36, x - 5 * k, h * .41, x + 4 * k, h * .415), fill=(112, 104, 92, 255), width=int(3 * k))
    im = shade(im, face, 1.0); return shade(im, lambda d: [E(d, x + s * 23 * k, h * .352, 4.5 * k, 4.5 * k, (250, 248, 240, 255)) for s in (-1, 1)], .8)
def sack(w, h):      # the one who did the slaughtering, in his good apron
    im = glow(grad(w, h, (0, (30, 22, 16)), (.7, (52, 34, 22)), (1, (18, 10, 8))), w * .42, h * .26, w * .34, (112, 74, 42), .6); x = w * .5; k = w / 400
    def body(d): d.polygon([(x - 196 * k, h), (x - 182 * k, h * .66), (x - 96 * k, h * .53), (x + 96 * k, h * .53), (x + 182 * k, h * .66), (x + 196 * k, h)], fill=(34, 40, 38, 255)); d.polygon([(x - 78 * k, h * .60), (x + 78 * k, h * .60), (x + 116 * k, h), (x - 116 * k, h)], fill=(136, 122, 96, 255)); [E(d, x + q * 31 * k, h * (.74 + .07 * (q * q % 3)), 24 * k, 40 * k, (92, 14, 10, 235)) for q in (-2, -1, 0, 1, 2)]
    im = shade(im, body, 2)
    def head(d): E(d, x, h * .36, 72 * k, 104 * k, (150, 126, 88, 255)); E(d, x + 22 * k, h * .38, 50 * k, 92 * k, (112, 90, 60, 255)); d.polygon([(x - 44 * k, h * .50), (x + 44 * k, h * .50), (x + 66 * k, h * .58), (x - 66 * k, h * .58)], fill=(104, 84, 56, 255))
    im = shade(im, head, 2.4)
    def face(d): [E(d, x + s * 27 * k, h * .342, 16 * k, 18 * k, (4, 3, 3, 255)) for s in (-1, 1)]; d.line((x - 2 * k, h * .20, x + 3 * k, h * .33), fill=(50, 36, 22, 255), width=int(4 * k)); [d.line((x - 11 * k, h * (.215 + .022 * i), x + 11 * k, h * (.222 + .022 * i)), fill=(44, 30, 18, 255), width=int(3 * k)) for i in range(6)]; d.line((x - 34 * k, h * .435, x + 34 * k, h * .438), fill=(34, 20, 12, 255), width=int(5 * k)); [d.line((x + q * 9 * k, h * .422, x + q * 9 * k, h * .452), fill=(34, 20, 12, 255), width=int(3 * k)) for q in range(-3, 4)]
    return shade(im, face, .8)
def kin(w, h):      # the whole family, on the day before. Somebody has been over the faces with a thumb
    im = glow(grad(w, h, (0, (36, 34, 26)), (.55, (64, 54, 38)), (1, (22, 16, 12))), w * .5, h * .2, w * .4, (96, 84, 58), .6); k = w / 560; who = ((.14, .46, 1.0), (.31, .36, 1.12), (.50, .58, .78), (.68, .34, 1.14), (.86, .50, .92))
    def rows(d):
        for a, y, s in who: x = w * a; y *= h; d.polygon([(x - 54 * k * s, h), (x - 48 * k * s, y + 92 * k * s), (x - 16 * k * s, y + 48 * k * s), (x + 16 * k * s, y + 48 * k * s), (x + 48 * k * s, y + 92 * k * s), (x + 54 * k * s, h)], fill=(20, 18, 20, 255) if s < 1.1 else (28, 22, 20, 255)); E(d, x, y, 31 * k * s, 44 * k * s, (176, 156, 124, 255)); d.pieslice((x - 35 * k * s, y - 52 * k * s, x + 35 * k * s, y + 30 * k * s), 180, 360, fill=(22, 17, 14, 255))
    im = shade(im, rows, 1.8); A = np.asarray(im, 'f4').copy(); rng = np.random.default_rng(5)
    for a, y, s in who:
        cx, cy, rx, ry = w * a, y * h, 36 * k * s, 42 * k * s; yy, xx = np.mgrid[0:h, 0:w]; an = rng.uniform(.5, 2.4); u = (xx - cx) * math.cos(an) + (yy - cy) * math.sin(an); v = -(xx - cx) * math.sin(an) + (yy - cy) * math.cos(an); m = np.clip(1.5 - np.hypot(u / (rx * 1.25), v / (ry * .75)) * 1.5, 0, 1)[..., None]; B = ndi.gaussian_filter(np.roll(A, (int(14 * k), int(20 * k)), (0, 1)), (3, 14, 0)); st = np.sin(v / (3.2 * k))[..., None] * 16; A = A * (1 - m) + (B * .55 + st) * m
    return Image.fromarray(np.clip(A, 0, 255).astype('u1'))
def reach(w, h):      # a door at the end of a red passage, and an arm that is longer than the passage
    im = glow(grad(w, h, (0, (26, 5, 4)), (.5, (92, 18, 9)), (1, (20, 4, 4))), w * .5, h * .42, w * .30, (210, 62, 22), .85); x = w * .5; k = w / 400
    def hall(d): [d.line((0, h * a, x - 52 * k, h * b), fill=(24, 5, 4, 255), width=int(7 * k)) or d.line((w, h * a, x + 52 * k, h * b), fill=(24, 5, 4, 255), width=int(7 * k)) for a, b in ((.0, .22), (.30, .34), (.72, .56), (1.0, .68))]; d.rectangle((x - 52 * k, h * .20, x + 52 * k, h * .68), fill=(6, 2, 2, 255))
    im = shade(im, hall, 2)
    def him(d): E(d, x, h * .30, 20 * k, 29 * k, (8, 3, 3, 255)); d.polygon([(x - 26 * k, h * .36), (x + 26 * k, h * .36), (x + 15 * k, h * .68), (x - 15 * k, h * .68)], fill=(8, 3, 3, 255)); d.line((x + 22 * k, h * .38, x + 84 * k, h * .50, x + 112 * k, h * .78, x + 88 * k, h * .96), fill=(7, 2, 2, 255), width=int(15 * k), joint='curve'); [d.line((x + 88 * k, h * .94, x + (88 + q * 17) * k, h * 1.03), fill=(7, 2, 2, 255), width=int(6 * k)) for q in (-2, -1, 0, 1, 2)]; d.line((x - 22 * k, h * .38, x - 38 * k, h * .54), fill=(8, 3, 3, 255), width=int(11 * k))
    im = shade(im, him, 1.6); return shade(im, lambda d: [E(d, x + s * 7 * k, h * .295, 2.6 * k, 2.6 * k, (255, 190, 120, 255)) for s in (-1, 1)], .7)
def howl(w, h):      # a face that ran out of face
    im = glow(grad(w, h, (0, (18, 24, 44)), (.5, (70, 30, 26)), (1, (14, 8, 10))), w * .5, h * .4, w * .36, (150, 96, 44), .7); x = w * .5; k = w / 400
    def head(d): E(d, x, h * .40, 96 * k, 150 * k, (196, 160, 116, 255)); E(d, x + 34 * k, h * .42, 62 * k, 130 * k, (142, 92, 66, 255)); d.polygon([(x - 70 * k, h * .62), (x + 70 * k, h * .62), (x + 150 * k, h), (x - 150 * k, h)], fill=(30, 20, 28, 255))
    im = shade(im, head, 5)
    def face(d): E(d, x - 38 * k, h * .33, 23 * k, 31 * k, (10, 6, 8, 255)); E(d, x + 40 * k, h * .345, 21 * k, 36 * k, (10, 6, 8, 255)); E(d, x + 2 * k, h * .53, 31 * k, 66 * k, (12, 5, 7, 255)); E(d, x + 2 * k, h * .55, 20 * k, 46 * k, (72, 10, 10, 255))
    return shade(im, face, 2)
def crooked(w, h):      # the house, seen from the road. One window is lit, and it has never been the same one
    im = glow(grad(w, h, (0, (18, 24, 27)), (.6, (62, 68, 60)), (1, (16, 16, 13))), w * .3, h * .2, w * .16, (176, 178, 150), .7); x = w * .52; k = w / 560
    def house(d): d.polygon([(x - 120 * k, h * .84), (x - 132 * k, h * .44), (x - 70 * k, h * .20), (x - 10 * k, h * .42), (x + 6 * k, h * .10), (x + 56 * k, h * .08), (x + 74 * k, h * .40), (x + 140 * k, h * .46), (x + 124 * k, h * .84)], fill=(10, 10, 11, 255)); d.rectangle((x - 30 * k, h * .14, x - 12 * k, h * .34), fill=(9, 9, 10, 255)); d.polygon([(0, h * .84), (w, h * .80), (w, h), (0, h)], fill=(12, 12, 9, 255)); [d.line((w * a, h * .88, w * (a + .03), h * .40, w * (a + b), h * .18), fill=(9, 9, 9, 255), width=int(7 * k)) for a, b in ((.08, .10), (.93, -.08))]
    im = shade(im, house, 1.4); return glow(shade(im, lambda d: (d.rectangle((x + 20 * k, h * .20, x + 42 * k, h * .30), fill=(224, 62, 18, 255)), d.line((x + 31 * k, h * .21, x + 31 * k, h * .30), fill=(6, 4, 4, 255), width=int(7 * k))), .9), x + 31 * k, h * .25, 26 * k, (200, 52, 16), .45)
def wet(f, seed, lo=.45, far=.30): return lambda w, h: run(f(w, h), seed, lo, far)
ART.update(widow=(widow, 400, 512, 21), sack=(sack, 400, 512, 22), kin=(kin, 512, 380, 23), reach=(reach, 400, 512, 24), howl=(howl, 400, 512, 25), crooked=(crooked, 512, 380, 26))
WET = {k: (wet(ART[k][0], i * 7 + 3, lo, far), *ART[k][1:3], 31 + i) for i, (k, lo, far) in enumerate((('widow', .50, .34), ('kin', .34, .42), ('howl', .40, .40), ('reach', .52, .30), ('founder', .36, .44), ('crooked', .40, .36)))}; ART.update({f'{k}_wet': v for k, v in WET.items()})
def picture(name, folder):
    p = os.path.join(folder, f'paint_{name}.jpg')
    if not os.path.exists(p): f, w, h, seed = ART[name]; os.makedirs(folder, exist_ok=True); strokes(f(w, h), seed).save(p, quality=95)
    return p
if __name__ == '__main__':
    o = Image.new('RGB', (1300, 1040), (30, 30, 30)); x = y = 0
    for n, (f, w, h, s) in ART.items():
        im = strokes(f(w, h), s)
        if x + w > 1300: x, y = 0, 520
        o.paste(im, (x, y)); x += w + 8
    o.save(sys.argv[1])
