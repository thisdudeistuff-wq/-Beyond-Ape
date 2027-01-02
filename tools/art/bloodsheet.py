"""Blood for the floors and walls of the Unity maps: a sheet of 4 x 4 pictures with colour, bumps and gloss. Thin blood is bright, thick blood is nearly black, and both shine.
usage: bloodsheet.py   writes tools/unity/pictures/blood_c.png, blood_n.jpg and blood_r.jpg"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi
BLOOD = {n: (i % 4, i // 4) for i, n in enumerate(('b_pool0', 'b_pool1', 'b_pool2', 'b_drops', 'b_splat0', 'b_splat1', 'b_spray', 'b_mist', 'b_run0', 'b_run1', 'b_run2', 'b_hand0', 'b_smear0', 'b_smear1', 'b_hand1', 'b_hands'))}
LIKE = dict(stain0=('b_pool0', 'b_pool1', 'b_pool2', 'b_splat0', 'b_splat1'), stain1=('b_pool1',), stain2=('b_pool2',), drip0=('b_run0', 'b_run1'), drip1=('b_run1', 'b_run0'), hand0=('b_hand0',), hand1=('b_hand1',), smear0=('b_smear0',), smear1=('b_smear1',), puddle=('b_pool0',))
def bloody(cell, tint, i=0):
    """The marks that were meant as blood (a red tint on a brown stain) -> a picture of blood, and how old it is: 1 is wet and red, .5 is brown and dull."""
    if cell in BLOOD or cell not in LIKE or tint[0] < 2.5 * max(tint[1], tint[2]): return cell, tint
    a = min(1, .42 + tint[0] * .55); k = LIKE[cell]; return k[i * 7 % len(k)], (a, a * .92, a * .90)
S = 512; Q = 2; N = S * Q; M = N / 2      # drawn twice as large, then made smaller
def sm(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def noise(f, seed, o=3):
    r = np.random.default_rng(seed); z = np.zeros((N, N), 'f4'); w = 0
    for k in range(o): g = r.random((f * 2 ** k + 3,) * 2).astype('f4'); n = ndi.zoom(g, N / (f * 2 ** k), order=3)[:N, :N]; z += n * .5 ** k; w += .5 ** k
    return z / w
def sheet(): im = Image.new('L', (N, N)); return im, ImageDraw.Draw(im)
def disc(d, x, y, r, ry=None, v=255): ry = ry or r; d.ellipse((x - r, y - ry, x + r, y + ry), fill=v)
def drop(d, x, y, a, l, w):
    """One drop that flew: a round head and a tail that points back to where it came from."""
    for t in np.linspace(0, 1, max(3, int(l / 3))): disc(d, x - math.cos(a) * l * t, y - math.sin(a) * l * t, max(.8, w * (1 - t) ** .8))
def liquid(im, s=9, k=.5, rough=0, seed=0):
    """What surface tension makes of it: blurred, then cut at one height."""
    a = ndi.gaussian_filter(np.asarray(im, 'f4') / 255, s); a = a + (noise(40, seed) - .5) * rough if rough else a; return a - k
def finish(f, thick=34.0, dry=0.0, seed=1):
    """From a shape (above 0 is inside) to colour, cover, height."""
    inside = f > 0; d = ndi.distance_transform_edt(inside).astype('f4'); t = 1 - np.exp(-d / thick); n = noise(18, seed); fine = noise(90, seed + 5, 2); t = np.clip(t * (.72 + .55 * n), 0, 1); h = (1 - np.exp(-d / 9)) * .55 + t * .75
    cover = sm(0, 2.4, d + (f > -.02) * .5) * np.clip(.80 + .5 * t, 0, 1); rim = np.exp(-((d - 3.2) / 2.6) ** 2); gaps = sm(.30, .46, fine * .6 + n * .4 + t * .5 + (1 - dry) * .6); c = np.array((.27, .0105, .008), 'f4') * (1 - t[..., None]) + np.array((.066, .0022, .0022), 'f4') * t[..., None]; c = c * (1 - .42 * rim[..., None] * (1 - t[..., None])) * (.88 + .24 * n[..., None]); return c, cover * gaps, h, .42 - .33 * t + .25 * dry
def pool(seed, big=.80, arms=2, drops=16, warp=.42):
    r = np.random.default_rng(seed); im, d = sheet(); R = M * big
    for _ in range(26): a, q = r.uniform(0, 6.3), R * .62 * math.sqrt(r.random()); disc(d, M + math.cos(a) * q * 1.1, M + math.sin(a) * q * .9, R * r.uniform(.16, .40))
    for _ in range(arms):      # where it found a way to run
        a = r.uniform(0, 6.3); x, y = M + math.cos(a) * R * .7, M + math.sin(a) * R * .7; w = R * r.uniform(.045, .09)
        for _ in range(int(r.uniform(8, 17))): a += r.normal(0, .26); x += math.cos(a) * w * .75; y += math.sin(a) * w * .75; w *= .965; disc(d, x, y, w)
        disc(d, x, y, w * 1.35)
    for _ in range(drops): a, q = r.uniform(0, 6.3), min(M * .92, R * r.uniform(.98, 1.35)); disc(d, M + math.cos(a) * q, M + math.sin(a) * q, r.choice((5, 8, 13, 20, 30)) * r.uniform(.7, 1.2))
    g = np.asarray(im, 'f4'); n1, n2 = (noise(5, seed + 7) - .5) * N * warp, (noise(5, seed + 8) - .5) * N * warp; Y, X = np.mgrid[0:N, 0:N]; im = ndi.map_coordinates(g, [Y + n1, X + n2], order=1, mode='constant'); return finish(liquid(im, 8, .46, .16, seed), 60, 0, seed)
def splat(seed, rays=46, core=.30):
    r = np.random.default_rng(seed); im, d = sheet(); R = M * core; lean = r.uniform(0, 6.3)
    for _ in range(18): a, q = r.uniform(0, 6.3), R * .7 * math.sqrt(r.random()); disc(d, M + math.cos(a) * q, M + math.sin(a) * q, R * r.uniform(.3, .6))
    for _ in range(rays):
        a = r.uniform(0, 6.3); far = R + (M * .95 - R) * r.beta(1.9, 1.7) * (1 + .25 * math.cos(a - lean)); far = min(far, M * .93); w = r.uniform(4, 20); x0 = R * .6
        for t in np.linspace(0, 1, 46):      # a strand that thins out, and the drop at the end of it
            q = x0 + (far - x0) * t; k = w * (1 - t) ** 1.5 * (1 if r.random() > .08 + .5 * t else 0); disc(d, M + math.cos(a) * q, M + math.sin(a) * q, k) if k > 1.2 else None
        drop(d, M + math.cos(a) * far, M + math.sin(a) * far, a, w * r.uniform(1.5, 4), w * r.uniform(.5, 1.0))
    for _ in range(170): a, q = r.uniform(0, 6.3), R + (M * .96 - R) * r.beta(1.3, 1.6); drop(d, M + math.cos(a) * q, M + math.sin(a) * q, a, r.uniform(2, 16), r.uniform(1.5, 5.5))
    return finish(liquid(im, 2.6, .42, .08, seed), 24, 0, seed)
def spray(seed):
    """Flung off something that was swung: rows of drops along a bow, all leaning the same way."""
    r = np.random.default_rng(seed); im, d = sheet()
    for row in range(5):
        y0 = N * (.24 + .13 * row) + r.normal(0, 12); b = r.uniform(.10, .22) * N
        for t in np.sort(r.random(int(46 - row * 5))): x = N * (.04 + .92 * t); y = y0 - b * math.sin(math.pi * t * .9) + r.normal(0, 9); a = math.atan2(-b * math.cos(math.pi * t * .9) * math.pi * .9, N * .92); w = r.choice((3, 5, 8, 12, 17), p=(.3, .28, .22, .14, .06)); drop(d, x, y, a, w * r.uniform(1.5, 5.5), w); [drop(d, x - math.cos(a) * w * 7, y - math.sin(a) * w * 7, a, w, w * .35) for _ in (0,) if r.random() < .4]
    return finish(liquid(im, 2.4, .42, 0, seed), 18, 0, seed)
def mist(seed):
    r = np.random.default_rng(seed); im, d = sheet()
    for _ in range(1500): a, q = r.uniform(0, 6.3), abs(r.normal(0, .36)) * M; w = r.exponential(2.0) + 1.2; disc(d, M + math.cos(a) * min(q, M * .95), M + math.sin(a) * min(q, M * .95), min(w, 15))
    return finish(liquid(im, 1.7, .40, 0, seed), 14, 0, seed)
def drops(seed):
    r = np.random.default_rng(seed); im, d = sheet(); x, y, a = N * .12, N * .5, 0
    for _ in range(40):
        a += r.normal(0, .25); x += N * .020; w = r.choice((6, 11, 19, 30), p=(.3, .35, .25, .1)) * r.uniform(.8, 1.2); yy = y + math.sin(x / N * 5 + seed) * N * .12 + r.normal(0, N * .07); disc(d, x, yy, w)
        for _ in range(int(w / 3)): b = r.uniform(0, 6.3); disc(d, x + math.cos(b) * w * r.uniform(1.3, 1.9), yy + math.sin(b) * w * r.uniform(1.3, 1.9), r.uniform(1.5, 4))
    return finish(liquid(im, 2.8, .45, 0, seed), 22, 0, seed)
def run(seed, heads=7, wide=.5, lip=.16):
    """It hit high up and ran down: thin trails that end in a heavy drop."""
    r = np.random.default_rng(seed); im, d = sheet()
    for _ in range(int(40 * wide + 14)): disc(d, M + r.normal(0, wide * .42) * N * .5, N * (.05 + lip * r.random()), r.uniform(8, 42) * (.6 + wide))
    for _ in range(heads):
        x = M + r.uniform(-wide, wide) * N * .46; l = N * r.uniform(.22, .80); w = r.uniform(5, 15); y = N * .10; end = y + l; s = 0
        while y < end: s += r.normal(0, .10); s *= .9; x += s; y += 4; t = (y - N * .1) / l; disc(d, x, y, w * (1.1 - .55 * t) * (.86 + .14 * math.sin(y * .045 + x)))
        disc(d, x, min(y, N * .95), w * 1.15, w * 1.7)
    for _ in range(26): disc(d, M + r.normal(0, wide * .5) * N * .5, N * r.uniform(.03, .5), r.uniform(1.5, 6))
    g = np.asarray(im, 'f4'); fall = sm(.5, .14, np.arange(N) / N)[:, None]; n1, n2 = (noise(16, seed + 7) - .5) * 90 * fall, (noise(16, seed + 8) - .5) * 90 * fall + (noise(7, seed + 9) - .5) * 26; Y, X = np.mgrid[0:N, 0:N]; im = ndi.map_coordinates(g, [Y + n1, X + n2], order=1, mode='constant'); return finish(liquid(im, 4.4, .45, .12, seed), 22, 0, seed)
def palm(d, x, y, s, a, r, v=255):
    c, q = math.cos(a), math.sin(a); P = lambda u, w: (x + (u * c - w * q) * s, y + (u * q + w * c) * s)
    def oval(u, w, ru, rw, t=0):
        k = 26; pts = [P(u + math.cos(i * 2 * math.pi / k) * ru * math.cos(t) - math.sin(i * 2 * math.pi / k) * rw * math.sin(t), w + math.cos(i * 2 * math.pi / k) * ru * math.sin(t) + math.sin(i * 2 * math.pi / k) * rw * math.cos(t)) for i in range(k)]; d.polygon(pts, fill=v)
    oval(-.11, .33, .16, .24, .12); oval(.13, .30, .17, .23, -.22); oval(.01, .16, .27, .13); oval(.02, .44, .15, .10)
    for i, (x0, y0, b, l, w) in enumerate(((-.21, .05, -.42, .40, .062), (-.07, .00, -.12, .52, .070), (.08, .00, .10, .55, .072), (.22, .06, .34, .47, .066), (.24, .36, 1.05, .40, .078))):
        n = 2 if i == 4 else 3
        for j in range(n): t0, t1 = l * j / n, l * (j + .93) / n; m = (t0 + t1) / 2; oval(x0 + math.sin(b) * m, y0 - math.cos(b) * m, w * r.uniform(.92, 1.1) * (1.12 if j == n - 1 else 1), (t1 - t0) / 2 * 1.16, b)
def hand(seed, slide=0.0, many=1):
    r = np.random.default_rng(seed); im, d = sheet()
    if many > 1: [palm(d, N * (.22 + .28 * (k % 3)) + r.normal(0, 14), N * (.28 + .42 * (k // 3)) + r.normal(0, 20), N * .20, r.normal(0, .45), r, int(r.uniform(150, 255))) for k in range(many)]
    else: palm(d, M, N * (.44 if not slide else .30), N * .42 if not slide else N * .34, r.normal(0, .12), r)
    a = np.asarray(im, 'f4') / 255; g = a.copy()
    if slide: n = int(N * slide); w = np.linspace(1, 0, n) ** 1.3; g = np.maximum(a, ndi.convolve1d(a, w / w.sum() * 2.2, axis=0, origin=-(n // 2) + 1, mode='constant').clip(0, 1) * .80)
    f = ndi.gaussian_filter(g, 2.6) - .36 - (noise(44, seed, 2) - .5) * .62 - (noise(220, seed + 3, 1) - .5) * .24; return finish(f, 20, .55, seed)
def smear(seed):
    """Something heavy was pulled over it. Runs off both ends, so that one follows another without a seam."""
    r = np.random.default_rng(seed); X = (np.arange(N) / N - .5)[None] + (noise(3, seed) - .5) * .05; g = np.zeros((N, N), 'f4')
    for _ in range(90): c, w = r.normal(0, .15), r.uniform(.002, .018); h = r.uniform(.4, 1) * float(sm(.46, .2, abs(c))); z = ndi.gaussian_filter1d(r.random(N * 2), 60)[int(M):int(M) + N]; z = (z - z.min()) / np.ptp(z); g = np.maximum(g, h * np.exp(-((X - c) / w) ** 2) * (.35 + .65 * sm(.1, .5, z))[:, None])
    g = np.maximum(g, .50 * np.exp(-(X / .15) ** 2) * (.15 + 1.2 * noise(11, seed + 1))); c, a, h, q = finish(g - .33 - (noise(120, seed + 2, 2) - .5) * .40, 22, .5, seed); e = np.arange(N) / N; return c, a * (np.minimum(sm(0, .16, e), sm(1, .84, e)))[:, None], h, q
MAKE = dict(b_pool0=lambda: pool(3), b_pool1=lambda: pool(8, .72, 3, 26), b_pool2=lambda: pool(15, .48, 2, 38), b_drops=lambda: drops(4), b_splat0=lambda: splat(5), b_splat1=lambda: splat(12, 70, .20), b_spray=lambda: spray(6), b_mist=lambda: mist(7), b_run0=lambda: run(21, 7, .42), b_run1=lambda: run(22, 4, .22, .12), b_run2=lambda: run(23, 17, .92, .10), b_hand0=lambda: hand(31), b_smear0=lambda: smear(41), b_smear1=lambda: smear(44), b_hand1=lambda: hand(33, .46), b_hands=lambda: hand(37, 0, 6))
def main():
    C = np.zeros((S * 4, S * 4, 4), 'f4'); H = np.zeros((S * 4,) * 2, 'f4'); G = np.zeros((S * 4,) * 2, 'f4') + .5; down = lambda a: a.reshape(S, Q, S, Q, -1).mean((1, 3)); e = np.minimum.reduce([*np.mgrid[0:S, 0:S], S - 1 - np.mgrid[0:S, 0:S][0], S - 1 - np.mgrid[0:S, 0:S][1]])
    for k, (x, y) in BLOOD.items():
        c, a, h, g = MAKE[k](); a = down(a)[..., 0] * sm(1, 10, e); c = down(c); q = (slice(y * S, y * S + S), slice(x * S, x * S + S)); C[q] = np.dstack([c, a]); H[q] = down(h)[..., 0]; G[q] = down(np.broadcast_to(g, (N, N)))[..., 0]
    w = C[..., 3:]; b = np.stack([ndi.gaussian_filter(C[..., i] * w[..., 0], 7) for i in range(3)], -1) / np.maximum(ndi.gaussian_filter(w[..., 0], 7), 1e-3)[..., None]; C[..., :3] = np.where(w > .02, C[..., :3], np.clip(b, 0, 1)); C[..., :3] = np.where(w > 1e-4, C[..., :3], (.35, .02, .015))
    srgb = lambda v: np.where(v <= .0031308, v * 12.92, 1.055 * np.maximum(v, 1e-9) ** (1 / 2.4) - .055); C[..., :3] = srgb(C[..., :3]); H = ndi.gaussian_filter(H, 1.0); gy, gx = np.gradient(H); n = np.dstack([-gx * 5.0, gy * 5.0, np.ones_like(H)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    o = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'unity', 'pictures'); save = lambda a, f, **k: Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('u1')).save(f'{o}/{f}', **k); save(C, 'blood_c.png', optimize=True); save(n * .5 + .5, 'blood_n.jpg', quality=93, subsampling=0); save(np.dstack([np.ones_like(G), np.clip(G, .07, .8), np.zeros_like(G)]), 'blood_r.jpg', quality=90, subsampling=0)
    if len(sys.argv) > 1: bg = np.full((S * 4, S * 4, 3), .42, 'f4'); Image.fromarray((np.clip(C[..., :3] * w + bg * (1 - w), 0, 1)[::2, ::2] * 255).astype('u1')).save(sys.argv[1])
if __name__ == '__main__': main()
