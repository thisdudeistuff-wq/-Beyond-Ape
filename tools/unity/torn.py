"""The ape in pieces: which parts each piece is made of, and how it lies once it has come to rest. The poses are worked out here, against a real floor, so nothing floats or sinks in."""
import json, os, struct
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); Z = np.load(f'{HERE}/chars/torn.npz'); ARMS = ['arml', 'armr']
# piece: (outside parts, cut faces, bone it is moved by, which soak channel)
PIECES = dict(Whole=(['head', *ARMS, 'torso'], [], 'chest', ()), Head=(['head'], ['neck+'], 'head', (0,)), ArmL=(['arml'], ['arml+'], 'foreL', (1,)), ArmR=(['armr'], ['armr+'], 'foreR', (1,)), Upper=(['head', *ARMS, 'upper'], ['waist-'], 'chest', (2,)), Lower=(['lower'], ['waist+'], 'belly', (2,)),
    Left=(['left', 'arml'], ['split+'], 'chest', (3,)), Right=(['right', 'armr', 'head'], ['split-'], 'chest', (3,)), NoHead=([*ARMS, 'torso'], ['neck-'], 'chest', (0,)), NoArmL=(['head', 'armr', 'torso'], ['arml-'], 'chest', (1,)), NoArmR=(['head', 'arml', 'torso'], ['armr-'], 'chest', (1,)), NoArms=(['head', 'torso'], ['arml-', 'armr-'], 'chest', (1,)), Opened=(['head', *ARMS, 'gaped'], ['open-'], 'chest', (3,)), Pierced=(['head', *ARMS, 'torso'], [], 'chest', ()))
ORDER = ['Whole', 'Head', 'ArmL', 'ArmR', 'Upper', 'Lower', 'Left', 'Right', 'NoHead', 'NoArmL', 'NoArmR', 'NoArms', 'Opened', 'Pierced']       # as in Takedown.cs
HINGE = dict(flapl=np.array([-.088, -.26, .050]), flapr=np.array([.088, -.26, .050]), heart=np.array([.008, -.232, .002]), gash=np.zeros(3))    # what turns, beats or is stuck on, and about which point (in Unity's space)
def V(*a): return np.array(a, 'f8')
def rot(ax, deg): a = np.radians(deg); u = np.array(ax, 'f8') / np.linalg.norm(ax); K = np.array([[0, -u[2], u[1]], [u[2], 0, -u[0]], [-u[1], u[0], 0]]); return np.eye(3) + np.sin(a) * K + (1 - np.cos(a)) * K @ K
X, Y, ZZ = (lambda d: rot((1, 0, 0), d)), (lambda d: rot((0, 1, 0), d)), (lambda d: rot((0, 0, 1), d))
def turned(a, b): a, b = a / np.linalg.norm(a), b / np.linalg.norm(b); v = np.cross(a, b); K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / max(1 + float(a @ b), 1e-6)
class Body:
    """The skeleton, in the space the models were made in: up is +Y, the face looks along -Z."""
    def __init__(s, h): s.names = [b['n'] for b in h['bones']]; s.par = [b['p'] for b in h['bones']]; s.at = np.array([b['at'] for b in h['bones']], 'f8'); s.hands = h['hands']; s.i = {n: k for k, n in enumerate(s.names)}
    def fk(s, L, p0=(0, 0, 0)):
        R, P = [], []
        for k, p in enumerate(s.par): R.append(L[k] if p < 0 else R[p] @ L[k]); P.append(np.array(p0, 'f8') if p < 0 else P[p] + R[p] @ (s.at[k] - s.at[p]))
        return np.array(R), np.array(P)
    def skin(s, L, p0, groups, lod=1):
        R, P = s.fk(L, p0); I = np.concatenate([Z[f'i{lod}_{g}'] for g in groups]); u, inv = np.unique(I, return_inverse=True); q, bi, bw = Z[f'p{lod}'][u].astype('f8'), Z[f'bi{lod}'][u], Z[f'bw{lod}'][u] / 255.; o = np.zeros_like(q)
        for k in range(4): b = bi[:, k]; o += bw[:, k:k + 1] * (np.einsum('nij,nj->ni', R[b], q - s.at[b]) + P[b])
        return o
    def arm(s, L, h, to, out, along, palm, curl, root, p0):
        """Reach a point in the world with one hand. out: where the elbow goes; along: the fingers; palm: what the palm faces."""
        a, b, c = (s.at[s.i[n + h]] for n in ('up', 'fore', 'hand')); inv = root.T; c0 = s.at[0]; loc = lambda w: inv @ (V(*w) - p0) + c0; d = loc(to) - a; l, m = np.linalg.norm(b - a), np.linalg.norm(c - b); k = min(np.linalg.norm(d), (l + m) * .985); d /= np.linalg.norm(d); x = (l * l - m * m + k * k) / (2 * k); o = inv @ V(*out); o -= d * (o @ d); o /= np.linalg.norm(o); e = a + d * x + o * np.sqrt(max(0, l * l - x * x)); w = a + d * k
        U, F = turned(b - a, e - a), turned(c - b, w - e); B = np.array(s.hands[h], 'f8').T; f = inv @ V(*along); f /= np.linalg.norm(f); q = inv @ V(*palm); q -= f * (q @ f); q /= np.linalg.norm(q); g = np.cross(q, f) if np.linalg.det(B) > 0 else np.cross(f, q); H = np.stack([f, g, q], 1) @ B.T
        L[s.i['up' + h]], L[s.i['fore' + h]], L[s.i['hand' + h]] = U, U.T @ F, F.T @ H; s.curl(L, h, curl)
    def curl(s, L, h, deg):
        B = np.array(s.hands[h], 'f8').T; hinge = np.cross(B[:, 0], B[:, 2])
        for t in ('index', 'middle', 'ring', 'pinky', 'thumb'):
            for j in (1, 2): L[s.i[f'{t}{j}{h}']] = rot(hinge, deg * (.6 if t == 'thumb' else 1) * (1.15 if j == 2 else .8))
FLAT = .032                                                                 # how high the middle of a hand lies above the floor
def settle(b, name):
    """Returns (local rotations, root rotation, where the moving bone is above the resting point)."""
    parts, _, main, _ = PIECES[name]; L = [np.eye(3) for _ in b.names]; root = np.eye(3); arms = {}
    def head(neck, skull, jaw=14): L[b.i['neck']], L[b.i['head']], L[b.i['jaw']] = neck, skull, X(-jaw); L[b.i['lidL']] = L[b.i['lidR']] = X(-52)
    # arms: hand (sideways, up from the floor, along the body from the chest) | elbow | fingers | palm | curl. Lying on the back the head points to +Z, face down to -Z.
    if name == 'Whole': root = X(86) @ Y(9); head(Y(24) @ X(4), Y(30) @ ZZ(-6)); arms = dict(L=((-.50, FLAT, .22), (-.4, .5, -.6), (-.7, 0, .7), (0, 1, 0), 34), R=((.42, FLAT, -.34), (.8, .4, 0), (.5, 0, -.8), (0, -1, 0), 22)); L[1] = X(-7)
    elif name == 'NoHead': root = X(-84) @ Y(-8); arms = dict(L=((-.38, FLAT, -.44), (-.8, .4, .3), (-.2, 0, -1), (0, -1, 0), 16), R=((.46, FLAT, .24), (.8, .4, 0), (.5, 0, .85), (0, 1, 0), 36)); L[1] = X(8)
    elif name == 'Opened': root = X(-84) @ Y(5); head(Y(16) @ X(6), Y(34) @ ZZ(8), 20); arms = dict(L=((-.50, FLAT, .12), (-.5, .4, -.6), (-.8, 0, .5), (0, 1, 0), 38), R=((.44, FLAT, -.36), (.8, .4, .2), (.3, 0, -1), (0, 1, 0), 30)); L[1] = X(5)
    elif name == 'Pierced': root = X(80) @ Y(-24); head(Y(-22) @ X(6), Y(-34), 16); arms = dict(L=((-.34, FLAT, -.42), (-.8, .4, .2), (-.3, 0, -1), (0, 1, 0), 32), R=((.50, FLAT, .20), (.4, .5, -.6), (.8, 0, .6), (0, 1, 0), 26)); L[1] = X(-8)
    elif name == 'NoArmL': root = X(82) @ Y(-16); head(Y(-20), Y(-34) @ X(6)); arms = dict(R=((.50, FLAT, .18), (.3, .5, -.7), (.8, 0, .5), (0, 1, 0), 38)); L[1] = X(-9)
    elif name == 'NoArmR': root = X(-80) @ Y(14); head(Y(26) @ X(8), Y(36)); arms = dict(L=((-.44, FLAT, -.38), (-.8, .4, .2), (-.3, 0, -1), (0, -1, 0), 14)); L[1] = X(6)
    elif name == 'NoArms': root = X(84) @ Y(-5); head(Y(-16) @ X(8), Y(-26)); L[1] = X(-12)
    elif name == 'Upper': root = X(-72) @ Y(6); head(X(14) @ Y(-12), X(12) @ Y(-20) @ ZZ(10)); arms = dict(L=((-.30, FLAT, -.52), (-.8, .5, .2), (-.1, 0, -1), (0, -1, 0), 20), R=((.42, FLAT, -.20), (.9, .5, .1), (.6, 0, -.8), (0, -1, 0), 12))
    elif name == 'Lower': root = X(-26) @ ZZ(12)
    elif name == 'Left': root = X(58) @ ZZ(38); arms = dict(L=((-.50, FLAT, -.12), (-.4, .6, .5), (-.9, 0, -.4), (0, 1, 0), 36))
    elif name == 'Right': root = X(62) @ ZZ(-34); head(Y(12) @ ZZ(-6), Y(18)); arms = dict(R=((.52, FLAT, .10), (.4, .6, -.5), (.9, 0, .3), (0, 1, 0), 34))
    elif name == 'Head': root = X(38) @ ZZ(58); head(np.eye(3), np.eye(3), 20)
    else: h = name[3]; q = 1 if h == 'R' else -1; root = X(4) @ ZZ(45 * q); L[b.i['fore' + h]] = rot((0, 0, 1) if 0 else (q * -.7071, -.7071 * -1 * 1, 0), 0) @ rot((0, 0, 1), 0) @ rot(V(q * .7071, .7071, 0), 0); L[b.i['fore' + h]] = rot((0, 0, 1), 0) @ (lambda ax: rot(ax, 34))(V(q * .7071, .7071, 0)); b.curl(L, h, 38)
    L[0] = root; trunk = [g for g in parts if g not in ARMS] or parts; p0 = V(0, 0, 0); p0[1] -= b.skin(L, p0, trunk)[:, 1].min()
    for _ in range(4):
        for h, (to, out, along, palm, curl) in arms.items(): b.arm(L, h, (to[0], to[1], to[2]), out, along, palm, curl, root, p0)
        low = b.skin(L, p0, parts)[:, 1].min()
        if abs(low) < .002: break
        p0[1] -= low * (1 if low < 0 else .6)
    q = b.skin(L, p0, parts); p0[1] -= max(q[:, 1].min(), -.004) if q[:, 1].min() > 0 else 0; q = b.skin(L, p0, parts); mid = q.mean(0); p0[[0, 2]] -= mid[[0, 2]]; R, P = b.fk(L, p0); return L, root, P[b.i[main]], p0
def look(b, name, lod=0): L, root, at, p0 = settle(b, name); return L, p0
