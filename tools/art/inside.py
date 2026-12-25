"""What is inside an ape, everywhere at once: a small 3D scan that a clean cut at any place and any angle can look into (see Slicer.cs and the _SLICE part of Character.shader).
One box holds the trunk with the head, and beside it one arm, laid straight; the other arm is its mirror image. usage: inside.py -> tools/unity/chars/inside.npz
near: skin depth, bone, organs, hollows, as distances in 8 bits | tone: the colour of the nearest organ and how patterned it is."""
import sys
import torn as T_
from torn import *
VOX = .006; LOW, HIGH = V(-.300, -.582, -.126), V(.300, .198, .234)          # of the trunk, in the space the models are made in
SH = V(.19, -.19, .07); AX = V(U, -U, 0); AU = V(U, U, 0); ARM = (.060, .806); HALF = .102      # an arm: where it starts, which way it goes, and how much of it is in the box
SPAN = dict(skin=(-.012, .052), bone=(-.012, .020), organ=(-.012, .020), hollow=(-.012, .020))
BRAIN, EYE, CORD, FATTY, STOMACH = range(20, 25)
TONE = {LUNG: ('cf8c90', .55), HEART: ('9a1f28', .25), PLUM: ('6e2f3c', .15), OCHRE: ('c08a4a', .2), PIPE: ('dcb7a6', 0), RED: ('b8202a', 0), BLUE: ('4a5c90', 0), GUT: ('d99284', .3), BRAIN: ('d9a79c', 1), EYE: ('efe9dd', 0), CORD: ('ecd9a0', 0), STOMACH: ('c77f6b', .35), MARROW: ('3a0b10', 0)}

def bones():
    B = Sculpt()
    spine(B, -.050, -.505, 15); B.path([(0, -.030, .118), (0, -.060, .126)], .020, .004, bone=0, mat=BONE)
    for s in (-1, 1):
        for i in range(8):
            y = -.140 - i * .0275; end = (2.98, 2.98, 2.96, 2.94, 2.90, 2.80, 2.35, 1.95)[i]; P_ = [(s * .024, y, .122)] + [round_(s, y - .020 * (a / 2.75) ** 1.6, a) for a in np.linspace(.60, end, 12)]; B.path(P_, [.0070] * 10 + [.0066, .0062, .0058], .002, bone=0, mat=BONE)
        c0 = (s * .014, -.138, front(s * .014, -.138) + .020); B.path([c0, (s * .070, -.128, .010), (s * .130, -.140, .040), (s * .176, -.160, .058)], [.0085, .0070, .0070, .0085], .003, bone=0, mat=BONE)      # collar bone
        t = .30 * s; R = np.array([[math.cos(t), 0, math.sin(t)], [0, 1, 0], [-math.sin(t), 0, math.cos(t)]]); B.ell((s * .108, -.212, .148), (.044, .056, .0060), .004, 0, BONE, R=R).cone((s * .080, -.176, .160), (s * .172, -.166, .112), .0070, .0080, .004, 0, BONE)      # shoulder blade
        B.ell((s * .186, -.186, .070), (.0290,) * 3, .003, 0, BONE); t = .55 * s; R = np.array([[math.cos(t), 0, math.sin(t)], [0, 1, 0], [-math.sin(t), 0, math.cos(t)]]); B.ell((s * .062, -.462, .082), (.044, .046, .0085), .006, 0, BONE, R=R).cone((s * .030, -.500, .010), (s * .070, -.470, .040), .0080, .0090, .005, 0, BONE).cone((s * .070, -.470, .040), (s * .080, -.462, .070), .0090, .0090, .005, 0, BONE)      # hip
        B.path([(s * .058, -.020, .062), (s * .052, -.062, .030), (s * .038, -.078, -.026), (0, -.086, -.056)], [.0085, .0105, .0105, .0110], .004, bone=0, mat=BONE); B.path([(s * .062, .014, .040), (s * .066, .004, .000), (s * .046, -.022, -.036)], .0070, .004, bone=0, mat=BONE)      # jaw and cheek
    B.path([(0, y, front(0, y) + .0185) for y in np.linspace(-.138, -.318, 9)], [.0110, .0100, .0098, .0098, .0098, .0098, .0094, .0080, .0052], .003, bone=0, mat=BONE)
    B.path([(-.046, -.047, -.016), (-.024, -.055, -.066), (.024, -.055, -.066), (.046, -.047, -.016)], .0072, .002, bone=0, mat=BONE).ell((0, -.034, -.040), (.044, .012, .036), .006, 0, BONE)      # upper jaw
    return B
def arm_bones():
    B = Sculpt(); at = lambda t, u=0, z=0: tuple(SH + AX * t + AU * u + V(0, 0, z)); g = lambda n: h_[n]; h_ = {k: np.array(v) for k, v in JOINT.items()}
    B.path([at(0), at(.05), at(.15), at(.25), at(.288)], [.0250, .0150, .0128, .0140, .0200], .006, bone=0, mat=BONE).ell(at(.292, 0, 0), (.021, .021, .026), .006, 0, BONE)
    B.path([at(.318, .012, -.010), at(.40, .013, -.013), at(.50, .010, -.016), at(.585, .006, -.016)], [.0125, .0082, .0086, .0125], .003, bone=0, mat=BONE).path([at(.306, -.012, .012), at(.40, -.013, .014), at(.50, -.010, .016), at(.580, -.006, .018)], [.0140, .0090, .0078, .0095], .003, bone=0, mat=BONE)
    for u, z in ((.006, -.020), (.006, .000), (.004, .020), (-.008, -.010), (-.008, .012)): B.ell(at(.606, u, z), (.0115,) * 3, .001, 0, BONE)
    for n in ('index', 'middle', 'ring', 'pinky', 'thumb'):
        a, b = h_[n + '1R'], h_[n + '2R']; d = (b - a) / np.linalg.norm(b - a); w = np.array(at(.618, 0, (a[2] - .07) * .62)) if n != 'thumb' else np.array(at(.604, -.004, -.024)); r = .0072 if n != 'pinky' else .0062; e = b + d * (.030 if n != 'thumb' else .028)
        gap = lambda p, q, m=.0045: (p + (q - p) / np.linalg.norm(q - p) * m, q - (q - p) / np.linalg.norm(q - p) * m)
        for p, q, k in ((w, a, 1), (a, b, .95), (b, e, .85)): p_, q_ = gap(p, q); m = (p_ + q_) / 2; B.path([tuple(p_), tuple(m), tuple(q_)], [r * 1.12 * k, r * .82 * k, r * 1.05 * k], .002, bone=0, mat=BONE)
    return B
JOINT = {b[0]: tuple(b[2]) for b in BN} if isinstance(BN[0], (list, tuple)) else {}

def organs():
    """Each in its own sculpt, so that neighbours keep a line between them. Later ones lie in front of earlier ones where they overlap."""
    L = []; add = lambda m: L.append((m, Sculpt())) or L[-1][1]
    for s in (-1, 1):
        A = add(LUNG); A.ell((s * .052, -.176, .056), (.034, .046, .050), .006, 0, LUNG).ell((s * .060, -.226, .050), (.042, .052, .060), .006, 0, LUNG).ell((s * .062, -.276, .058), (.040, .038, .054), .006, 0, LUNG)
    h = add(HEART); h.ell((.008, -.226, .014), (.032, .034, .030), .010, 0, HEART).ell((.018, -.254, .008), (.024, .030, .024), .012, 0, HEART); h = add(MARROW); h.ell((.000, -.224, .016), (.0105, .017, .0110), .001, 0, MARROW).ell((.021, -.240, .012), (.0100, .021, .0105), .001, 0, MARROW)      # and its two rooms
    p = add(PLUM); p.ell((-.036, -.334, .036), (.062, .032, .054), .004, 0, PLUM).ell((.018, -.332, .020), (.038, .020, .036), .010, 0, PLUM); p = add(STOMACH); p.ell((.050, -.342, .046), (.038, .032, .040), .004, 0, STOMACH); p = add(MARROW); p.ell((.052, -.342, .046), (.024, .017, .026), .001, 0, MARROW)
    for s in (-1, 1): k = add(PLUM); k.ell((s * .058, -.372, .112), (.020, .032, .017), .002, 0, PLUM)
    for row in range(3):      # coils, lying across, each layer a little apart from the next
        for z in (.002, .040, .078):
            a = add(GUT); y = -.392 - .036 * row; w = (.074, .072, .056)[row]; x = np.linspace(-w, w, 9); a.path([(float(q), y + .007 * math.sin(i * 1.9 + row * 2 + z * 60), z + .006 * math.cos(i * 1.4 + row)) for i, q in enumerate(x)], .0166, .001, bone=0, mat=GUT); a = add(OCHRE); a.path([(float(q), y + .007 * math.sin(i * 1.9 + row * 2 + z * 60), z + .006 * math.cos(i * 1.4 + row)) for i, q in enumerate(x)], .0085, .001, bone=0, mat=OCHRE)
    a = add(RED); a.path([(.004, -.200, .030), (.004, -.166, .046), (.006, -.190, .088), (.006, -.300, .096), (.004, -.440, .098)], [.0110, .0110, .0100, .0092, .0080], .003, bone=0, mat=RED); a = add(BLUE); a.path([(-.018, -.150, .040), (-.018, -.205, .030), (-.016, -.300, .086), (-.014, -.440, .094)], [.0085, .0090, .0090, .0080], .003, bone=0, mat=BLUE)
    p = add(PIPE); p.path([(0, -.040, .040), (0, -.100, .040), (0, -.172, .042)], .0150, .002, bone=0, mat=PIPE); p = add(MARROW); p.path([(0, -.030, .040), (0, -.100, .040), (0, -.176, .042)], .0098, .001, bone=0, mat=MARROW); p = add(GUT); p.path([(0, -.040, .068), (0, -.180, .072), (.020, -.310, .070)], .0072, .001, bone=0, mat=GUT)
    for s in (-1, 1): a = add(RED); a.path([(s * .036, -.030, .062), (s * .034, -.130, .056), (s * .020, -.160, .046)], .0066, .001, bone=0, mat=RED); a = add(BLUE); a.path([(s * .053, -.030, .070), (s * .052, -.130, .060), (s * .024, -.152, .040)], .0066, .001, bone=0, mat=BLUE); a = add(EYE); a.ell((s * .040, .010, -.0325), (.0225,) * 3, .001, 0, EYE); a = add(MARROW); a.ell((s * .040, .010, -.050), (.0100, .0100, .0050), .001, 0, MARROW)
    a = add(CORD); a.path([(0, -.020, .112), (0, -.060, .148), (0, -.200, .164), (0, -.300, .162), (0, -.480, .146)], .0064, .001, bone=0, mat=CORD); return L
def arm_organs():
    at = lambda t, u=0, z=0: tuple(SH + AX * t + AU * u + V(0, 0, z)); L = []
    for m, u, z, r in ((RED, -.026, .014, .0062), (BLUE, -.028, -.012, .0060), (BLUE, .036, .006, .0040), (CORD, -.018, .030, .0036)): A = Sculpt(); A.path([at(.0, u, z), at(.20, u * .95, z), at(.30, u * 1.15, z), at(.45, u * .7, z * 1.1), at(.60, u * .5, z)], [r, r, r, r * .85, r * .7], .002, bone=0, mat=m); L.append((m, A))
    return L

def hold(d, k): lo, hi = SPAN[k]; return np.round((np.clip(d, lo, hi) - lo) / (hi - lo) * 255).astype('u1')
def scan(P, bone, inner, trunk):
    """What is at these points."""
    f = S.f(P); near = np.abs(f) < .06; skin = -f; q = P[near]; skin[near] += disp(q - S.grad(q) * f[near][:, None])      # the model's fur stands out from the shape under it
    b = bone.f(P); D = [np.full(len(P), 9., 'f4')] ; ids = [0]
    if trunk:
        # The skull follows the shape of the head at an even depth. What it closes around is brain, folded, in two halves.
        cran = Sculpt(); cran.ell((0, .070, .072), (.104, .094, .112), .02, 0, 0); c = cran.f(P); deep = np.minimum(skin, -c + .006); shell = np.maximum(np.abs(deep - .0125) - .0042, -(P[:, 1] + .010 - .30 * (P[:, 2] - .05))); shell = np.maximum(shell, c - .010); face = Sculpt(); face.ell((0, .004, -.036), (.058, .034, .034), .006, 0, 0); hole = Sculpt()
        for s in (-1, 1): hole.ell((s * .040, .010, -.036), (.0275, .0260, .0300), .002, 0, 0).ell((s * .010, -.012, -.070), (.0070, .0130, .0180), .002, 0, 0)
        b = np.minimum(b, np.minimum(shell, np.maximum(np.maximum(face.f(P), -hole.f(P)), .0085 - skin))); brain = np.maximum(.0190 - deep, -(P[:, 1] - .004 - .10 * (P[:, 2] - .05))); brain = np.maximum(brain, .0011 - np.abs(P[:, 0])); D.append(np.maximum(brain, c).astype('f4')); ids.append(BRAIN)
    b = np.maximum(b, .0070 - skin)                                         # nothing hard comes closer to the skin than this
    for m, A in inner:
        d = A.f(P).astype('f4')
        for k in range(1, len(D)): D[k] = np.maximum(D[k], -d + .0009)      # it takes its room from whatever was there
        D.append(d); ids.append(m)
    D = np.stack(D, 1); D[:, 1:] = np.maximum(D[:, 1:], (.0100 - skin)[:, None]); D[:, 1:] = np.maximum(D[:, 1:], (.0008 - b)[:, None]); near = D.argmin(1); o = D[np.arange(len(P)), near]; kind = np.array(ids)[near]
    if trunk: h = Sculpt(); h.ell((0, -.232, .048), (.100, .118, .070), .012, 0, 0).ell((0, -.402, .048), (.088, .098, .074), .016, 0, 0); hollow = np.maximum(h.f(P), .0170 - skin)
    else: hollow = np.full(len(P), 9.)
    rgb = np.zeros((len(P), 4))
    for m, (c, k) in TONE.items(): rgb[kind == m] = (*col(c), k)
    return np.stack([hold(skin, 'skin'), hold(b, 'bone'), hold(o, 'organ'), hold(hollow, 'hollow')], 1), rgb
def grid_(lo, n, st): return np.stack(np.meshgrid(*[np.arange(k) * st for k in n], indexing='ij'), -1).reshape(-1, 3) + lo
if __name__ == '__main__':
    n = np.round((HIGH - LOW) / VOX).astype(int) + 1; m = np.array([int(round(2 * HALF / VOX)) + 1, int(round((ARM[1] - ARM[0]) / VOX)) + 1, int(round(2 * HALF / VOX)) + 1]); W = np.array([n[0] + 1 + m[0], n[1], n[2]]); W += W % 2; print('trunk', n, 'arm', m, 'box', W, 'MB', np.prod(W) * 4.5 / 1e6); assert m[1] <= W[1] and m[2] <= W[2]
    near = np.zeros((*W, 4), 'u1'); near[..., 1:] = 255; tone = np.zeros((*(W // 2), 4)); q = lambda P, trunk: scan(P, BB if trunk else AB, OO if trunk else AO_, trunk); BB, AB, OO, AO_ = bones(), arm_bones(), organs(), arm_organs()
    arm = lambda G: SH + AX * (G[:, 1:2] + ARM[0]) + AU * (G[:, 0:1] - HALF) + V(0, 0, 1) * (G[:, 2:3] - HALF)
    near[:n[0], :n[1], :n[2]] = q(grid_(LOW, n, VOX), 1)[0].reshape(*n, 4); near[n[0] + 1:n[0] + 1 + m[0], :m[1], :m[2]] = q(arm(grid_(V(0, 0, 0), m, VOX)), 0)[0].reshape(*m, 4)
    h = W // 2; C = (grid_(V(0, 0, 0), h, 2.) + .5); left = C[:, 0] < n[0]; t = np.zeros((len(C), 4)); t[left] = q(LOW + C[left] * VOX, 1)[1]; t[~left] = q(arm((C[~left] - V(n[0] + 1, 0, 0)) * VOX), 0)[1]; tone = t.reshape(*h, 4); tone[..., :3] = np.sqrt(np.clip(tone[..., :3], 0, 1))
    np.savez_compressed(os.path.join(ROOT, 'tools', 'unity', 'chars', 'inside.npz'), near=near, tone=np.round(tone * 255).astype('u1'), low=LOW, high=HIGH, vox=VOX, first=n[0] + 1, arm=np.array([*ARM, HALF]), count=n, sleeve=m); print('done')
