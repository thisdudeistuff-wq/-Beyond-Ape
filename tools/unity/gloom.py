"""What the loading screen and the ban screen are painted with: wet hands on glass, soft dark and soft light, torn signal."""
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from uikit import *
from forge import noise, sm
HERE = os.path.join(os.path.dirname(os.path.abspath(__file__)), '.')
def centre(q): n = q if hasattr(q, 'rect') else q.node; x, y, w, h = n.rect; n.ui.update(m_AnchorMin=(0, 1), m_AnchorMax=(0, 1), m_Pivot=(.5, .5), m_AnchoredPosition=(x + w / 2, -y - h / 2), m_SizeDelta=(w, h)); return q
def put(n, a, w, h): return PC.put(Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('u1'), 'RGBA').resize((w, h), Image.LANCZOS), f'{PC.UI}/Pictures/{n}', png=True, wrap=1, aniso=2, android=49, sprite=True)
white = lambda a, v=1.: np.dstack([np.broadcast_to(v, a.shape)] * 3 + [a])
def hand(seed):
    """A hand that has been pressed against something, and then slid down it."""
    S = 1024; im = Image.new('L', (S, S), 0); d = ImageDraw.Draw(im); g = np.random.default_rng(seed); cx, cy = 512, 600
    d.polygon([(390, 520), (430, 470), (600, 462), (652, 505), (660, 640), (610, 735), (500, 752), (410, 700)], fill=235); d.ellipse((376, 470, 660, 755), fill=225); d.ellipse((470, 560, 590, 680), fill=150)
    for x, y, a, l, w in ((420, 470, -24, 232, 54), (492, 445, -8, 300, 58), (566, 448, 5, 292, 56), (634, 482, 19, 236, 48)):
        a = np.radians(a + g.uniform(-3, 3)); dx, dy = np.sin(a), -np.cos(a)
        for k, (s0, s1) in enumerate(((.04, .34), (.40, .66), (.72, 1.0))): q = Image.new('L', (S, S), 0); e = ImageDraw.Draw(q); w_ = w * (1 - .10 * k); p = [(x + dx * l * s, y + dy * l * s) for s in (s0, s1)]; e.line(p, fill=240 - 14 * k, width=int(w_)); [e.ellipse((u - w_ / 2, v - w_ / 2, u + w_ / 2, v + w_ / 2), fill=240 - 14 * k) for u, v in p]; im = Image.fromarray(np.maximum(np.asarray(im), np.asarray(q)))
    q = Image.new('L', (S, S), 0); e = ImageDraw.Draw(q); [e.ellipse((u - r, v - r, u + r, v + r), fill=232) for u, v, r in ((372, 585, 42), (330, 548, 36), (292, 510, 32), (262, 480, 27))]; im = Image.fromarray(np.maximum(np.asarray(im), np.asarray(q))).filter(ImageFilter.GaussianBlur(7)); a = np.asarray(im, 'f8') / 255
    fine, big = noise(S, S, 3, 3, seed), noise(S, S, 26, 20, seed + 1); ridge = .5 + .5 * np.sin((np.mgrid[0:S, 0:S][0] + 40 * big) * .42 + 6 * big); body = sm(.30, .62, a * (.62 + .34 * big + .20 * fine)) * (.62 + .22 * ridge + .22 * fine); smear = np.zeros((S, S)); run = np.zeros((S, S)); y, x = np.mgrid[0:S, 0:S]
    for k in range(1, 15): smear = np.maximum(smear, np.roll(body, 15 * k, 0) * (np.arange(S)[:, None] > 15 * k) * (1 - k / 15) ** 1.4 * (.20 + .5 * noise(S, S, 200, 4, seed + 2)))
    for _ in range(7): u, v, l, w = g.uniform(395, 660), g.uniform(560, 735), g.uniform(90, 250), g.uniform(5, 9); u2 = u + 5 * np.sin(y / 31 + u); run = np.maximum(run, sm(1.2, .6, np.abs(x - u2) / w) * ((y > v) & (y < v + l)) * (.95 - .25 * (y - v) / l)); run = np.maximum(run, sm(1.1, .7, np.hypot(x - (u + 5 * np.sin((v + l) / 31 + u)), (y - v - l) * .8) / (w * 1.35)))
    al = np.clip(np.maximum(np.maximum(body, smear), run), 0, 1); rim = sm(.1, .5, al) - sm(.55, .95, al); return white(al, .62 + .38 * np.clip(al - .25 * rim, 0, 1))
def art():
    for i in (1, 2): put(f'LoadHand{i}', hand(7 * i), 512, 512)
    n = 256; y, x = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1; r = np.hypot(x, y); put('LoadGlow', white(np.clip(1 - r, 0, 1) ** 2.2), 128, 128);
    h, w = 128, 512; y, x = np.mgrid[0:h, 0:w]; u = x / w; put('LoadLine', white(np.exp(-((y - h / 2) / 2.0) ** 2) * np.sin(np.pi * u) ** .7), 512, 32)
    g = np.random.default_rng(4); a = np.zeros((256, 512)); v = np.zeros((256, 512)); t = 0      # a torn signal: bands of noise that slide over everything
    while t < 256: k = int(g.integers(2, 26)); on = g.random() < .45; a[t:t + k] = on * g.uniform(.25, .9) * (np.repeat(g.random((1, 64)), 8, 1) > g.uniform(.2, .8)); v[t:t + k] = np.repeat(g.random((1, 128)), 4, 1); t += k
    put('LoadTear', white(a, v), 512, 256)
    for k, n in ((0, 'LoadTop'), (1, 'LoadFoot')): y, x = np.mgrid[0:128, 0:256]; u, v = np.abs(x / 127.5 - 1), y / 127.; v = v if k else 1 - v; put(n, white(sm(0, .55, v) * sm(1, .45, u) * .9), 256, 128)
    im = np.asarray(Image.open(HERE + '/ban.jpg').convert('RGB').resize((512, 512), Image.LANCZOS), 'f8') / 255; y, x = np.mgrid[0:512, 0:512]; r = np.hypot((x - 250) / 205, (y - 250) / 262); l = np.clip((im @ (.35, .5, .15) - .035) * 2.3, 0, 1) ** .8 * (1 - .93 * sm(.20, .36, im[..., 1] - im[..., 2])) * sm(1.0, .7, r); eye = sm(.55, .85, im[..., 0] - im[..., 2]) * (im[..., 0] > .8); row = np.repeat(np.random.default_rng(9).normal(0, 1, 64), 8) * 5 * (np.repeat(np.random.default_rng(3).random(64), 8) > .72); ix = np.clip(x + row[:, None], 0, 511).astype(int); l = np.take_along_axis(l, ix, 1); eye = np.take_along_axis(eye, ix, 1); line = .72 + .28 * (y % 4 < 2); c = np.dstack([np.clip(l * 1.15 + .05, 0, 1), l ** 1.7 * .62, l ** 2.0 * .5]) * line[..., None]; c = c * (1 - eye[..., None]) + np.array([1, .93, .8]) * eye[..., None]
    put('BanFace', np.dstack([c, sm(1.06, .80, r)]), 512, 512)
def loading_card():
    """Not a Panel: the loading room drives it. No box: the words hang in the dark of the place itself. Returns everything the script moves."""
    art(); u = Ui('Card', (1500, 1000), 1.66, None, order=45, over=True, bg=None, press=False); g = u.root.comp('CanvasGroup', m_Interactable=0, m_BlocksRaycasts=0); pic = lambda n, x, y, w, h, c, a, name: (lambda q: (q.set(m_PreserveAspect=0, m_Color=rgba(c, a)), q)[1])(u.picture(n, x, y, w, h, name)); pic('LoadTop', 90, 0, 1320, 330, '040403', .86, 'Top Shade'); pic('LoadFoot', 90, 660, 1320, 340, '040403', .92, 'Foot Shade')
    P = [centre(pic(f'LoadHand{k}', x - 170, y - 170, 340, 340, '5a0806', 0., f'Hand {i + 1}')) for i, (k, x, y) in enumerate(((1, 250, 470), (2, 1270, 420), (2, 420, 640), (1, 1090, 610), (1, 760, 500)))]
    e = u.text('NOW ENTERING', 750, 66, 34, DIM, 'Head', 'center', max=700, name='Entering', space=9); [pic('LoadLine', x, 50, 300, 32, 'c8b27a', .75, n) for x, n in ((210, 'Left Line'), (990, 'Right Line'))]; T = lambda n, c: u.text('THE YELLOW HALLS', 750, 170, 150, c, 'Head', 'center', max=1240, fit=.4, name=n); a, b, t = T('Ghost Red', 'c0261a'), T('Ghost Blue', '2b7f9c'), T('Title', 'f4e6c0')
    p = u.wrap('A tip for the road.', 750, 742, 1040, 44, TEXT, 58, align='center', lines=2, name='Tip'); X, W, Y, H = 250, 1000, 866, 24; [u.box(x, Y - 9, 30, H + 18, '77705f', 7, 'a59c84', name=n) for x, n in ((X - 32, 'Left End'), (X + W + 2, 'Right End'))]; rail = u.box(X, Y, W, H, '11120f', 12, '5b5544', .9, 'Tube'); bar = u.part(rail.node, 'fff1c4', 10, .3, 'Light')
    def on(parent, n, w, h, c, a_, k, lo=(1, .5), hi=(1, .5)): q = u.picture(k, 0, 0, w, h, n); q.node.parent.children.remove(q.node); parent.children.append(q.node); q.node.parent = parent; q.node.ui.update(m_AnchorMin=lo, m_AnchorMax=hi, m_AnchoredPosition=(0, 0), m_SizeDelta=(w, h), m_Pivot=(.5, .5)); q.set(m_PreserveAspect=0, m_Color=rgba(c, a_)); return q
    halo = on(bar, 'Halo', 150, 190, 'ffcf6a', .34, 'LoadGlow', (0, 0), (1, 1)); tip = on(bar, 'Spark', 130, 130, 'fff6dc', .95, 'LoadGlow'); pc = u.text('30%', 1250, 924, 46, ACCENT, 'Head', 'right', max=200, name='Percent'); who = u.text('', 250, 924, 32, DIM, max=760, fit=.6, name='With'); v = u.text('Version', 750, 974, 24, '8d8570', align='center', max=900, name='Version'); tear = pic('LoadTear', 120, 75, 1260, 190, 'e8dcc0', 0., 'Tear')
    return u, g, dict(title=t, ghosts=[a, b], tip=p, bar=bar, halo=halo, spark=tip, percent=pc, company=who, version=v, prints=P, tear=tear, entering=e)

FRONT = 5
def ban_screen():
    """Panels that crowd in on somebody who brought a mod of their own. The last one says plainly what happened."""
    u = Ui('Ban Screen', (1400, 900), 1.5, 'BanScreen', order=90, over=True, layer=FRONT, bg=None, press=False); S = u.script; u.box(-5600, -4500, 12600, 9900, '030202', 0, name='Dark'); g = u.root.comp('CanvasGroup', m_Interactable=0, m_BlocksRaycasts=0); first = u.text('', 700, 430, 96, 'ff3a24', 'Head', 'center', max=1300, fit=.4, name='First'); W = []
    for i in range(10):
        with u.group(f'Window {i + 1}', 420, 300, 560, 300, active=False) as n:
            centre(n); u.box(420, 300, 560, 300, '0a0303', 5, 'c0261a', .97, 'Back'); u.box(420, 300, 560, 40, '5a0c08', 5, name='Top'); t = u.text('ape', 440, 321, 25, 'ffb7a8', max=480, name='Name'); l = u.wrap('.', 444, 378, 516, 34, 'ff6a52', 43, lines=5, name='Lines'); r = u.bar(444, 574, 512, 10, '2a0a08', 'ff3a24', name='Gauge', at=.1); k = u.icon('skull', 954, 321, 28, 'ffb7a8', 'Mark'); W.append(dict(root=n, name=t, lines=l, gauge=r, mark=k))
    sk = centre(u.picture('BanFace', 400, 150, 600, 600, 'Face')); sk.set(m_Color=rgba('ffffff', 0.)); q = centre(u.picture('LoadTear', -100, -60, 1600, 1020, 'Tear')); q.set(m_PreserveAspect=0, m_Color=rgba('ff4a30', 0.))
    with u.group('Plain', 200, 130, 1000, 640, active=False) as p:
        u.box(200, 130, 1000, 640, '0e0f0b', 30, LINE, .98, 'Plain Back'); u.text('Banned', 700, 220, 112, 'ff6a4a', 'Head', 'center', max=900, name='Banned'); why = u.wrap('This game found a mod that is not one of ours.', 700, 322, 880, 42, TEXT, 56, 'Label', 'center', 3, name='Why'); u.wrap('That was only a scare. Nothing on your headset or computer was opened, changed or sent anywhere.', 700, 506, 880, 32, DIM, 44, 'Label', 'center', 2, name='Calm'); d = u.text('Hold both grips to go on', 700, 640, 40, ACCENT, 'Label', 'center', max=880, fit=.6, name='Do'); h = u.bar(400, 694, 600, 14, OFF, ACCENT, name='Hold', at=.0)
    S.set(canvas=u.canvas, group=g, first=first, windows=W, face=sk, tear=q, plain=p, why=why, what=d, hold=h); return u
