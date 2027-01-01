"""The ores of the mine: coal, copper, silver, gold, sapphire and ruby. The models and textures come from the ore pack made for this game.
   python -I ores.py "<folder of the pack>"   reads the .glb files once and keeps what is needed in tools/unity/ores/."""
import io, json, os, struct, sys
import numpy as np
ORES, SIZES = ('coal', 'copper', 'silver', 'gold', 'sapphire', 'ruby'), ('small', 'medium', 'large'); HOME = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'ores')
MATS = []; LOOSE, CLUMP = .17, dict(small=.62, large=.20)      # how big they are in the game, next to the models of the pack

def glb(path):
    b = open(path, 'rb').read(); assert b[:4] == b'glTF', path; n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n]); B = b[28 + n:]; p = j['meshes'][0]['primitives'][0]
    def read(i): a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; t, s = {5126: ('<f4', 4), 5123: ('<u2', 2), 5125: ('<u4', 4)}[a['componentType']]; k = dict(SCALAR=1, VEC2=2, VEC3=3, VEC4=4)[a['type']]; assert v.get('byteStride', s * k) == s * k; return np.frombuffer(B, t, a['count'] * k, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, k)
    A = {k: read(v) for k, v in p['attributes'].items()}; I = read(p['indices'])[:, 0] if 'indices' in p else np.arange(len(A['POSITION'])); view = lambda i: j['bufferViews'][j['images'][i]['bufferView']]; m = j['materials'][0]; src = lambda t: j['textures'][t['index']]['source']
    pic = lambda t: B[view(src(t)).get('byteOffset', 0):][:view(src(t))['byteLength']]; r = m['pbrMetallicRoughness']; return A['POSITION'][I], A['NORMAL'][I], A['TEXCOORD_0'][I], A['COLOR_0'][I][:, 0], dict(c=pic(r['baseColorTexture']), n=pic(m['normalTexture']), r=pic(r['metallicRoughnessTexture']))
def bring(pack):
    from PIL import Image
    d = {}; M = os.path.join(pack, 'Ore models'); os.makedirs(HOME, exist_ok=True)
    def keep(n, q): d.update({f'{n}_{k}': v.astype('f4') for k, v in zip('pnuc', q)})
    for o in ORES:
        for s in SIZES: q = glb(f'{M}/{s}/{o}_{s}.glb'); keep(f'{o}_{s}', q)
        for k in 'cn': open(f'{HOME}/{o}_{k}.jpg', 'wb').write(q[4][k])
        m = np.array(Image.open(io.BytesIO(q[4]['r'])).convert('RGB')); m[..., 0] = 255; Image.fromarray(m).save(f'{HOME}/{o}_r.jpg', quality=95, subsampling=0)      # nothing in red there, and the game keeps the shade of corners in it
    for s in ('small', 'large'): keep(f'clump_{s}', glb(f'{M}/clumps/coal_clump_{s}.glb'))      # the same shape for every ore
    np.savez_compressed(f'{HOME}/ores.npz', **d); print(len(d) // 4, 'models,', len(ORES) * 3, 'textures')

# ================================================================================================ for the generator
def _mesh(D, n, k, turn=False):
    """A model in Unity's space. A clump is turned so that it grows out of the wall, towards -z, with its foot at zero."""
    P, N, U = (D[f'{n}_{q}'].astype('f8') for q in 'pnu'); P, N = P * [1, 1, -1], N * [1, 1, -1]; P = P - [0, P[:, 1].min(), 0] if turn else P - (P.min(0) + P.max(0)) / 2
    if turn: R = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]]); P, N = P @ R.T, N @ R.T
    return P * k, N, np.c_[U[:, 0], 1 - U[:, 1]], np.arange(len(P)).reshape(-1, 3)[:, ::-1], D[f'{n}_c'].astype('f8')
def _add(F, name, q):
    from uy import F32, UN8, POS, NRM, COL, UV0
    P, N, U, I, c = q; c = np.round(np.clip(np.c_[c, c, c, c * 0 + 1], 0, 1) * 255).astype('u1'); key = np.round(np.c_[P, N, U, c / 255.], 5); _, a, b = np.unique(key, axis=0, return_index=True, return_inverse=True)
    return F.add(name, {POS: (F32, P[a], 0), NRM: (F32, N[a], 0), COL: (UN8, c[a], 0), UV0: (F32, U[a], 0)}, b.ravel()[I.reshape(-1)])
def plain(F, name, f):
    """A mesh of the generator's own that may wear the material of an ore: in the light all over."""
    return _add(F, name, (np.array(f.P), np.array(f.N), np.array(f.U), np.array(f.I).reshape(-1, 3), np.ones(len(f.P))))
def spots(q, many, far):
    """Places on a clump that a pickaxe can aim at: well apart, in the open, and never two close ones in a row."""
    P, N, _, I, _ = q; T = P[I]; n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); a = np.linalg.norm(n, axis=1); n = n / np.maximum(a, 1e-9)[:, None]; n *= np.sign((n * N[I].mean(1)).sum(1))[:, None]; g = np.random.default_rng(3); t = g.choice(len(T), 1600, p=a / a.sum()); w = g.dirichlet((1, 1, 1), 1600); p = (T[t] * w[..., None]).sum(1); m = n[t]; h = -p[:, 2].min()
    def clear(o, d):      # nothing of the clump in front of it
        e1, e2 = T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]; x = np.cross(d, e2); k = (e1 * x).sum(1); k = np.where(np.abs(k) < 1e-12, 1e-12, k); s = o - T[:, 0]; u = (s * x).sum(1) / k; y = np.cross(s, e1); v = (y @ d) / k; r = (e2 * y).sum(1) / k; return not ((u >= 0) & (v >= 0) & (u + v <= 1) & (r > 1e-4) & (r < .5)).any()
    ok = [i for i in range(1600) if m[i, 2] < .25 and -p[i, 2] > h * .16 and clear(p[i] + m[i] * .004, m[i]) and clear(p[i] + m[i] * .004, unit(m[i] + [0, 0, -.5]))]; p, m = p[ok], m[ok]; pick = [int(np.argmin(p[:, 2]))]; d = np.linalg.norm(p - p[pick[0]], axis=1)
    while len(pick) < many: i = int(np.argmax(d)); pick.append(i); d = np.minimum(d, np.linalg.norm(p - p[i], axis=1))
    left, row = pick[1:], [pick[0]]
    while left:
        e = [np.linalg.norm(p[i] - p[row[-1]]) for i in left]; s = [(0 if x > far else 9) + (i * 7919 % 101) / 101 for i, x in zip(left, e)]; k = int(np.argmin(s)); row.append(left.pop(k))
    gap = [np.linalg.norm(p[row[i]] - p[row[i - 1]]) for i in range(len(row))]; near = min(np.linalg.norm(p[i] - p[j]) for i in row for j in row if i < j); print(f'    {many} weak spots, {min(gap):.2f} m from one to the next, {near:.2f} m apart at least'); assert min(gap) > far * .6, 'weak spots too close together'
    return [tuple(map(float, p[i] + m[i] * .008)) for i in row], [tuple(map(float, m[i])) for i in row]
def unit(v): return v / np.linalg.norm(v)
def build(F):
    """Meshes and materials, and what the prefabs need to know about them."""
    import pieces as PC, textures as X
    from PIL import Image
    from levels import shader
    from uy import BASE, material, tex
    D = np.load(f'{HOME}/ores.npz'); r, mats = {}, []
    for s, k in CLUMP.items(): q = _mesh(D, f'clump_{s}', k, True); r['clump', s] = _add(F, f'Clump {s.title()}', q); r['spots', s] = spots(q, 14 if s == 'small' else 26, .24 if s == 'small' else .34); r['size', s] = q[0]
    for o in ORES:
        for s in SIZES: r['loose', o, s] = _add(F, f'{o.title()} {s.title()}', _mesh(D, f'{o}_{s}', LOOSE))
        t = {n: tex(PC.put(Image.open(f'{HOME}/{o}_{k}.jpg'), f'{X.T}/Ores/{o.title()}{w}', quality=95, **a)) for n, k, w, a in (('_BaseMap', 'c', 'Color', dict(android=50, aniso=4)), ('_BumpMap', 'n', 'Normal', dict(kind='normal', android=50, aniso=2)), ('_MaskMap', 'r', 'Mask', dict(kind='data', android=51, aniso=2)))}
        mats.append(material(f'{BASE}/Art/Materials/Mining/Ore{o.title()}.mat', shader('Character'), t, dict(_Shaded=1, _Rim=.3 if o == 'coal' else .1, _RoughnessOffset=0, _MetallicOffset=-.15 if o in ('silver', 'gold', 'copper') else 0), dict(_BaseColor=(2.15, 2.1, 2.05, 1) if o == 'coal' else (1, 1, 1, 1), _EmissionColor=(0, 0, 0, 1)), keywords=['_SHADED']))
    r['lumps'] = [r.pop(('loose', o, s)) for o in ORES for s in SIZES]; MATS[:] = mats; return r
def still(n, o, k=1., turn=False, glow=0.):
    """One of them for the picture maker, with its texture."""
    from PIL import Image
    D = np.load(f'{HOME}/ores.npz'); P, N, U, I, c = _mesh(D, n, k); t = np.asarray(Image.open(f'{HOME}/{o}_c.jpg').convert('RGB'), 'f8') / 255; return P, N, I, (1, 1, 1), dict(coal=.35, copper=.6, silver=.8, gold=.8, sapphire=.75, ruby=.75)[o], glow, U, t ** 2.2, c
if __name__ == '__main__': bring(sys.argv[1])
