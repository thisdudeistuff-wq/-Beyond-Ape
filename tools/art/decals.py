"""Decal atlas (2048, 8x8 cells of 256): stains, damage, handprints and scrawled messages. usage: decals.py"""
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from common import *
S = 256
CELL = dict(stain0=(0, 0, 1, 1), stain1=(1, 0, 1, 1), stain2=(2, 0, 1, 1), ring=(3, 0, 1, 1), mold0=(4, 0, 1, 1), mold1=(5, 0, 1, 1), crack0=(6, 0, 1, 1), crack1=(7, 0, 1, 1),
            drip0=(0, 1, 1, 1), drip1=(1, 1, 1, 1), hand0=(2, 1, 1, 1), hand1=(3, 1, 1, 1), claw=(4, 1, 1, 1), scorch=(5, 1, 1, 1), rust0=(6, 1, 1, 1), puddle=(7, 1, 1, 1),
            arrow=(0, 2, 1, 1), eye=(1, 2, 1, 1), tally=(2, 2, 1, 1), peel0=(3, 2, 1, 1), peel1=(4, 2, 1, 1), ape=(5, 2, 1, 1), smear0=(6, 2, 1, 1), smear1=(7, 2, 1, 1),
            t_quiet=(0, 3, 4, 1), t_look=(4, 3, 4, 1), t_up=(0, 4, 4, 1), t_real=(4, 4, 4, 1), t_blink=(0, 5, 4, 1), t_door=(4, 5, 4, 1), t_count=(0, 6, 4, 1), t_banana=(4, 6, 4, 1), stripes=(0, 7, 4, 1), poster0=(4, 7, 1, 1), poster1=(5, 7, 1, 1), poster2=(6, 7, 1, 1), poster3=(7, 7, 1, 1))
def cell(name): x, y, w, h = CELL[name]; return x + y * 8, w, h
A = np.zeros((2048, 2048, 4), 'f4')
def put(name, rgb, a):
    x, y, w, h = CELL[name]; H, W = h * S, w * S; rgb = np.broadcast_to(np.asarray(rgb, 'f4'), (H, W, 3)); e = np.minimum(np.minimum(np.arange(W), W - 1 - np.arange(W))[None], np.minimum(np.arange(H), H - 1 - np.arange(H))[:, None]); a = a * smooth(1, 9, e)
    A[y * S:y * S + H, x * S:x * S + W] = np.dstack([rgb, np.clip(a, 0, 1)])
yy, xx = np.mgrid[0:S, 0:S].astype('f4') / S - .5; R = np.hypot(xx, yy)
def nz(f, s, o=4): return noise(S, f, s, o)
def text(msg, w, size, seed, col, font='DejaVuSans-Bold.ttf', drips=True):
    """Hand-painted lettering: jittered glyphs, dry-brush breakup, runs of paint."""
    rng = np.random.default_rng(seed); W, H = w * S, S; im = Image.new('L', (W, H)); f = ImageFont.truetype(f'/usr/share/fonts/truetype/dejavu/{font}', size); lines = msg.split('\n'); y = (H - len(lines) * size * 1.08) / 2
    for ln in lines:
        x = (W - sum(f.getlength(c) * .96 for c in ln)) / 2
        for c in ln:
            g = Image.new('L', (size * 2, size * 2)); ImageDraw.Draw(g).text((size * .5, size * .3), c, 255, f, stroke_width=1); g = g.rotate(rng.uniform(-9, 9), Image.BICUBIC).resize((int(size * 2 * rng.uniform(.9, 1.08)), int(size * 2 * rng.uniform(.94, 1.12)))); im.paste(255, (int(x - size * .5), int(y - size * .3 + rng.uniform(-6, 6))), g); x += f.getlength(c) * .96
        y += size * 1.08
    a = np.asarray(im.filter(ImageFilter.GaussianBlur(1.6)), 'f4') / 255; n = np.tile(nz(26, seed + 1), (1, w)); m = np.tile(ndi.zoom(nz(12, seed + 2), (1, 1)), (1, w)); ox = np.roll(a, 0); wob = (np.tile(nz(9, seed + 3), (1, w)) - .5) * 14
    Y, X = np.mgrid[0:H, 0:W]; a = ndi.map_coordinates(a, [Y + wob, X + np.roll(wob, 40, 1)], order=1, mode='constant'); a = smooth(.35, .6, a) * (smooth(.18, .42, n) * .8 + .2)
    if drips:
        d = np.zeros_like(a)
        for _ in range(9 * w):
            x = rng.integers(8, W - 8); col_ = np.where(a[:, x] > .6)[0]
            if len(col_): b = col_[-1]; l = int(rng.uniform(12, 70)); r = rng.uniform(.8, 2.0); d[b:b + l] = np.maximum(d[b:b + l], np.exp(-((np.arange(W) - x) / r) ** 2)[None] * np.linspace(1, .5, max(min(l, H - b), 0))[:, None])
        a = np.maximum(a, d * .9)
    return np.asarray(col, 'f4') * (.75 + .4 * m[..., None]), a * .93
if __name__ == '__main__':
    for k, s in (('stain0', 1), ('stain1', 2), ('stain2', 3)):
        n = nz(4, s * 7); r = R * 2.1 + (n - .5) * 1.0; body = smooth(.95, .45, r) * .34; edge = np.exp(-((r - .82) / .055) ** 2) * .55 + np.exp(-((r - .55) / .04) ** 2) * .22; put(k, (.30, .19, .07), (body + edge) * (.6 + .5 * nz(20, s)))
    r = R * 2; put('ring', (.26, .17, .08), np.exp(-((r - .7 + (nz(6, 5) - .5) * .06) / .035) ** 2) * (.4 + .6 * nz(5, 9)))
    for k, s in (('mold0', 11), ('mold1', 12)): n = nz(26, s, 3); b = smooth(.9, .2, R * 2 + (nz(5, s + 1) - .5) * .9); put(k, np.array([.06, .075, .05]) + .05 * nz(9, s)[..., None], smooth(.62, .72, n * .55 + b * .42) * .9 + b * .16)
    for k, s in (('crack0', 21), ('crack1', 22)):
        rng = np.random.default_rng(s); im = Image.new('L', (S * 2, S * 2)); d = ImageDraw.Draw(im)
        def branch(x, y, a, w, l):
            for _ in range(int(l)):
                a += rng.normal(0, .28); nx, ny = x + math.cos(a) * 9, y + math.sin(a) * 9; d.line((x, y, nx, ny), 255, max(1, int(w))); x, y = nx, ny; w *= .975
                if rng.random() < .11 and w > 1.4: branch(x, y, a + rng.choice([-1, 1]) * rng.uniform(.5, 1.1), w * .65, l * .45)
        branch(S * .3, S * .1 if s == 21 else S, .9 if s == 21 else 0, 6, 52); put(k, (.035, .03, .025), np.asarray(im.resize((S, S), Image.LANCZOS), 'f4') / 255)
    for k, s, c in (('drip0', 31, (.16, .10, .04)), ('drip1', 32, (.05, .045, .03)), ('rust0', 33, (.34, .13, .035))):
        n = ndi.gaussian_filter1d(np.random.default_rng(s).random(S), 2.2); n = (n - n.min()) / np.ptp(n); l = np.clip(n * 1.25 - .15, 0, 1)[None]; t = (yy + .5); put(k, c, smooth(0, .25, l - t * .9) * (.45 + .4 * nz(30, s, 2)) * smooth(.5, .38, np.abs(xx)))
    for k, s in (('hand0', 41), ('hand1', 42)):
        im = Image.new('L', (S, S)); d = ImageDraw.Draw(im); d.ellipse((78, 120, 178, 226), 255)
        for i, (a, l, w) in enumerate(((-2.35, 64, 25), (-1.92, 104, 23), (-1.57, 114, 24), (-1.24, 106, 23), (-.35, 72, 27))): bx, by = 128 + math.cos(a) * 40, 168 + math.sin(a) * 36; d.line((bx, by, 128 + math.cos(a) * l, 168 + math.sin(a) * l), 255, w); ex, ey = 128 + math.cos(a) * l, 168 + math.sin(a) * l; d.ellipse((ex - w / 2, ey - w / 2, ex + w / 2, ey + w / 2), 255)
        a = np.asarray(im.filter(ImageFilter.GaussianBlur(3)), 'f4') / 255; sm = ndi.uniform_filter1d(a, 110, axis=0, origin=-54) if s == 42 else a * 0; put(k, (.17, .02, .015) if s == 42 else (.06, .05, .035), smooth(.4, .7, a) * smooth(.3, .6, nz(22, s)) * .9 + sm * .45 * nz(60, s, 1))
    a = np.zeros((S, S), 'f4'); rim = a.copy(); jag = (nz(60, 45, 2) - .5) * .022      # four gouges, deep in the middle, with the paint lifted along one side
    for i in range(4):
        t = np.clip((yy + .45 - .05 * abs(i - 1.4)) / (.90 - .11 * abs(i - 1.2)), 0, 1); d = xx - (-.29 + i * .175) - .11 * (yy + .1) - .10 * yy * yy + jag; w = .030 * np.sin(np.pi * t ** .7) ** .8 * (1.1 - .13 * abs(i - 1.3)) + 1e-4; a = np.maximum(a, smooth(1.25, .75, np.abs(d) / w) * (w > .003)); rim = np.maximum(rim, smooth(1, .2, np.abs(d - w * 1.25) / (w * .5 + .002)) * (w > .006))
    rim *= 1 - a; put('claw', np.where((rim > a)[..., None], (.42, .38, .34), (.028, .020, .018)), np.clip(a * .95 + rim * .5, 0, 1))
    put('scorch', (.015, .013, .012), smooth(1, .15, R * 2 + (nz(6, 51) - .5) * .7) * .88); put('puddle', (.05, .045, .04), smooth(.88, .72, R * 2 + (nz(4, 52) - .5) * .8) * .5)
    im = Image.new('L', (S, S)); d = ImageDraw.Draw(im); d.line((30, 128, 205, 128), 255, 22); d.line((150, 66, 214, 128, 150, 190), 255, 22, joint='curve'); a = np.asarray(im.filter(ImageFilter.GaussianBlur(3)), 'f4') / 255; put('arrow', (.50, .05, .03), smooth(.25, .75, a) * (.55 + .5 * nz(30, 61)))
    im = Image.new('L', (S, S)); d = ImageDraw.Draw(im); d.arc((24, 40, 232, 250), 205, 335, 255, 12); d.arc((24, 6, 232, 216), 25, 155, 255, 12); d.ellipse((92, 92, 164, 164), outline=255, width=11); d.ellipse((116, 116, 140, 140), 255)
    for q in range(7): t = math.radians(215 + q * 18); d.line((128 + 112 * math.cos(t), 150 + 112 * math.sin(t), 128 + 136 * math.cos(t), 146 + 136 * math.sin(t)), 255, 7)
    put('eye', (.045, .035, .03), smooth(.3, .7, np.asarray(im.filter(ImageFilter.GaussianBlur(2)), 'f4') / 255) * (.55 + .5 * nz(28, 62)))
    im = Image.new('L', (S, S)); d = ImageDraw.Draw(im); rng = np.random.default_rng(7)
    for g in range(6):
        x, y = 22 + (g % 3) * 76, 34 + (g // 3) * 104
        for i in range(4): j = rng.uniform(-4, 4, 4); d.line((x + i * 14 + j[0], y + j[1], x + i * 14 + j[2], y + 74 + j[3]), 255, 5)
        if g < 5: d.line((x - 8, y + 60, x + 52, y + 12), 255, 5)
    put('tally', (.04, .035, .03), np.asarray(im, 'f4') / 255 * (.6 + .4 * nz(40, 63)))
    for k, s in (('peel0', 71), ('peel1', 72)): n = nz(5, s); m = smooth(.56, .575, n * .75 + smooth(.5, .1, R) * .4); ed = smooth(.53, .56, n * .75 + smooth(.5, .1, R) * .4) - m; put(k, np.where((m > .5)[..., None], np.array([.45, .41, .34]) * (.7 + .5 * nz(40, s, 3))[..., None], np.array([.09, .07, .04])), np.maximum(m, ed * .75))
    im = Image.new('L', (S * 2, S * 2)); d = ImageDraw.Draw(im); d.ellipse((120, 60, 392, 330), 255); d.ellipse((70, 150, 160, 250), 255); d.ellipse((352, 150, 442, 250), 255); d.ellipse((150, 230, 362, 440), 255); d.ellipse((188, 160, 236, 214), 0); d.ellipse((276, 160, 324, 214), 0); d.arc((196, 300, 316, 390), 15, 165, 0, 14); d.ellipse((226, 270, 244, 288), 0); d.ellipse((268, 270, 286, 288), 0)
    a = np.asarray(im.resize((S, S), Image.LANCZOS), 'f4') / 255; put('ape', (.62, .34, .05), a * (.55 + .5 * nz(30, 81)))
    for k, sd in (('smear0', 61), ('smear1', 62)):      # dragged along the floor: streaks that run off both ends, so that one follows another without a seam
        r = np.random.default_rng(sd); g = np.zeros((S, S), 'f4'); X = xx + (nz(3, sd + 1) - .5) * .05
        for _ in range(46): c, w = r.normal(0, .17), r.uniform(.003, .022); h = r.uniform(.3, 1) * smooth(.52, .2, abs(c)); g = np.maximum(g, h * np.exp(-((X - c) / w) ** 2) * (.35 + .65 * smooth(.25, .6, ndi.gaussian_filter1d(r.random(S * 2), 26)[S // 2:S // 2 + S] * 6 - 2.5))[:, None])
        wob = nz(40, sd + 3); a = np.maximum(g, np.exp(-((X - .02) / .15) ** 2) * .42) * (.42 + .75 * nz(24, sd + 5, 2)); ends = np.minimum(smooth(0, .30, yy + .5), smooth(0, .30, .5 - yy)); put(k, np.stack([.12 + .06 * wob, .024 + .012 * wob, .014 + .008 * wob], -1), np.clip(a * 1.1, 0, .92) * ends * smooth(.49, .40, np.abs(xx)))
    st = ((np.arange(S * 4)[None] + np.arange(S)[:, None]) // 64 % 2).astype('f4'); n4 = np.tile(nz(24, 92), (1, 4)); put('stripes', np.where(st[..., None] > .5, (.75, .55, .06), (.035, .035, .035)).astype('f4'), .95 * smooth(.2, .42, n4) * (np.abs(np.tile(yy, (1, 4))) < .46))
    for k, m, z, c in (('t_quiet', 'IT HEARS YOUR HANDS', 74, (.40, .025, .02)), ('t_look', "DON'T LOOK AWAY", 88, (.045, .035, .03)), ('t_up', 'CLIMB. IT CAN\'T CLIMB', 76, (.42, .03, .02)), ('t_real', 'IT CAN CLIMB', 104, (.045, .035, .03)), ('t_blink', 'DO NOT BLINK', 104, (.40, .025, .02)), ('t_door', 'THE DOOR WAS HERE', 82, (.045, .035, .03)), ('t_count', 'COUNT YOUR FRIENDS', 78, (.40, .025, .02)), ('t_banana', 'FREE BANANAS  -->', 82, (.55, .38, .04))): put(k, *text(m, 4, z, hash(k) % 997 if False else sum(map(ord, k)), c))
    def poster(k, bg, draw, seed):
        im = Image.new('RGB', (S * 2, S * 2), tuple(int(v * 255) for v in bg)); draw(ImageDraw.Draw(im)); c = np.asarray(im.resize((S, S), Image.LANCZOS), 'f4') / 255; n = nz(10, seed); c = c * (.72 + .4 * n)[..., None]; fold = np.minimum(np.abs(xx), np.abs(yy)) < .004; c[fold] *= .7; torn = smooth(.02, .035, np.minimum(.5 - np.abs(xx), .5 - np.abs(yy)) - .05 * smooth(.55, .8, nz(14, seed + 1))); put(k, c, torn * ((np.abs(xx) < .40)))
    F = lambda z: ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', z)
    def p0(d): d.rectangle((60, 40, 452, 120), (150, 30, 25)); d.text((256, 80), 'MISSING', (240, 230, 210), F(64), 'mm'); d.ellipse((170, 160, 342, 340), (60, 45, 35)); d.ellipse((205, 220, 235, 250), (230, 220, 200)); d.ellipse((277, 220, 307, 250), (230, 220, 200)); d.text((256, 390), 'LAST SEEN: HERE', (40, 35, 30), F(34), 'mm'); d.text((256, 440), 'SEE YOU SOON', (40, 35, 30), F(28), 'mm')
    def p1(d): d.text((256, 110), 'SAFETY', (30, 60, 50), F(74), 'mm'); d.text((256, 180), 'STARTS WITH', (30, 60, 50), F(40), 'mm'); d.text((256, 250), 'SILENCE', (160, 35, 25), F(70), 'mm'); [d.ellipse((256 - r, 370 - r, 256 + r, 370 + r), outline=(30, 60, 50), width=8) for r in (24, 48, 72)]
    def p2(d): d.text((256, 90), 'EMPLOYEE', (60, 45, 20), F(50), 'mm'); d.text((256, 145), 'OF THE MONTH', (60, 45, 20), F(46), 'mm'); d.rectangle((146, 190, 366, 400), (30, 25, 20)); d.ellipse((206, 220, 306, 370), (190, 180, 160)); d.text((256, 440), 'EVERY MONTH', (120, 30, 20), F(34), 'mm')
    def p3(d): d.rectangle((62, 40, 450, 472), (28, 74, 92)); d.text((256, 110), 'NO', (235, 235, 220), F(90), 'mm'); d.text((256, 190), 'RUNNING', (235, 235, 220), F(62), 'mm'); d.text((256, 262), 'DIVING', (235, 235, 220), F(62), 'mm'); d.text((256, 334), 'LOOKING', (235, 235, 220), F(62), 'mm'); d.text((256, 406), 'BACK', (235, 235, 220), F(62), 'mm')
    poster('poster0', (.80, .74, .60), p0, 101); poster('poster1', (.78, .76, .62), p1, 102); poster('poster2', (.82, .72, .45), p2, 103); poster('poster3', (.8, .8, .75), p3, 104)
    # Bleed colour under transparent texels so mip-maps don't pick up black fringes.
    w = A[..., 3:]; b = np.stack([blur(A[..., c] * w[..., 0], 6) for c in range(3)], -1) / np.maximum(blur(w[..., 0], 6), 1e-3)[..., None]; A[..., :3] = np.where(w > .02, A[..., :3], np.clip(b, 0, 1))
    e = Encoder(); e.add(f'{OUT}/tex/decals.ktx2', A, mode='uastc', srgb=True, rdo=1.2); e.run(1)
    if os.environ.get('PREVIEW'): save_png(os.environ['PREVIEW'], (A[..., :3] * w + np.array([.72, .62, .36]) * (1 - w))[::2, ::2])
