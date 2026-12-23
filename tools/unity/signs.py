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
def draw(): return dict(monster=monster(), **{f'hunt{i + 1}': poster(i) for i in range(4)})
if __name__ == '__main__':
    o = draw(); s = Image.new('RGB', (1536, 760)); s.paste(o['monster'].convert('RGB'), (0, 0)); [s.paste(o[f'hunt{i + 1}'].convert('RGB').resize((320, 488)), (i * 330, 264)) for i in range(4)]; s.save(sys.argv[1])
