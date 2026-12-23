"""Writes native Unity files: deterministic GUIDs, .meta files, meshes, materials, prefabs and scenes as Unity YAML.

Everything the generator makes lives under unity/Assets/BeyondApe. GUIDs and file ids are hashes of paths and names, so running it
again gives the same files and never breaks a reference.
"""
import hashlib, os, struct, zlib
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
PROJ = os.path.join(ROOT, 'unity')
BASE = 'Assets/BeyondApe'
HEAD = '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'
written = set()

def guid(path): return hashlib.md5(('beyondape:' + path).encode()).hexdigest()
def fid(key): return int.from_bytes(hashlib.sha1(key.encode()).digest()[:8], 'little') & 0x3fffffffffffffff | 0x1000000000000000

class Ref:
    """A reference to another object: in this file (guid None) or in another asset."""
    def __init__(s, fileID=0, guid=None, type=2): s.fileID, s.guid, s.type = fileID, guid, type
    def __str__(s): return '{fileID: %d}' % s.fileID if s.guid is None else '{fileID: %d, guid: %s, type: %d}' % (s.fileID, s.guid, s.type)
    def __bool__(s): return s.fileID != 0
NONE = Ref()
def script(path): return Ref(11500000, guid(path), 3)
def tex(path): return Ref(2800000, guid(path), 3)
def mat(path): return Ref(2100000, guid(path), 2)
def audio(path): return Ref(8300000, guid(path), 3)
def prefab_ref(path, key): return Ref(fid(path + '|' + key), guid(path), 3)

def full(path): return os.path.join(PROJ, path)
def write(path, data):
    p = full(path); os.makedirs(os.path.dirname(p), exist_ok=True); b = data.encode() if isinstance(data, str) else data
    if not (os.path.exists(p) and os.path.getsize(p) == len(b) and open(p, 'rb').read() == b): open(p, 'wb').write(b)
    written.add(path)

TAIL = '  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
def meta(path, body, g=None): write(path + '.meta', f'fileFormatVersion: 2\nguid: {g or guid(path)}\n{body}')
def meta_native(path, main): meta(path, f'NativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: {main}\n' + TAIL)
def meta_prefab(path): meta(path, 'PrefabImporter:\n  externalObjects: {}\n' + TAIL)
def meta_default(path): meta(path, 'DefaultImporter:\n  externalObjects: {}\n' + TAIL)
def meta_folder(path): meta(path, 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n' + TAIL)
def meta_text(path): meta(path, 'TextScriptImporter:\n  externalObjects: {}\n' + TAIL)
def meta_cs(path, order=0): meta(path, f'MonoImporter:\n  externalObjects: {{}}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: {order}\n  icon: {{instanceID: 0}}\n' + TAIL)
def meta_asmdef(path): meta(path, 'AssemblyDefinitionImporter:\n  externalObjects: {}\n' + TAIL)
def meta_shader(path): meta(path, 'ShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n' + ('  preprocessorOverride: 0\n' if path.endswith('.hlsl') else '') + TAIL)
def meta_font(path): meta(path, 'TrueTypeFontImporter:\n  externalObjects: {}\n  serializedVersion: 4\n  fontSize: 16\n  forceTextureCase: -2\n  characterSpacing: 0\n  characterPadding: 1\n  includeFontData: 1\n  fontNames:\n  - ' + os.path.basename(path).split('.')[0] + '\n  fallbackFontReferences: []\n  customCharacters: \n  fontRenderingMode: 0\n  ascentCalculationMode: 1\n  useLegacyBoundsCalculation: 0\n  shouldRoundAdvanceValue: 1\n' + TAIL)
def meta_audio(path, load=0, fmt=1, quality=.7, mono=0, preload=1, bg=0): meta(path, f'''AudioImporter:
  externalObjects: {{}}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: {load}
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: {fmt}
    quality: {quality}
    conversionMode: 0
    preloadAudioData: {preload}
  platformSettingOverrides: {{}}
  forceToMono: {mono}
  normalize: 0
  loadInBackground: {bg}
  ambisonic: 0
  3D: 1
''' + TAIL)

def meta_tex(path, kind='color', size=2048, wrap=0, mips=1, aniso=4, android=50, sprite=False, alpha=False, filt=1, uncompressed=False, coverage=False, sheet=None):
    """kind: color (sRGB), data (linear) or normal. `android` is the ASTC block format; PCs get high-quality BC7 or BC5 by default.
    `sheet` = [(name, x, y from the bottom, w, h, border)] cuts the picture into several sprites."""
    cuts = '    sprites: []\n' if not sheet else '    sprites:\n' + ''.join(f'''    - serializedVersion: 2
      name: {n}
      rect:
        serializedVersion: 2
        x: {x}
        y: {y}
        width: {w}
        height: {h}
      alignment: 0
      pivot: {{x: 0.5, y: 0.5}}
      border: {{x: {b}, y: {b}, z: {b}, w: {b}}}
      outline: []
      physicsShape: []
      tessellationDetail: 0
      bones: []
      spriteID: {guid(path + '|' + n)}
      internalID: {cut_id(path, n)}
      vertices: []
      indices: 
      edges: []
      weights: []
''' for n, x, y, w, h, b in sheet)
    table = '    nameFileIdTable: {}\n' if not sheet else '    nameFileIdTable:\n' + ''.join(f'      {n}: {cut_id(path, n)}\n' for n, *_ in sorted(sheet))
    comp = 0 if uncompressed else 2
    def plat(t, over, fmt): return f'''  - serializedVersion: 3
    buildTarget: {t}
    maxTextureSize: {size}
    resizeAlgorithm: 0
    textureFormat: {fmt}
    textureCompression: {comp}
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: {over}
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
'''
    meta(path, f'''TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 12
  mipmaps:
    mipMapMode: 0
    enableMipMap: {mips}
    sRGBTexture: {1 if kind == 'color' else 0}
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: {1 if coverage else 0}
    alphaTestReferenceValue: 0.45
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: {size}
  textureSettings:
    serializedVersion: 2
    filterMode: {filt}
    aniso: {aniso}
    mipBias: 0
    wrapU: {wrap}
    wrapV: {wrap}
    wrapW: {wrap}
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: {2 if sheet else 1 if sprite else 0}
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: {sprite if sprite is not True else 0}, y: {sprite if sprite is not True else 0}, z: {sprite if sprite is not True else 0}, w: {sprite if sprite is not True else 0}}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: {1 if alpha else 0}
  spriteTessellationDetail: -1
  textureType: {8 if sprite else 1 if kind == 'normal' else 0}
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
''' + plat('DefaultTexturePlatform', 0, -1) + plat('Standalone', 0, -1) + plat('Android', 0 if uncompressed else 1, -1 if uncompressed else android) + f'''  spriteSheet:
    serializedVersion: 2
{cuts}    outline: []
    physicsShape: []
    bones: []
    spriteID: {guid(path + '|sprite') if sprite else ''}
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
{table}  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
''' + TAIL)
def sprite(path): return Ref(21300000, guid(path), 3)
def cut_id(path, name): return int(hashlib.md5(f'{path}|cut|{name}'.encode()).hexdigest()[:8], 16) & 0x7fffffff | 1
def cut(path, name): return Ref(cut_id(path, name), guid(path), 3)

def num(v):
    if isinstance(v, (bool, np.bool_)): return '1' if v else '0'
    if isinstance(v, (int, np.integer)): return str(int(v))
    s = f'{float(np.float32(v)):.7g}'; return '0' if s == '-0' else s
def vec(v, k='xyzw'): return '{' + ', '.join(f'{k[i]}: {num(float(x))}' for i, x in enumerate(v)) + '}'
def col(v): v = list(v); return vec(v + [1.0] if len(v) == 3 else v, 'rgba')
class V(tuple): pass          # vector or quaternion
class C(tuple): pass          # colour
def qstr(s):
    if s == '': return ''
    if all(c.isalnum() or c in ' _-./()' for c in s) and s[0] not in ' -' and s[-1] != ' ' and not s[0].isdigit() and s.lower() not in ('yes', 'no', 'true', 'false', 'null', 'on', 'off', 'y', 'n') and s[0] != '.': return s
    return '"' + s.replace('\\', '\\\\').replace('"', '\\"').replace('\n', '\\n').encode('ascii', 'backslashreplace').decode().replace('\\x', '\\x') + '"'
def emit(v, ind):
    """Value of one YAML field, as text that follows 'name:'."""
    p = '  ' * ind
    if v is None: return ' ' + str(NONE)
    if isinstance(v, Ref): return ' ' + str(v)
    if isinstance(v, V): return ' ' + vec(v)
    if isinstance(v, C): return ' ' + col(v)
    if isinstance(v, str): return ' ' + qstr(v)
    if isinstance(v, dict): return '\n' + fields(v, ind + 1).rstrip('\n') if v else ' {}'
    if isinstance(v, (list, tuple, np.ndarray)):
        if len(v) == 0: return ' []'
        o = ''
        for e in v:
            if isinstance(e, dict): t = fields(e, ind + 1).split('\n'); o += '\n' + p + '- ' + '\n'.join(t).lstrip().rstrip('\n')
            else: o += '\n' + p + '-' + emit(e, ind)
        return o
    return ' ' + num(v)
def fields(d, ind=1): return ''.join('  ' * ind + f'{k}:{emit(v, ind)}\n' for k, v in d.items())

# ---- meshes
F32, F16, UN8, SN8, UN16, SN16, UI8, SI8, UI16, SI16, UI32, SI32 = range(12)
_T = {F32: ('<f4', 4), F16: ('<f2', 2), UN8: ('u1', 1), SN8: ('i1', 1), UN16: ('<u2', 2), SN16: ('<i2', 2), UI32: ('<u4', 4), UI16: ('<u2', 2)}
POS, NRM, TAN, COL, UV0, UV1, UV2, UV3 = 0, 1, 2, 3, 4, 5, 6, 7; WGT, BIX = 12, 13
def unorm16(a): return np.clip(np.round(np.asarray(a, 'f8') * 65535), 0, 65535).astype('<u2')
def aabb(P): lo, hi = P.min(0), P.max(0); return V((lo + hi) / 2), V((hi - lo) / 2)
def mesh_doc(name, id, ch, idx, readable=0, sub=None, bones=None):
    """One Mesh object. ch: {channel: (format, array[n, d], stream)}; idx: triangle list; sub: [(first index, count)]; bones: (bind matrices, names, root)."""
    P = np.asarray(ch[POS][1], 'f8'); n = len(P); streams = {}
    for k in sorted(ch): f, a, s = ch[k]; streams.setdefault(s, []).append((k, f, np.asarray(a)))
    chan = [(0, 0, 0, 0)] * 14; blob = b''
    for s in sorted(streams):
        off = 0; parts = []
        for k, f, a in streams[s]:
            t, z = _T[f]; a = a.astype(t); assert len(a) == n, (name, k); chan[k] = (s, off, f, a.shape[1]); off += z * a.shape[1]; parts.append(a.view('u1').reshape(n, -1)) if a.flags['C_CONTIGUOUS'] else parts.append(np.ascontiguousarray(a).view('u1').reshape(n, -1))
        assert off % 4 == 0; blob += b'\0' * (-len(blob) % 16) + np.concatenate(parts, 1).tobytes()
    idx = np.asarray(idx).reshape(-1); wide = n > 65535; assert idx.max() < n; ib = idx.astype('<u4' if wide else '<u2').tobytes(); sz = 4 if wide else 2; sub = sub or [(0, len(idx))]; subs = ''
    for o, c in sub:
        u = idx[o:o + c]; f, l = int(u.min()), int(u.max()); ce, ex = aabb(P[u]); subs += f'  - serializedVersion: 2\n    firstByte: {o * sz}\n    indexCount: {c}\n    topology: 0\n    baseVertex: 0\n    firstVertex: {f}\n    vertexCount: {l - f + 1}\n    localAABB:\n      m_Center: {vec(ce)}\n      m_Extent: {vec(ex)}\n'
    ce, ex = aabb(P[idx]); bind = ' []\n'; hashes = ''; rooth = 0; bb = ' []\n'
    if bones:
        M, names, root = bones; bind = '\n' + ''.join('  - ' + '\n    '.join(f'e{r}{c}: {num(m[r][c])}' for r in range(4) for c in range(4)) + '\n' for m in M); H = [zlib.crc32(x.encode()) for x in names]; hashes = struct.pack(f'<{len(H)}I', *H).hex(); rooth = zlib.crc32(root.encode()); bb = '\n'
        w, bi = np.asarray(ch[WGT][1], 'f8'), np.asarray(ch[BIX][1])
        for b, m in enumerate(M):
            sel = ((bi == b) & (w > 1e-4)).any(1); q = P[sel] @ np.asarray(m)[:3, :3].T + np.asarray(m)[:3, 3] if sel.any() else np.zeros((1, 3)); bb += f'  - m_Min: {vec(q.min(0))}\n    m_Max: {vec(q.max(0))}\n'
    cm = lambda nm, r: f'    {nm}:\n      m_NumItems: 0\n' + ('      m_Range: 0\n      m_Start: 0\n' if r else '') + '      m_Data: \n      m_BitSize: 0\n'
    return f'''--- !u!43 &{id}
Mesh:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name}
  serializedVersion: 11
  m_SubMeshes:
{subs}  m_Shapes:
    vertices: []
    shapes: []
    channels: []
    fullWeights: []
  m_BindPose:{bind}  m_BoneNameHashes: {hashes}
  m_RootBoneNameHash: {rooth}
  m_BonesAABB:{bb}  m_VariableBoneCountWeights:
    m_Data: 
  m_MeshCompression: 0
  m_IsReadable: {readable}
  m_KeepVertices: {readable}
  m_KeepIndices: {readable}
  m_IndexFormat: {1 if wide else 0}
  m_IndexBuffer: {ib.hex()}
  m_VertexData:
    serializedVersion: 3
    m_VertexCount: {n}
    m_Channels:
''' + ''.join(f'    - stream: {a}\n      offset: {b}\n      format: {c}\n      dimension: {d}\n' for a, b, c, d in chan) + f'''    m_DataSize: {len(blob)}
    _typelessdata: {blob.hex()}
  m_CompressedMesh:
''' + cm('m_Vertices', 1) + cm('m_UV', 1) + cm('m_Normals', 1) + cm('m_Tangents', 1) + cm('m_Weights', 0) + cm('m_NormalSigns', 0) + cm('m_TangentSigns', 0) + cm('m_FloatColors', 1) + cm('m_BoneIndices', 0) + cm('m_Triangles', 0) + f'''    m_UVInfo: 0
  m_LocalAABB:
    m_Center: {vec(ce)}
    m_Extent: {vec(ex)}
  m_MeshUsageFlags: 0
  m_CookingOptions: 30
  m_BakedConvexCollisionMesh: 
  m_BakedTriangleCollisionMesh: 
  'm_MeshMetrics[0]': 1
  'm_MeshMetrics[1]': 1
  m_MeshOptimizationFlags: 1
  m_StreamData:
    serializedVersion: 2
    offset: 0
    size: 0
    path: 
'''
class MeshFile:
    """Several meshes in one .asset. `ref(name)` points at one of them."""
    def __init__(s, path): s.path, s.docs, s.ids = path, [], {}
    def add(s, name, ch, idx, **k):
        assert name not in s.ids, name; i = 4300000 + 2 * len(s.ids); s.ids[name] = i; s.docs.append(mesh_doc(name, i, ch, idx, **k)); return s.ref(name)
    def ref(s, name): return Ref(s.ids[name], guid(s.path), 2)
    def save(s): write(s.path, HEAD + ''.join(s.docs)); meta_native(s.path, 4300000)

# ---- materials
def material(path, shader, textures={}, floats={}, colors={}, keywords=(), queue=-1, instancing=0, scale={}):
    name = os.path.basename(path)[:-4]; t = ''.join(f'    - {k}:\n        m_Texture: {v or NONE}\n        m_Scale: {vec(scale.get(k, (1, 1)))}\n        m_Offset: {{x: 0, y: 0}}\n' for k, v in sorted(textures.items()))
    sh = shader if isinstance(shader, Ref) else Ref(4800000, guid(shader), 3)
    kw = ''.join(f'  - {k}\n' for k in sorted(keywords))
    write(path, HEAD + f'''--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name}
  m_Shader: {sh}
  m_Parent: {{fileID: 0}}
  m_ModifiedSerializedProperties: 0
''' + (f'  m_ValidKeywords:\n{kw}' if kw else '  m_ValidKeywords: []\n') + f'''  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: {instancing}
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: {queue}
  stringTagMap: {{}}
  disabledShaderPasses: []
  m_LockedProperties: 
  m_SavedProperties:
    serializedVersion: 3
''' + ('    m_TexEnvs:\n' + t if t else '    m_TexEnvs: []\n') + '    m_Ints: []\n' + ('    m_Floats:\n' + ''.join(f'    - {k}: {num(v)}\n' for k, v in sorted(floats.items())) if floats else '    m_Floats: []\n') + ('    m_Colors:\n' + ''.join(f'    - {k}: {col(v)}\n' for k, v in sorted(colors.items())) if colors else '    m_Colors: []\n') + '  m_BuildTextureStacks: []\n  m_AllowLocking: 1\n')
    meta_native(path, 2100000); return mat(path)

def folders():
    """A .meta for every folder that holds something."""
    for dp, dn, fn in os.walk(full(BASE)):
        for d in dn: meta_folder(os.path.relpath(os.path.join(dp, d), PROJ))
    meta_folder(BASE)
