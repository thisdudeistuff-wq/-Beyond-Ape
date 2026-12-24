"""What there is to play with in the sandbox: toys, the hidden ducks, the rings of the climb, the fans of the shaft, the bell and the sheet of falling water. Unity's own space, metres."""
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from ub import *
from levels import shader, tex3
import machines as MC, pieces as PC, signs as SG, textures as X
S = 1024
# where things are in the picture: x0, y0, x1, y1 in texels from the top left
AT = dict(ball=(0, 0, 512, 256), melon=(512, 0, 1024, 256), keg=(0, 256, 512, 512), kegtop=(512, 256, 768, 512), tyre=(768, 256, 1024, 512), **{f'block{i}': (i * 256, 512, i * 256 + 256, 768) for i in range(4)}, yellow=(0, 768, 128, 896), orange=(128, 768, 256, 896), black=(256, 768, 384, 896), white=(384, 768, 512, 896), rubber=(512, 768, 640, 896))
def picture():
    im = Image.new('RGB', (S, S), (90, 90, 90)); d = ImageDraw.Draw(im); r = np.random.default_rng(12)
    for i, c in enumerate(((222, 58, 44), (244, 240, 228), (36, 108, 190), (244, 240, 228), (246, 188, 36), (244, 240, 228), (40, 150, 84), (244, 240, 228))): d.rectangle((i * 64, 0, i * 64 + 64, 256), fill=c)
    d.rectangle((0, 0, 512, 16), fill=(244, 240, 228)); d.rectangle((0, 240, 512, 256), fill=(244, 240, 228))
    d.rectangle((512, 0, 1024, 256), fill=(52, 104, 34))
    for k in range(12):
        x = 512 + k * 42.67 + 12; w = [r.uniform(6, 13) for _ in range(33)]; p = [(x + np.sin(j * .9 + k) * 4 + w[j], j * 8) for j in range(33)]; q = [(x + np.sin(j * .9 + k) * 4 - w[j] * .7, j * 8) for j in range(33)]; d.polygon(p + q[::-1], fill=(18, 48, 18))
    f = lambda s: SG.font(s)
    d.rectangle((0, 256, 512, 512), fill=(176, 34, 24)); d.rectangle((0, 346, 512, 422), fill=(236, 226, 204))
    for y in (266, 272, 494, 500): d.line((0, y, 512, y), fill=(120, 20, 15), width=3)
    for x in (128, 384): d.text((x, 384), 'BOOM', font=f(66), fill=(26, 24, 24), anchor='mm')
    for x in (0, 256, 512): d.polygon(((x - 30, 414), (x, 354), (x + 30, 414)), fill=(232, 158, 22), outline=(26, 24, 24)); d.text((x, 397), '!', font=f(40), fill=(26, 24, 24), anchor='mm')
    d.rectangle((512, 256, 768, 512), fill=(150, 30, 22)); d.ellipse((520, 264, 760, 504), outline=(96, 16, 12), width=8); d.ellipse((560, 304, 720, 464), fill=(164, 34, 25), outline=(110, 18, 13), width=5); d.ellipse((622, 330, 658, 366), fill=(44, 42, 42))
    d.rectangle((768, 256, 1024, 512), fill=(34, 33, 34))
    for i in range(32): y = 256 + i * 8; d.line((768, y, 896, y + 10), fill=(16, 16, 17), width=3); d.line((1024, y, 896, y + 10), fill=(16, 16, 17), width=3)
    for i, (c, t) in enumerate((((196, 60, 46), 'A'), ((44, 104, 164), 'P'), ((226, 168, 42), 'E'), ((58, 138, 82), '?'))):
        x, y = i * 256, 512; d.rectangle((x, y, x + 256, y + 256), fill=(206, 166, 112))
        for k in range(26): a = y + k * 10 + r.uniform(-3, 3); g = r.uniform(-14, 10); d.line((x, a, x + 256, a + r.uniform(-7, 7)), fill=tuple(int(v + g) for v in (198, 156, 102)), width=int(r.uniform(1, 4)))
        d.rounded_rectangle((x + 14, y + 14, x + 242, y + 242), 16, outline=c, width=16); d.text((x + 128, y + 130), t, font=f(150), fill=c, anchor='mm')
    for k, c in dict(yellow=(246, 196, 30), orange=(236, 104, 20), black=(14, 14, 16), white=(240, 240, 236), rubber=(30, 29, 30)).items(): d.rectangle(AT[k], fill=c)
    a = np.asarray(im, 'f8') / 255; n = np.asarray(Image.fromarray((r.random((256, 256)) * 255).astype('u1')).resize((S, S), Image.BICUBIC).filter(ImageFilter.GaussianBlur(1)), 'f8') / 255; big = np.asarray(Image.fromarray((r.random((20, 20)) * 255).astype('u1')).resize((S, S), Image.BICUBIC), 'f8') / 255
    a = a * (.90 + .10 * n + .10 * big)[..., None]; wear = np.clip((big * .6 + n * .5 - .83) * 9, 0, 1)[..., None] * .34; wear[:, :] *= (np.arange(S) >= 256)[:, None, None] * (np.arange(S) < 768)[:, None, None]; return (np.clip(a * (1 - wear) + np.array((.42, .38, .34)) * wear, 0, 1) * 255).astype('u1')
def uv(k, u, v): x0, y0, x1, y1 = AT[k]; return np.stack([(x0 + 2 + np.asarray(u) * (x1 - x0 - 4)) / S, 1 - (y1 - 2 - np.asarray(v) * (y1 - y0 - 4)) / S], -1)
class Toy(MC.Form):
    def ball(s, c, r, k, n=20, m=12, R=None, squeeze=None):
        """A ball, or an egg: r is how big it is along each axis. squeeze(P) may push its points about."""
        a, b = np.meshgrid(np.linspace(0, 2 * np.pi, n + 1), np.linspace(0, np.pi, m + 1)); q = np.stack([np.sin(b) * np.cos(a), -np.cos(b), np.sin(b) * np.sin(a)], -1); P = q * np.asarray(r)
        if squeeze: P = squeeze(P)
        du, dv = np.gradient(P, axis=1), np.gradient(P, axis=0); du[:, 0] = du[:, -1] = (P[:, 1] - P[:, -2]) / 2; N = np.cross(du, dv); l = np.linalg.norm(N, axis=-1, keepdims=True); N = np.where(l > 1e-9, N / np.maximum(l, 1e-9), q); N = np.where((N * q).sum(-1, keepdims=True) < 0, -N, N); N[0], N[-1] = (0, -1, 0), (0, 1, 0)
        if R is not None: P, N = P @ np.asarray(R).T, N @ np.asarray(R).T
        T = [(j * (n + 1) + i + x, j * (n + 1) + i + y, j * (n + 1) + i + z) for j in range(m) for i in range(n) for x, y, z in ((0, 1, n + 1), (1, n + 2, n + 1))]; s.tri((P + np.asarray(c)).reshape(-1, 3), N.reshape(-1, 3), uv(k, a / (2 * np.pi), b / np.pi).reshape(-1, 2), T); return s
    def lathe(s, prof, k, seg=24, axis=1, reach=None):
        """A profile of (radius, height) spun round an axis, with its own piece of the picture along it."""
        p = np.asarray(prof, 'f8'); L = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]; L /= L[-1]; a = np.linspace(0, 2 * np.pi, seg + 1); o = [(axis + 1) % 3, (axis + 2) % 3]
        for i in range(len(p) - 1):
            d = p[i + 1] - p[i]; nn = np.array((d[1], -d[0])) / max(1e-9, np.hypot(*d)); q = np.zeros((2, seg + 1, 3)); N = np.zeros_like(q)
            for e in (0, 1): q[e, :, o[0]], q[e, :, o[1]], q[e, :, axis] = p[i + e, 0] * np.cos(a), p[i + e, 0] * np.sin(a), p[i + e, 1]; N[e, :, o[0]], N[e, :, o[1]], N[e, :, axis] = nn[0] * np.cos(a), nn[0] * np.sin(a), nn[1]
            flat = k + 'top' if k + 'top' in AT and abs(nn[1]) > .9 else None; U = uv(flat, .5 + q[..., o[0]] / p[:, 0].max() * .5, .5 + q[..., o[1]] / p[:, 0].max() * .5) if flat else uv(k, np.stack([a, a]) / (2 * np.pi), np.stack([np.full(seg + 1, L[i]), np.full(seg + 1, L[i + 1])]))
            s.tri(q.reshape(-1, 3), N.reshape(-1, 3), U.reshape(-1, 2), [(j + x, j + y, j + z) for j in range(seg) for x, y, z in ((0, 1, seg + 1), (1, seg + 2, seg + 1))])
        return s
    def cube(s, h, k, bevel=.022):
        E = np.eye(3); b = bevel
        for a in range(3):
            i, j = (a + 1) % 3, (a + 2) % 3; i, j = (i, j) if j == 1 or (i != 1) else (j, i)
            for g in (-1, 1): q = [E[a] * g * h + E[i] * x * (h - b) + E[j] * y * (h - b) for x, y in ((-1, -1), (1, -1), (-1, 1), (1, 1))]; m = g if a == 2 else -g; s.tri(q, [E[a] * g] * 4, uv(k, [.5 - .46 * m, .5 + .46 * m, .5 - .46 * m, .5 + .46 * m], [.04, .04, .96, .96]), [(0, 1, 2), (1, 3, 2)])
            for x in (-1, 1):
                for y in (-1, 1): n1, n2 = E[i] * x, E[j] * y; q = [E[a] * t * (h - b) + v for t in (-1, 1) for v in (n1 * h + n2 * (h - b), n1 * (h - b) + n2 * h)]; s.tri(q, [n1, n2, n1, n2], uv(k, [.02, .035, .02, .035], [.1, .1, .9, .9]), [(0, 1, 2), (1, 3, 2)])
        for x in (-1, 1):
            for y in (-1, 1):
                for z in (-1, 1): e = np.array([x, y, z]); s.tri([e * (h - b) + E[a] * e[a] * b for a in range(3)], [E[a] * e[a] for a in range(3)], uv(k, [.02, .03, .02], [.02, .02, .03]), [(0, 1, 2)])
        return s
def duck(f, body='yellow', beak='orange'):
    def rump(P): P = P.copy(); t = np.clip((-P[..., 2] - .05) / .10, 0, 1); P[..., 1] += .075 * t ** 1.6; P[..., 0] *= 1 - .45 * t; P[..., 1] = np.maximum(P[..., 1], -.078); return P
    f.ball((0, -.035, -.012), (.098, .085, .135), body, 22, 14, squeeze=rump); f.ball((0, .082, .050), (.068, .066, .068), body, 18, 12)
    f.ball((0, .066, .118), (.036, .010, .034), beak, 12, 6, R=MC.rx(-.12)); f.ball((0, .055, .110), (.028, .008, .026), beak, 12, 6, R=MC.rx(.18))
    for x in (-1, 1): f.ball((x * .037, .103, .095), (.0155, .0165, .0130), 'white', 10, 6); f.ball((x * .0395, .103, .1035), (.0090, .0100, .0075), 'black', 10, 6); f.ball((x * .088, -.028, -.022), (.020, .045, .072), body, 12, 8, R=MC.rx(-.30))
    return f
def build():
    """Meshes and materials. Returns (meshes, materials)."""
    F = MeshFile(f'{BASE}/Art/Meshes/Toys.asset'); T = X.T; t = tex(PC.put(Image.fromarray(picture()), f'{T}/Props/Toys', wrap=1, aniso=4, android=48)); q = dict(MC.Q)
    c = lambda n, m, tint, rough=0, metal=0, glow=(0, 0, 0): material(f'{BASE}/Art/Materials/Toys/{n}.mat', shader('Character'), m, dict(_RoughnessOffset=rough, _MetallicOffset=metal, _Rim=.12), dict(_BaseColor=(*tint, 1), _EmissionColor=(*glow, 1)))
    q.update(shiny=c('Shiny Toys', dict(_BaseMap=t), (1, 1, 1), -.42), dull=c('Dull Toys', dict(_BaseMap=t), (1, 1, 1), -.02), gold=c('Gold', {}, (1.0, .66, .18), -.55, .85, (.05, .03, .004)), brass=c('Brass', tex3(T + '/Surfaces/PaintMetal'), (1.05, .74, .34), -.30, .8), hoop=c('Ring', {}, (.1, .3, .35), 0, 0, (.10, .55, .65)))
    q['falls'] = material(f'{BASE}/Art/Materials/Water/Falls.mat', shader('Falls'), {}, dict(_Speed=1), dict(_Tint=(.62, .82, .84, 1), _RoomLight=(.9, 1.0, .92, 1)))
    r = dict(ball=Toy().ball((0, 0, 0), (.17,) * 3, 'ball', 24, 14).ref2(F, 'Ball'), melon=Toy().ball((0, 0, 0), (.150, .150, .185), 'melon', 22, 12, ).ref2(F, 'Melon'), duck=duck(Toy()).ref2(F, 'Duck'))
    r['keg'] = Toy().lathe([(0, -.27), (.20, -.27), (.215, -.255), (.215, -.235), (.225, -.225), (.232, -.10), (.232, .10), (.225, .225), (.215, .235), (.215, .255), (.20, .27), (0, .27)], 'keg', 26).ref2(F, 'Keg')
    r['tyre'] = Toy().lathe([(.17, -.075), (.235, -.098), (.29, -.090), (.325, -.062), (.330, 0), (.325, .062), (.29, .090), (.235, .098), (.17, .075), (.182, 0), (.17, -.075)], 'tyre', 28).ref2(F, 'Tyre')
    for i in range(4): r[f'block{i}'] = Toy().cube(.28, f'block{i}').ref2(F, f'Block {i + 1}')
    a = np.linspace(0, 2 * np.pi, 13); r['hoop'] = Toy().lathe([(.50 + .030 * np.cos(v), .030 * np.sin(v)) for v in a[::-1]], 'white', 40, axis=2).ref2(F, 'Ring')
    r['bell'] = Toy().lathe([(0, .30), (.06, .30), (.13, .27), (.17, .18), (.19, 0), (.23, -.16), (.31, -.27), (.30, -.29), (.27, -.27), (.20, -.15), (.16, 0), (.13, .16), (0, .20)][::-1], 'white', 30).ref2(F, 'Bell'); r['clapper'] = Toy().lathe([(0, -.33), (.045, -.31), (.05, -.27), (.02, -.24), (.014, .18), (0, .18)], 'white', 12).ref2(F, 'Clapper'); r['yoke'] = MC.Form(.6).box((0, .36, 0), (.62, .10, .10), .015).turn((0, .30, 0), (0, 1, 0), [(.035, 0), (.035, .10), (0, .10)], 12).ref2(F, 'Bell Yoke')
    f = MC.Form(1.2).turn((0, -.20, 0), (0, 1, 0), [(.42, 0), (.42, .26), (.30, .34), (0, .36)], 24)
    for i in range(6): w = i * np.pi / 3; Y = np.array([[np.cos(w), 0, np.sin(w)], [0, 1, 0], [-np.sin(w), 0, np.cos(w)]]); [f.box(Y @ np.array((.40 + (k + .5) * .66, 0, 0)), (.70, .035, .82 - k * .07), .010, Y @ MC.rx(.62 - k * .10)) for k in range(4)]
    r['fan'] = f.ref2(F, 'Fan')
    n, m = 14, 26; x, y = np.meshgrid(np.linspace(-.5, .5, n + 1), np.linspace(0, 1, m + 1)); z = -.42 * np.sqrt(np.clip(y * 2.2, 0, 1)) - .05 * np.cos(x * 9) * np.clip(y * 6, 0, 1); P = np.stack([x * (1 + .10 * y), -y, z], -1).reshape(-1, 3); I = [v for j in range(m) for i in range(n) for a in (j * (n + 1) + i,) for v in (a, a + 1, a + n + 1, a + 1, a + n + 2, a + n + 1)]
    r['falls'] = PC.flat(F, 'Falls', P, np.tile([0, 0, -1.], (len(P), 1)), np.stack([x + .5, y], -1).reshape(-1, 2), I); F.save(); return r, q
MC.Form.ref2 = lambda s, F, name: PC.flat(F, name, s.P, s.N, s.U, s.I)
