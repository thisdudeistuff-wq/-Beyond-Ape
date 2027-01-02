"""Finish a Level: pack lightmap charts, bake with Cycles, derive nav + visibility, write <name>.lvl and textures.

Draft bakes: DRAFT=1. Skip baking entirely (reuse the last one): NOBAKE=1. Only relight props and probes: VCONLY=1.
"""
import json, os, struct, time
from collections import defaultdict
import numpy as np
from common import *
from levelkit import *
import props as PR
from decals import CELL
from bloodsheet import BLOOD, bloody
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

DRAFT = bool(os.environ.get('DRAFT')); T0 = time.time()
def log(*a): print(f'[{time.time() - T0:6.1f}s]', *a, flush=True)
RNM = np.array([(np.sqrt(2 / 3), 0, 1 / np.sqrt(3)), (-1 / np.sqrt(6), 1 / np.sqrt(2), 1 / np.sqrt(3)), (-1 / np.sqrt(6), -1 / np.sqrt(2), 1 / np.sqrt(3))])

def glow(c):
    """Too bright to store: fade towards white like film does. Clipping each channel by itself turns amber light green."""
    m = np.maximum(c.max(-1, keepdims=True), 1); k = .6 * (1 - 1 / m); return c / m * (1 - k) + k * (m > 1)

def even_hue(f, S):
    """The denoiser leaves odd colours in very hot spots, which the texture encoder turns into red and green blocks. Give them the hue of the light around them."""
    w = np.array([.25, .6, .15]); lum = f @ w; k = np.minimum(1, S / np.maximum(lum, 1e-6)); g = lambda a, r: ndi.gaussian_filter(a, r, truncate=2.5)
    hot = np.clip(g((lum > S * .9).astype('f4'), 1.6) * 5, 0, 1)[..., None]; c = np.stack([g(f[..., i] * k, 3) for i in range(3)], -1); return f * (1 - hot) + hot * c / np.maximum(g(lum * k, 3), 1e-6)[..., None] * lum[..., None]

def pack(patches, W, dens):
    """Shelf-pack one rectangle per patch. Returns the density that fits and pixel rects (x, y, w, h)."""
    S = np.array([p.size for p in patches])
    def attempt(d, commit=False):
        wh = np.maximum(np.ceil(S * d), 1).astype(int) + 1; rot = wh[:, 1] > wh[:, 0]; w = np.where(rot, wh[:, 1], wh[:, 0]); h = np.where(rot, wh[:, 0], wh[:, 1])
        if w.max() > W - 4: return None
        order = np.lexsort((-w, -h)); x = y = sh = 0; R = np.zeros((len(S), 5), int); pad = 3
        shelves = []
        for i in order:
            for s in shelves[-24:]:
                if s[0] + w[i] + pad <= W and h[i] + pad <= s[2]: R[i] = (s[0], s[1], w[i], h[i], rot[i]); s[0] += w[i] + pad; break
            else:
                if y + h[i] + pad > W: return None
                shelves.append([w[i] + pad, y, h[i] + pad]); R[i] = (0, y, w[i], h[i], rot[i]); y += h[i] + pad
        return R
    lo, hi = .5, dens * 2.0; best = None
    for _ in range(11):
        m = (lo + hi) / 2; r = attempt(m)
        if r is None: hi = m
        else: lo, best = m, r
    return lo, best

def tangents(P, UV, I):
    T, B = np.zeros_like(P), np.zeros_like(P); a, b, c = I[:, 0], I[:, 1], I[:, 2]
    e1, e2 = P[b] - P[a], P[c] - P[a]; d1, d2 = UV[b] - UV[a], UV[c] - UV[a]; r = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]; r = 1 / np.where(np.abs(r) < 1e-12, 1e-12, r)
    t = (e1 * d2[:, 1:] - e2 * d1[:, 1:]) * r[:, None]; q = (e2 * d1[:, :1] - e1 * d2[:, :1]) * r[:, None]
    for k in (a, b, c): np.add.at(T, k, t); np.add.at(B, k, q)
    return T, B

class Builder:
    def __init__(s, L, plan, zones, atlas_props, meta):
        s.L, s.plan, s.zones, s.meta = L, plan, zones, meta; s.enc = Encoder(); s.out = f'{OUT}/levels'; os.makedirs(s.out, exist_ok=True)
        names = sorted({p['name'] for p in L.props}); s.atlas = PR.atlas(names, s.enc, f'{s.out}/{L.name}_props') if names else {}
        s.albedo = {}
    def mean_albedo(s, m):
        if m not in s.albedo:
            from materials import M
            d = s.meta['materials'][m]; f = f"{CACHE}/cooked/albedo_{d['tex']}.npy"
            if not os.path.exists(f): os.makedirs(os.path.dirname(f), exist_ok=True); np.save(f, srgb2lin(M[d['tex']]()[0]).mean((0, 1)))
            s.albedo[m] = np.load(f) * srgb2lin(d.get('tint', (1, 1, 1)))
        return s.albedo[m]

    def albedo_of(s, p):
        """Average colour per corner; blended ground mixes its layers by the painted weights."""
        d = s.meta['materials'][p.mat]
        if p.C is None: return np.tile(s.mean_albedo(p.mat), (len(p.P), 1))
        a = s.mean_albedo(p.mat); o = [s.mean_tex(x) for x in d['layers']]; w = np.asarray(p.C)[:, :len(o)]; return a * (1 - w.sum(1, keepdims=True)).clip(0) + sum(w[:, i:i + 1] * q for i, q in enumerate(o))
    def mean_tex(s, name):
        from materials import M
        f = f"{CACHE}/cooked/albedo_{name}.npy"
        if not os.path.exists(f): np.save(f, srgb2lin(M[name]()[0]).mean((0, 1)))
        return np.load(f)
    def gather(s):
        L = s.L; small = lambda p: max(p.size) < 1.25 and (min(p.size) < .16 or p.size[0] * p.size[1] < .06)
        tiny = [p for p in L.patches if small(p)]; Q = s.Q = [p for p in L.patches if not small(p)]; W = 1024 if DRAFT else s.meta.get('lm', 2048); d, R = pack(Q, W, L.lm_density); s.W = W; s.dens = d; log(f'{len(Q)} charts, {d:.1f} texels/m at {W}')
        P, N, UV, LM, I, Z, Alb, mats, n0 = [], [], [], [], [], [], [], [], 0
        for p, (x, y, w, h, rot) in zip(Q, R):
            l = p.L[:, ::-1] if rot else p.L; LM.append((np.array([x, y]) + .5 + l * (np.array([w, h]) - 1)) / W)
            P.append(p.P); N.append(p.N); UV.append(p.UV); I.append(p.I.reshape(-1, 3) + n0); Z.append(np.full(len(p.P), p.zone)); Alb.append(s.albedo_of(p)); mats += [p.mat] * (len(p.I) // 3); n0 += len(p.P)
        s.vcol = np.concatenate([p.C if p.C is not None else np.zeros((len(p.P), 4)) for p in Q]) if any(p.C is not None for p in Q) else None
        s.R = R; s.lm = dict(P=np.concatenate(P), N=np.concatenate(N), UV=np.concatenate(UV), LM=np.concatenate(LM), I=np.concatenate(I), Z=np.concatenate(Z), A=np.concatenate(Alb), M=np.array(mats))
        # Vertex-lit set: small trim (tiling materials) first, then props (atlas materials).
        P, N, UV, I, Z, Alb, G, n0 = [], [], [], [], [], [], [], 0
        for p in tiny: P.append(p.P); N.append(p.N); UV.append(p.UV - np.floor(p.UV.min(0))); I.append(p.I.reshape(-1, 3) + n0); Z.append(np.full(len(p.P), p.zone)); Alb.append(np.tile(s.mean_albedo(p.mat), (len(p.P), 1))); G += [p.mat] * (len(p.I) // 3); n0 += len(p.P)
        for q in L.props:
            r = PR.load_prop(q['name']); M = q['M']; sc = np.cbrt(np.linalg.det(M)); p = r['P'] @ M.T + q['pos']; n = r['N'] @ (M / sc).T; uv = np.zeros((len(p), 2)); al = np.zeros(len(p), bool); ab = np.zeros((len(p), 3))
            for mi in np.unique(r['M']): t = s.atlas[(q['name'], mi)]; k = r['M'] == mi; uv[k] = PR.map_uv(r['UV'][k], t); ab[k] = t[4]; al[k] = t[5]
            c = p.mean(0); P.append(p); N.append(n); UV.append(uv); I.append(r['I'] + n0); Z.append(np.full(len(p), L.zone_at(q['pos'][0], q['pos'][2], c[1]) or 1)); Alb.append(ab); G += ['propsA' if a else 'props' for a in al[r['I'][:, 0]]]; n0 += len(p)
            if len(r['ci']) and q['col'] != 'none': L.collide(r['cp'] @ M.T + q['pos'], r['ci'], q['surf'] or r['surf'], opaque=False)
        s.vc = dict(P=np.concatenate(P), N=np.concatenate(N), UV=np.concatenate(UV), I=np.concatenate(I), Z=np.concatenate(Z), A=np.concatenate(Alb), G=np.array(G)) if P else None
        log(f"arch {len(s.lm['I'])} tris, vertex-lit {len(s.vc['I']) if s.vc else 0} tris, {len(L.props)} props, {len(L.lights)} lights")

    # ---- Cycles ----------------------------------------------------------------------------------------------
    def bake(s):
        PR.reset(); sc = bpy.context.scene; sc.render.engine = 'CYCLES'; c = sc.cycles; c.device = 'CPU'; c.max_bounces = 8; c.diffuse_bounces = 2 if DRAFT else 5; c.use_adaptive_sampling = False; c.sample_clamp_indirect = 6; c.sample_clamp_direct = 40; c.use_light_tree = True
        sc.render.bake.use_clear = True; sc.render.bake.margin = 2; sc.render.bake.margin_type = 'EXTEND'
        w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (*s.meta.get('sky', (0, 0, 0)), 1); w.node_tree.nodes['Background'].inputs[1].default_value = 1
        img = bpy.data.images.new('lm', s.W, s.W, float_buffer=True); img.colorspace_settings.name = 'Non-Color'
        def material(name, tilt, leaf=None):
            m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); o = t.nodes.new('ShaderNodeOutputMaterial'); d = t.nodes.new('ShaderNodeBsdfDiffuse'); a = t.nodes.new('ShaderNodeAttribute'); a.attribute_name = 'alb'
            t.links.new(a.outputs['Color'], d.inputs['Color']); t.links.new(d.outputs[0], o.inputs[0]); i = t.nodes.new('ShaderNodeTexImage'); i.image = img; t.nodes.active = i
            if leaf is not None:      # light goes through the gaps between leaves, and does not stop at the edges of the card they are painted on
                h = t.nodes.new('ShaderNodeTexImage'); h.image = leaf; u = t.nodes.new('ShaderNodeUVMap'); u.uv_map = 'atlas'; t.links.new(u.outputs[0], h.inputs[0]); th = t.nodes.new('ShaderNodeMath'); th.operation = 'GREATER_THAN'; th.inputs[1].default_value = .5; t.links.new(h.outputs['Color'], th.inputs[0])
                lp = t.nodes.new('ShaderNodeLightPath'); hit = t.nodes.new('ShaderNodeMath'); hit.operation = 'MAXIMUM'; t.links.new(th.outputs[0], hit.inputs[0]); t.links.new(lp.outputs['Is Camera Ray'], hit.inputs[1])      # the point being measured always counts as leaf: the corners of a card lie in the gaps, and would come out black
                clear = t.nodes.new('ShaderNodeBsdfTransparent'); mx = t.nodes.new('ShaderNodeMixShader'); t.links.new(hit.outputs[0], mx.inputs[0]); t.links.new(clear.outputs[0], mx.inputs[1]); t.links.new(d.outputs[0], mx.inputs[2]); t.links.new(mx.outputs[0], o.inputs[0]); t.nodes.active = i
            if tilt: b = t.nodes.new('ShaderNodeAttribute'); b.attribute_name = 'nb'; t.links.new(b.outputs['Vector'], d.inputs['Normal'])
            return m
        def mesh(name, G, tilt=False, uv=None, leaf=None):
            me = bpy.data.meshes.new(name); nV, nF = len(G['P']), len(G['I']); me.vertices.add(nV); me.vertices.foreach_set('co', G['P'].astype('f4').ravel()); me.loops.add(nF * 3); me.loops.foreach_set('vertex_index', G['I'].astype('i4').ravel()); me.polygons.add(nF); me.polygons.foreach_set('loop_start', np.arange(nF, dtype='i4') * 3)
            me.polygons.foreach_set('use_smooth', np.ones(nF, bool))
            if uv is not None: l = me.uv_layers.new(name='lm'); l.data.foreach_set('uv', uv[G['I'].ravel()].astype('f4').ravel())
            a = me.attributes.new('alb', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.c_[G['A'], np.ones(nV)].astype('f4').ravel())
            if tilt: me.attributes.new('nb', 'FLOAT_VECTOR', 'POINT')
            me.materials.append(material(name, tilt))
            if leaf is not None:      # before the check below: it takes out broken triangles, and what is set per triangle has to go with them
                l = me.uv_layers.new(name='atlas'); w = G['UV'][G['I'].ravel()].astype('f4'); w[:, 1] = 1 - w[:, 1]; l.data.foreach_set('uv', w.ravel()); me.materials.append(material(name + ' leaves', tilt, leaf)); al = G['G'] == 'propsA'; me.polygons.foreach_set('material_index', al.astype('i4'))
            me.update(); me.validate(); me.normals_split_custom_set_from_vertices(G['N'].astype('f4').tolist()); o = bpy.data.objects.new(name, me); sc.collection.objects.link(o)
            if leaf is not None:      # every triangle still called a leaf has to be one
                m = np.empty(len(me.polygons), 'i4'); me.polygons.foreach_get('material_index', m); v = np.empty(len(me.loops), 'i4'); me.loops.foreach_get('vertex_index', v); own = np.zeros(nV, bool); own[G['I'][al].ravel()] = True; assert (own[v.reshape(-1, 3)[:, 0]] == (m == 1)).all(), 'leaf labels slipped'; log(f'{(m == 1).sum()} leaf triangles, {nF - len(m)} broken ones left out')
            return o
        uv = s.lm['LM'].copy(); arch = mesh('arch', s.lm, False, uv)
        def run(o, samples, target='IMAGE_TEXTURES'):
            for x in sc.objects: x.select_set(False)
            o.select_set(True); bpy.context.view_layer.objects.active = o; c.samples = samples; bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, target=target)
        def colors(o):
            a = o.data.color_attributes['bake']; b = np.empty(len(o.data.vertices) * 4, 'f4'); a.data.foreach_get('color', b); return b.reshape(-1, 4)[:, :3]
        def vcol(o): a = o.data.color_attributes.new('bake', 'FLOAT_COLOR', 'POINT'); o.data.color_attributes.active_color = a
        a = PR.HOLES.get(f'{s.L.name}_props'); leaf = None
        if a is not None: leaf = bpy.data.images.new('leaves', a.shape[1], a.shape[0], float_buffer=True); leaf.colorspace_settings.name = 'Non-Color'; leaf.pixels.foreach_set(np.repeat(a[::-1, :, None], 4, 2).astype('f4').ravel())
        if s.vc: vo = mesh('props', s.vc, leaf=leaf); vcol(vo)
        for k, l in enumerate(s.L.lights):
            if l['kind'] == 'sun': d = bpy.data.lights.new(f'l{k}', 'SUN'); d.angle = l['size'][0]
            elif l['kind'] == 'spot': d = bpy.data.lights.new(f'l{k}', 'SPOT'); d.spot_size = l['angle'] or 1.6; d.spot_blend = .7; d.shadow_soft_size = l['size'][0]
            elif l['kind'] == 'point': d = bpy.data.lights.new(f'l{k}', 'POINT'); d.shadow_soft_size = l['size'][0]
            else: d = bpy.data.lights.new(f'l{k}', 'AREA'); d.shape = 'RECTANGLE'; d.size, d.size_y = l['size']
            d.energy = l['power']; d.color = l['color']; o = bpy.data.objects.new(f'l{k}', d); o.location = l['pos']; dr = Vector(l['dir']); o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = dr.to_track_quat('-Z', 'Y'); sc.collection.objects.link(o)
        # Ambient-cube probes: tiny boxes that nothing else can see.
        pr = s.probe_grid(); K = len(pr); cube = []; ci = []
        D = np.array([(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)], 'f8')
        PP, NN, II = [], [], []
        for f, n in enumerate(D): u = np.roll(np.abs(n), 1); v = np.cross(n, u); q = np.array([n * .05 + (a * u + b * v) * .05 for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]); PP.append(pr[:, None] + q); NN.append(np.tile(n, (K, 4, 1)))
        PP = np.stack(PP, 1).reshape(-1, 3); NN = np.stack(NN, 1).reshape(-1, 3); b = np.arange(K * 6) * 4; II = np.stack([b, b + 1, b + 2, b, b + 2, b + 3], 1).reshape(-1, 3)
        po = mesh('probes', dict(P=PP, N=NN, I=II, A=np.ones_like(PP) * .5)); vcol(po)
        for f in ('diffuse', 'glossy', 'transmission', 'shadow', 'volume_scatter'): setattr(po, f'visible_{f}', False)
        def grab(): a = np.empty(s.W * s.W * 4, 'f4'); img.pixels.foreach_get(a); return a.reshape(s.W, s.W, 4)[..., :3].copy()
        log('bake: probes + props'); run(po, 24 if DRAFT else 128, 'VERTEX_COLORS'); s.b_probe = colors(po).reshape(K, 6, 4, 3).mean(2)
        if s.vc: run(vo, 12 if DRAFT else 88, 'VERTEX_COLORS'); s.b_vc = colors(vo)
        if os.environ.get('VCONLY'):  # keep the lightmap, refresh probes and vertex light after props or trims changed
            f = f'{CACHE}/cooked/bake_{s.L.name}.npz'; z = np.load(f); s.b_flat, s.b_basis = z['flat'], z['basis']; np.savez(f, flat=s.b_flat, basis=s.b_basis, vc=s.b_vc if s.vc else np.zeros(0), probe=s.b_probe); log('baked props'); return
        log('bake: lightmap'); run(arch, 10 if DRAFT else s.meta.get('spp', 40)); flat = s.clean(grab())
        T, B = tangents(s.lm['P'], s.lm['UV'], s.lm['I']); T = T - s.lm['N'] * (T * s.lm['N']).sum(1, keepdims=True); T /= np.maximum(np.linalg.norm(T, axis=1, keepdims=True), 1e-9); Bn = np.cross(s.lm['N'], T); Bn *= np.sign((Bn * B).sum(1, keepdims=True) + 1e-12)
        sc.collection.objects.unlink(arch); half = s.W // 2; img.scale(half, half); s_W, s.W = s.W, half; arch = mesh('arch2', s.lm, True, uv); basis = []
        for k in range(3):
            nb = T * RNM[k][0] + Bn * RNM[k][1] + s.lm['N'] * RNM[k][2]; arch.data.attributes['nb'].data.foreach_set('vector', nb.astype('f4').ravel()); log(f'bake: basis {k}'); run(arch, 8 if DRAFT else 28); basis.append(s.clean(grab()) @ np.array([.25, .6, .15]))
        s.W = s_W; s.b_flat = s.stitch(flat); s.b_basis = s.stitch(np.stack(basis, -1)); flat = s.b_flat; np.savez(f'{CACHE}/cooked/bake_{s.L.name}.npz', flat=flat, basis=s.b_basis, vc=s.b_vc if s.vc else np.zeros(0), probe=s.b_probe); log('baked')
    def clean(s, a):
        """OIDN for big charts; thin strips (trims, chamfers) are smoothed along their length so neighbours can't bleed in."""
        d = denoise(np.nan_to_num(a)); k = s.W / (1024 if DRAFT else s.meta.get('lm', 2048)); out = d.copy()
        for x, y, w, h, _ in s.R:
            if h > 6: continue
            x0, y0, x1, y1 = int(x * k), int(y * k), int(np.ceil((x + w) * k)), int(np.ceil((y + h) * k)); r = a[y0:y1 + 1, x0:x1]
            if r.size and r.shape[1] > 1: v = ndi.uniform_filter1d(r.mean(0), min(9, r.shape[1]), axis=0, mode='nearest'); out[y0:y1 + 1, x0:x1] = v[None]
            elif r.size: out[y0:y1 + 1, x0:x1] = r.mean((0, 1))
        return np.maximum(out, 0)
    def stitch(s, img):
        """Hide chart seams: where two coplanar charts share an edge, pull both towards their common value."""
        from scipy.spatial import cKDTree
        k = img.shape[0] / s.W; px, pos, nrm, inw, own = [], [], [], [], []
        for i, (p, (x, y, w, h, rot)) in enumerate(zip(s.Q, s.R)):
            if len(p.P) != 4 or w * k < 6 or h * k < 6: continue
            o, u, v = p.P[0], p.P[1] - p.P[0], p.P[3] - p.P[0]; u, v = (v, u) if rot else (u, v)
            nx, ny = int(round(w * k)), int(round(h * k)); X, Y = x * k, y * k
            a, b = np.arange(nx), np.arange(ny); fa, fb = a / max(nx - 1, 1), b / max(ny - 1, 1)
            for xs, ys, ex, ey, d in ((a, 0 * a, fa, 0 * fa, (0, 1)), (a, 0 * a + ny - 1, fa, 0 * fa + 1, (0, -1)), (0 * b, b, 0 * fb, fb, (1, 0)), (0 * b + nx - 1, b, 0 * fb + 1, fb, (-1, 0))):
                px.append(np.c_[X + xs, Y + ys].astype(int)); pos.append(o + ex[:, None] * u + ey[:, None] * v); n = len(xs); nrm.append(np.tile(p.N[0], (n, 1))); inw.append(np.tile(d, (n, 1))); own.append(np.full(n, i))
        if not px: return img
        px, pos, nrm, inw, own = map(np.concatenate, (px, pos, nrm, inw, own)); px = px.clip(0, img.shape[0] - 1); t = cKDTree(pos + nrm * 50); D, J = t.query(pos + nrm * 50, k=4, distance_upper_bound=.8 / (s.dens * k)); out = img.copy(); val = img[px[:, 1], px[:, 0]]
        J = np.where(J >= len(pos), 0, J); ok = np.isfinite(D) & (own[J] != own[:, None]); any_ = ok.any(1); j = J[np.arange(len(J)), ok.argmax(1)]; dl = np.where(any_[:, None], (val[j] - val) * .5, 0)
        for st, w in enumerate((1, .8, .6, .4, .2)): q = (px + inw * st).clip(0, img.shape[0] - 1); np.add.at(out, (q[:, 1], q[:, 0]), dl * w)
        return np.maximum(out, 0)
    def probe_grid(s):
        p = s.plan; s.pstep = 2.0; s.pn = (int(p.nx * p.c / 2), int(p.nz * p.c / 2)); s.pys = s.meta.get('probe_y', [.6, 2.3])
        g = [(i * 2 + 1., y, j * 2 + 1.) for y in s.pys for j in range(s.pn[1]) for i in range(s.pn[0])]; return np.array(g)

    def floor(s, zid, x, z): g = s.zones[zid].get('ground'); return g(x, z) if g else s.zones[zid].get('floor_y', 0)
    @property
    def layers(s): return 2 if any(z.get('out') for z in s.zones.values()) else 1      # indoors and outdoors are culled apart, so a house seen from outside does not draw its rooms

    # ---- derived data ----------------------------------------------------------------------------------------
    def merged_collision(s):
        P, I, S, O, n = [], [], [], [], 0
        for (p, i, sf), op in zip(s.L.col, s.L.opaque): P.append(p); I.append(i + n); S.append(np.full(len(i), sf)); O.append(np.full(len(i), op)); n += len(p)
        P, I, S, O = map(np.concatenate, (P, I, S, O)); w, inv = np.unique(np.round(P, 4), axis=0, return_inverse=True); I = inv.ravel()[I]; ok = (I[:, 0] != I[:, 1]) & (I[:, 1] != I[:, 2]) & (I[:, 0] != I[:, 2]); return w.astype('f4'), I[ok].astype('u4'), S[ok].astype('u1'), O[ok]
    def nav(s, bvh):
        st = .5; p = s.plan; nx, nz = int(p.nx * p.c / st), int(p.nz * p.c / st); H = np.full((nz, nx), np.nan); down = Vector((0, -1, 0)); dirs = [Vector((np.cos(a), 0, np.sin(a))) for a in np.arange(8) * np.pi / 4]
        for j in range(nz):
            for i in range(nx):
                x, z = (i + .5) * st, (j + .5) * st; zid = p.zone(x, z)
                if not zid: continue
                fy = s.floor(zid, x, z); h = bvh.ray_cast(Vector((x, fy + 1.0, z)), down, 1.5)
                if h[0] is None or abs(h[1][1]) < .7: continue
                y = h[0][1]
                if all(bvh.ray_cast(Vector((x, y + yy, z)), d, .42)[0] is None for yy in (.35, .9, 1.7) for d in dirs) and bvh.ray_cast(Vector((x, y + .3, z)), Vector((0, 1, 0)), 1.7)[0] is None: H[j, i] = y
        seen = np.zeros((nz, nx), bool); q = []
        for m in s.L.markers['spawn'][:1]: q.append((int(m['pos'][2] / st), int(m['pos'][0] / st)))
        while q:
            j, i = q.pop()
            if not (0 <= j < nz and 0 <= i < nx) or seen[j, i] or np.isnan(H[j, i]): continue
            seen[j, i] = True
            for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if 0 <= j + a < nz and 0 <= i + b < nx and not np.isnan(H[j + a, i + b]) and abs(H[j + a, i + b] - H[j, i]) < .55: q.append((j + a, i + b))
        log(f'nav: {seen.sum()} of {np.isfinite(H).sum()} walkable cells reachable'); return dict(step=st, nx=nx, nz=nz), np.where(seen, np.round(np.nan_to_num(H) * 20) + 100, 0).astype('u1'), H, seen
    def pvs(s, bvh, H):
        p = s.plan; c = 4.0; nx, nz = int(np.ceil(p.nx * p.c / c)), int(np.ceil(p.nz * p.c / c)); cx, cz = int(np.ceil(p.nx * p.c / CHUNK)), int(np.ceil(p.nz * p.c / CHUNK)); lay = s.layers; V = np.zeros((nz * nx, lay * cx * cz), bool); rng = np.random.default_rng(1); n = 500 if DRAFT else 1500; far = p.nx * p.c * 1.5
        Out = np.array([bool(s.zones.get(i, {}).get('out', i == 0)) for i in range(32)]); Top = np.array([s.zones.get(i, {}).get('h', 0) for i in range(32)])
        for j in range(nz):
            for i in range(nx):
                k = j * nx + i; hs = []
                for z in np.arange(j * c + .25, j * c + c, .75):
                    for x in np.arange(i * c + .25, i * c + c, .75):
                        zid = p.zone(x, z)
                        if zid: hs.append((x, z, s.floor(zid, x, z), s.zones[zid]['h']))
                if not hs: continue
                for a in range(lay): V[k, a * cx * cz + int(j * c // CHUNK) * cx + int(i * c // CHUNK)] = True
                for x, z, f, h in hs:
                    for _ in range(n // len(hs) + 1):
                        o = np.array([x + rng.uniform(-.35, .35), rng.uniform(f + .15, h - .1), z + rng.uniform(-.35, .35)]); a = rng.uniform(0, 2 * np.pi); e = rng.normal(0, .22); d = np.array([np.cos(a) * np.cos(e), np.sin(e), np.sin(a) * np.cos(e)]); r = bvh.ray_cast(Vector(o), Vector(d), far); t = r[3] if r[0] is not None else far
                        q = o + d * np.arange(0, t + 2, 2.0).clip(0, t + .05)[:, None]; u, v = (q[:, 0] // CHUNK).astype(int), (q[:, 2] // CHUNK).astype(int); ok = (u >= 0) & (u < cx) & (v >= 0) & (v < cz)
                        if lay == 1: V[k, v[ok] * cx + u[ok]] = True
                        else: q = np.r_[q, [o + d * max(t - .05, 0)]]; q = q[(q[:, 0] >= 0) & (q[:, 2] >= 0) & (q[:, 0] < p.nx * p.c) & (q[:, 2] < p.nz * p.c)]; iz = p.z[(q[:, 2] // p.c).astype(int), (q[:, 0] // p.c).astype(int)]; out = Out[iz] | (q[:, 1] > Top[iz] + .05); V[k, out * cx * cz + (q[:, 2] // CHUNK).astype(int) * cx + (q[:, 0] // CHUNK).astype(int)] = True
        G_ = V.reshape(nz, nx, -1); U = G_.copy(); U[1:] |= G_[:-1]; U[:-1] |= G_[1:]; U[:, 1:] |= G_[:, :-1]; U[:, :-1] |= G_[:, 1:]; V = np.where(G_.any(2, keepdims=True), U, False).reshape(nz * nx, -1)   # neighbours' views too, so nothing pops at a cell border
        log(f'pvs: {V.sum(1)[V.any(1)].mean():.1f} of {lay * cx * cz} chunks visible on average'); return dict(cell=c, nx=nx, nz=nz, cx=cx, cz=cz, **(dict(layers=lay) if lay > 1 else {})), np.packbits(V, axis=1, bitorder='little')

    # ---- export ----------------------------------------------------------------------------------------------
    def export(s):
        L = s.L; blob = bytearray(); C0 = np.array([s.plan.nx * s.plan.c / 2, 0, s.plan.nz * s.plan.c / 2]); cx, cz = int(np.ceil(s.plan.nx * s.plan.c / CHUNK)), int(np.ceil(s.plan.nz * s.plan.c / CHUNK))
        def put(a):
            while len(blob) % 4: blob.append(0)
            o = len(blob); blob.extend(np.ascontiguousarray(a).tobytes()); return o
        s.probe_grid(); z = np.load(f'{CACHE}/cooked/bake_{L.name}.npz') if not hasattr(s, 'b_flat') else dict(flat=s.b_flat, basis=s.b_basis, vc=s.b_vc if s.vc else 0, probe=s.b_probe); flat, basis = z['flat'], z['basis']
        lum = flat @ np.array([.25, .6, .15]); S = float(np.clip(np.percentile(lum[lum > 1e-4], 99.7) * 1.15, .2, 12)); log(f'lightmap mean {lum[lum > 1e-5].mean():.3f}, range {S:.2f}')
        half = ndi.zoom(lum, (basis.shape[0] / lum.shape[0],) * 2, order=1) if basis.shape[0] * 2 != lum.shape[0] else lum.reshape(basis.shape[0], 2, basis.shape[1], 2).mean((1, 3)); ratio = np.clip(basis / np.maximum(half, 2e-3)[..., None], 0, 2) / 2
        s.enc.add(f'{s.out}/{L.name}_lm.ktx2', lin2srgb(glow(even_hue(flat, S) / S)), mode='uastc', srgb=True, mips=False, rdo=.6); s.enc.add(f'{s.out}/{L.name}_dir.ktx2', ratio, mode='uastc', srgb=False, mips=False, rdo=1.2)
        enc3 = lambda c: (np.sqrt(np.clip(glow(c / S), 0, 1)) * 255 + .5).astype('u1')
        meshes = []; lay, wide = s.layers, max(C0) > 32; Out = np.array([bool(s.zones.get(i, {}).get('out')) for i in range(32)])
        def emit(kind, mat, P, N, UV, I, Zn, lm=None, col=None, uvs=1024):
            tri = P[I].mean(1); ch = (tri[:, 2] // CHUNK).clip(0, cz - 1).astype(int) * cx + (tri[:, 0] // CHUNK).clip(0, cx - 1).astype(int)
            if lay > 1: ch = ch + Out[Zn[I[:, 0]].astype(int)] * cx * cz
            for k in np.unique(ch):
                f = I[ch == k]; u, inv = np.unique(f, return_inverse=True); inv = inv.ravel(); n = len(u); at = C0 if not wide else np.array([(k % (cx * cz) % cx + .5) * CHUNK, 0, (k % (cx * cz) // cx + .5) * CHUNK]); p = P[u] - at; step = 1000 if np.abs(p).max() < 32.7 else 500 if np.abs(p).max() < 65 else 250; q = np.round(p * step)
                if step < 1000: log(f'wide piece: {kind} {mat} {np.ptp(P[u], 0).round(1)}')
                uv = UV[u].copy()
                if uvs == 1024:
                    uv[:, 1] *= -1; tr = inv.reshape(-1, 3); uv -= np.floor(uv.min(0))
                    if uv.max() > 31.9: uv = np.minimum(uv, 31.9)
                d = dict(k=kind, m=mat, c=int(k), n=n, i=len(inv), box=[round(float(x), 3) for x in (*P[u].min(0), *P[u].max(0))], **(dict(at=[float(x) for x in at]) if wide else {}), **(dict(st=step) if step < 1000 else {}))
                d['p'] = put(np.c_[q, np.zeros(n)].astype('i2')); d['nr'] = put(np.c_[np.round(N[u] * 127), Zn[u]].astype('i1'))
                d['uv'] = put(np.round(uv * (1024 if uvs == 1024 else 65535)).clip(0, 65535).astype('u2'))
                if lm is not None: d['lm'] = put(np.round(lm[u] * 65535).clip(0, 65535).astype('u2'))
                if col is not None: d['cl'] = put(np.c_[col[u], np.full(n, 255)].astype('u1') if col.shape[1] == 3 else col[u].astype('u1'))
                d['idx'] = put(inv.astype('u2' if n < 65536 else 'u4')); d['w'] = int(n >= 65536); meshes.append(d)
        g = s.lm
        for m in sorted(set(g['M'])):
            k = g['M'] == m; mid = np.where(k)[0]; I = g['I'][mid]
            # tiling UVs: recentre each patch so 16-bit coordinates keep sub-texel precision
            emit('lm', m, s.grown(), g['N'], s.patch_uv(), I, g['Z'], lm=g['LM'], col=(s.vcol * 255 + .5).clip(0, 255) if s.meta['materials'][m].get('layers') else None)
        if s.vc:
            v = s.vc; col = enc3(z['vc'])
            for nm in sorted(set(v['G'])): emit('vc', nm, v['P'], v['N'], v['UV'], v['I'][v['G'] == nm], v['Z'], col=col, uvs=1 if nm.startswith('props') else 1024)
        E = defaultdict(list)
        for e in L.emissive: E[e['tex']].append(e)
        for t, es in E.items():
            n = len(es); P = np.concatenate([e['P'] for e in es]); N = np.repeat([e['N'] for e in es], 4, 0); c = np.repeat([np.r_[np.clip(e['color'], 0, 1) * 255, min(255, e['strength'] * 32)] for e in es], 4, 0); b = np.arange(n) * 4
            emit('em', t, np.array(P), N, np.tile([(0, 1), (1, 1), (1, 0), (0, 0)], (n, 1)).astype('f8'), np.stack([b, b + 1, b + 2, b, b + 2, b + 3], 1).reshape(-1, 3), np.repeat([e['zone'] for e in es], 4), col=c, uvs=1)
        s.export_decals(emit)
        P, I, Sf, O = s.merged_collision(); bv = BVHTree.FromPolygons(P.tolist(), I.tolist()); bo = BVHTree.FromPolygons(P.tolist(), I[O].tolist()); navh, navd, H, seen = s.nav(bv); pvh, pvd = s.pvs(bo, H)
        for k, ms in L.markers.items():
            for m in ms:
                if k in s.meta.get('ground_markers', ()):
                    if k == 'shard' and s.meta.get('sky') and any(s.meta['sky']):      # amber that landed on something nobody can stand on goes to the nearest place where they can
                        J, I_ = np.nonzero(seen); d = np.hypot((I_ + .5) * .5 - m['pos'][0], (J + .5) * .5 - m['pos'][2]) + 3 * np.abs(H[J, I_] - m['pos'][1]); q = int(d.argmin())
                        if .5 < d[q] < 6: m['pos'] = [float((I_[q] + .5) * .5), float(H[J[q], I_[q]]), float((J[q] + .5) * .5)]
                    i, j = int(m['pos'][0] / .5), int(m['pos'][2] / .5)
                    if not seen[max(j - 1, 0):j + 2, max(i - 1, 0):i + 2].any(): log(f'WARNING: {k} marker at {m["pos"]} is not near the navmesh')
        pg = z['probe']; pn = s.pn; pg = s.fix_probes(pg, bv)
        head = dict(name=L.name, title=s.meta['title'], center=C0.tolist(), size=[s.plan.nx * s.plan.c, s.plan.nz * s.plan.c], chunk=CHUNK, lmScale=S, materials=s.meta['materials'], meshes=meshes, zones={str(k): {a: b for a, b in v.items() if a in ('name', 'h', 'floor_y', 'fog', 'fogColor', 'ambience', 'reverb', 'dark', 'group', 'out')} for k, v in s.zones.items()},
            zoneGrid=dict(nx=s.plan.nx, nz=s.plan.nz, cell=s.plan.c, o=put(s.plan.z.astype('u1'))), lights=[dict(p=[round(x, 2) for x in l['pos']], z=int(l['zone']), c=[round(float(x), 3) for x in l['color']], e=round(l['power'], 1), **(dict(s=[round(float(x), 3) for x in l['size']], y=round(float(l['dir'][1]), 2)) if l['kind'] == 'rect' else {}), **(dict(f=1) if l.get('flick') else {})) for l in L.lights if l['kind'] != 'sun'], water=L.water, markers=L.markers, **(dict(outside=1) if any(s.meta.get('sky', ())) else {}),
            probes=dict(nx=pn[0], nz=pn[1], ys=s.pys, step=2.0, o=put(enc3(pg))), nav=dict(**navh, o=put(navd)), pvs=dict(**pvh, o=put(pvd), stride=pvd.shape[1]),
            col=dict(nv=len(P), nt=len(I), p=put(P), i=put(I), s=put(Sf), q=put(O.astype('u1'))), hasProps=bool(L.props), tris=int(sum(m['i'] for m in meshes) // 3))
        js = json.dumps(head, separators=(',', ':'), default=lambda o: o.item() if hasattr(o, 'item') else o.tolist()).encode(); js += b' ' * (-len(js) % 4)
        with open(f'{s.out}/{L.name}.lvl', 'wb') as f: f.write(struct.pack('<4sI', b'BAL1', len(js)) + js + bytes(blob))
        log(f'{L.name}.lvl {os.path.getsize(f"{s.out}/{L.name}.lvl") / 1e6:.1f} MB, {head["tris"]} tris, {len(meshes)} meshes, collision {len(I)} tris'); 
        if not os.environ.get('NOENC'): s.enc.run(); log('textures encoded')
        if not DRAFT: import subprocess; subprocess.run(['node', os.path.join(os.path.dirname(__file__), '..', 'pvs.ts'), L.name], check=True)   # aim rays at every chunk the random ones called hidden
    def grown(s, by=.0016):
        """Quads widened by a hair so neighbours overlap; otherwise T-junctions let bright fog glint through the cracks.
        An edge on an outside corner stays put: grown past it, it would stand proud of the next face as a thin line."""
        if not hasattr(s, '_grown'):
            q = [p for p in s.Q if len(p.P) == 4]; O = np.array([p.P.min(0) for p in q]) - .0005; H = np.array([p.P.max(0) for p in q]) + .0005; N = np.array([p.N[0] for p in q]); C = np.array([p.P[0] for p in q]); out = []
            def proud(e0, e1, n, d):
                for t in (.15, .5, .85):
                    c = e0 + (e1 - e0) * t; f = c + d * .004; near = np.where(((f > O) & (f < H)).all(1) & (N @ n > .999))[0]
                    if any(abs((f - C[k]) @ N[k]) < .0008 for k in near): return False   # more of the same wall: overlap it
                side = np.where((N @ d > .5) & (((e0 + e1) / 2 > O) & ((e0 + e1) / 2 < H)).all(1))[0]
                return any(abs(((e0 + e1) / 2 - C[k]) @ N[k]) < .0008 for k in side)
            for p in s.Q:
                if len(p.P) != 4: out.append(p.P); continue
                P = p.P; n = p.N[0]; m = P.mean(0); u = P[1] - P[0]; u = u / max(np.linalg.norm(u), 1e-9); v = np.cross(n, u); e = P - m; a, b = e @ u, e @ v; g = np.zeros((4, 3))
                for ax, w in ((u, a), (v, b)):
                    for sg in (-1, 1):
                        k = np.where(np.sign(w) == sg)[0]
                        if len(k) == 2 and not proud(P[k[0]], P[k[1]], n, ax * sg): g[k] += ax * sg * by
                out.append(P + g)
            s._grown = np.concatenate(out)
        return s._grown
    def patch_uv(s):
        if not hasattr(s, '_puv'):
            out = []
            for p in s.Q: out.append(p.UV - np.floor(p.UV.min(0)))
            s._puv = np.concatenate(out)
        return s._puv
    def fix_probes(s, pg, bv):
        """Probes buried in walls copy the average of their open neighbours."""
        nx, nz = s.pn; G = pg.reshape(len(s.pys), nz, nx, 6, 3).copy(); pos = s.probe_grid().reshape(len(s.pys), nz, nx, 3); ok = np.zeros(G.shape[:3], bool)
        for a in range(len(s.pys)):
            for j in range(nz):
                for i in range(nx): q = pos[a, j, i]; zid = s.plan.zone(q[0], q[2]); h = bv.find_nearest(Vector(q)); ok[a, j, i] = bool(zid) and q[1] < (s.zones[zid]['h'] if not s.zones[zid].get('out') else 99) and q[1] > s.floor(zid, q[0], q[2]) + .1 and (h[0] is None or h[3] > .07)
        for _ in range(4):
            w = ndi.uniform_filter(ok.astype('f4'), (0 or 1, 3, 3), mode='constant'); f = np.stack([[ndi.uniform_filter(np.where(ok, G[..., k, c], 0), (1, 3, 3), mode='constant') for c in range(3)] for k in range(6)]); f = np.moveaxis(f, (0, 1), (3, 4)) / np.maximum(w, 1e-6)[..., None, None]
            new = ~ok & (w > .01); G[new] = f[new]; ok |= new
        return G.reshape(-1, 3)
    def export_decals(s, emit):
        """Decals borrow the lightmap coordinates of the wall or floor they lie on."""
        if not s.L.decals: return
        def flat(p):      # its corner and two sides, if it is level and evenly unwrapped: a rectangle, or a round slab
            if len(p.P) == 4: return p.P[0], p.P[1] - p.P[0], p.P[3] - p.P[0]
            if len(p.P) < 12 or np.abs(np.asarray(p.N) - p.N[0]).max() > 1e-6: return None
            X, d, *_ = np.linalg.lstsq(np.c_[np.ones(len(p.P)), np.asarray(p.L, 'f8')], np.asarray(p.P, 'f8'), rcond=None); return X if len(d) and d.max() < 1e-6 else None
        Q = [(i, p, f) for i, p in enumerate(s.Q) for f in [flat(p)] if f is not None]; O, U, Vv = (np.array([f[k] for _, _, f in Q]) for k in range(3)); Q = [q[:2] for q in Q]; N = np.array([p.N[0] for _, p in Q]); uu, vv = (U ** 2).sum(1), (Vv ** 2).sum(1)
        J = {k: [[] for _ in range(7)] for k in ('dc', 'bd')}; miss = 0
        for i, d in enumerate(s.L.decals):
            cell, tint = bloody(d['cell'], d['tint'], i); red = cell in BLOOD; PP, NN, UV, LM, Z, C, I = J['bd' if red else 'dc']
            n = norm(np.cross(d['u'], d['v'])); c = d['o'] + d['u'] / 2 + d['v'] / 2; r = c - O; a, b = (r * U).sum(1) / uu, (r * Vv).sum(1) / vv
            hit = np.where((N @ n > .98) & (np.abs((r * N).sum(1)) < .03) & (a > 0) & (a < 1) & (b > 0) & (b < 1))[0]
            if not len(hit): miss += 1; continue
            q = Q[hit[0]]; x, y, w, h, rot = s.R[q[0]]; k = len(PP) * 4; P = np.array([d['o'], d['o'] + d['u'], d['o'] + d['u'] + d['v'], d['o'] + d['v']]); pr = P - O[hit[0]]; l = np.stack([(pr @ U[hit[0]]) / uu[hit[0]], (pr @ Vv[hit[0]]) / vv[hit[0]]], 1).clip(0, 1); l = l[:, ::-1] if rot else l
            W = s.R_W(); LM.append((np.array([x, y]) + .5 + l * (np.array([w, h]) - 1)) / W); PP.append(P + n * .003); NN.append(np.tile(n, (4, 1))); cu, cv, cw, chh = (*(2 * v for v in BLOOD[cell]), 2, 2) if red else CELL[cell]; UV.append((np.array([(0, 1), (1, 1), (1, 0), (0, 0)]) * .98 + .01) * (cw / 8, chh / 8) + (cu / 8, cv / 8)); Z.append([q[1].zone if d['zone'] is None else d['zone']] * 4); C.append(np.tile(np.r_[np.array(tint) * 255, d['alpha'] * 255], (4, 1))); I += [[k, k + 1, k + 2], [k, k + 2, k + 3]]
        for k, (PP, NN, UV, LM, Z, C, I) in J.items():
            log(f'{len(PP)} {k} marks ({miss} in all had no surface)')
            if PP: emit(k, dict(dc='decals', bd='blood')[k], np.concatenate(PP), np.concatenate(NN), np.concatenate(UV), np.array(I), np.concatenate(Z), lm=np.concatenate(LM), col=np.concatenate(C), uvs=1)
    def R_W(s): return s.W
    def run(s):
        s.gather()
        if not os.environ.get('NOBAKE'): s.bake()
        s.export()
