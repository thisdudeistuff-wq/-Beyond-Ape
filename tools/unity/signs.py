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
BOARDS = dict(title=('THE PROVING GROUND', (1.0, .62, .20)), home=('BACK TO THE LOBBY', (1.0, .80, .48)), board=('CONTROL PANEL', (1.0, .62, .20)), range=('THE RANGE', (1.0, .62, .20)), tank=('THE TANK', (.30, .90, 1.0)), cold=('COLD STORAGE', (.60, .84, 1.0)), copy=('THE COPY', (1.0, .84, .40)), press=('THE PRESS', (1.0, .12, .05)), control=('CONTROL', (1.0, .62, .20)), cannon=('THE CANNON', (1.0, .12, .05)), canopy=('THE CANOPY', (.46, 1.0, .40)), shaft=('THE SHAFT', (.30, .90, 1.0)), tunnel=('THE TUNNEL', (1.0, .62, .20)), climb=('THE CLIMB', (.46, 1.0, .40)))
def board(text, c):
    """A lit name over a door of the Proving Ground: stencilled letters on a smoked pane, between two warning stripes."""
    w, h = 1536, 256; n = 150
    while sum(ImageDraw.Draw(Image.new('L', (8, 8))).textlength(q, font(n)) + 14 for q in text) > w - 300: n -= 4
    a = neon(text, n, w, h, [v * .55 for v in c], [min(1, .55 + .5 * v) for v in c], (.018, .018, .020), 14); y, x = np.mgrid[0:h, 0:w]; s = ((x + y) // 34 % 2).astype('f4')[..., None]; e = ((x < 84) | (x >= w - 84))[..., None]; a = np.where(e, s * np.array(c, 'f4') * .62 + .012, a); return Image.fromarray((np.clip(a, 0, 1) * 255).astype('u1')).convert('RGBA')
PARK = dict(title='THE SANCTUARY', apes='APE HOUSE', clinic='CLINIC', cafe='CANOPY CAFE', shop='WORKSHOP', birds='AVIARY', wood='THE WOOD', hedge='HEDGE GARDEN', lake='BOAT LAKE', play='PLAYGROUND', glass='GLASSHOUSE', pit='APE PIT')
STREET = dict(rl_gate=('PLEASE STAY BEHIND THE LINE', 21), rl_stop=('SHE SEES YOU MOVE', 22))
def enamel(text, seed):
    """A sign of the Sanctuary: cream letters on green enamel, lit from behind, chipped and streaked since nobody comes to clean it."""
    w, h = 1536, 256; n = 158
    while sum(ImageDraw.Draw(Image.new('L', (8, 8))).textlength(q, font(n)) + 12 for q in text) > w - 230: n -= 4
    r = np.random.default_rng(seed); m = Image.new('L', (w, h), 0); letters(ImageDraw.Draw(m), text, w / 2, h * .49, font(n), 255, 12, 'm'); a = np.asarray(m, 'f4')[..., None] / 255; halo = np.asarray(m.filter(ImageFilter.GaussianBlur(16)), 'f4')[..., None] / 255
    y, x = np.mgrid[0:h, 0:w]; wear = lambda k: np.asarray(Image.fromarray((r.random((max(2, h // k), max(2, w // k))) * 255).astype('u1')).resize((w, h), Image.BICUBIC), 'f4')[..., None] / 255; base = np.array((.030, .105, .070), 'f4') * (.75 + .5 * wear(40)); c = base + halo * np.array((.10, .16, .09), 'f4')
    e = np.minimum.reduce([x, w - 1 - x, y, h - 1 - y]); rim = ((e > 14) & (e < 22))[..., None]; cream = np.array((.98, .90, .68), 'f4') * (.86 + .14 * wear(60)); c = np.where(rim, cream * .55, c); c = c * (1 - a) + cream * a
    streak = np.asarray(Image.fromarray((r.random((3, w // 9)) * 255).astype('u1')).resize((w, h), Image.BICUBIC), 'f4')[..., None] / 255; c *= 1 - .42 * np.clip(streak * 1.8 - 1.0, 0, 1); chip = np.clip((wear(7) * .55 + wear(22) * .45 - .70) * 14, 0, 1); c = c * (1 - chip) + np.array((.10, .045, .022), 'f4') * chip; return Image.fromarray((np.clip(c, 0, 1) * 255).astype('u1')).convert('RGBA')
def shape(who, turn, bend, w, h, size=.95):
    """The outline of one of the game's own monsters, posed and seen from the front, as a grey picture. bend: how far each joint is turned about x, y and z."""
    import characters as CH
    s = CH.Msh(who); n = [b[0] for b in s.bones]; at = np.array([b[2] for b in s.bones]); R, P = [], []
    def rot(v): a, b, c = v; x = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]]); y = np.array([[np.cos(b), 0, np.sin(b)], [0, 1, 0], [-np.sin(b), 0, np.cos(b)]]); z = np.array([[np.cos(c), -np.sin(c), 0], [np.sin(c), np.cos(c), 0], [0, 0, 1]]); return z @ y @ x
    for k, (name, par, _) in enumerate(s.bones): R.append((R[par] if par >= 0 else np.eye(3)) @ rot(bend.get(name, (0, 0, 0)))); P.append(P[par] + R[par] @ (at[k] - at[par]) if par >= 0 else at[k])
    o = np.zeros_like(s.P)
    for q in range(4): i = s.si[:, q].astype(int); o += s.sw[:, q:q + 1] * (np.einsum('nij,nj->ni', np.array(R)[i], s.P - at[i]) + np.array(P)[i])
    o = o @ rot((0, turn, 0)).T; a, c = s.h['lods'][1]['body'] if 'body' in s.h['lods'][1] else next(iter(s.h['lods'][1].values())); I = s.I[a:a + c].reshape(-1, 3); use = o[np.unique(I)]; lo, hi = use.min(0), use.max(0); k = size * min(h / (hi[1] - lo[1]), w / (hi[0] - lo[0])); q = np.c_[w / 2 + (o[:, 0] - (lo[0] + hi[0]) / 2) * k, h - 4 - (o[:, 1] - lo[1]) * k]
    m = Image.new('L', (w, h), 0); d = ImageDraw.Draw(m); [d.polygon([tuple(q[v]) for v in t], fill=255) for t in I]; return m
def drowned(i):
    """What the glass cells in the Pipeworks show from any side: cloudy green water, lit from above, and somebody in it. 0 is a cell whose lamp is dead."""
    w, h = 384, 592; r = np.random.default_rng(90 + i); y, x = np.mgrid[0:h, 0:w]; soft = lambda k, b: np.asarray(Image.fromarray((r.random((h // k + 2, w // k + 2)) * 255).astype('u1')).resize((w, h), Image.BICUBIC).filter(ImageFilter.GaussianBlur(b)), 'f4') / 255
    murk = .55 * soft(70, 12) + .45 * soft(26, 5); top = np.clip(1.25 - y / h * 1.15, .10, 1.2); side = 1 - .5 * np.abs(x / w - .5) ** 1.5 * 2.2; c = (.10 + .62 * top * side * (.55 + .8 * murk))[..., None] * np.array((.40, .98, .46), 'f4')
    if i:
        who, turn, bend, size = {1: ('lank', .35, dict(upL=(-.9, 0, .25), upR=(0, 0, -.10), foreL=(-1.5, 0, 0), foreR=(-.35, 0, 0), neck1=(.15, 0, .15), head=(.10, .2, .30)), 1.0), 2: ('bather', -.25, dict(upL=(-1.5, 0, .9), upR=(-1.6, 0, -.8), foreL=(-1.0, 0, 0), foreR=(-.9, 0, 0), head=(.1, 0, -.2)), .98), 3: ('hark', 1.05, dict(neck1=(.7, 0, 0), head=(.5, 0, 0), upL=(-.6, 0, 0), upR=(.5, 0, 0), foreL=(-.8, 0, 0)), .86)}[i]
        m = shape(who, turn, bend, w, h, size)
        a = np.asarray(m.filter(ImageFilter.GaussianBlur(7)), 'f4')[..., None] / 255; far = np.asarray(m.filter(ImageFilter.GaussianBlur(26)), 'f4')[..., None] / 255; c = c * (1 - .45 * far) * (1 - .93 * a) + np.array((.012, .030, .014), 'f4') * a
    else: c *= .16
    for _ in range(70): bx, by, q = r.uniform(0, w), r.uniform(0, h), r.uniform(1.2, 4.2); e = np.hypot(x - bx, y - by); c += (np.exp(-((e - q) / 1.1) ** 2) * .22 * top * (1 if i else .3))[..., None] * np.array((.7, 1, .75), 'f4')
    for _ in range(9 if i else 22):      # slime and old hand marks on the inside of the glass
        bx, by = r.uniform(0, w), r.uniform(h * .2, h); q = r.uniform(18, 60); c *= 1 - (.5 * np.exp(-(((x - bx) / q) ** 2 + ((y - by) / (q * 1.9)) ** 2)))[..., None]
    if i == 2 or i == 0:
        bl = np.asarray(Image.fromarray((r.random((4, w // 7)) * 255).astype('u1')).resize((w, h), Image.BICUBIC), 'f4') / 255; q = np.clip((bl - .58) * 5, 0, 1) * np.clip(1.25 - y / h * 1.6, 0, 1); c = c * (1 - q[..., None] * .9) + q[..., None] * np.array((.20, .012, .006), 'f4')
    return Image.fromarray((np.clip(c, 0, 1) ** (1 / 1.25) * 255).astype('u1'))
def metres(n):
    w, h = 512, 256; im = Image.new('RGB', (w, h), (16, 17, 19)); d = ImageDraw.Draw(im); d.rectangle((10, 10, w - 11, h - 11), outline=(236, 176, 40), width=8); letters(d, f'{n} M', w / 2, h * .49, font(176), (250, 224, 170), 8, 'm'); return im.convert('RGBA')
NIGHT = dict(lh_title=('THE NIGHT HOUSE', (1.0, .16, .10)), lh_one=('ONE PLAYER', (1.0, .36, .16)), lh_two=('TWO PLAYERS', (1.0, .18, .14)), lh_inf=('INFECTION', (.52, 1.0, .26)), lh_shape=('SHAPESHIFTER', (.62, .42, 1.0)), market=('THE NIGHT MARKET', (1.0, .52, .16)), way=('ARRIVALS', (1.0, .70, .36)), wy_hang=('ARRIVALS', (.16, .92, .80)), wy_market=('NIGHT MARKET', (1.0, .26, .16)), gambit=('GORILLA GAMBIT', (.20, 1.0, .46)), mods=('MODS', (.72, .28, 1.0)), vault=('THE VAULT', (1.0, .72, .14)), cafe=('LATE CAFE', (1.0, .22, .52)), outfit=('OUTFITTER', (1.0, .60, .14)), mine=('THE AMBER MINE', (1.0, .60, .10)), partygames=('PARTY GAMES', (1.0, .34, .10)), pr_title=('THE PARTY ROOM', (1.0, .26, .56)), pr_desk=('TYPE A CODE HERE', (1.0, .66, .24)), pr_out=('WAY OUT', (.30, 1.0, .46)), pg_simon=('SIMON SAYS', (1.0, .78, .26)), pg_light=('RED LIGHT, GREEN LIGHT', (.26, 1.0, .40)), pg_lava=('THE FLOOR IS LAVA', (1.0, .36, .08)), pg_potato=('HOT POTATO', (1.0, .24, .22)), si_title=('SIMON SAYS', (1.0, .78, .26)), si_clap=('APPLAUSE', (1.0, .22, .12)), si_air=('ON AIR', (1.0, .16, .10)), si_still=('STAND STILL', (1.0, .30, .12)), rl_toys=('TOYS', (1.0, .52, .22)), rl_bread=('BAKERY', (1.0, .74, .34)), hp_title=('THE HOT POTATO', (1.0, .26, .14)), hp_night=('OPEN ALL NIGHT', (.50, 1.0, .78)))
CAVE = dict(crusher=('THE CRUSHER', (.98, .72, .20)), drift=('THE SILVER DRIFT', (.80, .88, 1.0)), heart=('THE HEART', (1.0, .46, .16)), harvest=('HOLLOW HARVEST', (.90, 1.0, .56)), pr_late=('YOU ARE LATE', (.92, .20, .24)), lv_warn=('MIND THE FLOOR', (1.0, .56, .16)), hp_store=('POTATOES', (.98, .82, .50)), hv_title=('HOLLOW HARVEST FARM', (.92, .86, .70)), hv_dark=('TURN YOUR LIGHT OFF', (.86, .16, .10)), hv_count=('COUNT THE SCARECROWS', (.88, .80, .62)), hv_still=('THAT ONE WAS NOT HERE', (.86, .16, .10)))
def tube(text, c):
    """A shop sign of the Night Market: bent glass letters with a thin second tube around them."""
    w, h = 1536, 256; n = 168
    while sum(ImageDraw.Draw(Image.new('L', (8, 8))).textlength(q, font(n)) + 18 for q in text) > w - 210: n -= 4
    m = Image.new('L', (w, h), 0); ImageDraw.Draw(m).rounded_rectangle((24, 22, w - 25, h - 23), 46, outline=255, width=7); a = np.asarray(m, 'f4')[..., None] / 255; halo = np.asarray(m.filter(ImageFilter.GaussianBlur(9)), 'f4')[..., None] / 255
    g = np.array(c, 'f4'); core = np.minimum(1, .55 + .5 * g); x = neon(text, n, w, h, list(g), list(core), (.020, .016, .024), 18); x = x + halo * g * .55 * (1 - a); x = x * (1 - a) + a * (core * .92); return Image.fromarray((np.clip(x, 0, 1) * 255).astype('u1')).convert('RGBA')
def plank(text, c, seed):
    """A name burnt into a mine timber and painted over by somebody with a steady hand and a bad brush."""
    w, h = 1536, 256; n = 158; r = np.random.default_rng(seed)
    while sum(ImageDraw.Draw(Image.new('L', (8, 8))).textlength(q, font(n)) + 12 for q in text) > w - 200: n -= 4
    m = Image.new('L', (w, h), 0); letters(ImageDraw.Draw(m), text, w / 2, h * .49, font(n), 255, 12, 'm'); a = np.asarray(m, 'f4')[..., None] / 255; soft = np.asarray(m.filter(ImageFilter.GaussianBlur(12)), 'f4')[..., None] / 255
    blur = lambda sx, sy: np.asarray(Image.fromarray((r.random((max(2, h // sy), max(2, w // sx))) * 255).astype('u1')).resize((w, h), Image.BICUBIC), 'f4')[..., None] / 255
    grain = blur(90, 3) * .6 + blur(30, 5) * .4; base = np.array((.23, .135, .070), 'f4') * (.45 + .85 * grain); y = np.arange(h)[:, None, None]
    for cut in (86, 170): base = base * np.where(np.abs(y - cut) < 3, .18, 1)
    wear = np.clip((blur(5, 4) * .5 + grain * .5 - .30) * 7, 0, 1); paint = np.array(c, 'f4') * (.80 + .20 * blur(50, 6)); x = base * (1 - .45 * soft); x = x * (1 - a * wear) + paint * a * wear; edge = np.minimum(y, h - 1 - y); x = x * np.clip(edge / 12, .25, 1); return Image.fromarray((np.clip(x, 0, 1) * 255).astype('u1')).convert('RGBA')
def digging():
    """How the mine pays, on one poster: dig, carry, crush, spend."""
    w, h = 640, 960; r = np.random.default_rng(12); y, x = np.mgrid[0:h, 0:w]; P = np.full((h, w, 3), (.055, .034, .020), 'f4'); d0 = np.hypot((x - 320) / 420, (y - 300) / 400)
    P += np.clip(1 - d0, 0, 1)[..., None] ** 1.4 * np.array((.62, .30, .06), 'f4'); ang = np.arctan2(y - 300, x - 320); P += (np.sin(ang * 14) > 0)[..., None] * np.clip(1.15 - d0, 0, 1)[..., None] * np.array((.16, .075, .012), 'f4'); P *= .92 + .12 * r.random((h, w, 1)); im = Image.fromarray((np.clip(P, 0, 1) * 255).astype('u1')); d = ImageDraw.Draw(im)
    d.polygon([(0, 560), (120, 500), (230, 540), (360, 486), (500, 548), (640, 500), (640, 600), (0, 600)], fill=(20, 13, 9)); q = 4; I = Image.new('RGBA', (w * 2, 1200), (0, 0, 0, 0)); g = ImageDraw.Draw(I)
    def gem(cx, cy, s, c):
        p = [(0, -1.25), (.62, -.55), (.52, .75), (0, 1.1), (-.55, .70), (-.62, -.50)]; k = lambda i: (cx + p[i][0] * s, cy + p[i][1] * s); m = (cx + s * .08, cy - s * .18); shade = (1.15, .82, .52, .42, .68, .98)
        for i in range(6): g.polygon([k(i), k((i + 1) % 6), m], fill=tuple(min(255, int(v * shade[i])) for v in c) + (255,))
    for cx, cy, s, c in ((640, 520, 250, (246, 150, 30)), (330, 720, 130, (240, 130, 24)), (950, 740, 150, (250, 164, 44)), (480, 860, 86, (214, 104, 20)), (800, 880, 96, (240, 140, 30))): gem(cx, cy, s, c)
    a, b = (250, 990), (1040, 170); g.line((a, b), fill=(94, 60, 34, 255), width=44); g.line(((262, 978), (1030, 180)), fill=(140, 94, 54, 255), width=12); g.polygon([(800, 60), (900, 120), (1120, 300), (1200, 470), (1090, 350), (960, 235), (830, 150)], fill=(150, 156, 164, 255)); g.polygon([(800, 60), (900, 120), (1120, 300), (1200, 470), (1130, 340), (930, 168)], fill=(206, 212, 220, 255)); I = I.resize((w, 600), Image.LANCZOS); im.paste(I, (0, 0), I)
    d = ImageDraw.Draw(im); letters(d, 'DIG FOR AMBER', w / 2, 668, font(82), (250, 176, 52), 4, 'm'); f = font(35, 'barlow-condensed-latin-600-normal')
    for i, t in enumerate(('Swing at the shining stones.', 'Carry them back to the Crusher.', 'It pays in amber and XP.', 'Better picks reach deeper rock.')):
        yy = 748 + i * 48; d.ellipse((62, yy - 17, 96, yy + 17), fill=(250, 176, 52)); letters(d, str(i + 1), 79, yy, font(26), (32, 18, 8), 0, 'm'); letters(d, t, 116, yy, f, (236, 218, 190), 1)
    d.rectangle((14, 14, w - 15, h - 15), outline=(196, 128, 40), width=4); return im.convert('RGBA')
def banner():
    """HAPPY BIRTHDAY, painted by hand on an old bed sheet, one letter at a time, for whoever is looking at it."""
    w, h = 1184, 768; r = np.random.default_rng(66); im = Image.fromarray((r.random((12, 18)) * 255).astype('u1')).resize((w, h), Image.BICUBIC); a = np.asarray(im, 'f4')[..., None] / 255; y, x = np.mgrid[0:h, 0:w]
    weave = 1 + .05 * np.sin(x * 1.3)[..., None] * np.sin(y * 1.3)[..., None]; fold = 1 - .16 * np.exp(-((x % 296 - 148) / 5.) ** 2)[..., None] - .13 * np.exp(-((y % 256 - 128) / 5.) ** 2)[..., None]; c = np.array((.80, .74, .60), 'f4') * (.74 + .30 * a) * weave * fold
    for _ in range(5): u, v, s = r.integers(w), r.integers(h), r.uniform(40, 120); d = np.hypot(x - u, y - v) / s; c *= (1 - .20 * np.exp(-((d - 1) / .10) ** 2) - .10 * (d < 1))[..., None]
    im = Image.fromarray((np.clip(c, 0, 1) * 255).astype('u1')); paint = ((186, 34, 40), (30, 92, 142), (206, 130, 22), (42, 118, 62), (138, 48, 122))
    def line(text, cy, size, k0, colours=paint, drip=.35):
        f = font(size); space = size * .07; W = [f.getlength(q) for q in text]; at = w / 2 - (sum(W) + space * (len(text) - 1)) / 2
        for k, q in enumerate(text):
            if q != ' ':
                m = Image.new('L', (int(W[k]) + 80, int(size * 1.7)), 0); d = ImageDraw.Draw(m); d.text((40, m.height / 2), q, font=f, fill=255, anchor='lm'); m = m.rotate(r.uniform(-7, 7), Image.BICUBIC); brush = np.asarray(Image.fromarray((r.random((m.height // 3, 9)) * 255).astype('u1')).resize(m.size, Image.BICUBIC), 'f4') / 255; t = np.asarray(m, 'f4') / 255
                m = Image.fromarray((t * np.clip(.62 + .75 * brush, 0, 1) * 238).astype('u1')); o = (int(at - 40), int(cy - m.height / 2 + r.uniform(-9, 9))); im.paste(colours[(k + k0) % len(colours)], o, m)
                if r.random() < drip: u = int(at + W[k] * r.uniform(.3, .7)); l = int(r.uniform(30, 96)); g = ImageDraw.Draw(im); g.line((u, int(cy + size * .30), u, int(cy + size * .30) + l), fill=colours[(k + k0) % len(colours)], width=5); g.ellipse((u - 4, int(cy + size * .30) + l - 4, u + 4, int(cy + size * .30) + l + 6), fill=colours[(k + k0) % len(colours)])
            at += W[k] + space
    line('HAPPY', 146, 196, 0); line('BIRTHDAY', 352, 214, 2); line('TO YOU', 556, 168, 1); line('everybody is already here', 694, 58, 0, ((58, 30, 26),), 0); e = np.minimum.reduce([x, w - 1 - x, y, h - 1 - y])[..., None]; c = np.asarray(im, 'f4') / 255 * np.clip(.55 + e / 90, 0, 1); return Image.fromarray((np.clip(c, 0, 1) * 255).astype('u1')).convert('RGBA')
def pane():
    """One pane of the dance floor: thick ribbed glass with a lamp under the middle, dirty at the edges and scratched by shoes."""
    n = 256; r = np.random.default_rng(12); y, x = np.mgrid[0:n, 0:n]; d = np.hypot(x - n / 2 + .5, y - n / 2 + .5) / (n / 2); e = np.minimum.reduce([x, n - 1 - x, y, n - 1 - y]); a = .42 + .72 * np.exp(-(d / .62) ** 2) + .07 * np.cos(x * 2 * np.pi / 16) * np.cos(y * 2 * np.pi / 16); a *= np.clip(.35 + e / 16, 0, 1); a = np.where((e > 5) & (e < 8), a * 1.35, a)
    soft = np.asarray(Image.fromarray((r.random((14, 14)) * 255).astype('u1')).resize((n, n), Image.BICUBIC), 'f4') / 255; a *= .80 + .32 * soft; im = Image.new('L', (n, n), 0); g = ImageDraw.Draw(im)
    for _ in range(34): u, v, w, l = r.uniform(0, n), r.uniform(0, n), r.uniform(0, 7), r.uniform(12, 70); g.line((u, v, u + l * np.cos(w), v + l * np.sin(w)), fill=int(r.uniform(40, 130)), width=1)
    a *= 1 - np.asarray(im.filter(ImageFilter.GaussianBlur(.7)), 'f4') / 255; return Image.fromarray((np.clip(np.repeat(a[..., None], 3, 2), 0, 1) * 255).astype('u1')).convert('RGBA')
def starlight():
    """The bit of night over the crater: stars, a thin moon and the smoke that goes up past them."""
    n = 512; r = np.random.default_rng(7); y, x = np.mgrid[0:n, 0:n] / n - .5; soft = lambda k: np.asarray(Image.fromarray((r.random((k, k)) * 255).astype('u1')).resize((n, n), Image.BICUBIC), 'f4') / 255; smoke = np.clip(soft(5) * .6 + soft(13) * .3 + soft(31) * .1 - .34, 0, 1)[..., None]; c = np.array((.030, .052, .120), 'f4') * (1.3 - np.hypot(x, y)[..., None]) + smoke * np.array((.20, .085, .045), 'f4'); m = np.zeros((n, n), 'f4')
    for _ in range(210): a, b, s, v = r.integers(4, n - 4), r.integers(4, n - 4), r.uniform(.5, 1.1), r.uniform(.25, 1) ** 2; yy, xx = np.mgrid[a - 3:a + 4, b - 3:b + 4]; m[a - 3:a + 4, b - 3:b + 4] += v * np.exp(-((yy - a) ** 2 + (xx - b) ** 2) / (2 * s * s))
    c = c + m[..., None] * np.array((.9, .95, 1.0), 'f4') * (1 - smoke * 1.6).clip(0, 1); d, e = np.hypot(x - .09, y + .11), np.hypot(x - .058, y + .125); moon_ = (np.clip((.060 - d) * 260, 0, 1) * np.clip((e - .057) * 200, 0, 1))[..., None]; c = c * (1 - moon_) + moon_ * np.array((1.0, .96, .84), 'f4') + np.exp(-d * 17)[..., None] * np.array((.10, .13, .19), 'f4'); return Image.fromarray((np.clip(c, 0, 1) ** .4545 * 255).astype('u1')).convert('RGBA')
WAYS = dict(wy_dep=('DEPARTURES', (.93, .56, .08), 0), wy_hunt=('BE THE MONSTER', (.74, .09, .07), 0), wy_shop=('SHOP', (.84, .13, .36), 0), wy_mirror=('MIRROR', (.90, .50, .06), 0), wy_mine=('THE MINE', (.86, .46, .05), 0), wy_lounge=('LOUNGE', (.04, .46, .46), 0), wy_gym=('JUNGLE GYM', (.17, .48, .10), 0), wy_behind=('MARKET AND MINE', (.80, .22, .10), 2), canopy_in=('THE CANOPY', (.10, .40, .20), 0), wy_gcav=('GREAT CAVERN', (.04, .44, .48), -1), wy_out=('WAY OUT', (.16, .46, .14), 0))
def way(text, c, arrow=0):
    """A painted board that says where something is: cream letters on one strong colour, with a hand-cut edge. arrow: -1 left, 1 right, 2 behind you."""
    k = 2; w, h = 1536 * k, 256 * k; im = Image.new('L', (w, h), 0); d = ImageDraw.Draw(im); n = 176 * k; room = w - (560 if arrow else 300) * k; tl = lambda n: sum(ImageDraw.Draw(Image.new('L', (8, 8))).textlength(q, font(n)) + 12 * k for q in text)
    while tl(n) > room: n -= 6
    letters(d, text, w / 2 + (-arrow if abs(arrow) == 1 else 1 if arrow else 0) * 105 * k, h * .49, font(n), 255, 12 * k, 'm')
    if arrow: s = -1 if arrow in (-1, 2) else 1; x = w / 2 + s * (w / 2 - 190 * k); y = h / 2; q = (lambda a, b: (x + s * a * k, y + b * k)) if arrow != 2 else (lambda a, b: (x + b * k, y + a * k)); d.polygon([q(92, 0), q(6, -78), q(6, -30), q(-84, -30), q(-84, 30), q(6, 30), q(6, 78)], fill=255)
    e = Image.new('L', (w, h), 0); ImageDraw.Draw(e).rounded_rectangle((20 * k, 18 * k, w - 20 * k, h - 18 * k), 40 * k, outline=255, width=8 * k); im, e = [np.asarray(q.resize((w // k, h // k), Image.LANCZOS), 'f4')[..., None] / 255 for q in (im, e)]
    r = np.random.default_rng(len(text)); blur = lambda sx, sy: np.asarray(Image.fromarray((r.random((h // k // sy, w // k // sx)) * 255).astype('u1')).resize((w // k, h // k), Image.BICUBIC), 'f4')[..., None] / 255; g = np.array(c, 'f4'); y = np.linspace(-1, 1, h // k)[:, None, None]
    x = g * (.86 + .20 * blur(60, 5)) * (1.06 - .16 * y); x = x * (1 - e) + np.minimum(1, g * 1.5 + .10) * e; x = x * (1 - im) + np.array((1.0, .95, .82), 'f4') * im; x = x * (1 - .22 * np.clip(blur(9, 7) * 5 - 3.6, 0, 1)); return Image.fromarray((np.clip(x, 0, 1) * 255).astype('u1')).convert('RGBA')
def arcade(i):
    """The screens of the three machines in the Lounge, one pixel at a time."""
    n = 80; P = np.zeros((n, n, 3), 'u1'); r = np.random.default_rng(40 + i); pal = dict(k=(8, 8, 20), r=(232, 60, 50), o=(250, 150, 40), y=(255, 224, 80), g=(70, 210, 90), b=(60, 120, 250), w=(250, 246, 226), p=(210, 70, 220), t=(40, 220, 210), n=(120, 66, 34), s=(226, 170, 120), d=(40, 34, 78))
    def spr(x, y, rows):
        for j, l in enumerate(rows):
            for k, c in enumerate(l):
                if c != '.' and 0 <= y + j < n and 0 <= x + k < n: P[y + j, x + k] = pal[c]
    APE = ('..nnnn..', '.nssssn.', '.nwswsn.', 'nnssssnn', 'nnnrrnnn', 'n.nnnn.n', '..n..n..'); P[:] = pal['k']; f = font(11)
    def txt(x, y, t, c): m = Image.new('L', (n, n), 0); ImageDraw.Draw(m).text((x, y), t, font=f, fill=255); P[np.asarray(m) > 110] = pal[c]
    if i == 0:
        for q in range(60): P[r.integers(0, 78), r.integers(0, n)] = pal['d']
        for k, y in enumerate((72, 58, 44, 30)): a, b = (0, 66) if k % 2 else (14, 80); P[y:y + 2, a:b] = pal['r']; P[y + 2:y + 4, a:b:4] = pal['o']; lx = 20 if k % 2 else 56; P[y - 10:y, lx] = pal['t']; P[y - 10:y, lx + 5] = pal['t']; P[y - 9:y:3, lx:lx + 6] = pal['t']
        spr(30, 65, APE); spr(6, 51, APE); [spr(x, y, ('..y', '.yy', 'yy.')) for x, y in ((44, 52), (62, 38), (30, 38), (70, 66))]; spr(34, 16, ('....nnnnnn....', '...nssssssn...', '...nrwssrwn...', '.nnnsswwssnnn.', 'nnnnnwwwwnnnnn', 'nn.nnnnnnnn.nn', 'nn.nnnnnnnn.nn', '...nnn..nnn...')); [spr(x, y, ('.oo.', 'onno', 'onno', '.oo.')) for x, y in ((50, 26), (24, 40), (44, 68))]; txt(3, 0, '1UP 08450', 'w')
    elif i == 1:
        for q in range(90): P[r.integers(0, n), r.integers(0, n)] = pal[('w', 'd', 'b')[q % 3]]
        for j, c in enumerate('pgt'): [spr(8 + k * 13, 16 + j * 11, [l.replace('#', c) for l in (('.######.', '########', '#kk##kk#', '#kk##kk#', '.######.', '..#.#.#.') if (k + j) % 2 else ('.######.', '#kk##kk#', '#kk##kk#', '########', '.#kkkk#.', '..####..'))]) for k in range(5)]
        [spr(6 + k * 20, 60, ('.gggggg.', 'gggggggg', 'ggg..ggg', 'gg....gg')) for k in range(4)]; spr(36, 71, ('....w....', '...www...', '.wwwwwww.', 'wwwwwwwww', 'wrwwwwwrw')); [P.__setitem__((slice(y, y + 4), x), pal[c]) for x, y, c in ((40, 62, 'y'), (40, 52, 'y'), (22, 54, 'r'), (61, 50, 'r'))]; txt(3, 0, 'HI 31900', 'y')
    else:
        M = np.ones((20, 20), int); todo = [(1, 1)]; M[1, 1] = 0
        while todo:
            y, x = todo[-1]; o = [(a, b) for a, b in ((0, 2), (0, -2), (2, 0), (-2, 0)) if 0 < y + a < 19 and 0 < x + b < 19 and M[y + a, x + b]]
            if not o: todo.pop(); continue
            a, b = o[r.integers(len(o))]; M[y + a // 2, x + b // 2] = M[y + a, x + b] = 0; todo.append((y + a, x + b))
        for _ in range(36): a, b = r.integers(1, 18, 2); M[a, b] = 0
        for y in range(3, 20):
            for x in range(20):
                if M[y, x] and y < 19: P[y * 4:y * 4 + 4, x * 4:x * 4 + 4] = pal['d']; P[y * 4, x * 4:x * 4 + 4] = pal['b']
                elif not M[y, x]: P[y * 4 + 1:y * 4 + 3, x * 4 + 1:x * 4 + 3] = pal['y'] if (x * y) % 9 else pal['w']
        free = [(x, y) for y in range(5, 18) for x in range(1, 18) if not M[y, x]]; spots = [free[k] for k in r.choice(len(free), 5, replace=False)]; G = ('#.#.#', '.###.', '##w##', '.###.', '#.#.#'); [spr(x * 4, y * 4, [l.replace('#', c) for l in G]) for (x, y), c in zip(spots, 'rpto')]; spr(spots[4][0] * 4 - 1, spots[4][1] * 4 - 1, ('.ooo.', 'owowo', 'ossso', '.srs.', '..s..')); P[:11] = pal['k']; txt(3, 0, 'SCORE 720', 'w')
    im = np.asarray(Image.fromarray(P).resize((640, 640), Image.NEAREST), 'f4'); line = .80 + .20 * (np.arange(640) % 8 < 5)[:, None, None]; u = np.linspace(-1, 1, 640); v = np.clip(1.15 - .28 * (u[:, None] ** 4 + u[None] ** 4), 0, 1)[..., None]; glow_ = np.asarray(Image.fromarray(im.astype('u1')).filter(ImageFilter.GaussianBlur(10)), 'f4'); return Image.fromarray(np.clip((im * line + glow_ * .35) * v, 0, 255).astype('u1')).convert('RGBA')
def field():
    """The travel poster of the fourth door: a photograph of the place, and what a farmer would say about it."""
    import os
    w, h = 640, 960; a = Image.open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'harvest.jpg')).convert('RGB'); k = 690 / a.height; a = a.resize((int(a.width * k), 690), Image.LANCZOS); x = (a.width - w) // 2; p = np.asarray(a.crop((x, 0, x + w, 690)), 'f4') / 255; p = np.clip(p ** .72 * np.array((1.06, 1.10, .86)), 0, 1); im = np.full((h, w, 3), (.78, .70, .44), 'f4'); im[30:690, 30:-30] = p[30:690, 30:-30]; im = Image.fromarray((im * 255).astype('u1')); d = ImageDraw.Draw(im)
    for y, t, n in ((752, 'SEE THE', 62), (826, 'HOLLOW HARVEST', 62)): letters(d, t, w / 2, y, font(n), (44, 34, 14), 3, 'm')
    letters(d, 'Fresh air. Tall corn. Somebody in it.', w / 2, 900, font(28), (70, 56, 26), 1, 'm'); return im.convert('RGBA')
def draw(): return dict(**{f"pw_tank{i}": drowned(i) for i in range(4)}, **{k: way(*v) for k, v in WAYS.items()}, **{f'arcade{i + 1}': arcade(i) for i in range(3)}, poster_harvest=field(), lv_sky=starlight(), **{k: enamel(*v) for k, v in STREET.items()}, poster_mine=digging(), pr_banner=banner(), pr_tile=pane(), **{k: tube(*v) for k, v in NIGHT.items()}, **{k: plank(*v, i) for i, (k, v) in enumerate(CAVE.items())}, monster=monster(), **{f'hunt{i + 1}': poster(i) for i in range(4)}, **{f'sb_{k}': board(*v) for k, v in BOARDS.items()}, **{f'sb_m{n}': metres(n) for n in range(5, 36, 5)}, **{f'sn_{k}': enamel(v, i) for i, (k, v) in enumerate(PARK.items())}, sandbox=board('SANDBOX', (1.0, .62, .20)))
if __name__ == '__main__':
    o = draw(); s = Image.new('RGB', (1536, 760)); s.paste(o['monster'].convert('RGB'), (0, 0)); [s.paste(o[f'hunt{i + 1}'].convert('RGB').resize((320, 488)), (i * 330, 264)) for i in range(4)]; s.save(sys.argv[1])
