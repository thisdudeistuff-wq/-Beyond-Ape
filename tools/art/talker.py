"""The ape of the Unity game can talk. This is the ape of characters.py with a real mouth: it is sculpted with the jaw down, so that the lips are apart and there are gums, teeth
and a tongue behind them, and then the finished model is closed again by turning the jaw back up. usage: talker.py"""
import sys
from characters import *
import sdf, fiends
DROP = .255; JOINT = V(0, -.045, .045); SLOPE = .2111; CORNER = -.050; H = J = 0      # how far the jaw is down while sculpting; how the lips slope; how far back the corners are
def turn(a): return np.array([[1, 0, 0], [0, math.cos(a), math.sin(a)], [0, -math.sin(a), math.cos(a)]])
DOWN = turn(DROP)
def drop(p): return (np.asarray(p, 'f8') - JOINT) @ DOWN.T + JOINT
def lift(p): return (np.asarray(p, 'f8') - JOINT) @ DOWN + JOINT
def lip(z): return -.050 + .215 * (z + .030)                                          # the line where the lips meet, seen from the side
def rim(a, k, y=0.0): z = -.036 - .071 * k * math.cos(a); return V(.058 * k * math.sin(a), lip(z) + y, z)      # a point on that line, seen from above; k: how far out
def ratio(q): return np.hypot(q[:, 0] / .058, np.minimum(q[:, 2] + .036, 0) / .071)
TONGUE = (0, -.0705, -.062), (.0215, .0062, .033)
class Mouth:
    def carve(m, S, h, j):
        """Jaw, lips and the hole between them."""
        m.H, m.J = h, j; d = lambda *p: tuple(drop(p)); fan = np.linspace(-1.22, 1.22, 9)
        S.ell(d(0, -.077, -.044), (.052, .021, .050), .012, j, R=DOWN).cone(d(-.060, -.062, .030), d(-.020, -.086, -.060), .028, .020, .03, j).cone(d(.060, -.062, .030), d(.020, -.086, -.060), .028, .020, .03, j).ell(d(0, -.082, -.074), (.030, .017, .020), .016, j, R=DOWN)
        S.path([rim(a, .90, .0060) for a in fan], [.0070, .0085, .0095, .0100, .0100, .0100, .0095, .0085, .0070], .012, bone=h); S.path([drop(rim(a, .885, -.0065)) for a in fan], [.0070, .0085, .0095, .0105, .0110, .0105, .0095, .0085, .0070], .012, bone=j)
        n, f = V(0, math.cos(SLOPE), -math.sin(SLOPE)), V(0, math.sin(SLOPE), math.cos(SLOPE)); R = np.stack([V(1, 0, 0), n, f], 1); mid = V(0, lip(CORNER), CORNER) - f * .060
        S.box(tuple(mid - n * .0125), (.090, .0125, .060), .003, .005, h, cut=True, R=R); S.box(d(*(mid + n * .0125)), (.090, .0125, .060), .003, .005, j, cut=True, R=DOWN @ R)
        S.ell((0, -.060, -.066), (.039, .017, .040), .006, h, cut=True); S.ell(d(0, -.069, -.066), (.037, .014, .038), .006, j, cut=True, R=DOWN); S.ell((0, -.066, -.040), (.027, .016, .030), .008, h, cut=True)
        S.path([rim(a, .76, .0095) for a in fan], .0052, .006, bone=h); S.path([drop(rim(a, .72, -.0110)) for a in fan], .0050, .006, bone=j)      # gums
        S.ell(d(*TONGUE[0]), TONGUE[1], .004, j, R=DOWN @ turn(-.05)); S.ell(d(0, -.0700, -.088), (.0150, .0052, .0100), .006, j, R=DOWN)
    def side(m, q):
        """How far a point goes with the jaw: 0 for the upper lip and all above it, 1 for the lower lip and the chin, and in between where the cheek joins them."""
        z = q[:, 2]; top = lip(z); gap = np.maximum(math.sin(DROP) * (JOINT[2] - z), 0); e = .032 * ss(CORNER - .004, .012, z); return np.clip((top + e - q[:, 1]) / np.maximum(gap + 2 * e, 1e-4), 0, 1)
    def weigh(m, q, w):
        w = w.copy(); hj = w[:, m.H] + w[:, m.J]; own = w[:, m.J] / np.maximum(hj, 1e-9); k = lerp(own, m.side(q), ss(.050, .018, q[:, 2])); w[:, m.J], w[:, m.H] = hj * k, hj * (1 - k); return w
    def shut(m, q): k = (m.side(q) * ss(.055, .020, q[:, 2]) * ss(-.20, -.15, q[:, 1]) * ss(.12, .085, np.abs(q[:, 0])))[:, None]; return q * (1 - k) + lift(q) * k
    def inside(m, q, qc):
        top = lip(q[:, 2]); gap = math.sin(DROP) * (JOINT[2] - q[:, 2]); up = q[:, 1] - top; dn = top - gap - q[:, 1]; return ss(.955, .86, ratio(qc)) * ss(.024, .019, up) * ss(.024, .019, dn) * ss(.0, -.012, q[:, 2])
    def paint(m, base, q, wet):
        """q: with the mouth closed."""
        a = lerp(col('8f3d3f'), col('b0605a'), ss(-.4, .5, fbm(q, 60, 3, 31))[:, None]); a = lerp(a, col('1c0507'), (ss(-.066, -.028, q[:, 2]) * .95)[:, None]); t = ellm(q, TONGUE[0], (.026, .0125, .040), .18) * ss(-.078, -.070, q[:, 1]); tc = lerp(col('b5555a'), col('cf7f78'), ss(-.3, .5, fbm(q, 240, 2, 5))[:, None]) * (1 - .35 * ss(.0022, 0, np.abs(q[:, 0])))[:, None]
        return lerp(base, lerp(a, tc, t[:, None]), wet[:, None])
    def teeth(m):
        T = Sculpt()
        for s in (-1, 1):
            for i, (a, r, l) in enumerate(((.118, .0066, .0135), (.352, .0061, .0130), (.590, .0060, .0175), (.830, .0062, .0125), (1.07, .0060, .0115))): p, q = rim(s * a, .775, .0085), rim(s * a, .785, .0085 - l); T.cone(p, q, r, r * (.42 if i == 2 else .90), .0012, m.H)
            for i, (a, r, l) in enumerate(((.098, .0052, .0120), (.292, .0052, .0120), (.505, .0057, .0155), (.750, .0060, .0115), (1.00, .0060, .0105))): p, q = drop(rim(s * a, .735, -.0100)), drop(rim(s * a, .745, -.0100 + l)); T.cone(p, q, r, r * (.42 if i == 2 else .90), .0012, m.J)
        def sh(q, n, x):
            h = fbm(q * V(1, .25, 1), 220, 2, 3) * .0002
            if x.get('height'): return h
            c = m.shut(q); g = np.abs(c[:, 1] - lip(c[:, 2])); a = lerp(col('efe6cf'), col('c2a467'), (ss(.002, .010, g) * .75 + .15 * ss(.1, .5, fbm(q, 90, 2, 9)))[:, None]); return a * (.55 + .45 * x['ao'])[:, None], np.full(len(q), .24), np.zeros(len(q)), np.zeros(len(q)), h
        P, I = T.mesh(.0015); P, I = simplify(P, I, 1500); return [Part(P, I, sh, sculpt=T, group='head', uvscale=1.5)]
def close(path):
    """Turn the jaw back up in a finished model."""
    b = bytearray(open(path, 'rb').read()); n = struct.unpack('<I', b[4:8])[0]; h = json.loads(b[8:8 + n]); N, o = h['n'], 8 + n; j = [q['n'] for q in h['bones']].index('jaw'); at = lambda k, t, c: np.frombuffer(b, t, N * c, o + h[k]).reshape(N, c)
    w = (at('sw', 'u1', 4) / 255. * (at('si', 'u1', 4) == j)).sum(1)[:, None]; P = at('p', '<f4', 3).astype('f8'); Q = P * (1 - w) + lift(P) * w; q = at('nr', 'i1', 4).copy(); v = q[:, :3] / 127.; v = v * (1 - w) + (v @ DOWN) * w; v /= np.maximum(np.linalg.norm(v, axis=1, keepdims=True), 1e-9); q[:, :3] = np.round(v * 127); h['box'] = [*Q.min(0).round(4).tolist(), *Q.max(0).round(4).tolist()]
    b[o + h['p']:o + h['p'] + N * 12] = Q.astype('<f4').tobytes(); b[o + h['nr']:o + h['nr'] + N * 4] = q.tobytes(); js = json.dumps(h, separators=(',', ':')).encode(); js += b' ' * (-len(js) % 4); open(path, 'wb').write(b'BAM1' + struct.pack('<I', len(js)) + js + bytes(b[o:])); print('closed', w.max(), float(np.abs(Q - P).max()))
if __name__ == '__main__': sdf.OUT, sdf.Encoder = os.path.join(ROOT, 'tools', 'unity'), fiends.Pictures; ape(mouth=Mouth()); close(os.path.join(ROOT, 'tools', 'unity', 'chars', 'ape.msh'))
