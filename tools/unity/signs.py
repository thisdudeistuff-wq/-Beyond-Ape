"""Signs that only the Unity game has: the neon over the Den and the four posters inside it."""
import io, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from uy import ROOT
HERE = os.path.dirname(os.path.abspath(__file__)); _f = {}
def font(size, name='oswald-latin-700-normal'):
    if name not in _f: from fontTools.ttLib import TTFont; f = TTFont(f'{ROOT}/client/public/fonts/{name}.woff2'); f.flavor = None; b = io.BytesIO(); f.save(b); _f[name] = b.getvalue()
    return ImageFont.truetype(io.BytesIO(_f[name]), size, layout_engine=ImageFont.Layout.BASIC)
def letters(d, text, x, y, f, fill, space=0, anchor='l'):
    """Text with room between the letters, centred on y. Returns its width."""
    w = sum(d.textlength(c, f) + space for c in text) - space; x = x - w / 2 if anchor == 'm' else x
    for c in text: d.text((x, y), c, font=f, fill=fill, anchor='lm'); x += d.textlength(c, f) + space
    return w
def neon(text, size, w, h, glow, core, back, space):
    m = Image.new('L', (w, h), 0); letters(ImageDraw.Draw(m), text, w / 2, h * .49, font(size), 255, space, 'm'); a = np.asarray(m, 'f4') / 255; soft = lambda r: np.asarray(m.filter(ImageFilter.GaussianBlur(r)), 'f4') / 255
    c = np.array(back, 'f4') + (soft(26)[..., None] * 1.15 + soft(9)[..., None] * .75) * np.array(glow, 'f4') * (1 - a[..., None]) + a[..., None] * np.array(core, 'f4'); return np.clip(c, 0, 1)
def monster():
    """BE THE MONSTER, in red tube light, with something having had a go at it."""
    w, h = 1536, 256; c = neon('BE THE MONSTER', 168, w, h, (1.0, .06, .03), (1.0, .60, .50), (.045, .006, .005), 22); im = Image.new('L', (w * 2, h * 2), 255); d = ImageDraw.Draw(im)
    for k in range(4):
        x0, x1 = 2250 + k * 74, 1990 + k * 74; p = [(x0 + (x1 - x0) * t, -10 + 532 * t + 14 * np.sin(t * 9 + k)) for t in np.linspace(0, 1, 240)]
        for (a, b), t in zip(p, np.linspace(0, 1, 240)): r = 2 + 9 * np.sin(np.pi * min(1, t * .86 + .10)) ** .8; d.ellipse((a - r, b - r * 2.2, a + r, b + r * 2.2), fill=0)
    k = np.asarray(im.resize((w, h), Image.LANCZOS), 'f4')[..., None] / 255; c = c * (.10 + .90 * k); return Image.fromarray((c * 255).astype('u1')).convert('RGBA')
POSTERS = (('ONE OF YOU', 'is not hungry for bananas.'), ('TWO OF YOU', 'can cover both ways out.'), ('ALL OF YOU', 'in the end. It only takes a touch.'), ('NONE OF YOU', 'will know which one it was.'))
def poster(i):
    w, h = 640, 976; im = Image.open(f'{HERE}/poster{i + 1}.jpg').convert('RGB'); s = max((w - 36) / im.width, 772 / im.height); im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS); x = (im.width - w + 36) // 2; im = im.crop((x, 0, x + w - 36, 772)); a = np.asarray(im, 'f4') / 255
    g = a.mean(2, keepdims=True); a = np.clip((g * .45 + a * .55) * np.array([1.12, .80, .70]) * 1.15, 0, 1); y, x = np.mgrid[0:772, 0:w - 36]; a = a * np.clip(1.5 - np.hypot((x - 302) / 380, (y - 386) / 520), 0, 1)[..., None] ** .7; a[-150:] *= np.linspace(1, .12, 150)[:, None, None]
    P = np.full((h, w, 3), (.055, .018, .016), 'f4'); P[18:790, 18:w - 18] = a; r = np.random.default_rng(i); P *= .93 + .10 * r.random((h, w, 1)); im = Image.fromarray((np.clip(P, 0, 1) * 255).astype('u1')); d = ImageDraw.Draw(im); d.rectangle((17, 17, w - 18, h - 18), outline=(150, 34, 22), width=3)
    t, u = POSTERS[i]; n = 104; m = ImageDraw.Draw(im)
    while sum(m.textlength(c, font(n)) + 6 for c in t) > 566: n -= 2
    f = font(n); q = Image.new('L', (w, h), 0); letters(ImageDraw.Draw(q), t, w / 2, 836, f, 255, 6, 'm'); im.paste((236, 70, 44), (0, 0), q); d = ImageDraw.Draw(im); letters(d, u, w / 2, 921, font(37, 'barlow-condensed-latin-600-normal'), (226, 198, 178), 1, 'm'); return im.convert('RGBA')
BOARDS = dict(title=('THE PROVING GROUND', (1.0, .62, .20)), home=('BACK TO THE LOBBY', (1.0, .80, .48)), board=('CONTROL PANEL', (1.0, .62, .20)), range=('THE RANGE', (1.0, .62, .20)), tank=('THE TANK', (.30, .90, 1.0)), cold=('COLD STORAGE', (.60, .84, 1.0)), copy=('THE COPY', (1.0, .84, .40)), press=('THE PRESS', (1.0, .12, .05)), control=('CONTROL', (1.0, .62, .20)), cannon=('THE CANNON', (1.0, .12, .05)))
def board(text, c):
    """A lit name over a door of the Proving Ground: stencilled letters on a smoked pane, between two warning stripes."""
    w, h = 1536, 256; n = 150
    while sum(ImageDraw.Draw(Image.new('L', (8, 8))).textlength(q, font(n)) + 14 for q in text) > w - 300: n -= 4
    a = neon(text, n, w, h, [v * .55 for v in c], [min(1, .55 + .5 * v) for v in c], (.018, .018, .020), 14); y, x = np.mgrid[0:h, 0:w]; s = ((x + y) // 34 % 2).astype('f4')[..., None]; e = ((x < 84) | (x >= w - 84))[..., None]; a = np.where(e, s * np.array(c, 'f4') * .62 + .012, a); return Image.fromarray((np.clip(a, 0, 1) * 255).astype('u1')).convert('RGBA')
PARK = dict(title='THE SANCTUARY', apes='APE HOUSE', clinic='CLINIC', cafe='CANOPY CAFE', shop='WORKSHOP', birds='AVIARY', wood='THE WOOD', hedge='HEDGE GARDEN', lake='BOAT LAKE', play='PLAYGROUND', glass='GLASSHOUSE', pit='APE PIT')
def enamel(text, seed):
    """A sign of the Sanctuary: cream letters on green enamel, lit from behind, chipped and streaked since nobody comes to clean it."""
    w, h = 1536, 256; n = 158
    while sum(ImageDraw.Draw(Image.new('L', (8, 8))).textlength(q, font(n)) + 12 for q in text) > w - 230: n -= 4
    r = np.random.default_rng(seed); m = Image.new('L', (w, h), 0); letters(ImageDraw.Draw(m), text, w / 2, h * .49, font(n), 255, 12, 'm'); a = np.asarray(m, 'f4')[..., None] / 255; halo = np.asarray(m.filter(ImageFilter.GaussianBlur(16)), 'f4')[..., None] / 255
    y, x = np.mgrid[0:h, 0:w]; wear = lambda k: np.asarray(Image.fromarray((r.random((max(2, h // k), max(2, w // k))) * 255).astype('u1')).resize((w, h), Image.BICUBIC), 'f4')[..., None] / 255; base = np.array((.030, .105, .070), 'f4') * (.75 + .5 * wear(40)); c = base + halo * np.array((.10, .16, .09), 'f4')
    e = np.minimum.reduce([x, w - 1 - x, y, h - 1 - y]); rim = ((e > 14) & (e < 22))[..., None]; cream = np.array((.98, .90, .68), 'f4') * (.86 + .14 * wear(60)); c = np.where(rim, cream * .55, c); c = c * (1 - a) + cream * a
    streak = np.asarray(Image.fromarray((r.random((3, w // 9)) * 255).astype('u1')).resize((w, h), Image.BICUBIC), 'f4')[..., None] / 255; c *= 1 - .42 * np.clip(streak * 1.8 - 1.0, 0, 1); chip = np.clip((wear(7) * .55 + wear(22) * .45 - .70) * 14, 0, 1); c = c * (1 - chip) + np.array((.10, .045, .022), 'f4') * chip; return Image.fromarray((np.clip(c, 0, 1) * 255).astype('u1')).convert('RGBA')
def metres(n):
    w, h = 512, 256; im = Image.new('RGB', (w, h), (16, 17, 19)); d = ImageDraw.Draw(im); d.rectangle((10, 10, w - 11, h - 11), outline=(236, 176, 40), width=8); letters(d, f'{n} M', w / 2, h * .49, font(176), (250, 224, 170), 8, 'm'); return im.convert('RGBA')
def draw(): return dict(monster=monster(), **{f'hunt{i + 1}': poster(i) for i in range(4)}, **{f'sb_{k}': board(*v) for k, v in BOARDS.items()}, **{f'sb_m{n}': metres(n) for n in range(5, 36, 5)}, **{f'sn_{k}': enamel(v, i) for i, (k, v) in enumerate(PARK.items())}, sandbox=board('SANDBOX', (1.0, .62, .20)))
if __name__ == '__main__':
    o = draw(); s = Image.new('RGB', (1536, 760)); s.paste(o['monster'].convert('RGB'), (0, 0)); [s.paste(o[f'hunt{i + 1}'].convert('RGB').resize((320, 488)), (i * 330, 264)) for i in range(4)]; s.save(sys.argv[1])
