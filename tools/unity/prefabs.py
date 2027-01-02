"""Everything that is spawned or placed: characters, puzzle parts, shop items, lobby furniture, the player's rig and the App object."""
import json, sys
from ub import *
from levels import LEVELS, Lvl, screen, shader, tex3
from uikit import Ui
import arms as AR, audio as AU, characters as CH, contest as CT, farm as FM, machines as MC, mining as MN, pieces as PC, things as TH, toys as TY, ui as UI
import textures as X
P = BASE + '/Prefabs'; M = BASE + '/Art/Materials'
WORLD, CLEAR, BODY, LOADING, FRONT = 6, 7, 8, 10, 5
def lin(h): return [v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in ((h >> 16 & 255) / 255, (h >> 8 & 255) / 255, (h & 255) / 255)] + [1]
def eul(x=0, y=0, z=0): return (-x, -y, z)                    # a web rotation, in degrees
def save(name, root): return File(f'{P}/{name}.prefab', [root]).save()

# ================================================================================================ small parts
FIENDS = dict(beast=1.62, skulk=1.42)      # the two monsters a player can be, and how much bigger than an ape they are. Catalog.Beasts has the same numbers.
class Art:
    """Converted meshes and the materials that go on them."""
    def __init__(s):
        s.pc = PC.build(); s.sh, s.mt, s.fx = s.pc['shapes'], s.pc['mats'], s.pc['particles']; s.msh = {}; s.mesh = {}
        for n in CH.ALL: s.msh[n], s.mesh[n] = CH.build(n)
        s.msh['torn'], s.mesh['torn'] = CH.torn(); flow = tex(PC.put(PC.flow(), f'{X.T}/Effects/Flow', kind='data', wrap=0, aniso=4, android=50)); gore = tex(PC.put(PC.gore(), f'{X.T}/Effects/Gore', wrap=0, aniso=2, android=50))
        c = CH.character_material; em = lambda n: tex(X.find(f'{X.T}/Characters/{X.pascal(n)}Color'))
        s.m = dict(ape=c('ape', tint=1, _Rim=.45, _TintMask=1, gore=gore), **{k: v for n in FIENDS for k, v in ((n, c(n, tint=1, _Rim=.35, _TintMask=1, gore=gore)), (n + 'statue', c(n, X.pascal(n) + 'Statue', tint=1, _Rim=.35, _TintMask=1, color=(.13, .075, .055))))}, **{n + 'eyes': c(n, X.pascal(n) + 'Eyes', _Rim=0, emission=[v * k for v in lin(h)[:3]] + [1], glow=em(n)) for n, h, k in (('beast', 0xff5a1c, 1), ('skulk', 0xdce8ff, 1.4))},  innards=c('innards', _Rim=.12, bleeds=flow), cut=material(f'{BASE}/Art/Materials/Characters/Cut.mat', shader('Cut'), dict(_FlowMap=flow)), chunks=c('chunks', _Rim=.25, _RoughnessOffset=-.10), wear=c('wear', _Rim=.25), gear=c('gear'), lens=c('gear', 'LampLens'), idol=c('idol'), computer=c('computer'), computerlamp=c('computer', 'ComputerLamp', emission=lin(0xff5a14)),
            lank=c('lank', _Rim=.35, gore=gore), lankeyes=c('lank', 'LankEyes', _Rim=.35, emission=lin(0xffe9b0), glow=em('lank')), husk=c('husk', _Rim=.25, gore=gore), huskdull=c('husk', 'HuskDull', _Rim=0), mother=c('mother', _Rim=.12), mothereyes=c('mother', 'MotherEyes', _Rim=0, emission=(.10, .06, .02, 1), glow=em('mother')), huskeyes=c('husk', 'HuskEyes', _Rim=0, emission=lin(0xff8a2c), glow=em('husk')), hark=c('hark', _Rim=.3, gore=gore), harkeyes=c('hark', 'HarkEyes', _Rim=0, emission=lin(0xff8a30), glow=em('hark')), bather=c('bather', _Rim=.4, color=screen((.74, .73, .71)), gore=gore), bathereyes=c('bather', 'BatherEyes', _Rim=.4, color=screen((.74, .73, .71)), emission=lin(0xbfe8ff), glow=em('bather')),
            shard=c('shard', _Rim=1.2, emission=lin(0x9a4a08), glow=em('shard'), ambient=(.7, .55, .35)), orb=c('shard', 'Orb', _Rim=1.6, emission=lin(0x2a9a7a), glow=em('shard'), ambient=(.7, .7, .7)))
        for i, (n, _, col, _) in enumerate(UI.VALVES): s.m['valve', i] = c('gear', f'Valve{n}', tint=1, _TintMask=1, color=screen(col))
        s.quad = lambda k: s.sh[k]; s.mc = MC.build(); s.ar = AR.build(); s.mn, s.mm = MN.build(); s.ty, s.tm = TY.build(); s.cn, s.cm = CT.build(); s.fm, s.fq = FM.build(s.msh['husk']); s.th, s.tq = TH.build()
A = None
def solid(parent, name, mesh, mat, pos=(0, 0, 0), rot=None, scale=1, shadow=1, layer=None, order=0):
    """An ordinary mesh object."""
    n = parent.node(name, pos=pos, rot=rot, scale=scale, layer=layer); n.f = n.comp('MeshFilter', m_Mesh=mesh); n.r = n.comp('MeshRenderer', m_Materials=[mat], m_CastShadows=shadow, m_ReceiveShadows=int(shadow > 0), m_ReflectionProbeUsage=3 if shadow else 0, m_SortingOrder=order); return n
class Kit:
    """Collects the detailed and simple versions of an object's parts so that one LOD Group can switch them."""
    def __init__(s, root, src='gear', mat=None): s.root, s.src, s.mat, s.lod = root, src, mat or src, {}
    def part(s, parent, group, pos=(0, 0, 0), rot=None, scale=1, mat=None, name=None, src=None, first=0):
        """One moving part: an empty pivot with a renderer per level of detail."""
        q = src or s.src; n = parent.node(name or CH.nice(group).strip(), pos=pos, rot=rot, scale=scale); n.rs = []
        for l in range(first, len(A.msh[q].h['lods'])): o = solid(n, f'LOD{l - first}', A.mesh[q][group, l], A.m[mat or s.mat]); s.lod.setdefault(l - first, []).append(o.r); n.rs.append(o.r)
        return n
    def close(s, size, center, far, cull=None): return lods(s.root, [(d, s.lod[l]) for l, d in zip(sorted(s.lod), list(far) + [cull or 400])], size, center)
    @property
    def all(s): return [r for l in s.lod.values() for r in l]
def lods(node, levels, size, center=(0, 0, 0)):
    """levels = [(use it up to this many metres away, renderers)]; the last distance is where the object disappears."""
    return node.comp('LODGroup', m_LocalReferencePoint=V(center), m_Size=size, m_LODs=[dict(screenRelativeHeight=round(min(.99, size / (2.2 * d)), 5), fadeTransitionWidth=0, renderers=[dict(renderer=r) for r in rs]) for d, rs in levels])
def spot(parent, pos, r, prompt='', repeats=0, name='Hand Spot'): n = parent.node(name, pos=pos); return n.comp('HandSpot', radius=r, prompt=prompt, repeats=repeats)
def lit(node, offset=(0, .2, -.25), every=0, gain=1, lift=0, renderers=()): return node.comp('ProbeLit', offset=offset, every=every, gain=gain, lift=lift, renderers=list(renderers))
def shadow(parent, name, size, pos=(0, .012, 0), mat='shadow', scale=None): return solid(parent, name, A.sh['floor'], A.mt[mat], pos=pos, scale=scale or (size, 1, size), shadow=0)
def box(node, center, size, surface, moves=0, material=None, trigger=0, still=0):
    """A box collider that knows what it is made of. One per object, so that a hand can tell them apart."""
    c = node.comp('BoxCollider', m_Center=V(center), m_Size=V(size), m_Material=material, m_IsTrigger=trigger)
    if surface is not None: node.comp('SurfaceTag', surface=surface, moves=moves, still=still)
    return c

# ================================================================================================ puzzle parts
def breaker():
    r = Node('Breaker'); k = Kit(r); k.part(r, 'breaker'); fuses = [k.part(r, 'fuse', ((i - 1) * .16, .13, -.066), name=f'Fuse {i + 1}') for i in range(3)]; arm = k.part(r, 'breaker_arm', (0, -.17, -.062), eul(20.05), name='Arm')
    for f in fuses: f.active = False
    r.comp('Breaker', fuses=fuses, arm=arm, grip=spot(r, (0, -.08, -.12), .2)); lit(r); k.close(1, (0, 0, 0), [4]); return r
def key_at(k): i = 10 if k == 0 else k - 1; return ((i % 3) - 1) * .058, .032 - i // 3 * .047
def keypad():
    r = Node('Keypad'); k = Kit(r); k.part(r, 'keypad'); keys = [k.part(r, 'key', (*key_at(i), -.036), name=f'Key {i}') for i in range(10)]
    u, f = UI.keypad_screen(); u.root.pos = (0, .11, -.0355); r.put(u.root); l = UI.key_legends([key_at(i) for i in range(10)]); l.root.pos = (0, -.04, -.0482); r.put(l.root)
    r.comp('KeypadPart', keys=keys, spot=spot(r, (0, 0, -.1), .34), **f); lit(r); k.close(.5, (0, 0, 0), [3]); return r
def digit():
    r = Node('Scrawled Digit'); n = solid(r, 'Paint', A.sh['wall'], A.mt['scrawl'], (0, 0, -.008), scale=(.72, .84, 1), shadow=0); n.comp('DigitPart', columns=9, rows=4); return r
def valve():
    r = Node('Valve'); k = Kit(r); k.part(r, 'valve_mount', name='Mount'); w = k.part(r, 'valve', (0, 0, -.022), mat=('valve', 0), name='Wheel'); u, f = UI.valve_plate(); u.root.pos = (0, .30, -.012); r.put(u.root)
    r.comp('ValvePart', styles=[dict(name=n, color=C(screen(c) + [1]), shape=PC.icon('shape_' + s)) for n, _, c, s in UI.VALVES], wheel=w, wheelPaint=w.rs[0], spot=spot(r, (0, 0, -.07), .27), **f); lit(r); k.close(.6, (0, 0, 0), [4]); return r
def board():
    r = Node('Bleed Board'); u, f = UI.bleed_board(); u.root.pos = (0, 0, -.03); r.put(u.root); r.comp('BleedBoard', styles=[dict(name=n, color=C(PC.hexc(h) + [1]), shape=PC.icon('shape_' + s)) for n, h, _, s in UI.VALVES], **f); return r
def lever():
    r = Node('Lift Lever'); k = Kit(r); k.part(r, 'lever', name='Housing'); a = k.part(r, 'lever_arm', (0, 0, -.045), eul(-43), name='Arm'); r.comp('LiftLever', arm=a, spot=spot(r, (0, .16, -.2), .17, 'Grip and pull down')); lit(r); k.close(.7, (0, 0, 0), [4]); return r
def bell_rope():
    """The other way to call the lift: two ropes, two bells. Hangs a little in front of the wall."""
    m, t = A.fm, A.fq; r = Node('Bell Rope'); a = r.node('Rope', pos=(0, 0, -.42)); p = [solid(a, 'Line', m['rope'], t['rope']), solid(a, 'Grip', m['sally'], t['sally']), solid(a, 'Knot', m['knot'], t['rope'])]; r.comp('LiftLever', arm=a, rope=1, spot=spot(r, (0, 0, -.42), .22, 'Grip and pull down')); lit(r, (0, 0, -.5), renderers=[q.r for q in p]); return r
def straw(i):
    """One scarecrow among the others. Same coat, same sack, same way of hanging."""
    m = A.fm; r = Node(f'Scarecrow {i + 1}'); R = {(g, l): solid(r, f'{g.title()} LOD{l}', m['straw', i, g, l], A.m['husk' if g == 'body' else 'huskdull'], shadow=int(l == 1 and g == 'body')).r for g in ('body', 'eyes') for l in (1, 2)}; lods(r, [(10, [R['body', 1], R['eyes', 1]]), (70, [R['body', 2], R['eyes', 2]])], 2.75, (0, 1.37, 0)); lit(r, (0, 1.4, .3), renderers=list(R.values())); return r
def sails():
    r = Node('Mill Sails'); g = r.node('Cross'); p = [solid(g, 'Lattice', A.fm['sails'], A.fq['wood']), solid(g, 'Canvas', A.fm['canvas'], A.fq['canvas'])]; r.comp('MillSails', cross=g); lit(r, (0, 0, .6), renderers=[q.r for q in p]); return r
def heart():
    r = Node('Furnace Heart'); g = r.node('Body'); e = solid(g, 'Ember', A.th['ember'], A.tq['ember']); f = solid(g, 'Flesh', A.th['gut'], A.tq['gut']); r.comp('BeatingHeart', body=g, ember=e.r); lit(r, (0, 0, .9), renderers=[f.r], gain=1.1); lods(r, [(60, [e.r, f.r])], 2.6); return r
def hookline(n, hx, hz, c):
    r = Node('Hook Line'); g = []
    for i in range(n): k = r.node(f'Load {i + 1}', pos=((i - n / 2) * 1.5, 0, -hz)); q = [solid(k, 'Hook', A.th['hook', i % 3], A.tq['hook']), solid(k, 'Body', A.th['hung', i % 3], A.tq['hung'])]; lit(k, (0, -1.5, 0), every=1.5, renderers=[x.r for x in q]); lods(k, [(34, [x.r for x in q])], 2.6, (0, -1.3, 0)); g.append(k)
    r.comp('HookLine', load=g, halfX=hx, halfZ=hz, corner=c); return r
def socket(pipes):
    r = Node('Canister Socket' if pipes else 'Idol Socket'); k = Kit(r)
    if pipes: k.part(r, 'cradle')
    f = k.part(r, 'canister', (0, .022, 0), name='Canister') if pipes else k.part(r, 'body', src='idol', mat='idol', name='Idol'); f.active = False
    r.comp('SocketPart', filled=f, flash=C(lin(0xff8a30) if pipes else lin(0x60e0ff))); lit(r, (0, .3, -.1), renderers=k.all); k.close(.5, (0, .2, 0), [3.5]); return r
def pad():
    r = Node('Tone Pad'); q = solid(r, 'Ring', A.sh['floor'], A.mt['tone'], (0, .02, 0), scale=(1.5, 1, 1.5), shadow=0); r.comp('TonePad', ring=q.r, spot=spot(r, (0, .05, 0), .62, 'Slap the tile', 1), colors=[C(lin(c)) for c in (0xff5a4a, 0x4aa8ff, 0x6ae07a, 0xffd04a)]); return r
def remains():
    """What is left of somebody: a faint warmth to reach into. The pieces themselves are separate, see torn()."""
    r = Node('Remains'); w = r.node('Warmth', pos=(0, .55, 0)); w.comp('Light', m_Type=2, m_Range=2.6, m_Intensity=.9, m_Color=C((1, .52, .2, 1)), m_Shadows=dict(m_Type=0)); w.comp('UniversalAdditionalLightData', m_UsePipelineSettings=1); solid(w, 'Glow', A.sh['warm'], A.fx['glow'], (0, -.52, 0), scale=(1.7, 1, 1.7), shadow=0)
    r.comp('RemainsPart', warmth=w, spot=spot(r, (0, .3, 0), .55, 'Call them back')); return r
WEIGHT = dict(Whole=1, Head=.18, ArmL=.3, ArmR=.3, Upper=.8, Lower=.45, Left=.6, Right=.8, NoHead=.9, NoArmL=.9, NoArmR=.9, NoArms=.8, Opened=.95, Pierced=1)
def skinpoint(s, p, z):
    """Where the skin of the ape's trunk is, straight ahead (1) or behind (-1) a point inside it."""
    o, c = s.h['lods'][0]['body']; t = s.P[s.I[o:o + c]].reshape(-1, 3, 3); m = t.mean(1); k = np.hypot(m[:, 0] - p[0], m[:, 1] - p[1]) < .012; assert k.any(); q = m[k][:, 2]; return np.array([p[0], p[1], q.max() if z > 0 else q.min()])
def skin(s, n=640):
    """Points spread evenly over the ape's skin, each seen from the bone it moves with: that is where a blade can leave a mark."""
    d = s.h['lods'][0]; I = np.concatenate([s.I[o:o + c] for o, c in d.values()]).reshape(-1, 3); a, b, c = (s.P[I[:, i]] for i in range(3)); w = np.cross(b - a, c - a); area = np.linalg.norm(w, axis=1); R = np.random.default_rng(5); pick = R.choice(len(I), 9000, p=area / area.sum()); u = R.random((9000, 2)); u[u.sum(1) > 1] = 1 - u[u.sum(1) > 1]; P = a[pick] + (b - a)[pick] * u[:, :1] + (c - a)[pick] * u[:, 1:]; near = I[pick, 0]; N = s.N[near]; B = s.si[near, s.sw[near].argmax(1)]; names = [q[0] for q in s.bones]
    ok = np.array([names[k].rstrip('LR').rstrip('0123456789') in ('chest', 'belly', 'neck', 'head', 'spine', 'up', 'fore', 'hand') for k in B]); P, N, B = P[ok], N[ok], B[ok]; keep = [0]; D = np.linalg.norm(P - P[0], axis=1)
    while len(keep) < n: k = int(D.argmax()); keep.append(k); D = np.minimum(D, np.linalg.norm(P - P[k], axis=1))
    at = np.array([q[2] for q in s.bones]); used = sorted(set(B[keep].tolist())); return used, [(*map(float, P[k] - at[B[k]]), float(used.index(B[k]))) for k in keep], [tuple(map(float, N[k])) for k in keep]
def gash():
    """One open cut, to be stuck on somebody."""
    r = Node('Gash'); k = [[solid(r, f'LOD{l}', A.mesh['torn']['c_gash+', l], A.m['innards'], shadow=0).r] for l in range(2)]; lods(r, [(2.5, k[0]), (12, k[1])], .07); return r
def torn(name):
    """One piece of an ape: only the parts that belong to it, what the cut shows, and the pose it settles in (see torn.py)."""
    import torn as TN
    s = A.msh['ape']; I = A.msh['torn']; parts, caps, main, soak = TN.PIECES[name]; r = Node('Torn ' + ''.join(' ' + c if c.isupper() else c for c in name).strip()); B = skeleton(s, r.node('Skeleton')); N = {n: q for (n, _, _), q in zip(s.bones, B)}; at = {n: a for n, _, a in s.bones}; fur, lod, INSIDE = [], {}, []
    for g in parts + ['c_' + c for c in caps]:
        for l in range(3): n = r.node(f'{CH.nice(g[2:] if g[1] == "_" else g).replace("+", " Loose").replace("-", " Left")} LOD{l}'); q = n.comp('SkinnedMeshRenderer', m_Mesh=A.mesh['torn'][g, l], m_Materials=[A.m['innards' if g[1] == '_' else 'ape']], m_Bones=B, m_RootBone=B[0], m_ReflectionProbeUsage=3, m_AABB=dict(m_Center=V((0, -.1, 0)), m_Extent=V((1.15, .9, .9)))); lod.setdefault(l, []).append(q); fur += [q] * (g[1] != '_')
    everything = [q for l in lod.values() for q in l]; cuts = []
    for c in caps:                                                          # a marker in the middle of every cut, facing out of the body
        o, k = I.h['lods'][0]['c_' + c]; t = I.I[o:o + k].reshape(-1, 3); a, b, d = (I.P[t[:, i]] for i in range(3)); w = np.cross(d - a, b - a).sum(0) if c != 'open-' else np.array([0, 0, 1.]); w = w / np.linalg.norm(w); assert c == 'open-' or w @ I.N[np.unique(t)].mean(0) > .2, (name, c, 'points into the body'); m = I.P[np.unique(t)].mean(0) if c != 'open-' else np.array([0, -.27, .035]); W = np.zeros(len(s.bones)); [np.add.at(W, I.si[np.unique(t), j], I.sw[np.unique(t), j]) for j in range(4)]; n0, _, a0 = s.bones[int(W.argmax())]; u = np.cross((0, 1, 0) if abs(w[1]) < .9 else (0, 0, 1), w); u /= np.linalg.norm(u); M = np.stack([u, np.cross(w, u), w], 1)
        cuts.append(N[n0].node('Cut ' + CH.nice(c[:-1]).strip(), pos=tuple(map(float, m - a0)), rot=quat(M)))
    flaps, heart, C0 = [], None, np.array(at['chest'], 'f8')
    def rigid(parent, g):                                                   # something that does not bend, in all its levels of detail
        for l in range(3): q = solid(parent, f'{CH.nice(g.replace("c_", "").replace("+", ""))}{" Inside" if g[1] == "_" and g != "c_heart+" else ""} LOD{l}', A.mesh['torn'][g, l], A.m['innards' if g[1] == '_' else 'ape']).r; lod[l].append(q); everything.append(q); (INSIDE if g[1] == '_' else fur).append(q)
    if name == 'Opened':
        for g in ('flapl', 'flapr'): h = N['chest'].node('Flap ' + g[-1].upper(), pos=tuple(map(float, TN.HINGE[g] - C0))); rigid(h, g); rigid(h, f'c_{g}+'); flaps.append(h)
        heart = N['chest'].node('Heart', pos=tuple(map(float, TN.HINGE['heart'] - C0))); rigid(heart, 'c_heart+')
    if name == 'Pierced':
        for z, a in ((1, 0), (-1, np.pi)): p = np.array([0, -.24, 0]); f = skinpoint(s, p, z); h = N['chest'].node('Cut ' + ('Front' if z > 0 else 'Back'), pos=tuple(map(float, f - C0)), rot=yaw(a)); rigid(h, 'c_gash+'); cuts.append(h)
    plate = flaps[1] if flaps else N['chest']; home = TN.HINGE['flapr'] if flaps else C0
    if any(g in parts for g in ('torso', 'upper', 'right', 'gaped')): k = Kit(r); k.part(plate, 'lamp', tuple(map(float, np.array([.07, -.205, .092]) - home)), eul(np.degrees(-.08), np.degrees(-.12)), .82, name='Lamp'); [lod[min(l, 2)].extend(v) for l, v in k.lod.items()]; everything += k.all; worn = N['chest']
    else: worn = None
    body = TN.Body(s.h); L, root, p, _ = TN.settle(body, name); G, _ = body.fk(L); lods(N[main], [(4.5, lod[0]), (10, lod[1]), (60, lod[2])], 1.3 if WEIGHT[name] > .5 else .7)
    r.comp('TornPiece', piece=TN.ORDER.index(name), root=N['chest'], main=N[main], bones=B, rest=[unity(q) for q in L], restAt=(float(p[0]), float(p[1]), -float(p[2])), restTurn=unity(G[body.i[main]]), cuts=cuts, fur=fur, flaps=flaps, heart=heart, open=[q for q in everything if q not in fur and (q.short == 'SkinnedMeshRenderer' or q in INSIDE)], lighting=lit(r, (0, 0, 0), every=.066, renderers=everything), head=N['head'] if 'head' in parts else None, chest=worn, soak=tuple(float(i in soak) for i in range(4)), weight=WEIGHT[name]); return r
def sliced():
    """What a blade left. Which part that is, and so its whole shape, is decided when it happens (see SlicedBody.cs). Here is everything around that."""
    import torn as TN, cut as CU
    b = CU.data(); write(CU.OUT, b); meta_text(CU.OUT); s = A.msh['ape']; r = Node('Torn Sliced'); B = skeleton(s, r.node('Skeleton')); N = {n: q for (n, _, _), q in zip(s.bones, B)}; at = {n: a for n, _, a in s.bones}; m = [A.m['ape'], A.m['innards'], A.m['cut']]; lod = {}
    skins = [r.node(f'Cut Body LOD{l}').comp('SkinnedMeshRenderer', m_Mesh=NONE, m_Materials=m, m_Bones=B, m_RootBone=B[0], m_ReflectionProbeUsage=3, m_Enabled=0, m_AABB=dict(m_Center=V((0, -.1, 0)), m_Extent=V((1.15, .9, .9)))) for l in range(3)]; lod = {l: [q] for l, q in enumerate(skins)}
    marks = [N['chest'].node(f'Cut {i + 1}') for i in range(6)]; holder = N['chest'].node('Lamp Holder'); k = Kit(r); k.part(holder, 'lamp', tuple(map(float, np.array([.07, -.205, .092]) - np.array(at['chest'], 'f8'))), eul(np.degrees(-.08), np.degrees(-.12)), .82, name='Lamp'); [lod[min(l, 2)].extend(v) for l, v in k.lod.items()]
    body = TN.Body(s.h); L, root, p, _ = TN.settle(body, 'Whole'); G, _ = body.fk(L); lods(N['chest'], [(4.5, lod[0]), (10, lod[1]), (60, lod[2])], 1.3); trunk = ('chest', 'belly', 'neck', 'head'); sb = r.comp('SlicedBody', scan=Ref(4900000, guid(CU.OUT), 3), levels=skins, marks=marks, lamp=holder)
    r.comp('TornPiece', piece=len(TN.ORDER), root=N['chest'], main=N['chest'], bones=B, rest=[unity(np.eye(3) if n in trunk else q) for (n, _, _), q in zip(s.bones, L)], restAt=(float(p[0]), float(p[1]), -float(p[2])), restTurn=unity(G[body.i['chest']]), cuts=[], fur=skins, open=[], flaps=[], heart=None, lighting=lit(r, (0, 0, 0), every=.066, renderers=skins + k.all), head=None, chest=None, soak=(0., 0., 0., 0.), weight=.5, sliced=sb); return r
def tape():
    r = Node('Tape'); k = Kit(r); k.part(r, 'tape', rot=yaw(-.5), scale=1.25, name='Cassette'); r.comp('TapePart', spot=spot(r, (0, .03, 0), .17, 'Pick up the tape')); lit(r, (0, .25, 0)); k.close(.2, (0, 0, 0), [1.6], 40); return r
def shard(): r = Node('Amber'); b = solid(r, 'Crystal', A.mesh['shard']['body', 1], A.m['shard'], scale=1.35, shadow=0); r.comp('ShardPart', body=b.r); return r
def carry(kind, name, gap, drop, lies, rest, prompt, src='gear', group=None, size=.3):
    r = Node(name); k = Kit(r, src); k.part(r, group or name.lower(), name='Model'); r.comp('Carryable').set(kind=kind, palmGap=gap, drop=drop, liesDown=lies, restHeight=rest, prompt=prompt, lighting=lit(r, every=.15), parts=k.all); k.close(size, (0, size / 2, 0), [2.5], 60); return r
def doors(m):
    """The two halves of a lift door, across local X, centred on the doorway."""
    w, h = dict(yellow=(1.77, 2.3), pipes=(1.83, 2.98), baths=(1.97, 2.4), sanctuary=(1.93, 2.4), harvest=(1.93, 2.4))[m]; r = Node(f'Lift Doors {LEVELS[m]}'); B = []
    for s, n in ((-1, 'Left'), (1, 'Right')):
        l = r.node(n, pos=(s * w / 2, 0, 0), layer=WORLD); solid(l, 'Leaf', A.sh['leaf'][m], A.mt['door']); box(l, (0, h / 2, 0), (w, h, .11), 4, 1); B.append(l.comp('Rigidbody', m_Mass=200, m_UseGravity=0, m_IsKinematic=1))
    r.comp('LiftDoors', left=B[0], right=B[1], travel=round(w - .06, 3)); lit(r, (0, 1.2, -.8)); return r

# ================================================================================================ things to wear
WEAR = ['hardhat', 'fisher', 'beanie', 'tophat', 'crown', 'cap', 'gasmask', 'specs', 'phones', 'bowtie', 'scarf', 'medal', 'backpack', 'lifebuoy']
def wear(id):
    s = A.msh['wear']; o, c = s.h['lods'][0][id]; q = s.P[np.unique(s.I[o:o + c])]; lo, hi = q.min(0), q.max(0); r = Node(id.title()); k = Kit(r, 'wear')
    for l in range(3): n = solid(r, f'LOD{l}', A.mesh['wear'][id, l], A.m['wear']); k.lod[l] = [n.r]
    k.close(round(float(max(hi - lo)), 3), tuple(map(float, (lo + hi) / 2)), [3, 8], 60); return r

# ================================================================================================ bodies with bones
def skeleton(s, parent):
    B = []
    for n, p, at in s.bones: q = (parent if p < 0 else B[p]).node(n, pos=tuple(map(float, at - (0 if p < 0 else s.bones[p][2])))); B.append(q)
    return B
def skins(root, B, name, mats, reach):
    """One Skinned Mesh Renderer per part and level of detail. Returns {(part, level): renderer}."""
    R = {}
    for (g, l), mesh in A.mesh[name].items(): n = root.node(f'{CH.nice(g)} LOD{l}'); R[g, l] = n.comp('SkinnedMeshRenderer', m_Mesh=mesh, m_Materials=[A.m[mats[g]]], m_Bones=B, m_RootBone=B[0], m_ReflectionProbeUsage=3, m_AABB=dict(m_Center=V(reach[:3]), m_Extent=V(reach[3:])))
    return R
def ape(root):
    """The player's body, posed every frame from a head and two hands."""
    s = A.msh['ape']; b = root.node('Skeleton'); B = skeleton(s, b); N = {n: q for (n, _, _), q in zip(s.bones, B)}; R = skins(root, B, 'ape', dict(body='ape', head='ape'), (0, 0, 0, 1.3, 1.3, 1.3)); at = {n: a for n, _, a in s.bones}
    k = Kit(root); chest = np.array(at['chest']); p = tuple(map(float, np.array([.07, -.205, .092]) - chest)); L = k.part(N['chest'], 'lamp', p, eul(np.degrees(-.08), np.degrees(-.12)), .82, name='Lamp'); G = k.part(L, 'lamp_lens', mat='lens', name='Lens'); w = k.part(root, 'watch', name='Watch'); w.active = False
    beam = root.node('Beam').comp('Light', m_Type=0, m_Range=17, m_SpotAngle=61.4, m_InnerSpotAngle=34.5, m_Intensity=4.4, m_Color=C((1, .9, .72, 1)), m_Enabled=0, m_Shadows=dict(m_Type=1, m_Resolution=-1, m_CustomResolution=-1, m_Strength=1, m_Bias=.02, m_NormalBias=.35, m_NearPlane=.12, m_CullingMatrixOverride=MTX, m_UseCullingMatrixOverride=0)); beam.node.comp('UniversalAdditionalLightData', m_UsePipelineSettings=0, m_AdditionalLightsShadowResolutionTier=2)
    lod = lods(N['chest'], [(4.5, [R['body', 0], R['head', 0]] + k.lod[0]), (11, [R['body', 1], R['head', 1]] + k.lod[1]), (70, [R['body', 2], R['head', 2]])], 1.4); a = posed(root, N, R, lens=G.rs[0], lamp=L, watch=w, beam=beam, lods=lod); a.miner = miner(root, N, at); a.miner.set(body=a); u, pts, out = skin(s); a.set(skinBones=[B[i] for i in u], skinAt=pts, skinOut=out); return a
def frame(y, z):
    """The rotation that turns up into y and forward as far towards z as it can."""
    y, z = np.array(y, 'f8'), np.array(z, 'f8'); y /= np.linalg.norm(y); z -= y * (z @ y); z /= np.linalg.norm(z); return quat(np.stack([np.cross(y, z), y, z], 1))
def armed(name, s, N):
    """The Skulk has no right hand: a blade grows out of the arm, straight on, with its edge on the side of the little finger. Returns everything of it that can be seen."""
    if name != 'skulk': return []
    f, t, p = (np.array(v, 'f8') * (1, 1, -1) for v in s.h['hands']['R']); z = FIENDS[name]; n = N['handR'].node('Blade', pos=tuple(map(float, f * .05 * z)), rot=frame(.995 * f - .0998 * p, -t), scale=z); return [solid(n, 'Steel', A.ar['blade'], A.ar['steel']).r]
def pickaxe(parent, kind=0, **k):
    m, t = A.mn, A.mm; n = parent.node('Pickaxe', **k); return n, solid(n, 'Head', m['pick', 'head', kind], t['pick']), solid(n, 'Handle', m['pick', 'handle'], t['handle'])
SACK, REST = (0, -.20, -.205), (-.02, -.40, -.42)
def miner(root, N, at):
    """Pickaxe and ore backpack, on the back or in a hand."""
    m, t = A.mn, A.mm; on = lambda p: tuple(map(float, np.array(p) - at['chest'])); sack = N['chest'].node('Ore Backpack', pos=on(SACK)); c = solid(sack, 'Sack', m['sack', 'cloth'], t['sack']); solid(sack, 'Straps', m['sack', 'straps'], t['straps']); f = solid(sack, 'Frame', m['sack', 'frame'], t['frame'])
    rest = N['chest'].node('Pickaxe Rest', pos=on(REST), rot=tuple(qmul(euler(0, 0, -38), euler(0, 90, 0)))); n, h, g = pickaxe(root); return root.comp('Pickaxe', tool=n, rest=rest, head=h.r, handle=g.r, heads=[m['pick', 'head', i] for i in range(6)], shape=h.f, sack=sack, cloth=c.r, frame=f)
def beast(root, name='beast'):
    """A monster a player turns into: the ape's own bones, bigger, with eyes that burn by themselves. One of them has a blade for an arm."""
    s = A.msh[name]; z = FIENDS[name]; b = root.node('Skeleton'); B = skeleton(s, b); N = {n: q for (n, _, _), q in zip(s.bones, B)}; R = skins(root, B, name, dict(body=name, head=name, eyes=name + 'eyes'), (0, 0, 0) + (round(1.3 * z, 2),) * 3); seen = armed(name, s, N); burn = [R['eyes', l] for l in range(3)]
    lod = lods(N['chest'], [(d, [R[g, l] for g in ('body', 'head', 'eyes')] + seen) for l, d in enumerate((7, 16, 90))], round(1.42 * z, 2)); body = posed(root, N, R, lods=lod, size=z, beast=1, burning=burn)
    if seen: body.arms = root.comp('Blade', body=body, steel=seen[0], streak=A.fx['glow'])
    return body
def posed(root, N, R, **more):
    fingers = [N[f'{f}{j}{h}'] for h in 'LR' for f in ('index', 'middle', 'ring', 'pinky', 'thumb') for j in (1, 2)]; sh = [shadow(root, n, .3) for n in ('Head Shadow', 'Left Hand Shadow', 'Right Hand Shadow')]
    return root.comp('ApeBody', **{n: N[n] for n in ('chest', 'belly', 'neck', 'head', 'jaw', 'eyeL', 'eyeR', 'lidL', 'lidR')}, arms=[N[a + h] for h in 'LR' for a in ('up', 'fore', 'hand')], fingers=fingers, fur=[r for (g, _), r in R.items() if g != 'eyes'], headParts=[r for (g, _), r in R.items() if g != 'body'], lighting=lit(root, (0, 0, 0), every=.066), contactShadows=sh, **more)
def unity(R):
    """A web rotation matrix as a Unity quaternion."""
    M = np.array(R, 'f8') * np.array([[1, 1, -1], [1, 1, -1], [-1, -1, 1]]); K = np.array([[M[0, 0] - M[1, 1] - M[2, 2], 0, 0, 0], [M[1, 0] + M[0, 1], M[1, 1] - M[0, 0] - M[2, 2], 0, 0], [M[2, 0] + M[0, 2], M[2, 1] + M[1, 2], M[2, 2] - M[0, 0] - M[1, 1], 0], [M[2, 1] - M[1, 2], M[0, 2] - M[2, 0], M[1, 0] - M[0, 1], M[0, 0] + M[1, 1] + M[2, 2]]]) / 3
    w, v = np.linalg.eigh(K); q = v[:, np.argmax(w)]; q = q if q[3] >= 0 else -q; return tuple(map(float, q))
def quat(M): S = np.diag([1, 1, -1]); return unity(S @ M @ S)      # one that is already in Unity's space
def turned(a, b):
    """The shortest turn that takes direction a to direction b."""
    a, b = (np.array(v, 'f8') / np.linalg.norm(v) for v in (a, b)); v = np.cross(a, b); K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + float(a @ b))
def about(axis, deg): a = np.radians(deg); u = np.array(axis, 'f8') / np.linalg.norm(axis); K = np.array([[0, -u[2], u[1]], [u[2], 0, -u[0]], [-u[1], u[0], 0]]); return np.eye(3) + np.sin(a) * K + (1 - np.cos(a)) * K @ K
def stand(s, N, arms, turns, flat=False):
    """Poses a skeleton for good. arms = {'L': (where the hand goes, where the elbow points, finger direction, palm direction, curl)} in web space, from the head.
    flat: the hands are aimed in the room, not in a chest that leans, so they can rest on something."""
    at = {n: np.array(a, 'f8') * (1, 1, -1) for n, _, a in s.bones}; Q = np.array(turns['chest'], 'f8').T if flat else np.eye(3); o_ = at['chest']
    for n, R in turns.items(): N[n].rot = unity(R)
    for h, (to, out, along, palm, curl) in arms.items():
        to, out, along, palm = o_ + Q @ (np.array(to, 'f8') - o_), Q @ np.array(out, 'f8'), Q @ np.array(along, 'f8'), Q @ np.array(palm, 'f8')
        a, b, c = at['up' + h], at['fore' + h], at['hand' + h]; l, m = np.linalg.norm(b - a), np.linalg.norm(c - b); d = np.array(to, 'f8') - a; k = min(np.linalg.norm(d), (l + m) * .995); d /= np.linalg.norm(d); x = (l * l - m * m + k * k) / (2 * k); o = np.array(out, 'f8'); o -= d * (o @ d); o /= np.linalg.norm(o); e = a + d * x + o * np.sqrt(max(0, l * l - x * x)); w = a + d * k
        U, F = turned(b - a, e - a), turned(c - b, w - e); B = np.array(s.h['hands'][h], 'f8').T; f = np.array(along, 'f8'); f /= np.linalg.norm(f); q = np.array(palm, 'f8'); q -= f * (q @ f); q /= np.linalg.norm(q); g = np.cross(q, f) if np.linalg.det(B) > 0 else np.cross(f, q); H = np.stack([f, g, q], 1) @ B.T
        N['up' + h].rot, N['fore' + h].rot, N['hand' + h].rot = unity(U), unity(U.T @ F), unity(F.T @ H); hinge = np.cross(B[:, 0], B[:, 2])
        for t in ('index', 'middle', 'ring', 'pinky', 'thumb'):
            for j in (1, 2): N[f'{t}{j}{h}'].rot = unity(about(hinge, curl * (.6 if t == 'thumb' else 1) * (1.15 if j == 2 else .8)))
# How each of them stands on the plinth: how much bigger than itself, how high the eyes are, the hands, how far it leans and how far the mouth hangs open.
STAND = dict(
    beast=(1.62, 1.052, dict(L=((-.46, -.745, -.30), (-1, .30, .6), (-.25, -.12, -1), (.05, -1, .1), 8), R=((.62, -.02, -.80), (1, -.5, .45), (-.12, .22, -1), (-.25, -.95, -.2), 26)), -10, -24),
    skulk=(1.50, 1.10, dict(L=((-.52, -.98, -.42), (-1, .45, .5), (-.25, -.06, -1), (.05, -1, .05), 4), R=((.60, -.34, -.62), (1, -.45, .5), (-.42, .72, -.55), (-.85, -.35, .25), 20)), -14, -16))
def den():
    """What moves in the Den: the thing on the plinth, which is whichever monster this player has chosen, and two lights that breathe with the room."""
    r = Node('Den'); rx = lambda a: about((1, 0, 0), a); st, hd, ey = [], [], []; shadow(r, 'Shadow', 2.4, (4.15, .572, 0))
    for name, (z, up, arms, chest, jaw) in STAND.items():
        q = r.node(f'Watcher {X.pascal(name)}', pos=(4.30, .56 + up * z, 0), rot=tuple(yaw(-np.pi / 2)), scale=z); s = A.msh[name]; B = skeleton(s, q.node('Skeleton')); N = {n: b for (n, _, _), b in zip(s.bones, B)}; R = skins(q, B, name, dict(body=name + 'statue', head=name + 'statue', eyes=name + 'eyes'), (0, 0, 0, 1.4, 1.4, 1.4))
        stand(s, N, arms, dict(chest=rx(chest), neck=rx(4), head=rx(2), jaw=rx(jaw)), flat=name != 'beast'); own = armed(name, s, N)
        lods(N['chest'], [(d, [R[g, l] for g in ('body', 'head', 'eyes')] + own) for l, d in enumerate((6, 13, 60))], 2.3); lit(q, (0, 0, -.5), renderers=[c for (g, _), c in R.items() if g != 'eyes'] + own); q.active = name == 'beast'; st.append(q); hd.append(N['head']); ey.append(R['eyes', 0])
    def glow(n, p, reach, power): l = r.node(n, pos=p).comp('Light', m_Type=2, m_Range=reach, m_Intensity=power, m_Color=C((1, .14, .06, 1)), m_Shadows=dict(m_Type=0)); l.node.comp('UniversalAdditionalLightData', m_UsePipelineSettings=1); return l
    r.comp('Den', glow=[glow('Glow Behind', (5.3, 1.9, 0), 4.2, 2.6), glow('Glow Below', (2.4, .7, 0), 3.4, 1.5)], mouth=r.node('Mouth', pos=(-6.0, 1.9, 0)), statues=st, heads=hd, eyes=ey, turn=38); return r
def light_all(root, comp): comp.set(renderers=[c for n in root.walk() for c in n.comps if c.short in ('MeshRenderer', 'SkinnedMeshRenderer') and not n.name.endswith('Shadow')])
BODY_OF = dict(lank=('LankBody', 'The Lank', 2.31, 1.15), hark=('HarkBody', 'The Hark', 1.35, 1.95), bather=('BatherBody', 'The Bather', 1.72, .95), husk=('HuskBody', 'The Husk', 2.40, 1.20))
def moves(r): r.comp('NetworkTransform', SyncScaleX=0, SyncScaleY=0, SyncScaleZ=0, SyncRotAngleX=0, SyncRotAngleZ=0, PositionThreshold=.005, RotAngleThreshold=.5, UseHalfFloatPrecision=1, Interpolate=1)
def monster(k, real):
    """real: the networked monster. Otherwise a glimpse of it that belongs to one player."""
    cls, name, head, wide = BODY_OF[k]; s = A.msh[k]; r = Node(name if real else name.replace('The ', '') + ' Glimpse')
    if real: network(r); moves(r)
    b = r.node('Skeleton'); B = skeleton(s, b); lo, hi = np.array(s.h['box'][:3]), np.array(s.h['box'][3:]); lo[2], hi[2] = -hi[2], -lo[2]; mid = (lo + hi) / 2 - s.bones[0][2]; R = skins(r, B, k, dict(body=k, eyes=k + 'eyes'), (*map(float, mid), *map(float, (hi - lo) / 2 + .7)))
    lod = [(d, [R[g, l] for g in ('body', 'eyes') if (g, l) in R]) for l, d in enumerate((9, 18, 90))]; lods(r, lod, float(s.h['height']), (0, s.h['height'] / 2, 0)); light = lit(r, (0, 1.3, 0), every=.066); light_all(r, light); sh = shadow(r, 'Shadow', wide)
    r.comp(cls, hips=B[0], skeleton=b, eyes=R.get(('eyes', 0)), lighting=light, contactShadow=sh, headHeight=head)
    r.comp('MonsterActor').set(kind=k.title()) if real else r.comp('Phantom'); return r

# ================================================================================================ networking
def xxh32(b, seed=0):
    P1, P2, P3, P4, P5, K = 2654435761, 2246822519, 3266489917, 668265263, 374761393, 0xffffffff; rot = lambda x, r: ((x << r) | (x >> (32 - r))) & K; n = len(b); i = 0; g = lambda: int.from_bytes(b[i:i + 4], 'little')
    if n >= 16:
        v = [(seed + P1 + P2) & K, (seed + P2) & K, seed, (seed - P1) & K]
        while i <= n - 16:
            for j in range(4): v[j] = rot((v[j] + g() * P2) & K, 13) * P1 & K; i += 4
        h = (rot(v[0], 1) + rot(v[1], 7) + rot(v[2], 12) + rot(v[3], 18)) & K
    else: h = (seed + P5) & K
    h = (h + n) & K
    while i + 4 <= n: h = rot((h + g() * P3) & K, 17) * P4 & K; i += 4
    while i < n: h = rot((h + b[i] * P5) & K, 11) * P1 & K; i += 1
    h ^= h >> 15; h = h * P2 & K; h ^= h >> 13; h = h * P3 & K; return h ^ h >> 16
assert xxh32(b'') == 0x02CC5D05 and xxh32(b'abc') == 0x32D153FF and xxh32(b'Nobody inspects the spammish repetition') == 0xE2293B2F
def network(n, transform=1): return n.comp('NetworkObject', SynchronizeTransform=transform, SpawnWithObservers=1, ActiveSceneSynchronization=0, SceneMigrationSynchronization=0, DontDestroyWithOwner=0, AutoObjectParentSync=0)
def save_net(name, root):
    """Netcode finds a prefab on every device by a hash of its asset id; the Editor would compute the same one."""
    f = File(f'{P}/{name}.prefab', [root]); c = root.get('Unity.Netcode.NetworkObject'); c.set(GlobalObjectIdHash=xxh32(f'GlobalObjectId_V1-1-{guid(f.path)}-{f.idof(c)}-0'.encode())); return f.save()
def player():
    r = Node('Ape Player'); network(r, 0); b = r.node('Body'); body = ape(b); light_all(b, body.f['lighting']); big = []
    for k, n in zip(FIENDS, ('Howler', 'Skulk')): g = r.node(n); g.active = False; big.append(beast(g, k)); light_all(g, big[-1].f['lighting'])
    eyes = solid(r, 'Eyeshine', A.sh['eyes'], A.fx['glow'], shadow=0); t = Instance(File.all[UI.FOLDER + '/Name Tag.prefab'], parent=r); m = r.node('Mouth'); m.comp('AudioSource', m_PlayOnAwake=0, Loop=1, m_Volume=0); v = m.comp('VoiceOut'); v.set(muffle=m.comp('AudioLowPassFilter')); me = r.comp('NetPlayer', ape=body, beasts=big, tag=t, mouth=v, glare=eyes); body.miner.set(owner=me)
    for q in big:
        if hasattr(q, 'arms'): q.arms.set(owner=me)
    assert me is not None and sum(hasattr(q, 'arms') for q in big) == 1
    return r
def room(director): r = Node('Room State'); network(r, 0); r.comp('RoomState', directorPrefab=director); r.comp('Commons'); return r
def duplicate():
    """The monster that looks like one of the players: the same body, the same name tag, and eyes that only light up when it is too late."""
    r = Node('The Duplicate'); network(r); moves(r); body = ape(r); tag = Instance(File.all[UI.FOLDER + '/Name Tag.prefab'], parent=r); eyes = solid(r, 'Eyeshine', A.sh['eyes'], A.fx['glow'], shadow=0); eyes.active = False
    light_all(r, body.f['lighting']); r.comp('DoubleBody', ape=body, tag=tag, glare=eyes, headHeight=.66); r.comp('MonsterActor').set(kind='Duplicate'); return r
def director(monsters): r = Node('Game Director'); network(r, 0); r.comp('GameDirector', monsterPrefabs=monsters); return r

# ================================================================================================ lobby furniture
def plinth():
    r = Node('Shop Plinth'); st = r.node('Stage', pos=(0, .36, 0)); u, f = UI.plinth(); u.root.pos = (0, -.145, -.335); r.put(u.root); r.comp('Plinth', stage=st, spot=spot(r, (0, .36, 0), .36, 'Touch to try it on'), lighting=lit(st, (0, -.06, 0), gain=1.5, lift=.12), size=.5, **f); return r
def computer():
    r = Node('Lobby Computer'); s = A.msh['computer'].h; k = Kit(r, 'computer'); k.part(r, 'body', name='Case'); k.part(r, 'lamp', mat='computerlamp', name='Power Lamp'); shadow(r, 'Floor Shadow', 0, (0, .006, -.02), 'deskshadow', (1.25, 1, .95))
    for n, y, z, sz in (('Foot', .03, .05, (.6, .06, .47)), ('Neck', .16, .075, (.4, .26, .26)), ('Monitor', .64, .16, (.74, .52, .36))): box(r.node(n + ' Collider', layer=WORLD), (0, y, z), sz, 4)
    d = A.pc['data']; dx, dy, dz, tilt = s['deck']; deck = r.node('Keyboard', pos=(dx, dy, -dz), rot=eul(tilt)); caps = solid(deck, 'Keycaps', A.sh['caps'], A.mt['caps'], (0, .004, 0)); caps.r.set(m_DynamicOccludee=0)
    keys = [(q['id'], q['label'], q['x'], -q['z'], q['w'], q['d']) for q in d['keys']]; ku, comps = UI.key_deck(keys, d['deck']['w'], d['deck']['d']); ku.root.pos = (0, .0275, 0); ku.root.rot = tuple(euler(90, 0, 0)); deck.put(ku.root); fx, fy, fz, ft = s['face']; F = {}; u = UI.computer_screen(F); u.root.pos = (fx, fy, -fz); u.root.rot = tuple(euler(*eul(ft))); r.put(u.root)
    c = r.comp('LobbyComputer', deck=deck, caps=caps, keys=[dict(id=q[0], at=(q[2], q[3]), size=(q[4], q[5])) for q in keys], perKey=d['per'], kit=r.find('Case'), keyCanvas=ku.canvas, **F)
    for q in comps: q.set(computer=c)
    lit(r, (0, .7, -.3), gain=1.2); k.close(1, (0, .45, 0), [3, 8]); return r
def mirror():
    r = Node('Mirror'); g = solid(r, 'Glass', A.sh['wall'], A.mt['mirror'], scale=(7, 3.46, 1), shadow=0, layer=11); e = r.node('Mirror Camera'); cam = e.comp('Camera', m_Enabled=0, m_ClearFlags=2, m_BackGroundColor=C((.01, .01, .01, 1)), m_CullingMask=bits(0xffffffff & ~(1 << FRONT | 1 << LOADING | 1 << 11))); e.comp('UniversalAdditionalCameraData', m_RenderShadows=0, m_AllowXRRendering=0, m_AllowHDROutput=0); r.comp('MirrorSurface', glass=g.r, size=(7, 3.46), eye=cam, range=13, pixels=1280); return r
NICE = ('Yellow Halls', 'Pipeworks', 'Drowned Baths', 'Hollow Harvest'); LEADS = (0, 1, 2, 11); PORTALS = [p['color'] for p in Lvl('lobby').h['markers']['portal']]
def portal(i, color):
    c = [v * .9 for v in color]; n = NICE[i]; m = material(f'{M}/Lobby/Portal{n.replace(" ", "")}.mat', shader('Portal'), floats=dict(_Seed=round(i * 7.3, 2), _Open=.18), colors=dict(_Tint=c + [1])); r = Node(f'Portal {n}'); q = solid(r, 'Surface', A.sh['wall'], m, scale=(2.56, 3.12, 1), shadow=0); u, n, w = UI.door_tally(); u.root.pos = (0, .62, -.16); r.put(u.root); r.comp('Portal', map=LEADS[i], surface=q.r, size=(2.56, 3.12), color=C(c + [1]), tally=u.root, number=n, word=w); return r

# ================================================================================================ the sandbox and the way in
def lamp(parent, name, pos, col, reach, power): l = parent.node(name, pos=pos).comp('Light', m_Type=2, m_Range=reach, m_Intensity=power, m_Color=C(tuple(col) + (1,)), m_Shadows=dict(m_Type=0)); l.node.comp('UniversalAdditionalLightData', m_UsePipelineSettings=1); return l
def press():
    m, q = A.mc, MC.Q; r = Node('Press'); a = r.node('Block', pos=(0, 4.3, 0)); parts = [solid(a, 'Slab', m['ram'], q['red']), solid(a, 'Face', m['ramface'], q['steel']), solid(a, 'Stripes', m['ramedge'], q['hazard']), solid(a, 'Piston', m['piston'], q['steel']), solid(a, 'Bolts', m['bolts'], q['dark'])]; st = solid(a, 'Stain', m['stain'], q['stain'], shadow=0); st.r.set(m_Enabled=0)
    sirens = [solid(r, f'Siren {i + 1}', m['siren'], q['amber'], (x, 4.55, -2.32), shadow=0) for i, x in enumerate((-2.2, 2.2))]; r.comp('PressRam', ram=a, stain=st.r, lamp=lamp(r, 'Warning Light', (0, 4.2, -2.6), (1, .42, .08), 9, 7), high=4.3, low=.07); lit(r, (0, 1.6, -2.3), renderers=[p.r for p in parts + [st]]); return r
def cannon():
    m, q = A.mc, MC.Q; r = Node('Cannon'); g = r.node('Carriage', layer=WORLD); parts = [solid(g, 'Frame', m['carriage'], q['dark']), solid(g, 'Wheels', m['wheels'], q['steel']), solid(g, 'Stripes', m['cannonedge'], q['hazard'])]; box(g, (0, .46, -.10), (1.12, .90, 1.36), 4); b = r.node('Barrel', pos=(0, 1.25, 0), rot=tuple(euler(-np.degrees(.36), 0, 0))); parts += [solid(b, 'Tube', m['barrel'], q['red']), solid(b, 'Bands', m['bands'], q['hazard']), solid(b, 'Inside', m['bore'], q['bore'], shadow=0)]
    f = solid(b, 'Fuse', m['fuse'], q['steel']); mz = b.node('Muzzle', pos=(0, 0, 1.32)); r.comp('CannonPart', barrel=b, fuse=b.node('Fuse End', pos=(0, .72, -.71)), muzzle=mz, flash=lamp(mz, 'Flash', (0, 0, .3), (1, .55, .2), 14, 18)); lit(r, (0, 1.2, 1.6), renderers=[p.r for p in parts + [f]]); return r
def launchpad():
    m, q = A.mc, MC.Q; r = Node('Launch Pad'); p = r.node('Plate'); a = [solid(p, 'Disc', m['plate'], q['steel']), solid(p, 'Spring', m['spring'], q['dark'])]; g = solid(p, 'Ring', m['ring'], q['aqua'], shadow=0); r.comp('LaunchPad', plate=p, glow=g.r, radius=.62); lit(r, (0, .6, 0), renderers=[x.r for x in a]); return r
def home():
    c = (.90, .62, .26); m = material(f'{M}/Machines/HomeDoor.mat', shader('Portal'), floats=dict(_Seed=31.7, _Open=.35), colors=dict(_Tint=(*c, 1))); r = Node('Way Home'); q = solid(r, 'Surface', A.sh['wall'], m, scale=(2.4, 2.7, 1), shadow=0); r.comp('HomeDoor', surface=q.r, size=(2.4, 2.7), color=C((*c, 1))); return r
def door(size, boards):
    """A doorway of the Sanctuary with something in it (see GatePart): a door of one or two wings, or boards with a gap under them."""
    m, q = A.mc, MC.Q; w, h, n = MC.DOORS[size]; r = Node(('Boards' if boards else 'Door') + (' Wide' if size == 'wide' else '')); L, all_ = [], []; gap = .74
    if boards:
        g = r.node('Boards'); b = solid(g, 'Wood', m['boards', size, 0], q['board'], layer=WORLD); i = solid(g, 'Nails', m['nails', size], q['iron'], shadow=0); c = box(g.node('Solid', layer=WORLD), (0, (gap + h) / 2, -.18), (w + .1, h - gap, .07), 7); L.append(dict(hinge=g, shape=b.f, solid=c, spot=None, side=0, looks=[m['boards', size, s] for s in range(3)])); all_ += [b.r, i.r]
    else:
        for s in ((1,) if n == 1 else (1, -1)):
            tag = size + ('' if s > 0 else ' right'); g = r.node('Wing' + ('' if s > 0 else ' Right'), pos=(-s * w / 2, 0, 0)); b = solid(g, 'Wood', m['door', tag, 0], q['wood'], layer=WORLD); i = solid(g, 'Iron', m['iron', tag], q['iron'], shadow=0); lw = w / n; k = g.node('Solid', layer=WORLD); c = box(k, (s * lw / 2, h / 2, 0), (lw - .01, h - .04, .075), 7, moves=1)
            L.append(dict(hinge=g, shape=b.f, solid=c, spot=spot(g, (s * (lw - .12), .86, 0), .34, 'Grip to open the door'), side=-s, looks=[m['door', tag, z] for z in range(3)])); all_ += [b.r, i.r]
    e = r.node('Remains'); a = solid(e, 'Wood', m['boardends' if boards else 'stump', size], q['board' if boards else 'wood']); b = solid(e, 'Iron', m['nails' if boards else 'stumpiron', size], q['iron'], shadow=0); all_ += [a.r, b.r]; e.active = False
    low = box(r.node('Too Low For A Monster', layer=CLEAR), (0, gap / 2, -.18), (w + .1, gap, .07), 7) if boards else None
    if low: low.set(m_Enabled=0)
    r.comp('GatePart', leaves=L, stump=e, low=low, plank=m['plank'], wood=q['board' if boards else 'wood'], size=(w, h), under=spot(r, (0, .40, -.18), .5, 'Crawl under') if boards else None); lit(r, (0, 1.0, -.45), renderers=all_); lods(r, [(70, all_)], 2.5, (0, 1.2, 0)); return r
def fusebox():
    m, q = A.mc, MC.Q; r = Node('Fusebox'); b = r.node('Box', layer=WORLD); parts = [solid(b, 'Housing', m['fbox'], q['grey']), solid(b, 'Clips', m['clips'], q['steel'], shadow=0), solid(b, 'Pivot', m['fpivot'], q['steel'], shadow=0)]; box(b, (0, 0, -.05), (.52, .70, .16), 4); d = r.node('Door', pos=(-.25, 0, -.135)); parts += [solid(d, 'Panel', m['fdoor'], q['grey']), solid(d, 'Stripes', m['fstripe'], q['hazard'], shadow=0)]
    w = r.node('Whole'); parts.append(solid(w, 'Fuses', m['fuses'], q['red'], shadow=0)); t = r.node('Torn'); parts.append(solid(t, 'Cables', m['cables'], q['dark'], shadow=0)); t.active = False; h = r.node('Handle', pos=(.300, 0, -.075)); parts.append(solid(h, 'Lever', m['fhandle'], q['red'])); g = solid(r, 'Lamp', m['fbulb'], q['green'], shadow=0)
    r.comp('FuseboxPart', door=d, handle=h, whole=w, torn=t, spot=spot(r, (.30, 0, -.27), .26, 'Pump the handle'), light_=g.r, on=q['green'], off=q['bore'], mending=q['amber'], sparks=r.node('Sparks', pos=(0, 0, -.12))); lit(r, (0, 0, -.5), renderers=[p.r for p in parts]); lods(r, [(45, [p.r for p in parts] + [g.r])], .9); return r
def heavy(name, kind, mesh, mat, half, band=None):
    m, q = A.mc, MC.Q; r = Node(name); a = [solid(r, 'Body', m[mesh], q[mat])] + ([solid(r, 'Stripes', m[band], q['hazard'], shadow=0)] if band else []); k = r.node('Solid', layer=WORLD); c = box(k, (0, 0, 0), (.52, half * 2, .52), 4 if band else 7, moves=1); c.set(m_Enabled=0)
    r.comp('HeavyItem').set(kind=kind, palmGap=.30, drop=-.05, liesDown=0, restHeight=half, prompt='Grip to lift', lighting=lit(r, (0, .1, 0), every=.15, renderers=[p.r for p in a]), parts=[p.r for p in a], solid=c, plank=m['plank'], wood=q['board'], half=half, round=.27); lods(r, [(60, [p.r for p in a])], .8); return r
def toy(name, kind, looks, mat, girth, gap, words, knock, knocks=3, held='', soft=.3, hard=None, surface=10):
    """Something to play with (see ToyItem). looks: its mesh. hard: half the size of what can be stood on."""
    r = Node(name); g = r.node('Shape'); a = [solid(g, 'Model', A.ty[looks], A.tm[mat])]; k = None
    if hard: k = box(r.node('Solid', layer=WORLD), (0, 0, 0), hard, surface, moves=1); k.set(m_Enabled=0)
    r.comp('ToyItem').set(kind=kind, palmGap=gap, drop=-.03, liesDown=0, restHeight=girth, prompt=words, lighting=lit(r, (0, .1, 0), every=.15, renderers=[p.r for p in a]), parts=[p.r for p in a], solid=k, shape=g, soft=soft, knock=knock, knocks=knocks, held=held); lods(r, [(48, [p.r for p in a])], girth * 2.4); return r
def loot(name, kind, girth, gap, drop, words, knock, knocks, a, shape, parent, **k):
    """Something that is called up from the Mods page (see LootItem)."""
    parent.comp('LootItem').set(kind=kind, palmGap=gap, drop=drop, liesDown=0, restHeight=girth, prompt=words, lighting=lit(parent, (0, .1, 0), every=.15, renderers=[p.r for p in a]), parts=[p.r for p in a], solid=None, shape=shape, soft=.05, knock=knock, knocks=knocks, held='', **k); lods(parent, [(30, [p.r for p in a])], girth * 2.4); return parent
def loose_lump():
    r = Node('Ore Lump'); g = r.node('Shape'); s = solid(g, 'Ore', A.mn['ore', 'lumps'][3], A.mm['ores'][1]); return loot('Ore Lump', 13, .10, .10, -.03, 'Ore', 'clunk', 3, [s], g, r, ore=s.r, ores=A.mm['ores'], looks=A.mn['ore', 'lumps'], face=s.f)
def loose_bag():
    r = Node('Loose Backpack'); m, t = A.mn, A.mm; g = r.node('Shape'); k = g.node('Sack', pos=(0, 0, .085)); c = solid(k, 'Cloth', m['sack', 'cloth'], t['sack']); s = solid(k, 'Straps', m['sack', 'straps'], t['straps']); f = solid(k, 'Frame', m['sack', 'frame'], t['frame'])
    return loot('Loose Backpack', 14, .18, .10, -.24, 'Backpack', 'flop', 3, [c, s, f], g, r, sack=k, cloth=c.r, frame=f)
def block():
    """One of four letters. Which one follows from its number, so it is the same for everybody."""
    r = toy('Toy Block', 10, 'block0', 'dull', .28, .29, 'Grip it. Stack it.', 'toy_block', 3, '', .04, (.56, .56, .56), 7); r.get('BeyondApe.ToyItem').set(looks=[A.ty[f'block{i}'] for i in range(4)], face=r.children[0].children[0].f); return r
def climb(marks):
    """The nine rings of the climb, in one object that knows their order."""
    r = Node('Climb Course'); T, G = [], []
    for i, m in enumerate(marks): n = r.node(f'Ring {i + 1}', pos=m); g = solid(n, 'Hoop', A.ty['hoop'], A.tm['hoop'], shadow=0); T.append(n); G.append(g.r)
    r.comp('ClimbCourse', rings=T, glows=G); return r
def goldduck():
    r = Node('Golden Duck'); g = r.node('Shape', pos=(0, .115, 0)); a = solid(g, 'Model', A.ty['duck'], A.tm['gold']); r.comp('GoldDuck', spot=spot(r, (0, .13, 0), .26, 'Squeeze it'), shape=g); lit(r, (0, .3, 0), renderers=[a.r]); lods(r, [(30, [a.r])], .3); return r
def bell():
    r = Node('Great Bell'); y = solid(r, 'Yoke', A.ty['yoke'], A.tm['dark']); s = r.node('Swings', pos=(0, .36, 0)); a = [solid(s, 'Bell', A.ty['bell'], A.tm['brass'], (0, -.36, 0)), solid(s, 'Clapper', A.ty['clapper'], A.tm['dark'], (0, -.36, 0))]
    r.comp('ShaftBell', swings=s, spot=spot(r, (0, -.05, 0), .42, 'Hit it')); lit(r, (0, -.6, 0), renderers=[p.r for p in a + [y]]); return r
def windshaft(fans):
    """The column of air, and the fans that move it. fans: how high each is, and how big."""
    r = Node('Wind Shaft'); T, a = [], []
    for i, (y, k) in enumerate(fans): n = r.node(f'Fan {i + 1}', pos=(0, y, 0)); g = solid(n, 'Blades', A.ty['fan'], A.tm['steel'], scale=k); T.append(n); a.append(g.r)
    r.comp('WindShaft', wide=3.3, high=15.4, fans=T); lit(r, (0, 1.4, 0), renderers=a); return r
def waterfall(w, h): r = Node('Waterfall'); solid(r, 'Sheet', A.ty['falls'], A.tm['falls'], scale=(w, h, 1), shadow=0); r.comp('Waterfall', high=h, wide=w); return r
def keglight(): r = Node('Explosion Light'); r.comp('KegLight', lamp=lamp(r, 'Lamp', (0, 0, 0), (1, .62, .28), 16, 26)); return r
def gate():
    """In Departures: the way to the sandbox, with a red button that asks to be pressed. It is low: the eyes of an ape are half a metre up."""
    m, q = A.mc, MC.Q; r = Node('Sandbox Gate'); b = r.node('Body', layer=WORLD); parts = [solid(b, 'Housing', m['gate'], q['dark']), solid(b, 'Frame', m['gateframe'], q['steel']), solid(b, 'Stripes', m['gateedge'], q['hazard']), solid(b, 'Desk', m['desk'], q['red']), solid(b, 'Collar', m['collar'], q['hazard'])]; box(b, (0, 1.9, -.48), (2.68, 3.8, .96), 4); box(b.node('Desk Collider', layer=WORLD), (0, .175, -1.10), (.84, .35, .56), 4); solid(r, 'Sign', A.sh['wall'], q['sign'], (0, 3.30, -.925), scale=(1.98, .33, 1), shadow=0)
    k = r.node('Button', pos=(0, .38, -1.10)); cap = solid(k, 'Cap', m['cap'], q['button']); parts.append(cap); u = Instance(File.all[f'{UI.FOLDER}/Sand Gate Screen.prefab'], parent=r, pos=(0, 2.06, -.905)); si = [r.node(f'Beacon {i + 1}', pos=(x, 3.84, -.50)) for i, x in enumerate((-1.0, 1.0))]; [solid(n, 'Dome', m['siren'], q['amber'], shadow=0) for n in si]; sp = spot(k, (0, .09, 0), .23, 'Press for the sandbox')
    r.gate = dict(spot=sp, cap=cap, glow=lamp(k, 'Glow', (0, .30, -.12), (1, .12, .05), 2.4, 2.2), beacons=si); u.set(File.all[f'{UI.FOLDER}/Sand Gate Screen.prefab'].root.get('BeyondApe.SandGate'), **r.gate); lamp(r, 'Sign Light', (0, 3.0, -1.7), (1, .62, .25), 5.5, 3.2); shadow(r, 'Floor Shadow', 0, (0, .012, -.75), 'deskshadow', (3.3, 1, 1.9)); lit(r, (0, 1.2, -1.8), renderers=[p.r for p in parts]); return r

def cabinet(name, paint, glass, posts=None):
    """The arcade cabinet of the party games: painted, with a lit sign and two rounds of bulbs. Returns (the whole thing, its solid parts, its bulbs)."""
    m, q = A.cn, A.cm; r = Node(name); b = r.node('Body', layer=WORLD); parts = [solid(b, 'Cabinet', m['body'], paint), solid(b, 'Pillars', m['pillars'], posts or q['cream']), solid(b, 'Trim', m['trim'], q['trim'])]; box(b, (0, 1.66, -.24), (2.78, 3.32, .50), 4); solid(r, 'Sign', A.sh['wall'], glass, (0, 3.06, -.468), scale=(2.10, .35, 1), shadow=0); return r, parts, [solid(r, f'Bulbs {i + 1}', m['bulbs', i], q['bulb'], shadow=0).r for i in (0, 1)]
def partygate():
    """In the Canopy, right where people arrive: the machine the party games start from."""
    r, parts, B = cabinet('Party Games Machine', MC.Q['red'], A.cm['sign'])
    u = r.put(Instance(File.all[f'{UI.FOLDER}/Contest Gate Screen.prefab'], pos=(0, 1.525, -.432))); u.set(File.all[f'{UI.FOLDER}/Contest Gate Screen.prefab'].root.get('BeyondApe.ContestGate'), bulbs=B); lamp(r, 'Glow', (0, 2.2, -1.3), (1, .55, .24), 4.2, 2.4); shadow(r, 'Floor Shadow', 0, (0, .012, -.45), 'deskshadow', (3.3, 1, 1.3)); lit(r, (0, 1.3, -1.3), gain=1.15, lift=.05, renderers=[p.r for p in parts]); return r
def partystand(i):
    """One of the four in the Party Room. No lamp of its own: that room is lit for them."""
    n = ('Simon Says', 'Red Light Green Light', 'The Floor Is Lava', 'Hot Potato')[i]; r, parts, B = cabinet(n + ' Machine', *A.cm['stand'][i]); s = File.all[f'{UI.FOLDER}/Contest Stand Screen.prefab']; u = r.put(Instance(s, pos=(0, 1.525, -.432))); u.set(s.root.get('BeyondApe.ContestStand'), slot=i, bulbs=B); shadow(r, 'Floor Shadow', 0, (0, .012, -.45), 'deskshadow', (3.3, 1, 1.3)); lit(r, (0, 1.3, -1.3), gain=1.1, lift=.04, renderers=[p.r for p in parts]); return r
def lairstand(i):
    """One of the four in the Night House, in black iron and old paint, under the cage it speaks for."""
    n = ('One Player', 'Two Players', 'Infection', 'Shapeshifter')[i]; r, parts, B = cabinet(n + ' Cage', *A.cm['lair'][i], posts=MC.Q['dark']); s = File.all[f'{UI.FOLDER}/Lair Stand Screen.prefab']; u = r.put(Instance(s, pos=(0, 1.525, -.432))); u.set(s.root.get('BeyondApe.ContestStand'), slot=i, bulbs=B); shadow(r, 'Floor Shadow', 0, (0, .012, -.45), 'deskshadow', (3.3, 1, 1.3)); lit(r, (0, 1.3, -1.3), gain=1.15, lift=.03, renderers=[p.r for p in parts]); return r
def partystage(game, L):
    """What a party game needs besides its map: the pieces that move and light up. Every game has a scene of its own, so each gets only what is its own."""
    m, q = A.cn, A.cm; r = Node('Party Game'); o = {}; M = L.h['markers']; mid = (16, 0, 16)
    if game in ('simon', 'lava'): o['ring'] = solid(r, 'Lit Ring', m['ring'], q['ring'], mid, shadow=0).r
    if game == 'simon': w = r.node('Wheel', pos=m['wheel'], rot=tuple(yaw(np.pi))); o['panes'] = [solid(w, f'Glass {k + 1}', m['pane', k], q['pane', k], shadow=0).r for k in range(4)]; [x.set(m_Enabled=0) for x in o['panes'][1:]]
    if game == 'street':
        w = r.node('Traffic Lights'); o['lamps'] = [solid(w, f'{n} Glasses', m['lamp', k], q['lamp', k], shadow=0).r for k, n in enumerate(('Red', 'Amber', 'Green'))]; [x.set(m_Enabled=0) for x in o['lamps'][1:]]; o['colours'] = [(1, .10, .05, 1), (1, .55, .12, 1), (.16, 1, .42, 1)]; big = max(M['signal'], key=lambda v: v['r'] * 10 + (v['lamp'] == 1)); p = L.pos(big['pos']); o['signal'] = lamp(r, 'Signal Light', (p[0] - 4.5, p[1] - .6, p[2]), (1, .10, .05), 20, 9)
        w = r.node('Mother', pos=L.pos(M['mother'][0]['pos']), rot=tuple(yaw(-np.pi / 2))); b = A.msh['mother'].bones; pv = {n: w.node(n.title(), pos=tuple(map(float, at))) for n, _, at in b[1:]}; G = {(g, l): solid(pv['head' if g == 'eyes' else g] if g != 'body' else w, f'{g.title()} LOD{l}', A.mesh['mother'][g, l], A.m['mothereyes' if g == 'eyes' else 'mother'], pos=(0, 0, 0) if g == 'body' else tuple(-float(v) for v in b[2 if g == 'key' else 1][2]), shadow=0).r for g in ('body', 'head', 'key', 'eyes') for l in range(3) if (g, l) in A.mesh['mother'] and not (g == 'eyes' and l)}
        lods(w, [(d, [c for (g, k), c in G.items() if k == l or g == 'eyes']) for l, d in enumerate((24, 52, 220))], 8.2, (0, 4, 0)); lit(w, (0, 3.5, 2.6), renderers=[c for (g, _), c in G.items() if g != 'eyes']); shadow(w, 'Shadow', 5.2, pos=(0, .03, 0)); s = pv['head'].node('Stare', pos=(0, 1.1, 1.3)).comp('Light', m_Type=0, m_Range=100, m_SpotAngle=52, m_InnerSpotAngle=20, m_Intensity=60, m_Color=C((1, .16, .07, 1)), m_Shadows=dict(m_Type=0), m_Enabled=0); s.node.comp('UniversalAdditionalLightData', m_UsePipelineSettings=1); o.update(motherHead=pv['head'], motherKey=pv['key'], motherEyes=G['eyes', 0], stare=s)
    if game == 'lava':
        l = solid(r, 'Lava', m['lava'], q['lava'], (16, -.25, 16), shadow=0); o.update(lava=l, lavaSheet=l.r, heat=lamp(r, 'Lava Light', (16, 1.4, 16), (1, .36, .08), 19, 7)); w = r.node('Lava Falls'); [solid(w, f'Lava Fall {i + 1}', m['fall'], q['lava'], scale=(v['w'], v['h'], 1), shadow=0, pos=L.pos(v['pos']), rot=tuple(yaw(-v['yaw']))) for i, v in enumerate(M['lavafall'])]
    if game == 'kitchen':
        b = r.node('Potato', pos=(16, 1, 16)); P = [solid(b, 'Skin', m['potato'], q['potato']), solid(b, 'Straps', m['strap'], MC.Q['dark']), solid(b, 'Fuse', m['fuse'], MC.Q['grey'])]; solid(b, 'Dial', m['dial'], MC.Q['button'], shadow=0); s = solid(b, 'Spark', m['spark'], q['spark'], m['tip'], shadow=0); lit(b, (0, .1, -.1), every=.2, renderers=[p.r for p in P]); o.update(bomb=b, spark=s, fuse=lamp(b, 'Fuse Light', (0, .26, 0), (1, .62, .22), 2.6, 2.2))
    r.comp('ContestStage', **o); return r
# ================================================================================================ the player's rig
# ================================================================================================ the Night Market and the mine
def screen_on(r, name, pos, y=0, foot=None):
    if foot: st = r.node(name + ' Stand', pos=(pos[0], 0, pos[2])); q = euler(0, y, 0); solid(st, 'Post', A.mn['stand', 'post'], A.mm['iron'], pos=tuple(qrot(q, (0, 0, .05))), scale=(1, foot, 1))
    k = ('stand', 'back', name.split()[0].lower())
    if k in A.mn: solid(r, name + ' Back', A.mn[k], A.mm['iron'], pos=pos, rot=tuple(euler(0, y, 0)))      # nobody should read a screen from behind
    return r.put(Instance(File.all[f'{UI.FOLDER}/{name}.prefab'], pos=pos, rot=tuple(euler(0, y, 0))))
def drawn(r, *no): return [n.r for n in r.walk() if hasattr(n, 'r') and n.name not in no]
def orenode(kind):
    """A place where ore grows: a small clump on a wall, or a large one on the ground. Its foot is at zero and it grows towards -z."""
    big = kind == 'large'; r = Node('Ore Clump' if big else 'Ore Rock'); m, t = A.mn, A.mm; s = solid(r, 'Bed', m['ore', 'stone'], t['rock'], scale=(1.46, 1.58, 1.0) if big else (1.06, 1.06, .9)); k = r.node('Clump', pos=(0, 0, .03)); l = solid(k, 'Ore', m['ore', 'clump', kind], t['ores'][1]); P = m['ore', 'size', kind]; h = -P[:, 2].min(); S = []
    box(r.node('Bed Collider', layer=WORLD), (0, 0, .03), (.90, .88, .22) if big else (.62, .56, .20), 0, still=1)
    for i, (a, b) in enumerate(((0, .42), (.42, .86)) if big else ((0, .78),)):      # one or two boxes as wide as the clump is there
        q = P[(-P[:, 2] >= a * h) & (-P[:, 2] <= b * h)]; lo, hi = np.percentile(q, 14, 0), np.percentile(q, 86, 0); S.append(box(r.node(f'Clump Collider {i + 1}', layer=WORLD), (*((lo + hi) / 2)[:2], -(a + b) / 2 * h), (*(hi - lo)[:2], (b - a) * h), 0, still=1))
    reach = .30 if big else .24; spots, faces = m['ore', 'spots', kind]
    r.comp('OreNode', large=int(big), foot=V((0, 0, -reach * .8)), top=V((0, 0, -(h - reach * (.9 if big else 1)))), reach=reach, clump=k, look=l.r, stone=s.r, solid=S, ores=t['ores'], spots=[V(x) for x in spots], faces=[V(x) for x in faces], lumps=m['ore', 'lumps'], chip=m['ore', 'chip'], rock=t['rock'], lighting=lit(r, (0, 0, -1.1 if big else -.55), gain=1.45, lift=.06, renderers=[s.r, l.r])); return r
def minegate():
    r = Node('Mine Gate'); m, t = A.mn, A.mm; b = r.node('Bars'); solid(b, 'Iron', m['gate', 'bars'], t['iron']); solid(b, 'Rivets', m['gate', 'rivets'], t['bright']); c = r.node('Way Through', layer=CLEAR); box(c, (0, 1.3, 0), (2.14, 2.6, .12), 4, moves=1)
    k = b.node('Lock', pos=(0, 1.20, 0)); solid(k, 'Chains', m['lock', 'chain'], t['kit'], pos=(0, -1.20, 0)); pad = solid(k, 'Padlock', m['lock', 'lock'], t['kit'], pos=(0, -.06, -.190)); solid(k, 'Plate', m['lock', 'plate'], t['kit'], pos=(0, .62, -.085)); l = solid(k, 'Lamp', m['gate', 'bulb'], MC.Q['button'], pos=(0, .155, -.262), shadow=0); k.put(Instance(File.all[f'{UI.FOLDER}/Gate Plate.prefab'], pos=(0, .62, -.094)))
    r.comp('MineGate', bars=b, solid=c.get('UnityEngine.BoxCollider'), spot=spot(r, (0, 1.14, -.30), .40), lamp=l.r, red=MC.Q['button'], green=MC.Q['green'], chained=k, padlock=pad.f); lit(r, (0, 1.2, -.7), gain=1.15, lift=.04, renderers=drawn(r, 'Lamp')); return r
def crusher():
    r = Node('Crusher'); m, t = A.mn, A.mm; b = r.node('Machine')
    for n, k, c in (('Body', 'body', 'teal'), ('Iron', 'iron', 'iron'), ('Fittings', 'bright', 'bright'), ('Tray', 'tray', 'iron')): solid(b, n, m['crusher', k], t[c])
    solid(b, 'Stripes', m['crusher', 'stripes'], MC.Q['hazard'], shadow=0); solid(b, 'Dials', m['crusher', 'dials'], t['dial'], shadow=0); w = solid(b, 'Window', m['crusher', 'fire'], t['fire'], shadow=0); R = [solid(b, f'Roll {i + 1}', m['crusher', 'roll'], t['bright'], pos=(0, 1.42, z)) for i, z in enumerate((-.20, .16))]
    heap = solid(b, 'Amber', m['crusher', 'heap'], t['amber'], pos=(0, .37, -.92), shadow=0); mouth, tray = r.node('Mouth', pos=(0, 2.75, .02)), r.node('Tray Middle', pos=(0, .55, -.92)); solid(r, 'Lever Post', m['stand', 'pillar'], t['iron'], pos=(-1.80, 0, -.40)); k = r.node('Lever', pos=(-1.80, .62, -.42)); solid(k, 'Bracket', m['crusher', 'bracket'], t['iron']); lv = solid(k, 'Handle', m['crusher', 'lever'], MC.Q['red'])
    for n, c, s in (('Base', (0, .14, .02), (3.10, .28, 1.44)), ('Left Tower', (-1.10, 1.35, .02), (.70, 2.2, 1.12)), ('Right Tower', (1.10, 1.35, .02), (.70, 2.2, 1.12)), ('Middle', (0, 1.35, .10), (1.62, 2.2, .90)), ('Hopper', (0, 2.55, .02), (2.17, .72, 1.30)), ('Tray', (0, .42, -.92), (1.46, .20, .54)), ('Post', (-1.80, .30, -.40), (.18, .56, .18))): box(r.node(n + ' Collider', layer=WORLD), c, s, 4)
    g = r.node('Fire Light', pos=(1.10, 1.42, -1.0)).comp('Light', m_Type=2, m_Range=4.5, m_Intensity=.6, m_Color=C((1, .52, .16, 1)), m_Shadows=dict(m_Type=0)); g.node.comp('UniversalAdditionalLightData', m_UsePipelineSettings=1); screen_on(r, 'Crusher Screen', (2.36, 1.10, -.34), 12, .72)
    r.comp('Crusher', spot=spot(k, (0, .30, -.02), .26), lever=lv, rolls=R, body=b, mouth=mouth, tray=tray, window=w.r, glow=g, lumps=m['ore', 'lumps'], ores=t['ores'], heap=heap); lit(r, (0, 1.3, -1.1), gain=1.2, lift=.05, renderers=drawn(r, 'Stripes')); return r
def chesstable():
    r = Node('Chess Table'); m, t = A.mn, A.mm; solid(r, 'Table', m['chess', 'table'], t['table']); solid(r, 'Trim', m['chess', 'trim'], t['kit']); solid(r, 'Board Top', m['chess', 'top'], t['board'], shadow=0); b = r.node('Board', pos=(0, MN.TOP, 0)); S = [solid(b, n + ' Men', m['chess', 'man', 0], t[n.lower()]) for n in ('White', 'Black')]
    for i, z in enumerate((-.98, .98)): s = r.node(f'Stool {i + 1}', pos=(0, 0, z)); solid(s, 'Seat', m['chess', 'stool'], t['table']); solid(s, 'Trim', m['chess', 'stooltrim'], t['kit'], shadow=0); solid(s, 'Cushion', m['chess', 'cushion'], t['cushion']); box(s.node('Stool Collider', layer=WORLD), (0, .11, 0), (.34, .22, .34), 6)
    top = r.node('Table Collider', layer=CLEAR); box(top, (0, .18, 0), (1.24, .33, 1.24), 5, moves=1); light = lit(r, (0, .9, 0), gain=1.2, lift=.06, renderers=drawn(r)); shadow(r, 'Floor Shadow', 1.9)
    c = r.comp('ChessTable', board=b, cell=MN.CELL, men=[m['chess', 'man', i] for i in range(6)], sides=[s.f for s in S], paint=[t['white'], t['black']], glow=A.fx['glow'], top=top.get('UnityEngine.BoxCollider'), lighting=light, mate=dict(talon=m['mate', 'talon'], crown=m['mate', 'crown'], shard=m['mate', 'shard'], ball=m['mate', 'ball'], disc=m['mate', 'disc'], chip=m['mate', 'chip'], stone=m['mate', 'stone'], ice=t['ice'], pit=t['pit'], claw=t['talon'], gold=t['gold'], rock=t['meteor']))
    u = screen_on(r, 'Chess Screen', (1.22, .90, -.12), 62, .60); u.set(File.all[f'{UI.FOLDER}/Chess Screen.prefab'].root.get('BeyondApe.ChessScreen'), table=c); return r
def pickstand():
    r = Node('Pick Stand'); m, t = A.mn, A.mm; solid(r, 'Board', m['stand', 'board'], t['table']); solid(r, 'Pegs', m['stand', 'pegs'], t['bright']); n, h, g = pickaxe(r, pos=(-.17, -.24, -.095), rot=tuple(qmul(euler(0, 0, -34), euler(0, 90, 0)))); ch = r.node('Locked'); solid(ch, 'Chains and Padlock', m['lock', 'stand'], t['kit']); solid(ch, 'Plate', m['lock', 'tag'], t['kit'], pos=(0, -.300, -.165)); ch.put(Instance(File.all[f'{UI.FOLDER}/Pick Plate.prefab'], pos=(0, -.300, -.169)))
    r.comp('PickStand', tool=n, head=h.r, handle=g.r, shape=h.f, heads=[m['pick', 'head', i] for i in range(6)], spot=spot(r, (0, 0, -.12), .34), chain=ch, lighting=lit(r, (0, 0, -.5), gain=1.25, lift=.05, renderers=drawn(r))); return r

def action(name, kind, path, key): u = lambda k: '%s-%s-%s-%s-%s' % (lambda h: (h[:8], h[8:12], h[12:16], h[16:20], h[20:]))(guid(key + k)); return dict(m_UseReference=0, m_Action=dict(m_Name=name, m_Type=0, m_ExpectedControlType=kind, m_Id=u('a'), m_Processors='', m_Interactions='', m_SingletonActionBindings=[dict(m_Name='', m_Id=u('b'), m_Path=path, m_Interactions='', m_Processors='', m_Groups='', m_Action=name, m_Flags=0)], m_Flags=0), m_Reference=None)
ACTIONS = BASE + '/Settings/Controls.inputactions'
def pointer(parent, right):
    n = parent.node('Right Pointer' if right else 'Left Pointer', layer=FRONT); y = n.node('Beam Interactor'); f = n.node('Fingertip Interactor'); d = solid(n, 'Dot', A.sh['wall'], A.fx['glow'], scale=.02, shadow=0); d.r.set(m_Enabled=0)
    ray = y.comp('XRRayInteractor', m_Handedness=2 if right else 1, m_LineType=0, m_MaxRaycastDistance=6, m_RaycastMask=1 | 1 << FRONT, m_EnableUIInteraction=1, m_UIPressInput=dict(m_InputSourceMode=4)); tip = f.comp('XRPokeInteractor', m_Handedness=2 if right else 1, m_PokeDepth=.1, m_PokeWidth=.0075, m_PokeSelectWidth=.015, m_PokeHoverRadius=.015, m_PokeInteractionOffset=.005, m_PhysicsLayerMask=1 | 1 << FRONT, m_RequirePokeFilter=1, m_EnableUIInteraction=1, m_ClickUIOnDown=1)
    n.comp('HandPointer', right=right, ray=ray, finger=tip, glow=A.fx['glow'], dot=d.r, reach=6)
def rig():
    r = Node('Player Rig', layer=BODY); r.comp('Rigidbody', m_Mass=60, m_LinearDamping=0, m_AngularDamping=0, m_UseGravity=0, m_IsKinematic=1, m_Interpolate=0, m_Constraints=112, m_CollisionDetection=2); slick = A.pc['physics']['Slick']; head = r.comp('SphereCollider', m_Radius=.13, m_Center=V((0, .75, 0)), m_Material=slick); body = r.comp('CapsuleCollider', m_Radius=.17, m_Height=.34, m_Center=V((0, .41, 0)), m_Material=slick)
    o = r.node('Camera Offset'); e = o.node('Main Camera', tag='MainCamera', layer=0); cam = e.comp('Camera', m_ClearFlags=2, m_BackGroundColor=C((0, 0, 0, 1)), **{'near clip plane': .04, 'far clip plane': 140, 'field of view': 75}, m_CullingMask=bits(0xffffffff & ~(1 << 9 | 1 << LOADING))); e.comp('UniversalAdditionalCameraData', m_RenderShadows=1, m_RenderPostProcessing=0, m_Antialiasing=0, m_AllowXRRendering=1, m_AllowHDROutput=0); e.comp('AudioListener')
    e.comp('UnityEngine.InputSystem.XR.TrackedPoseDriver', m_TrackingType=0, m_UpdateType=0, m_PositionInput=action('Head Position', 'Vector3', '<XRHMD>/centerEyePosition', 'hp'), m_RotationInput=action('Head Rotation', 'Quaternion', '<XRHMD>/centerEyeRotation', 'hr'), m_TrackingStateInput=action('Head Tracking State', 'Integer', '<XRHMD>/trackingState', 'ht'))
    veil = solid(e, 'Veil', A.sh['ball'], A.mt['veil'], shadow=0, layer=FRONT); r.comp('XROrigin', m_Camera=cam, m_OriginBaseGameObject=r, m_CameraFloorOffsetObject=o, m_RequestedTrackingOriginMode=2, m_CameraYOffset=0); pr = r.comp('PlayerRig', actions=Ref(-944628639613478452, guid(ACTIONS), 3), eyes=cam, headBall=head, torso=body, veil=veil.r); r.comp('HandsOn', rig=pr); night = r.node('Night Sight').comp('Light', m_Enabled=0, m_Type=2, m_Range=13, m_Intensity=0, m_Color=C((1, .30, .20, 1)), m_Shadows=dict(m_Type=0)); night.node.comp('UniversalAdditionalLightData', m_UsePipelineSettings=1); r.comp('Hunter', rig=pr, sense=A.mt['sense'], night=night); r.comp('Miner', rig=pr, glow=A.fx['glow']); st = []
    for s in ('Left', 'Right'): n = solid(r, s + ' Step', A.mn['step'], A.mm['step'], shadow=0, layer=CLEAR); box(n, (0, 0, 0), (.42, .06, .42), 4, moves=1); n.active = False; st.append(n)
    r.comp('Mods', rig=pr, steps=st, glow=A.fx['glow']); pointer(r, 0); pointer(r, 1); return r, pr

# ================================================================================================ standing in a horror map while the game loads
def loading_room():
    r = Node('Loading Room', layer=LOADING); S = []
    for m in [k for k in ('yellow', 'pipes', 'baths', 'harvest') if k in A.pc['loading']]:
        shell, wall, fig, h = A.pc['loading'][m]; q = r.node(LEVELS[m], active=False); s = solid(q, 'Room', shell, wall, shadow=0); s.r.set(m_DynamicOccludee=0); w = q.node('Figure'); f = solid(w, 'Shape', A.sh['foot'], fig, scale=(h['who'][0], h['who'][1], 1), shadow=0); p = solid(w, 'Footprint', A.sh['floor'], A.mt['shadow'], (0, .02, 0), scale=(h['who'][0] * .62, 1, .95), shadow=0)
        S.append(dict(root=q, shell=s.r, figure=f.r, footprint=p.r, who=w, spots=[(float(a), -float(h['eye']), float(b)) for a, b in h['spots']], bed=h['bed']))
    import gloom; u, g, w = gloom.loading_card(); u.root.layer = FRONT; r.put(u.root); return r, r.comp('LoadingRoom', scenes=S, card=u.root, cardGroup=g, speck=A.fx['glow'], mist=A.fx['puff'], **w)

# ================================================================================================ the App
def asset(path, cls, **f):
    """A ScriptableObject."""
    t = typename(cls); h = File(path, []); write(path, HEAD + f'--- !u!114 &11400000\nMonoBehaviour:\n' + File.HEADER + '  m_GameObject: {fileID: 0}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n' + f'  m_Script: {script_ref(t)}\n  m_Name: {os.path.basename(path)[:-6]}\n  m_EditorClassIdentifier: \n' + fields(h.fields(t, f, path))); meta_native(path, 11400000); return Ref(11400000, guid(path), 2)
def networking(room_p, player_p, nets):
    """Netcode insists on a NetworkManager that is not a child of anything, so this stands next to the App in the Boot scene."""
    g = Node('Networking'); nl = asset(BASE + '/Settings/NetworkPrefabs.asset', 'NetworkPrefabsList', IsDefault=0, List=[dict(Override=0, Prefab=p, SourcePrefabToOverride=None, SourceHashToOverride=0, OverridingTargetPrefab=None) for p in nets])
    tr = g.comp('UnityTransport', m_ProtocolType=0, m_UseWebSockets=0, m_UseEncryption=0, m_MaxPacketQueueSize=512, m_MaxPayloadSize=6144, m_HeartbeatTimeoutMS=500, m_ConnectTimeoutMS=1000, m_MaxConnectAttempts=10, m_DisconnectTimeoutMS=12000, ConnectionData=dict(Address='127.0.0.1', Port=7777, ServerListenAddress='0.0.0.0'))
    g.comp('NetworkManager', RunInBackground=1, LogLevel=1, NetworkConfig=dict(ProtocolVersion=1, NetworkTransport=tr, PlayerPrefab=player_p, Prefabs=dict(NetworkPrefabsLists=[nl]), TickRate=30, ClientConnectionBufferTimeout=12, ConnectionApproval=1, ConnectionData=[], EnableTimeResync=1, TimeResyncInterval=30, EnsureNetworkVariableLengthSafety=0, EnableSceneManagement=1, ForceSamePrefabs=1, RecycleNetworkIds=1, NetworkIdRecycleDelay=120, RpcHashSize=0, LoadSceneTimeOut=60, SpawnTimeout=120, EnableNetworkLogs=1, NetworkTopology=0))
    g.comp('Session', roomPrefab=room_p); return g
def app(L, S):
    r = Node('App'); a = r.node('Audio'); echo = a.comp('AudioReverbZone', m_MinDistance=5000, m_MaxDistance=5001, m_ReverbPreset=27); a.comp('Sound', bank=S, echo=echo, voices=28); mic = a.comp('MicCapture'); r.node('Effects').comp('Effects', **{k: A.fx[k] for k in ('puff', 'spark', 'drop', 'chip', 'glow')}); fx = r.children[-1]; fx.comp('Blood', stain=A.mt['splat'], drop=A.fx['bead']); fx.comp('KillingStage'); pl_ = solid(fx, 'Step', A.mn['step'], A.mm['step'], shadow=0); pl_.active = False; fx.comp('AirInk', glow=A.fx['glow'], plate=pl_); ch = A.mesh['chunks']; fx.comp('Chunks', shapes=[m for (g, l), m in ch.items() if l == 1], material=A.m['chunks'], most=30)
    r.node('Quality').comp('Quality', standalone=Ref(11400000, guid(BASE + '/Settings/Rendering/Quest.asset'), 2), pc=Ref(11400000, guid(BASE + '/Settings/Rendering/PC.asset'), 2)); rn, pr = rig(); r.put(rn); ln, lr = loading_room(); r.put(ln); at = lambda n: Instance(File.all[f'{UI.FOLDER}/{n}.prefab'], parent=r); hud, wrist, vote, res, watch = at('Hud'), at('Wrist Menu'), at('Vote Screen'), at('Results'), at('Watch Face'); at('Hunt Hud'); at('Ban Screen')
    e = r.node('Event System'); e.comp('EventSystem', m_FirstSelected=None, m_sendNavigationEvents=0, m_DragThreshold=10); e.comp('XRUIInputModule', m_ActiveInputMode=1, m_EnableXRInput=1, m_EnableMouseInput=1, m_EnableTouchInput=0, m_EnableGamepadInput=0, m_EnableJoystickInput=0, m_EnableBuiltinActionsAsFallback=1, m_TrackedDeviceDragThresholdMultiplier=2); e.comp('XRInteractionManager'); r.comp('App', library=L, moderationUrl='', rig=pr, mic=mic, hud=hud, loading=lr, wrist=wrist, vote=vote, results=res, watch=watch); return r

def build():
    """Writes every prefab and returns the ones the scenes place."""
    global A; A = Art(); UI.build(); o = {}
    for k, f in dict(breaker=breaker, keypad=keypad, digit=digit, valve=valve, board=board, lever=lever, bell_rope=bell_rope, socket_canister=lambda: socket(1), socket_idol=lambda: socket(0), pad=pad, remains=remains, tape=tape, shard=shard,
        fuse=lambda: carry('Fuse', 'Fuse', .035, 0, 1, -.018, 'Fuse: grip to carry', size=.14), canister=lambda: carry('Canister', 'Canister', .075, -.31, 0, -.05, 'Fuel: grip to carry', size=.35), idol=lambda: carry('Idol', 'Idol', .045, -.12, 0, -.05, 'Idol: grip to carry', 'idol', 'body', .25), bottle=lambda: carry('Bottle', 'Bottle', .035, -.10, 1, -.012, 'Bottle: grip, then throw it as a decoy', size=.25),
        door=lambda: door('narrow', 0), door_wide=lambda: door('wide', 0), boards=lambda: door('narrow', 1), boards_wide=lambda: door('wide', 1), fusebox=fusebox, barrel=lambda: heavy('Barrel', 5, 'drum', 'drum', .37, 'drumband'), crate=lambda: heavy('Crate', 6, 'crate', 'board', .29),
        ball=lambda: toy('Beach Ball', 7, 'ball', 'shiny', .17, .175, 'Grip it, or just hit it', 'toy_ball'), duck=lambda: toy('Rubber Duck', 8, 'duck', 'shiny', .12, .10, 'Grip it. Squeeze it.', 'squeak', 3, 'squeak', .45), tyre=lambda: toy('Tyre', 9, 'tyre', 'dull', .17, .20, 'Grip the tyre', 'toy_tyre', 2, '', .12), keg=lambda: toy('Boom Keg', 11, 'keg', 'dull', .27, .27, 'Grip it. Throw it hard. Stand back.', 'toy_keg', 2, 'fuse_fizz', .05, (.44, .54, .44), 4), lump=loose_lump, bag=loose_bag, melon=lambda: toy('Melon', 12, 'melon', 'shiny', .16, .165, 'Grip the melon', 'toy_melon', 2, '', .10), block=block,
        **{f'torn_{n.lower()}': lambda n=n: torn(n) for n in WEIGHT}, torn_sliced=sliced, gash=gash,
        phantom_lank=lambda: monster('lank', 0), phantom_hark=lambda: monster('hark', 0), phantom_bather=lambda: monster('bather', 0), phantom_husk=lambda: monster('husk', 0)).items(): r = f(); o[k] = save('Props/' + r.name, r)
    W = {i: save('Wear/' + i.title(), wear(i)) for i in WEAR}
    pics = {f'wear_{i}': PC.picture('Wear' + i.title()) for i in WEAR} | {f'map_{i}': PC.picture('Map' + n) for i, n in enumerate(('YellowHalls', 'Pipeworks', 'DrownedBaths', 'HollowHarvest'))} | {'map_lobby': PC.picture('MapLobby')}
    L = asset(BASE + '/Settings/Library.asset', 'Library', wear=[dict(id=k, prefab=v) for k, v in W.items()], props=[dict(id=k, prefab=v) for k, v in o.items()], pictures=[dict(id=k, sprite=v) for k, v in pics.items()]); S = asset(BASE + '/Settings/SoundBank.asset', 'SoundBank', clips=[audio(p) for p in AU.clips()])
    mon = [save_net('Network/' + BODY_OF[k][1], monster(k, 1)) for k in ('lank', 'hark', 'bather')] + [save_net('Network/The Duplicate', duplicate()), save_net('Network/' + BODY_OF['husk'][1], monster('husk', 1))]; d = save_net('Network/Game Director', director(mon)); rm = save_net('Network/Room State', room(d)); pl = save_net('Network/Ape Player', player())
    for m in ('yellow', 'pipes', 'baths', 'sanctuary', 'harvest'): o['doors', m] = save('Props/' + f'Lift Doors {LEVELS[m]}', doors(m))
    o['straw', 0], o['straw', 1], o['sails'] = (save('Props/' + f.name, f) for f in (straw(0), straw(1), sails()))
    o['heart'] = save('Props/Furnace Heart', heart()); o['hookline'] = save('Props/Hook Line', hookline(7, 7.0, 3.0, 1.5))
    o['plinth'] = save('Lobby/Shop Plinth', plinth()); o['computer'] = save('Lobby/Lobby Computer', computer()); o['mirror'] = save('Lobby/Mirror', mirror()); o['den'] = save('Lobby/Den', den()); o['gate'] = save('Lobby/Sandbox Gate', gate()); o['partygate'] = save('Lobby/Party Games Machine', partygate()); o.update({('stand', i): save('Lobby/' + f.name, f) for i, f in ((i, partystand(i)) for i in range(4))}); o.update({('cage', i): save('Lobby/' + f.name, f) for i, f in ((i, lairstand(i)) for i in range(4))}); o.update({k: save('Lobby/' + f.name, f) for k, f in ((k, f()) for k, f in (('orenode', lambda: orenode('small')), ('oreclump', lambda: orenode('large')), ('minegate', minegate), ('crusher', crusher), ('chesstable', chesstable), ('pickstand', pickstand)))}); o.update({k: save('Sandbox/' + f().name, f()) for k, f in (('press', press), ('cannon', cannon), ('launchpad', launchpad), ('home', home), ('goldduck', goldduck), ('bell', bell), ('keglight', keglight))}); o['app'] = save('App', app(L, S)); o['net'] = save('Networking', networking(rm, pl, [rm, d, pl] + mon))
    for i, c in enumerate(PORTALS): o['portal', LEADS[i]] = save(f'Lobby/Portal {NICE[i]}', portal(i, c))
    return o
if __name__ == '__main__': r = build(); print(len(r), 'prefabs;', len(written), 'files')
