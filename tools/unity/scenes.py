"""The scenes: Boot (what starts the game), the lobby, the three horror maps, the Proving Ground, which is the sandbox, the Sanctuary, where players are the monsters, the Night House, the lobby of those, and the Party Room, a third lobby where party games are voted on."""
import sys
import prefabs as PF
from prefabs import *
import levels as LV, echo
def settings(f):
    """Lighting is baked into textures the shaders read, so Unity's own ambient light, sky and fog are off."""
    return ('--- !u!29 &1\nOcclusionCullingSettings:\n  m_ObjectHideFlags: 0\n  serializedVersion: 2\n  m_OcclusionBakeSettings:\n    smallestOccluder: 5\n    smallestHole: 0.25\n    backfaceThreshold: 100\n  m_SceneGUID: 00000000000000000000000000000000\n  m_OcclusionCullingData: {fileID: 0}\n'
    '--- !u!104 &2\nRenderSettings:\n  m_ObjectHideFlags: 0\n  serializedVersion: 10\n  m_Fog: 0\n  m_FogColor: {r: 0.5, g: 0.5, b: 0.5, a: 1}\n  m_FogMode: 3\n  m_FogDensity: 0.01\n  m_LinearFogStart: 0\n  m_LinearFogEnd: 300\n  m_AmbientSkyColor: {r: 0, g: 0, b: 0, a: 1}\n  m_AmbientEquatorColor: {r: 0, g: 0, b: 0, a: 1}\n  m_AmbientGroundColor: {r: 0, g: 0, b: 0, a: 1}\n  m_AmbientIntensity: 1\n  m_AmbientMode: 3\n  m_SubtractiveShadowColor: {r: 0.42, g: 0.478, b: 0.627, a: 1}\n  m_SkyboxMaterial: {fileID: 0}\n  m_HaloStrength: 0.5\n  m_FlareStrength: 1\n  m_FlareFadeSpeed: 3\n  m_HaloTexture: {fileID: 0}\n  m_SpotCookie: {fileID: 10001, guid: 0000000000000000e000000000000000, type: 0}\n  m_DefaultReflectionMode: 1\n  m_DefaultReflectionResolution: 128\n  m_ReflectionBounces: 1\n  m_ReflectionIntensity: 1\n  m_CustomReflection: {fileID: 0}\n  m_Sun: {fileID: 0}\n  m_UseRadianceAmbientProbe: 0\n'
    '--- !u!157 &3\nLightmapSettings:\n  m_ObjectHideFlags: 0\n  serializedVersion: 13\n  m_BakeOnSceneLoad: 0\n  m_GISettings:\n    serializedVersion: 2\n    m_BounceScale: 1\n    m_IndirectOutputScale: 1\n    m_AlbedoBoost: 1\n    m_EnvironmentLightingMode: 0\n    m_EnableBakedLightmaps: 0\n    m_EnableRealtimeLightmaps: 0\n  m_LightingDataAsset: {fileID: 0}\n  m_LightingSettings: {fileID: 0}\n'
    '--- !u!196 &4\nNavMeshSettings:\n  serializedVersion: 2\n  m_ObjectHideFlags: 0\n  m_BuildSettings:\n    serializedVersion: 2\n    agentTypeID: 0\n    agentRadius: 0.5\n    agentHeight: 2\n    agentSlope: 45\n    agentClimb: 0.4\n    ledgeDropHeight: 0\n    maxJumpAcrossDistance: 0\n    minRegionArea: 2\n    manualCellSize: 0\n    cellSize: 0.16666667\n    manualTileSize: 0\n    tileSize: 256\n    buildHeightMesh: 0\n    maxJobWorkers: 0\n    preserveTilesOutsideBounds: 0\n    debug:\n      m_Flags: 0\n  m_NavMeshData: {fileID: 0}\n')
def scene(name, roots): f = File(f'{BASE}/Scenes/{name}.unity', roots); f.save(settings(f)); return f
def at(L, m): return dict(pos=L.pos(m['pos']), rot=tuple(yaw(-m.get('yaw', 0))))
MAPS = ('yellow', 'pipes', 'baths', 'sandbox', 'sanctuary', 'party', 'simon', 'street', 'lava', 'kitchen', 'lair', 'harvest')      # in the order of MapId
HAZE = dict(yellow=(1.7, 1.25, .10), pipes=(3.2, 1.5, .125), baths=(2.5, 1.5, .125), sanctuary=(2.0, 1.15, .085), harvest=(2.3, 1.2, .098))      # how much thicker and paler the air is than it was in the light, and where that stops: a torch has to die in it before the far wall

def markers(L, root):
    q = root.node('Markers')
    for kind, l in L.h['markers'].items():
        if kind == 'shaft': continue                                      # these became light, not places
        g = q.node(kind.title())
        for i, m in enumerate(l):
            size = m.get('size') or (m.get('w', 0), m.get('h', 0), 0); idx = m['color'] if kind == 'valve' else m.get('slot', i) if kind == 'display' else i
            if kind == 'portal': idx = MAPS.index(m['map'])
            if kind == 'vein': size = (m['area'], m['tilt'], m['large'])
            if kind == 'gallery': idx = m['area']
            assert m.get('idx', i) == i, (kind, m); n = g.node(f'{kind.title()} {i + 1}', **at(L, m)); n.comp('LevelMarker', kind=kind, index=idx, id=str(m.get('id', '')), size=size)
    old = [l for l in L.h['lights'] if l.get('f')]
    if old:
        g = q.node('Broken')
        for i, l in enumerate(old): n = g.node(f'Dying Lamp {i + 1}', pos=L.pos(l['p'])); n.comp('LevelMarker', kind='broken', index=i, id='', size=(round(float(np.clip(1.35 * l['p'][1], 3.6, 5.6)), 2), 0, 0))
    return q
def world(name):
    """Rooms, collision, water, markers and the Level component that runs them."""
    L, parts, cols, data = LV.build(name); h = L.h; U = LEVELS[name]; r = Node(' '.join(X.words(U)) if hasattr(X, 'words') else CH.nice(U)); pieces, squares = [], []; rooms = r.node('Rooms'); G = {}
    for nm, mesh, mt, c, k in parts:
        g = G.get(c) or G.setdefault(c, rooms.node(f'Square {c & 65535:02d}' + (f' x{c >> 16}' if c >> 16 else ''))); n = solid(g, nm, mesh, mt, shadow=int(k in ('lm', 'vc')), layer=WORLD); n.r.set(m_DynamicOccludee=0, m_ReflectionProbeUsage=3 if k in ('lm', 'vc') else 0); n.static = 0; pieces.append(n.r); squares.append(c)
    q = r.node('Collision'); P = PF.A.pc['physics']
    for su, clear, mesh in cols: n = q.node(LV.SURFACES[su] + (' See-through' if clear else ''), layer=CLEAR if clear else WORLD); n.comp('MeshCollider', m_Mesh=mesh, m_Material=P['Bouncy'] if su == 10 else None); n.comp('SurfaceTag', surface=su)
    if h['water']:
        q = r.node('Water'); low = float(L.col()[0][:, 1].min()); sheets = []
        for i, w in enumerate(h['water']):
            sx, sz = w['x1'] - w['x0'], w['z1'] - w['z0']; n = solid(q, f'{w["kind"].title()} {i + 1}', PF.A.sh['water'][name, i], PF.A.mt['water'][name, i], pos=((w['x0'] + w['x1']) / 2, w['y'], L.D - (w['z0'] + w['z1']) / 2), shadow=0, layer=4); d = max(.3, w['y'] - low)
            n.comp('BoxCollider', m_IsTrigger=1, m_Center=V((0, -d / 2, 0)), m_Size=V((sx, d, sz))); n.comp('WaterVolume', surface=n.r); pieces.append(n.r); squares.append(-1); sheets.append(n.r)
        e = f'{BASE}/Levels/{U}Echo.bytes'; write(e, echo.field(name)); meta_text(e); q.comp('WaterMirror', rooms=Ref(4900000, guid(e), 3), sheets=sheets)
    if h.get('outside'): s = solid(r, 'Night Sky', PF.A.sh['sky'], PF.A.mt['fogsky' if name == 'harvest' else 'sky'], pos=(L.W / 2, 0, L.D / 2), shadow=0, layer=WORLD); s.r.set(m_DynamicOccludee=0); pieces.append(s.r); squares.append(-1)
    k = markers(L, r); p = r.node('Reflection Probe', pos=(L.W / 2, 2, L.D / 2)); pr = p.comp('ReflectionProbe', m_BoxSize=V((2 * L.W + 20, 80, 2 * L.D + 20)), m_CullingMask=bits(1 | 1 << WORLD | 1 << CLEAR | 1 << 4)); p.comp('ReflectionCapture')
    thick, pale, most = HAZE.get(name, (1, 1, 9)); Z = [dict(id=int(i), name=z['name'], fog=max(z['fog'], min(most, z['fog'] * thick)) if z['name'] != 'Lift' else z['fog'], fogColor=tuple(c * pale for c in z['fogColor']) + (1,), ambience=z['ambience'], reverb=z['reverb'], dark=bool(z.get('dark'))) for i, z in sorted(h['zones'].items(), key=lambda q: int(q[0]))]
    r.comp('Level', lobby=name in ('lobby', 'party', 'lair'), map=max(0, MAPS.index(name)) if name in MAPS else 0, grids=data, lightScale=h['lmScale'], night=dict(sanctuary=(.090, .125, .180, 1), harvest=(.080, .102, .132, 1), street=(.030, .034, .044, 1)).get(name, (0, 0, 0, 0)), mist=dict(harvest=1.35, yellow=.9, pipes=1.7, baths=1.6, sanctuary=1.1, street=.35, lava=.5, kitchen=.5).get(name, 0), zones=Z, markerRoot=k, pieces=pieces, squares=squares, probe=pr); return L, r

def horror(name, o):
    L, r = world(name); m = L.h['markers']['exit'][0]; dx, dz, _ = m['door']; p = L.pos((dx, m['pos'][1], dz)); e = L.pos(m['pos']); d = np.array(p) - np.array(e); turn = np.arctan2(-d[0], -d[2]); d = np.round(turn / (np.pi / 2)) * np.pi / 2
    r.put(Instance(o['doors', name], pos=p, rot=tuple(yaw(d))))
    k = L.h['markers']
    if k.get('scarecrow'): g = r.node('Scarecrows'); [g.put(Instance(o['straw', i % 2], f'Scarecrow {i + 1}', **at(L, s))) for i, s in enumerate(k['scarecrow'])]; r.get('BeyondApe.Level').set(things=[g])      # none of these will ever move
    for s in k.get('sails', ()): r.put(Instance(o['sails'], **at(L, s)))
    for q in ('heart', 'hookline'): [r.put(Instance(o[q], **at(L, s))) for s in k.get(q, ())]
    if L.h['markers'].get('steam'):
        g = r.node('Steam')
        for i, s in enumerate(L.h['markers']['steam']): g.node(f'{"Haze" if s.get("soft") else "Burst Pipe"} {i + 1}', **at(L, s)).comp('SteamVent', index=i, soft=bool(s.get('soft')), lit=.5 if name == 'baths' else .28)
    return scene(LEVELS[name], [r])
EGGS = dict(gnome=('ui_good', 'The gnome was facing the other way a moment ago.'), cat=('ui_info', 'The cat is warm. It has been waiting for someone.'), bananas=('ui_good', 'Left here by someone who found the way out.'), tv=('fuse_buzz', 'For one frame, the static showed this room, empty.'))
def lobby(o):
    L, r = world('lobby'); M = L.h['markers']; g = r.node('Screens')
    for k, f in dict(leaderboard='Troop Board', party='Party Board', shop='Shop Screen', wardrobe='Wardrobe Screen', settings='Settings Screen', welcome='Welcome Board', hunt='Lair Gate Screen').items():
        m = M[k][0]; q = euler(*eul(np.degrees(m.get('tilt', 0)), np.degrees(m.get('yaw', 0)))); g.put(Instance(File.all[f'{UI.FOLDER}/{f}.prefab'], pos=tuple(np.array(L.pos(m['pos'])) + qrot(q, (0, 0, -.012)) + (0, .4 if k == 'shop' else 0, 0)), rot=tuple(q)))   # the shop's screen hangs above the low way through to the mirrors
    g = r.node('Shop Plinths')
    for m in M['display']: g.put(Instance(o['plinth'], f'Plinth {m["slot"] + 1}', change={o['plinth'].root.get('BeyondApe.Plinth'): dict(slot=m['slot'])}, **at(L, m)))
    g = r.node('Portals')
    for m in M['portal']: g.put(Instance(o['portal', MAPS.index(m['map'])], **at(L, m)))
    r.put(Instance(o['mirror'], **at(L, M['mirror'][0]))); r.put(Instance(o['den'], **at(L, M['den'][0]))); r.put(Instance(o['gate'], pos=L.pos((12.15, 0, 5.72)), rot=tuple(yaw(-np.pi / 2)))); r.put(Instance(o['partygate'], pos=(16.12, 0, 58.03), rot=tuple(euler(0, 180, 0)))); r.put(Instance(o['computer'], pos=L.pos((28.45, 0, 30.72)), rot=tuple(yaw(.34)))); n = r.node('Radio', **at(L, M['radio'][0])); n.comp('Radio', spot=spot(n, (0, 0, 0), .34, 'Radio on or off')); g = r.node('Secrets')
    for m in M['egg']: n = g.node(m['id'].title(), **at(L, m)); s = EGGS[m['id']]; n.comp('Secret', id=m['id'], says=s[1], sound=s[0], flash=(1, .8, .3, 1), spot=spot(n, (0, 0, 0), .36))
    for i, m in enumerate(M['orb']): n = g.node(f'Orb {i + 1}', **at(L, m)); b = solid(n, 'Crystal', PF.A.mesh['shard']['body', 0], PF.A.m['orb'], scale=2.6, shadow=0); n.comp('Secret', id=f'orb{i}', says='', sound='secret', flash=(.3, 1, .8, 1), floats=b, spot=spot(n, (0, 0, 0), .42))
    g = stalls = r.node('Night Market'); wall = lambda m, d=.012: dict(pos=tuple(np.array(L.pos(m['pos'])) + qrot(euler(*eul(0, np.degrees(m['yaw']))), (0, 0, -d))), rot=tuple(euler(*eul(0, np.degrees(m['yaw'])))))
    for k, f in dict(outfit='Outfit Screen', coins='Coin Screen', mods='Mod Shop Screen').items(): g.put(Instance(File.all[f'{UI.FOLDER}/{f}.prefab'], **wall(M[k][0])))
    c = o['pickstand'].root.get('BeyondApe.PickStand'); [g.put(Instance(o['pickstand'], f'Pick Stand {m["slot"] + 1}', change={c: dict(slot=m['slot'])}, **wall(m, 0))) for m in M['pickrack']]
    [g.put(Instance(o['crusher'], f'Crusher {i + 1}', **at(L, m))) for i, m in enumerate(M['refinery'])]; c = o['chesstable'].root.get('BeyondApe.ChessTable'); [g.put(Instance(o['chesstable'], f'Chess Table {m["slot"] + 1}', change={c: dict(index=m['slot'])}, **at(L, m))) for m in M['chess']]
    g = r.node('Mine'); f = M['falls'][0]; n = PF.waterfall(f['w'], f['h'] + .05); a = at(L, f); n.pos, n.rot = a['pos'], a['rot']; g.put(n); c = o['minegate'].root.get('BeyondApe.MineGate'); [g.put(Instance(o['minegate'], f'Mine Gate {m["area"]}', change={c: dict(area=m['area'])}, **at(L, m))) for m in M['gallery']]
    for i, m in enumerate(M['vein']):
        z = np.random.default_rng(900 + i); big = m['large'] > 0; q = o['oreclump' if big else 'orenode']; g.put(Instance(q, f'Ore {"Clump" if big else "Rock"} {i + 1}', change={q.root.get('BeyondApe.OreNode'): dict(index=i, area=m['area'])}, pos=tuple(np.array(L.pos(m['pos'])) - (0, .075 * m['large'] if big else 0, 0)), rot=tuple(qmul(euler(*eul(np.degrees(m['tilt']), np.degrees(m['yaw']))), euler(0, 0, z.uniform(-180, 180)))), scale=float(np.round(m['large'] if big else z.uniform(.92, 1.16), 3))))
    r.get('BeyondApe.Level').set(things=[stalls, g]); return scene('Lobby', [r])
def sandbox(o):
    """The Proving Ground: the map, its control boards, and the machines in it."""
    L, r = world('sandbox'); M = L.h['markers']; g = r.node('Boards')
    for m, f in zip(M['board'], ('Floor', 'Toys', 'Control', 'Range', 'Press', 'Copy')): q = euler(*eul(0, np.degrees(m['yaw']))); g.put(Instance(File.all[f'{UI.FOLDER}/Sand {f} Board.prefab'], pos=tuple(np.array(L.pos(m['pos'])) + qrot(q, (0, 0, -.012))), rot=tuple(q)))
    g = r.node('Machines'); g.put(Instance(o['press'], **at(L, M['press'][0]))); g.put(Instance(o['cannon'], **at(L, M['cannon'][0]))); g.put(Instance(o['home'], **at(L, M['home'][0]))); c = o['launchpad'].root.get('BeyondApe.LaunchPad')
    for i, m in enumerate(M['pad']): g.put(Instance(o['launchpad'], f'Launch Pad {i + 1}', change={c: dict(index=i)}, **at(L, m)))
    q = euler(*eul(0, np.degrees(M['climb'][0]['yaw']))); r.children[[c.name for c in r.children].index('Boards')].put(Instance(File.all[f'{UI.FOLDER}/Climb Board.prefab'], pos=tuple(np.array(L.pos(M['climb'][0]['pos'])) + qrot(q, (0, 0, -.012))), rot=tuple(q)))
    g = r.node('Playground'); g.put(PF.climb([tuple(L.pos(m['pos'])) for m in sorted(M['ring'], key=lambda m: m['slot'])])); g.put(Instance(o['bell'], **at(L, M['bell'][0]))); g.put(Instance(o['keglight']))
    w, f = M['wind'][0], M['falls'][0]; n = PF.windshaft([(m['pos'][1] - w['pos'][1], k) for m, k in zip(M['fan'], (1, .98))]); n.pos = tuple(L.pos(w['pos'])); g.put(n); n = PF.waterfall(f['w'], f['h'] + .05); a = at(L, f); n.pos, n.rot = a['pos'], a['rot']; g.put(n); d = o['goldduck'].root.get('BeyondApe.GoldDuck')
    for m in M['goldduck']: g.put(Instance(o['goldduck'], f"Golden Duck {m['slot'] + 1}", change={d: dict(index=m['slot'])}, **at(L, m)))
    r.put(Instance(o['mirror'], **at(L, M['mirror'][0]))); return scene('Sandbox', [r])
def partyroom(o):
    """The lobby of the party games: four machines to vote at, the board over the stage, a computer and a player list of its own, and the way back."""
    L, r = world('party'); M = L.h['markers']; wall = lambda m, d=.012: dict(pos=tuple(np.array(L.pos(m['pos'])) + qrot(euler(*eul(0, np.degrees(m['yaw']))), (0, 0, -d))), rot=tuple(euler(*eul(0, np.degrees(m['yaw']))))); g = r.node('Screens'); ui = lambda n: File.all[f'{UI.FOLDER}/{n}.prefab']
    g.put(Instance(ui('Hall Board'), **wall(M['voteboard'][0]))); g.put(Instance(ui('Troop Board'), **wall(M['leaderboard'][0]))); h = dict(M['wayhome'][0]); h['pos'] = [h['pos'][0], 1.45, h['pos'][2]]; f = g.put(Instance(ui('Way Home Screen'), **wall(h))); g.put(Instance(ui('Party Board'), **wall(M['partyboard'][0]))); d = r.node('Exit Door', **at(L, M['exitdoor'][0])); f.set(ui('Way Home Screen').root.get('BeyondApe.WayHome'), door=spot(d, (0, 0, 0), .5, 'Push to leave'))
    g = r.node('Machines'); [g.put(Instance(o['stand', m['slot']], **wall(m, 0))) for m in M['gamestand']]; r.put(Instance(o['computer'], **at(L, M['computer'][0]))); n = r.node('Radio', **at(L, M['radio'][0])); n.comp('Radio', spot=spot(n, (0, 0, 0), .34, 'Radio on or off'))
    return scene('PartyRoom', [r])
def nighthouse(o):
    """The lobby of Be the Monster: four cages to vote at, the board with the maps and the draw, a lamp that looks for somebody, and in the keeper's room a computer of its own, the players' board and the way back."""
    L, r = world('lair'); M = L.h['markers']; wall = lambda m, d=.012: dict(pos=tuple(np.array(L.pos(m['pos'])) + qrot(euler(*eul(0, np.degrees(m['yaw']))), (0, 0, -d))), rot=tuple(euler(*eul(0, np.degrees(m['yaw']))))); g = r.node('Screens'); ui = lambda n: File.all[f'{UI.FOLDER}/{n}.prefab']
    eye = PF.lamp(r, 'Draw Lamp', L.pos(M['lamp'][0]['pos']), (1, .80, .62), 12, 30); eye.set(m_Type=0, m_SpotAngle=34, m_InnerSpotAngle=14); b = g.put(Instance(ui('Lair Board'), **wall(M['voteboard'][0]))); b.set(ui('Lair Board').root.get('BeyondApe.LairBoard'), lamp=eye)
    g.put(Instance(ui('Troop Board'), **wall(M['leaderboard'][0]))); h = dict(M['wayhome'][0]); h['pos'] = [h['pos'][0], 1.45, h['pos'][2]]; f = g.put(Instance(ui('Way Home Screen'), **wall(h))); g.put(Instance(ui('Party Board'), **wall(M['partyboard'][0]))); g.put(Instance(ui('Form Screen'), **wall(M['formboard'][0]))); d = r.node('Exit Door', **at(L, M['exitdoor'][0])); f.set(ui('Way Home Screen').root.get('BeyondApe.WayHome'), door=spot(d, (0, 0, 0), .5, 'Push to leave'))
    g = r.node('Cages'); [g.put(Instance(o['cage', m['slot']], **wall(m, 0))) for m in M['gamestand']]; r.put(Instance(o['computer'], **at(L, M['computer'][0]))); n = r.node('Radio', **at(L, M['radio'][0])); n.comp('Radio', spot=spot(n, (0, 0, 0), .34, 'Radio on or off'))
    return scene('NightHouse', [r])
def arena(name, o):
    """The place one party game is played in: the map, what moves in it, and two scoreboards."""
    L, r = world(name); M = L.h['markers']; r.put(PF.partystage(name, L)); f = File.all[f'{UI.FOLDER}/Contest Board.prefab']; g = r.node('Scoreboards')
    for m in M['scoreboard']: q = euler(*eul(0, np.degrees(m['yaw']))); g.put(Instance(f, f"Scoreboard {m['slot'] + 1}", pos=tuple(np.array(L.pos(m['pos'])) + qrot(q, (0, 0, -.012))), rot=tuple(q), scale=round(m['w'] / 1560, 6)))
    return scene(LEVELS[name], [r])
def boot(o):
    a, n = Instance(o['app']), Instance(o['net']); a.set(o['app'].root.get('BeyondApe.App'), session=n.of(o['net'].root.get('BeyondApe.Session'))); return scene('Boot', [n, a])
def build():
    o = PF.build(); boot(o); lobby(o)
    for m in MAPS[:3]: horror(m, o)
    sandbox(o); horror('sanctuary', o); horror('harvest', o); partyroom(o); nighthouse(o); [arena(m, o) for m in MAPS[6:10]]; folders(); return o
if __name__ == '__main__': build(); print('14 scenes,', len(written), 'files')
