"""Import Poly Haven props through Blender: join, decimate, build collision proxies and per-level texture atlases."""
import json, os
import numpy as np
from common import *
from paintings import picture
import bpy, bmesh

#        name: (triangles, atlas tile px, collision, surface[, uniform scale])
SPEC = {
 'SchoolChair_01': (1100, 256, 'mesh', 'wood'), 'metal_office_desk': (1400, 512, 'mesh', 'metal'), 'ArmChair_01': (1500, 512, 'hull', 'fabric'), 'wall_clock': (500, 256, 'none', 'default'),
 'Television_01': (700, 512, 'hull', 'default'), 'cardboard_box_01': (500, 512, 'hull', 'default'), 'security_camera_01': (900, 256, 'none', 'metal'), 'fire_alarm': (400, 256, 'none', 'metal'),
 'korean_fire_extinguisher_01': (1200, 256, 'hull', 'metal'), 'WetFloorSign_01': (400, 256, 'hull', 'default'), 'drawer_cabinet': (1300, 512, 'hull', 'metal'), 'potted_plant_02': (5000, 512, 'none', 'foliage'),
 'trashbag': (900, 256, 'hull', 'fabric'), 'power_box_01': (1300, 512, 'none', 'metal'), 'wheelchair_01': (3200, 512, 'hull', 'metal'), 'hanging_picture_frame_01': (400, 256, 'none', 'wood'), 'metal_trash_can': (1200, 256, 'hull', 'metal'),
 'Barrel_01': (900, 512, 'hull', 'metal'), 'barrel_03': (900, 512, 'hull', 'metal'), 'utility_box_01': (1100, 512, 'hull', 'metal'), 'utility_box_02': (1400, 512, 'hull', 'metal'), 'steel_frame_shelves_01': (1600, 512, 'mesh', 'metal', .1),
 'steel_frame_shelves_03': (2400, 512, 'mesh', 'metal'), 'metal_tool_chest': (1100, 256, 'hull', 'metal'), 'worn_metal_rack': (1500, 512, 'mesh', 'metal'), 'industrial_caged_sconce': (1000, 256, 'none', 'metal'),
 'caged_hanging_light': (1200, 256, 'none', 'metal'), 'hand_truck': (1300, 256, 'hull', 'metal'), 'old_military_compressor': (4200, 1024, 'hull', 'metal'), 'portable_generator': (2400, 512, 'hull', 'metal'), 'propane_tank': (900, 256, 'hull', 'metal'),
 'ladder_sectioned_01': (1500, 256, 'none', 'metal'), 'wooden_crate_01': (900, 512, 'hull', 'wood'), 'wooden_crate_02': (900, 512, 'hull', 'wood'), 'plastic_crate_01': (1200, 256, 'hull', 'default'), 'industrial_wall_lamp': (900, 256, 'none', 'metal'),
 'metal_jerrycan': (900, 256, 'hull', 'metal'), 'old_tyre': (900, 256, 'hull', 'fabric'), 'korean_public_payphone_01': (2600, 512, 'hull', 'metal', .01),
 'rubber_duck_toy': (1200, 256, 'hull', 'bouncy'), 'lifebuoy': (900, 256, 'none', 'fabric'), 'plastic_monobloc_chair_01': (1300, 512, 'mesh', 'default'), 'marble_bust_01': (3200, 512, 'hull', 'tile'), 'potted_plant_04': (2600, 256, 'none', 'foliage'), 'life_jacket': (1200, 256, 'none', 'fabric'),
 'CoffeeCart_01': (5200, 512, 'mesh', 'wood'), 'CashRegister_01': (2200, 512, 'hull', 'metal'), 'Sofa_01': (1500, 512, 'hull', 'fabric'), 'sofa_02': (1500, 512, 'hull', 'fabric'), 'coffee_table_round_01': (1300, 512, 'hull', 'wood'),
 'pachira_aquatica_01': (6400, 512, 'none', 'foliage'), 'calathea_orbifolia_01': (3600, 512, 'none', 'foliage'), 'calathea_solo': (2400, 512, 'none', 'foliage'), 'potted_plant_01': (9000, 512, 'none', 'foliage'), 'ClassicConsole_01': (1800, 512, 'hull', 'wood'), 'boombox': (2200, 512, 'hull', 'default'),
 'standing_chalkboard_01': (900, 512, 'hull', 'wood'), 'Chandelier_03': (4200, 512, 'none', 'metal'), 'Lantern_01': (2200, 256, 'none', 'metal'), 'wooden_display_shelves_01': (1200, 512, 'mesh', 'wood'), 'dartboard': (600, 256, 'none', 'wood'),
 'modern_ceiling_lamp_01': (1100, 256, 'none', 'metal'), 'vintage_suitcase': (1600, 256, 'hull', 'fabric'), 'garden_gnome': (2600, 256, 'hull', 'default'), 'bananas': (1800, 256, 'none', 'default'), 'concrete_cat_statue': (2000, 256, 'hull', 'concrete'),
 'Shelf_01': (400, 512, 'mesh', 'wood'), 'mid_century_lounge_chair': (2200, 512, 'hull', 'fabric'), 'hanging_industrial_lamp': (1400, 256, 'none', 'metal'), 'planter_box_01': (1000, 256, 'hull', 'wood'),
 'vintage_grandfather_clock_01': (2000, 512, 'hull', 'wood'), 'fern_02': (2600, 512, 'none', 'foliage'), 'mounted_fluorescent_lights': (1200, 256, 'none', 'metal'), 'Megaphone_01': (1400, 256, 'none', 'metal'),
 'vintage_flashlight': (1500, 256, 'none', 'metal'), 'portable_cassette_player': (2000, 256, 'none', 'default'), 'crowbar_01': (900, 256, 'none', 'metal'), 'binoculars': (1500, 256, 'none', 'metal'), 'circuit_board': (1600, 256, 'none', 'default'),
 'Ottoman_01': (1100, 256, 'hull', 'fabric'), 'bar_chair_round_01': (1400, 256, 'hull', 'fabric'), 'wooden_bookshelf_worn': (1800, 512, 'mesh', 'wood'), 'fancy_picture_frame_01': (1300, 512, 'none', 'wood'), 'fancy_picture_frame_02': (1300, 512, 'none', 'wood'), 'painted_wooden_bench': (900, 256, 'hull', 'wood'),
 'chinese_screen_panels': (1800, 512, 'mesh', 'wood'), 'vintage_cabinet_01': (1800, 512, 'hull', 'wood'), 'brass_vase_01': (900, 256, 'none', 'metal'), 'tool_cart': (1800, 512, 'mesh', 'metal'), 'industrial_storage_cart': (1600, 512, 'mesh', 'metal'), 'portable_welding_cart': (2600, 512, 'hull', 'metal'), 'drill_press_01': (2400, 512, 'hull', 'metal'),
 'old_bed_frame': (1500, 256, 'mesh', 'metal'), 'wicker_basket_01': (1400, 256, 'hull', 'fabric'), 'medical_box': (700, 256, 'none', 'metal'),
 'fishermans_hat': (1800, 512, 'none', 'fabric'), 'old_gas_mask': (3600, 512, 'none', 'fabric'), 'round_spectacles': (1600, 256, 'none', 'metal'), 'vintage_oil_lamp': (1800, 256, 'none', 'metal'),
}
# Some assets ship as a catalogue of variants laid out in a row. Keep only the named parts and move them to the origin.
def _pick(first, *rest):
    table = [first, *rest]
    def f(n):
        for test, off in table:
            if test(n): return off
        return None
    return f
_end = lambda *e: (lambda n: n.endswith(e))
SOURCE = {'calathea_solo': 'calathea_orbifolia_01', 'fern_far': 'fern_02', 'lantern_far': 'Lantern_01'}
SPEC['fern_far'] = (1000, *SPEC['fern_02'][1:]); SPEC['lantern_far'] = (900, *SPEC['Lantern_01'][1:])      # for places nobody can get close to
# Framed pictures: a scanned frame around one of our own paintings (paintings.py). name: (frame, picture)
# Clear panes would come out solid here and hide what is behind them, so they are left out.
PANES = {'wall_clock': (1,), 'vintage_grandfather_clock_01': (1,), 'vintage_cabinet_01': (2,), 'Lantern_01': (1,), 'lantern_far': (1,), 'CashRegister_01': (1,)}
OPAL = (0.4678, 0.1416)
FRAMED = {'art_founder': ('fancy_picture_frame_02', 'founder'), 'art_guest': ('fancy_picture_frame_02', 'guest'), 'art_canopy': ('fancy_picture_frame_02', 'canopy'), 'art_doorway': ('fancy_picture_frame_01', 'doorway'), 'art_bananas': ('fancy_picture_frame_01', 'bananas'), 'print_hallway': ('hanging_picture_frame_01', 'hallway'), 'print_guest': ('hanging_picture_frame_01', 'guest'), 'print_canopy': ('hanging_picture_frame_01', 'canopy')}
for k, (f, _) in FRAMED.items(): SPEC[k] = SPEC[f]; SOURCE[k] = f
PICK = {
 'pachira_aquatica_01': _pick((_end('_d'), (-4.0, 0, 0)), (_end('_a'), (2.12, 0, .13))),
 'calathea_solo': _pick((_end('_a'), (1.0, 0, 0)), (_end('_c'), (-.86, 0, .10)), (_end('_b'), (-.13, 0, -.10))),
 'industrial_caged_sconce': _pick((_end('sconce_a'), (-.5, 0, 0))),
 'metal_trash_can': _pick((lambda n: 'rust' not in n, (-.5, 0, 0))),
}
_cache = {}

def reset(): bpy.ops.wm.read_factory_settings(use_empty=True)
def _arrays(me):
    me.calc_loop_triangles(); n = len(me.loop_triangles); L = np.empty(n * 3, 'i4'); me.loop_triangles.foreach_get('loops', L)
    lv = np.empty(len(me.loops), 'i4'); me.loops.foreach_get('vertex_index', lv); co = np.empty(len(me.vertices) * 3, 'f4'); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
    nr = np.empty(len(me.loops) * 3, 'f4'); me.corner_normals.foreach_get('vector', nr); nr = nr.reshape(-1, 3)
    uv = np.zeros((len(me.loops), 2), 'f4')
    if me.uv_layers: b = np.empty(len(me.loops) * 2, 'f4'); me.uv_layers.active.data.foreach_get('uv', b); uv = b.reshape(-1, 2)
    mi = np.empty(n, 'i4'); me.loop_triangles.foreach_get('material_index', mi)
    P = co[lv[L]]; P = np.stack([P[:, 0], P[:, 2], -P[:, 1]], 1); nn = nr[L]; nn = np.stack([nn[:, 0], nn[:, 2], -nn[:, 1]], 1)
    return P, nn, uv[L], np.repeat(mi, 3)

def weld(*arrs):
    """Index a triangle soup given per-corner attribute arrays."""
    key = np.concatenate([np.round(np.asarray(a, 'f8').reshape(len(a), -1) * s).astype('i8') for a, s in arrs], 1)
    _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); return first, inv.ravel()

def load_prop(name):
    """-> dict(P,N,UV,M(material per vertex),I, mats=[(diff,nor,arm,alpha)], col=(P,I))"""
    if name in _cache: return _cache[name]
    tris, px, col, surf, *sc = SPEC[name]; sc = sc[0] if sc else 1.0; file = SOURCE.get(name, name); path = f'{CACHE}/models/{file}/{file}.gltf'; npz = f'{CACHE}/cooked/{name}_{tris}{"_v2" if name in PICK else ""}.npz'
    g = json.load(open(path)); mats = []
    for m in g.get('materials', []):
        p = m.get('pbrMetallicRoughness', {}); src = lambda t: os.path.join(os.path.dirname(path), g['images'][g['textures'][t['index']]['source']]['uri']) if t else None
        mats.append((src(p.get('baseColorTexture')), src(m.get('normalTexture')), src(p.get('metallicRoughnessTexture')), m.get('alphaMode', 'OPAQUE') != 'OPAQUE'))
    if not os.path.exists(npz):
        reset(); bpy.ops.import_scene.gltf(filepath=path); obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']; pick = PICK.get(name); obs = [o for o in obs if not pick or pick(o.name.split('.')[0].replace('_bark', '').replace('_leaves', '')) is not None]; assert obs, f'{name}: no parts picked'; names = [m['name'] for m in g.get('materials', [])]
        P, N, UV, M = [], [], [], []; total = sum(len(o.data.polygons) for o in obs)
        for o in obs:
            if len(o.data.polygons) and total > tris:
                d = o.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, max(tris * (len(o.data.polygons) / total), 24) / len(o.data.polygons)); d.use_collapse_triangulate = True
            ev = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = ev.to_mesh(); me.transform(o.matrix_world); p, n, u, m = _arrays(me); p = p + np.array(pick(o.name.split('.')[0].replace('_bark', '').replace('_leaves', '')) if pick else (0, 0, 0), 'f4')
            idx = np.array([names.index(s.material.name) if s.material and s.material.name in names else 0 for s in o.material_slots] or [0]); P.append(p); N.append(n); UV.append(u); M.append(idx[np.minimum(m, len(idx) - 1)]); ev.to_mesh_clear()
        P, N, UV, M = map(np.concatenate, (P, N, UV, M)); P = P * sc; f, I = weld((P, 1e4), (N, 60), (UV, 4096), (M[:, None], 1))
        bm = bmesh.new(); vs = [bm.verts.new(p) for p in np.unique(np.round(P, 3), axis=0)]; cp, ci = np.zeros((0, 3)), np.zeros((0, 3), 'i4')
        if col == 'hull':
            bmesh.ops.convex_hull(bm, input=vs); bmesh.ops.triangulate(bm, faces=bm.faces); me = bpy.data.meshes.new('h'); bm.to_mesh(me); o = bpy.data.objects.new('h', me); bpy.context.scene.collection.objects.link(o)
            if len(me.polygons) > 90: d = o.modifiers.new('d', 'DECIMATE'); d.ratio = 90 / len(me.polygons)
            me = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); me.calc_loop_triangles(); cp = np.array([v.co for v in me.vertices]); ci = np.array([t.vertices for t in me.loop_triangles])
        elif col == 'mesh':
            me = bpy.data.meshes.new('h'); w, wi = np.unique(np.round(P, 3), axis=0, return_inverse=True); me.from_pydata(w.tolist(), [], wi.reshape(-1, 3).tolist()); me.validate(); o = bpy.data.objects.new('h', me); bpy.context.scene.collection.objects.link(o)
            d = o.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, 420 / max(len(me.polygons), 1)); me = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); me.calc_loop_triangles(); cp = np.array([v.co for v in me.vertices]); ci = np.array([t.vertices for t in me.loop_triangles])
        os.makedirs(os.path.dirname(npz), exist_ok=True); np.savez(npz, P=P[f], N=N[f], UV=UV[f], M=M[f], I=I.reshape(-1, 3), cp=cp, ci=ci)
    z = np.load(npz); r = dict(P=z['P'], N=z['N'], UV=z['UV'], M=z['M'], I=z['I'], mats=mats, px=px, col=col, surf=surf, cp=z['cp'], ci=z['ci'])
    if name in FRAMED:      # our picture on the canvas, no glass in front of it
        c = r['M'] == 1; lo, hi = r['P'][c].min(0), r['P'][c].max(0); r['UV'] = r['UV'].copy(); r['UV'][c] = np.stack([(r['P'][c, 0] - lo[0]) / (hi[0] - lo[0]), (r['P'][c, 1] - lo[1]) / (hi[1] - lo[1])], 1); r['P'] = r['P'].copy(); r['P'][c, 2] += {'fancy_picture_frame_01': .012, 'fancy_picture_frame_02': .040}.get(SOURCE[name], .004); mats[1] = (picture(FRAMED[name][1], f'{CACHE}/cooked'), None, None, False); r['big'] = 1
        if SOURCE[name].startswith('hanging'): r['I'] = r['I'][r['M'][r['I'][:, 0]] != 0]; mats[0] = mats[2]
    for i in PANES.get(name, ()): r['I'] = r['I'][r['M'][r['I'][:, 0]] != i]
    if name == 'vintage_oil_lamp': c = r['M'] == 0; r['M'] = np.where(c, 1, r['M']); r['UV'] = np.where(c[:, None], OPAL + np.clip(r['UV'], 0, 1) * .02 - .01, r['UV'])      # the chimney becomes milk glass
    r['lo'], r['hi'] = r['P'].min(0), r['P'].max(0); _cache[name] = r
    return r

def atlas(names, enc, out, extra=()):
    """Pack every material of the named props into one atlas. Returns {(name, matIndex): (u, v, su, sv, mean albedo, alpha)}."""
    tiles, same, alias = [], {}, []
    for n in names:
        r = load_prop(n)
        for i, m in enumerate(r['mats']):
            if m in same: alias.append(((n, i), same[m])); continue      # frames share one tile, only the picture differs
            same[m] = (n, i); tiles.append((r['px'] if i == 0 or i == r.get('big') else min(r['px'], 256), n, i, m))
    tiles.sort(key=lambda t: -t[0]); area = sum(t[0] ** 2 for t in tiles); W = 2048 if area > 1024 * 1024 else 1024; H = W if area > W * W / 2 else W // 2
    tall = max(H * 2, 6144 if W == 2048 else 0); cells = np.zeros((tall // 256, W // 256), bool); place = {}; top = 0
    C, Nn, R = np.zeros((tall, W, 4), 'f4'), np.zeros((tall, W, 3), 'f4') + (.5, .5, 1), np.ones((tall, W, 3), 'f4') * (1, .8, 0)
    for px, n, i, (d, nr, arm, al) in tiles:
        k = px // 256; done = False
        for y in range(0, cells.shape[0] - k + 1):
            for x in range(0, cells.shape[1] - k + 1):
                if not cells[y:y + k, x:x + k].any(): done = True; break
            if done: break
        assert done, 'atlas overflow'; cells[y:y + k, x:x + k] = True; Y, X = y * 256, x * 256; top = max(top, Y + px)
        c = load(d, px, 'RGBA') if d else np.ones((px, px, 4), 'f4') * .5; C[Y:Y + px, X:X + px] = c
        if nr: Nn[Y:Y + px, X:X + px] = load(nr, px)
        if arm: R[Y:Y + px, X:X + px] = load(arm, px)
        w = c[..., 3:] ; mean = (srgb2lin(c[..., :3]) * w).sum((0, 1)) / max(w.sum(), 1); place[(n, i)] = (X, Y, px, mean, al)
    for k, o in alias: place[k] = place[o]
    H = 2 ** int(np.ceil(np.log2(max(top, 256)))) if top <= 4096 else -(-top // 512) * 512; C, Nn, R = C[:H], Nn[:H], R[:H]; print(f'atlas {W}x{H}, {len(tiles)} tiles, used to {top}', flush=True); hasA = C[..., 3].min() < .5
    enc.add(f'{out}_c.ktx2', C if hasA else C[..., :3], quality=215); enc.add(f'{out}_n.ktx2', Nn, mode='uastc', srgb=False, normal=True, rdo=2); enc.add(f'{out}_r.ktx2', R, srgb=False, quality=150)
    return {k: (X / W, Y / H, px / W, px / H, mean, al, px) for k, (X, Y, px, mean, al) in place.items()}
def map_uv(uv, tile):
    x, y, su, sv, _, _, px = tile; e = 1.5 / px; f = np.clip(uv - np.floor(uv.min(0) + 1e-4), 0, None); f = np.where(f > 1.0001, f % 1, f); f = np.clip(f, e, 1 - e); return np.stack([x + f[:, 0] * su, y + (1 - f[:, 1]) * sv], 1)
