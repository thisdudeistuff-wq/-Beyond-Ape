"""Builds GameObject trees and saves them as Unity prefabs and scenes.

Every field that is written is looked up in types.json (a dump of the compiled scripts), so a misspelt field, a wrong type or a
reference to a component that is not there stops the generator instead of turning into a missing reference in the Editor.
"""
import json, os, re, sys
import numpy as np
from uy import *
TYPES_AT = os.environ.get('UNITY_TYPES', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'types.json'))
TYPES = json.load(open(TYPES_AT)); SCRIPTS = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'scripts.json')))   # class -> guid, for package scripts
used_types = set()

# ---- our own scripts: class name -> path
OURS = {}
for dp, dn, fn in os.walk(full(BASE + '/Scripts')):
    for f in fn:
        if f.endswith('.cs'): OURS[f[:-3]] = os.path.relpath(os.path.join(dp, f), PROJ)
def typename(n):
    """Full name of a class written by its short name."""
    if n in TYPES: return n
    for p in ('BeyondApe.', 'BeyondApe.Core.', 'UnityEngine.UI.', 'TMPro.', 'Unity.Netcode.', 'UnityEngine.EventSystems.'):
        if p + n in TYPES: return p + n
    c = [k for k in TYPES if k.endswith('.' + n)]
    if len(c) == 1: return c[0]
    raise KeyError(f'{n}: {c[:5]}')
def script_ref(t): s = t.split('.')[-1]; return script(OURS[s]) if t.startswith('BeyondApe.') else Ref(11500000, SCRIPTS[t], 3)

# ---- built-in components: class id, base classes, and every field with Unity's own default
def curve(*k): return dict(serializedVersion=2, m_Curve=[dict(serializedVersion=3, time=t, value=v, inSlope=a, outSlope=b, tangentMode=0, weightedMode=0, inWeight=1 / 3, outWeight=1 / 3) for t, v, a, b in k], m_PreInfinity=2, m_PostInfinity=2, m_RotationOrder=4)
def bits(n): return dict(serializedVersion=2, m_Bits=n)
RENDER = dict(m_Enabled=1, m_CastShadows=1, m_ReceiveShadows=1, m_DynamicOccludee=1, m_StaticShadowCaster=0, m_MotionVectors=1, m_LightProbeUsage=0, m_ReflectionProbeUsage=1, m_RayTracingMode=2, m_RayTraceProcedural=0, m_RayTracingAccelStructBuildFlagsOverride=0, m_RayTracingAccelStructBuildFlags=1, m_SmallMeshCulling=1)
RENDER2 = dict(m_RenderingLayerMask=1, m_RendererPriority=0, m_Materials=[], m_StaticBatchInfo=dict(firstSubMesh=0, subMeshCount=0), m_StaticBatchRoot=None, m_ProbeAnchor=None, m_LightProbeVolumeOverride=None, m_ScaleInLightmap=1, m_ReceiveGI=2, m_PreserveUVs=0, m_IgnoreNormalsForChartDetection=0, m_ImportantGI=0, m_StitchLightmapSeams=1, m_SelectedEditorRenderState=3, m_MinimumChartSize=4, m_AutoUVMaxDistance=.5, m_AutoUVMaxAngle=89, m_LightmapParameters=None)
SORT = dict(m_SortingLayerID=0, m_SortingLayer=0, m_SortingOrder=0)
HIT = dict(m_Material=None, m_IncludeLayers=bits(0), m_ExcludeLayers=bits(0), m_LayerOverridePriority=0, m_IsTrigger=0, m_ProvidesContacts=0, m_Enabled=1)
MTX = {f'e{r}{c}': int(r == c) for r in range(4) for c in range(4)}
NATIVE = dict(
    MeshFilter=(33, [], dict(m_Mesh=None)),
    MeshRenderer=(23, ['Renderer'], {**RENDER, 'm_ForceMeshLod': -1, 'm_MeshLodSelectionBias': 0, **RENDER2, 'm_GlobalIlluminationMeshLod': 0, **SORT, 'm_AdditionalVertexStreams': None}),
    SkinnedMeshRenderer=(137, ['Renderer'], {**RENDER, 'm_RayTracingMode': 3, **RENDER2, **SORT, 'serializedVersion': 2, 'm_Quality': 0, 'm_UpdateWhenOffscreen': 0, 'm_SkinnedMotionVectors': 0, 'm_Mesh': None, 'm_Bones': [], 'm_BlendShapeWeights': [], 'm_RootBone': None, 'm_AABB': dict(m_Center=V((0, 0, 0)), m_Extent=V((1, 1, 1))), 'm_DirtyAABB': 0}),
    LineRenderer=(120, ['Renderer'], None),
    MeshCollider=(64, ['Collider'], {**HIT, 'serializedVersion': 5, 'm_Convex': 0, 'm_CookingOptions': 30, 'm_Mesh': None}),
    BoxCollider=(65, ['Collider'], {**HIT, 'serializedVersion': 3, 'm_Size': V((1, 1, 1)), 'm_Center': V((0, 0, 0))}),
    SphereCollider=(135, ['Collider'], {**HIT, 'serializedVersion': 3, 'm_Radius': .5, 'm_Center': V((0, 0, 0))}),
    CapsuleCollider=(136, ['Collider'], {**HIT, 'serializedVersion': 2, 'm_Radius': .5, 'm_Height': 1, 'm_Direction': 1, 'm_Center': V((0, 0, 0))}),
    Rigidbody=(54, [], dict(serializedVersion=5, m_Mass=1, m_LinearDamping=0, m_AngularDamping=.05, m_CenterOfMass=V((0, 0, 0)), m_InertiaTensor=V((1, 1, 1)), m_InertiaRotation=V((0, 0, 0, 1)), m_IncludeLayers=bits(0), m_ExcludeLayers=bits(0), m_ImplicitCom=1, m_ImplicitTensor=1, m_UseGravity=1, m_IsKinematic=0, m_Interpolate=0, m_Constraints=0, m_CollisionDetection=0)),
    Camera=(20, [], {**dict(m_Enabled=1, serializedVersion=2, m_ClearFlags=2, m_BackGroundColor=C((0, 0, 0, 0)), m_projectionMatrixMode=1, m_GateFitMode=2, m_FOVAxisMode=0, m_Iso=200, m_ShutterSpeed=.005, m_Aperture=16, m_FocusDistance=10, m_FocalLength=50, m_BladeCount=5, m_Curvature=V((2, 11)), m_BarrelClipping=.25, m_Anamorphism=0, m_SensorSize=V((36, 24)), m_LensShift=V((0, 0)), m_NormalizedViewPortRect=dict(serializedVersion=2, x=0, y=0, width=1, height=1)), 'near clip plane': .05, 'far clip plane': 100, 'field of view': 80, 'orthographic': 0, 'orthographic size': 5, **dict(m_Depth=0, m_CullingMask=bits(4294967295), m_RenderingPath=-1, m_TargetTexture=None, m_TargetDisplay=0, m_TargetEye=3, m_HDR=0, m_AllowMSAA=1, m_AllowDynamicResolution=0, m_ForceIntoRT=0, m_OcclusionCulling=0, m_StereoConvergence=10, m_StereoSeparation=.022)}),
    Light=(108, [], dict(m_Enabled=1, serializedVersion=13, m_Type=0, m_Color=C((1, 1, 1, 1)), m_Intensity=1, m_Range=10, m_SpotAngle=30, m_InnerSpotAngle=21.8, m_CookieSize2D=V((10, 10)), m_Shadows=dict(m_Type=0, m_Resolution=-1, m_CustomResolution=-1, m_Strength=1, m_Bias=.05, m_NormalBias=.4, m_NearPlane=.2, m_CullingMatrixOverride=MTX, m_UseCullingMatrixOverride=0), m_Cookie=None, m_DrawHalo=0, m_Flare=None, m_RenderMode=0, m_CullingMask=bits(4294967295), m_RenderingLayerMask=1, m_Lightmapping=4, m_LightShadowCasterMode=0, m_AreaSize=V((1, 1)), m_BounceIntensity=1, m_ColorTemperature=6570, m_UseColorTemperature=0, m_BoundingSphereOverride=V((0, 0, 0, 0)), m_UseBoundingSphereOverride=0, m_UseViewFrustumForShadowCasterCull=1, m_ForceVisible=0, m_ShapeRadius=.025, m_ShadowAngle=0, m_LightUnit=1, m_LuxAtDistance=1, m_EnableSpotReflector=1)),
    LODGroup=(205, [], dict(serializedVersion=2, m_LocalReferencePoint=V((0, 0, 0)), m_Size=1, m_FadeMode=0, m_AnimateCrossFading=0, m_LastLODIsBillboard=0, m_LODs=[], m_Enabled=1)),
    ReflectionProbe=(215, [], dict(m_Enabled=1, serializedVersion=2, m_Type=0, m_Mode=1, m_RefreshMode=2, m_TimeSlicingMode=0, m_Resolution=128, m_UpdateFrequency=0, m_BoxSize=V((10, 10, 10)), m_BoxOffset=V((0, 0, 0)), m_NearClip=.1, m_FarClip=60, m_ShadowDistance=0, m_ClearFlags=2, m_BackGroundColor=C((0, 0, 0, 0)), m_CullingMask=bits(4294967295), m_IntensityMultiplier=1, m_BlendDistance=1, m_HDR=1, m_BoxProjection=0, m_RenderDynamicObjects=0, m_UseOcclusionCulling=0, m_Importance=1, m_CustomBakedTexture=None)),
    AudioListener=(81, [], dict(m_Enabled=1)),
    AudioSource=(82, [], dict(m_Enabled=1, serializedVersion=4, OutputAudioMixerGroup=None, m_audioClip=None, m_Resource=None, m_PlayOnAwake=0, m_Volume=1, m_Pitch=1, Loop=0, Mute=0, Spatialize=0, SpatializePostEffects=0, Priority=128, DopplerLevel=0, MinDistance=1, MaxDistance=25, Pan2D=0, rolloffMode=0, BypassEffects=0, BypassListenerEffects=0, BypassReverbZones=0, rolloffCustomCurve=curve((0, 1, 0, 0), (1, 0, 0, 0)), panLevelCustomCurve=curve((0, 1, 0, 0)), spreadCustomCurve=curve((0, 0, 0, 0)), reverbZoneMixCustomCurve=curve((0, 1, 0, 0)))),
    AudioReverbZone=(167, [], dict(m_Enabled=1, serializedVersion=2, m_MinDistance=10, m_MaxDistance=15, m_ReverbPreset=1)),
    AudioLowPassFilter=(169, [], dict(m_Enabled=1, serializedVersion=3, lowpassResonanceQ=1, lowpassLevelCustomCurve=curve((0, 1, 0, 0)))),
    Canvas=(223, [], dict(m_Enabled=1, serializedVersion=3, m_RenderMode=2, m_Camera=None, m_PlaneDistance=100, m_PixelPerfect=0, m_ReceivesEvents=1, m_OverrideSorting=0, m_OverridePixelPerfect=0, m_SortingBucketNormalizedSize=0, m_VertexColorAlwaysGammaSpace=0, m_UseReflectionProbes=0, m_AdditionalShaderChannelsFlag=25, m_UpdateRectTransformForStandalone=0, m_SortingLayerID=0, m_SortingOrder=0, m_TargetDisplay=0)),
    CanvasRenderer=(222, [], dict(m_CullTransparentMesh=1)),
    CanvasGroup=(225, [], dict(m_Enabled=1, m_Alpha=1, m_Interactable=1, m_BlocksRaycasts=1, m_IgnoreParentGroups=0)),
)
UNITY = 'UnityEngine.'

def euler(x, y, z):
    """Unity's Quaternion.Euler, in degrees: z first, then x, then y."""
    a, b, c = np.radians([x, y, z]) / 2; q = lambda ax, h: np.r_[np.array(ax) * np.sin(h), np.cos(h)]; return qmul(q((0, 1, 0), b), qmul(q((1, 0, 0), a), q((0, 0, 1), c)))
def qmul(a, b): x, y, z, w = a; X, Y, Z, W = b; return np.array([w * X + x * W + y * Z - z * Y, w * Y - x * Z + y * W + z * X, w * Z + x * Y - y * X + z * W, w * W - x * X - y * Y - z * Z])
def qrot(q, v): u = np.array(q[:3]); v = np.array(v, 'f8'); return v + 2 * np.cross(u, np.cross(u, v) + q[3] * v)
def yaw(rad): return euler(0, np.degrees(rad), 0)

class Comp:
    def __init__(s, node, kind, f): s.node, s.f = node, f; s.native = kind in NATIVE; s.type = UNITY + kind if s.native else typename(kind); s.short = kind.split('.')[-1]; s.label = s.short
    @property
    def bases(s):
        if s.native: return [s.type] + [UNITY + b for b in NATIVE[s.short][1]] + [UNITY + 'Component', UNITY + 'Behaviour', UNITY + 'Object']
        return [s.type] + TYPES[s.type]['bases']
    def set(s, **f): s.f.update(f); return s
class Node:
    """A GameObject. `rect` = (x, y, w, h) in the parent's pixels from its top left corner makes it a UI element."""
    def __init__(s, name, pos=(0, 0, 0), rot=None, scale=1, layer=None, active=True, parent=None, tag='Untagged', rect=None, static=0):
        s.name, s.pos, s.rot, s.active, s.tag, s.static = name, tuple(pos), (0, 0, 0, 1) if rot is None else euler(*rot) if len(rot) == 3 else tuple(rot), active, tag, static; s.scale = (scale,) * 3 if np.isscalar(scale) else tuple(scale); s.layer = layer; s.children, s.comps, s.parent, s.rect, s.ui = [], [], None, rect, None if rect is None else {}
        if parent is not None: parent.put(s)
    def put(s, c): c.parent = s; s.children.append(c); return c
    def node(s, name, *a, **k): return s.put(Node(name, *a, **k))
    def comp(s, kind, /, **f):
        c = Comp(s, kind, f); n = sum(q.short == c.short for q in s.comps); c.label += f'#{n}' if n else ''; s.comps.append(c)
        return c
    def get(s, *t):
        """The component of a type (or of a type derived from it) on this object."""
        for b in t: assert b in TYPES or b.startswith(UNITY) and b[len(UNITY):] in ('Object', 'Component', 'Behaviour', *NATIVE), f'no type is called {b}'
        for q in s.comps:
            if any(b in q.bases for b in t): return q
        return None
    def find(s, name):
        for n in s.walk():
            if n.name == name: return n
        raise KeyError(name)
    def walk(s):
        yield s
        for c in s.children:
            if isinstance(c, Node): yield from c.walk()
    @property
    def lay(s): return s.layer if s.layer is not None else s.parent.lay if s.parent is not None else 0
class Instance:
    """A copy of another prefab placed in this one or in a scene. `change` = {Comp or Node of that prefab: {property path: value}}."""
    def __init__(s, asset, name=None, pos=(0, 0, 0), rot=None, scale=None, active=None, parent=None, change=None):
        s.asset, s.name, s.pos, s.rot, s.scale, s.active, s.change, s.parent = asset, name or asset.root.name, tuple(pos), (0, 0, 0, 1) if rot is None else euler(*rot) if len(rot) == 3 else tuple(rot), scale, active, change or {}, None
        if parent is not None: parent.put(s)
    def of(s, c): return Inside(s, c)
    def set(s, c, **f): s.change.setdefault(c, {}).update(f); return s
class Inside:
    """An object inside a placed prefab."""
    def __init__(s, inst, c): s.inst, s.c = inst, c

class File:
    """A prefab (one root) or a scene (any number)."""
    all = {}
    def __init__(s, path, roots): s.path, s.roots = path, roots; s.scene = path.endswith('.unity'); s.keys, s.docs, s.strip = {}, [], {}; s.instances = []; File.all[path] = s; s.number()
    @property
    def root(s): return s.roots[0]
    def number(s):
        seen = set()
        def go(n, p):
            k = p + '/' + n.name; i = 1
            while k in seen: i += 1; k = f'{p}/{n.name} ({i})'
            seen.add(k); s.keys[id(n)] = fid(f'{s.path}|{k}')
            if isinstance(n, Instance): s.instances.append(n); return
            s.keys[id(n), 't'] = fid(f'{s.path}|{k}|Transform')
            for c in n.comps: s.keys[id(c)] = fid(f'{s.path}|{k}|{c.label}')
            for c in n.children: go(c, k)
        for r in s.roots: go(r, '')
    def idof(s, o, transform=False): return s.keys[(id(o), 't') if transform else id(o)]
    def holds(s, o): return id(o) in s.keys
    def ref(s, o, transform=False):
        """Reference to one of this file's objects from another file."""
        return Ref(s.idof(o, transform), guid(s.path), 3)

    # ---- turning Python values into what Unity expects for a field
    def point(s, o, transform=False):
        if s.holds(o): return Ref(s.idof(o, transform))
        for f in File.all.values():
            if f.holds(o): return f.ref(o, transform)
        raise KeyError(f'{getattr(o, "name", o)} is not in any file yet ({s.path})')
    def stripped(s, inst, o, transform=False):
        src = inst.asset.idof(o, transform); i = s.idof(inst) ^ src; s.strip[i] = (inst, o, transform, src); return Ref(i)
    def object(s, v, t, at):
        if v is None: return NONE
        if isinstance(v, Ref): return v
        inst = None
        if isinstance(v, Inside): inst, v = v.inst, v.c
        elif isinstance(v, Instance): inst, v = v, v.asset.root
        elif isinstance(v, File): v = v.root
        go = lambda o, tr=False: s.stripped(inst, o, tr) if inst else s.point(o, tr)
        if isinstance(v, Comp):
            if t not in v.bases and t != 'UnityEngine.Object': raise TypeError(f'{at}: {v.type} is not a {t}')
            return go(v)
        if t in ('UnityEngine.GameObject', 'UnityEngine.Object'): return go(v)
        if t == 'UnityEngine.Transform' or t == 'UnityEngine.RectTransform' and v.rect is not None: return go(v, True)
        c = v.get(t)
        if c is None: raise TypeError(f'{at}: "{v.name}" has no {t}')
        return go(c)
    def value(s, v, t, arr, kind, at):
        if arr:
            if not isinstance(v, (list, tuple, np.ndarray)): raise TypeError(f'{at}: needs a list')
            return [s.value(x, t, 0, kind, f'{at}[{i}]') for i, x in enumerate(v)]
        if kind == 'obj': return s.object(v, t, at)
        if t in ('UnityEngine.Vector2', 'UnityEngine.Vector3', 'UnityEngine.Vector4', 'UnityEngine.Quaternion'): v = tuple(v); assert len(v) == int(t[-1]) if t[-1].isdigit() else 4, at; return V(v)
        if t == 'UnityEngine.Color': return C(tuple(v) + ((1,) if len(v) == 3 else ()))
        if t == 'UnityEngine.LayerMask': return bits(v)
        if kind == 'enum':
            if isinstance(v, str): return dict(map(tuple, TYPES[t]['fields']))[v]
            return int(v)
        if kind == 'struct':
            if not isinstance(v, dict): raise TypeError(f'{at}: {t} needs a dict')
            return s.fields(t, v, at) if t in TYPES else v
        if t == 'System.String': assert isinstance(v, str), at; return v
        if t == 'System.Boolean': return int(bool(v))
        if isinstance(v, str): raise TypeError(f'{at}: text for {t}')
        return v
    def fields(s, t, f, at):
        used_types.add(t); F = {q[0]: q for q in TYPES[t]['fields']}; o = {}
        for b in TYPES[t]['bases']:
            if b in TYPES and isinstance(TYPES[b].get('fields'), list):
                for q in TYPES[b]['fields']: F.setdefault(q[0], q)
        for k in F:
            if k in f: o[k] = s.value(f[k], F[k][1], F[k][2], F[k][3], f'{at}.{k}')
        miss = set(f) - set(F)
        if miss: raise KeyError(f'{at}: {t} has no field {sorted(miss)}; it has {sorted(F)}')
        return o

    # ---- documents
    HEADER = '  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n'
    def trans(s, n): return Ref(s.idof(n, True)) if isinstance(n, Node) else s.stripped(n, n.asset.root, True)
    def emit(s, n, father):
        g = s.idof(n); at = f'{s.path}:{n.name}'; ids = [s.idof(n, True)] + [s.idof(c) for c in n.comps]
        s.docs.append(f'--- !u!1 &{g}\nGameObject:\n' + s.HEADER + '  serializedVersion: 6\n  m_Component:\n' + ''.join(f'  - component: {{fileID: {i}}}\n' for i in ids) + fields(dict(m_Layer=n.lay, m_Name=n.name, m_TagString=n.tag, m_Icon=None, m_NavMeshLayer=0, m_StaticEditorFlags=n.static, m_IsActive=n.active)))
        kids = [s.trans(c) for c in n.children]; e = hint(n.rot); T = dict(m_GameObject=Ref(g))
        if n.rect is None: T['serializedVersion'] = 2
        T.update(m_LocalRotation=V(n.rot), m_LocalPosition=V(n.pos if n.rect is None or not isinstance(n.parent, Node) or n.parent.rect is None else (0, 0, n.pos[2])), m_LocalScale=V(n.scale), m_ConstrainProportionsScale=0, m_Children=kids, m_Father=father, m_LocalEulerAnglesHint=V(e))
        if n.rect is not None: T.update({k: V(v) for k, v in placed(n).items()})
        s.docs.append(f'--- !u!{4 if n.rect is None else 224} &{s.idof(n, True)}\n{"Transform" if n.rect is None else "RectTransform"}:\n' + s.HEADER + fields(T))
        for c in n.comps:
            i = s.idof(c)
            if c.native:
                k, _, d = NATIVE[c.short]; assert d is not None, f'{at}: {c.short} can only be made by a script'; d = dict(d); bad = set(c.f) - set(d) - EXTRA.get(c.short, set()); assert not bad, (at, c.short, bad); d.update(c.f); d = {a: s.plain(b, f'{at}.{a}') for a, b in d.items()}; s.docs.append(f'--- !u!{k} &{i}\n{c.short}:\n' + s.HEADER + fields(dict(m_GameObject=Ref(g))) + fields(d))
            else:
                en = c.f.pop('m_Enabled', 1); body = s.fields(c.type, c.f, f'{at}<{c.short}>'); c.f['m_Enabled'] = en; s.docs.append(f'--- !u!114 &{i}\nMonoBehaviour:\n' + s.HEADER + fields(dict(m_GameObject=Ref(g), m_Enabled=en, m_EditorHideFlags=0, m_Script=script_ref(c.type))) + '  m_Name: \n  m_EditorClassIdentifier: \n' + fields(body)); c.f.pop('m_Enabled')
        for q in n.children: s.emit(q, s.trans(n)) if isinstance(q, Node) else s.instance(q, s.trans(n))
    def plain(s, v, at):
        """Built-in component values: objects become references, everything else stays."""
        if isinstance(v, (V, C, Ref, str)) or v is None: return v
        if isinstance(v, (Node, Comp, Inside, Instance, File)): return s.object(v, WANTS.get(at.split('.')[-1].split('[')[0], 'UnityEngine.Object'), at)
        if isinstance(v, dict): return {k: s.plain(x, f'{at}.{k}') for k, x in v.items()}
        if isinstance(v, (list, tuple)): return [s.plain(x, at) for x in v]
        return v
    def instance(s, n, father):
        a = n.asset; r = a.root; g = guid(a.path); i = s.idof(n); m = []
        def mod(o, tr, path, v):
            q = v if isinstance(v, Ref) else NONE; m.append((a.idof(o, tr), path, '' if isinstance(v, Ref) else v if isinstance(v, str) else num(v), q))
        mod(r, False, 'm_Name', n.name)
        if r.rect is not None:
            q = placed(r)
            if not isinstance(n.parent, Node) or n.parent.rect is None: q['m_AnchoredPosition'] = (n.pos[0], n.pos[1])     # Unity works out x and y from the anchored position and ignores m_LocalPosition.x/y, so a screen placed without it ends up at 0, 0
            for k, v in q.items():
                for ax, x in zip('xy', v): mod(r, True, f'{k}.{ax}', float(x))
        for ax, x in zip('xyz', n.scale if n.scale is not None and not np.isscalar(n.scale) else (n.scale,) * 3 if n.scale is not None else ()): mod(r, True, f'm_LocalScale.{ax}', float(x))
        for ax, x in zip('xyz', n.pos): mod(r, True, f'm_LocalPosition.{ax}', float(x))
        for ax, x in zip('wxyz', np.roll(n.rot, 1)): mod(r, True, f'm_LocalRotation.{ax}', float(x))
        for ax, x in zip('xyz', hint(n.rot)): mod(r, True, f'm_LocalEulerAnglesHint.{ax}', float(x))
        if n.active is not None: mod(r, False, 'm_IsActive', int(n.active))
        for o, f in n.change.items():
            for path, v in f.items():
                if isinstance(o, Comp) and not o.native:
                    v = s.fieldpath(o.type, path, v, f'{s.path}:{n.name}<{o.short}>')
                for p, x in spread(path, v): mod(o, False, p, x)
        L = ''.join(f'    - target: {{fileID: {t}, guid: {g}, type: 3}}\n      propertyPath: {qstr(p) if ":" in p else p}\n      value:{" " + (v if re.fullmatch(r"-?[0-9.e+-]+", v) else qstr(v)) if v != "" else " "}\n      objectReference: {q}\n' for t, p, v, q in m)
        s.docs.append(f'--- !u!1001 &{i}\nPrefabInstance:\n  m_ObjectHideFlags: 0\n  serializedVersion: 2\n  m_Modification:\n    serializedVersion: 3\n    m_TransformParent: {father}\n    m_Modifications:\n{L}    m_RemovedComponents: []\n    m_RemovedGameObjects: []\n    m_AddedGameObjects: []\n    m_AddedComponents: []\n  m_SourcePrefab: {{fileID: 100100000, guid: {g}, type: 3}}\n')
    def fieldpath(s, t, path, v, at):
        """Checks an override's path such as `slot` or `styles.Array.data[2].name` against the script."""
        k = path.split('.')[0]; F = {q[0]: q for b in [t] + TYPES[t]['bases'] if b in TYPES and isinstance(TYPES[b].get('fields'), list) for q in TYPES[b]['fields']}
        if k not in F: raise KeyError(f'{at}: no field {k}')
        return s.value(v, F[k][1], F[k][2], F[k][3], f'{at}.{path}')
    def text(s, settings=''):
        s.docs = []; s.strip = {}
        for r in s.roots: s.emit(r, NONE) if isinstance(r, Node) else s.instance(r, NONE)
        for i, (inst, o, tr, src) in s.strip.items():
            k = '4 Transform' if tr and o.rect is None else '224 RectTransform' if tr else '1 GameObject' if isinstance(o, Node) else f'{NATIVE[o.short][0]} {o.short}' if o.native else '114 MonoBehaviour'; c, nm = k.split()
            d = f'--- !u!{c} &{i} stripped\n{nm}:\n  m_CorrespondingSourceObject: {{fileID: {src}, guid: {guid(inst.asset.path)}, type: 3}}\n  m_PrefabInstance: {{fileID: {s.idof(inst)}}}\n  m_PrefabAsset: {{fileID: 0}}\n'
            if c == '114': d += f'  m_GameObject: {{fileID: 0}}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {script_ref(o.type)}\n  m_Name: \n  m_EditorClassIdentifier: \n'
            s.docs.append(d)
        end = ''
        if s.scene: end = f'--- !u!1660057539 &9223372036854775807\nSceneRoots:\n  m_ObjectHideFlags: 0\n  m_Roots:\n' + ''.join(f'  - {{fileID: {s.idof(r, True) if isinstance(r, Node) else s.idof(r)}}}\n' for r in s.roots)
        return HEAD + settings + ''.join(s.docs) + end
    def save(s, settings=''):
        write(s.path, s.text(settings)); meta_default(s.path) if s.scene else meta_prefab(s.path); return s
WANTS = dict(m_Mesh='Mesh', m_Bones='UnityEngine.Transform', m_RootBone='UnityEngine.Transform', renderer='UnityEngine.Renderer', m_Camera='UnityEngine.Camera')
EXTRA = {}
def spread(path, v):
    """One override per number, the way Unity stores them."""
    if isinstance(v, V): return [(f'{path}.{a}', float(x)) for a, x in zip('xyzw', v)]
    if isinstance(v, C): return [(f'{path}.{a}', float(x)) for a, x in zip('rgba', v)]
    if isinstance(v, dict): return [q for k, x in v.items() for q in spread(f'{path}.{k}', x)]
    if isinstance(v, (list, tuple)): return [(f'{path}.Array.size', len(v))] + [q for i, x in enumerate(v) for q in spread(f'{path}.Array.data[{i}]', x)]
    return [(path, v)]
def hint(q):
    """Euler angles of a rotation, as the Inspector shows them."""
    x, y, z, w = map(float, q); s = np.clip(2 * (w * x - y * z), -1, 1); return tuple(round(float(np.degrees(a)), 4) + 0.0 for a in (np.arcsin(s), np.arctan2(2 * (w * y + x * z), 1 - 2 * (x * x + y * y)), np.arctan2(2 * (w * z + x * y), 1 - 2 * (x * x + z * z))))
def placed(n):
    """RectTransform numbers: from the parent's top left corner by default, or whatever n.ui says."""
    x, y, w, h = n.rect; u = dict(m_AnchorMin=(0, 1), m_AnchorMax=(0, 1), m_AnchoredPosition=(x, -y), m_SizeDelta=(w, h), m_Pivot=(0, 1))
    if not isinstance(n.parent, Node) or n.parent.rect is None: u = dict(m_AnchorMin=(0, 0), m_AnchorMax=(0, 0), m_AnchoredPosition=(n.pos[0], n.pos[1]), m_SizeDelta=(w, h), m_Pivot=(.5, .5))
    u.update(n.ui); return u
