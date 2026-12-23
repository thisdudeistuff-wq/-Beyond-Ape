"""Web fonts -> TrueType files and ready-made TextMesh Pro font assets (signed distance atlases), so text works the moment the project opens."""
import io, os
import numpy as np
from fontTools.ttLib import TTFont
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import distance_transform_edt as edt
from uy import *
SRC = os.path.join(ROOT, 'client', 'public', 'fonts'); F = BASE + '/Art/Fonts'
FONTS = dict(Head=('oswald-latin-700-normal', 'Oswald Bold'), Label=('barlow-condensed-latin-600-normal', 'Barlow Condensed SemiBold'), Body=('barlow-latin-400-normal', 'Barlow Regular'))
SCRIPT = Ref(11500000, '71c1514a6bd24e1e882cebbe1904ce04', 3); MOBILE = Ref(4800000, 'fe393ace9b354375a9cb14cdbbc28be4', 3); OVERLAY = Ref(4800000, 'a02a7d8c237544f1962732b55a9aebf1', 3)
SIZE = 1024; OVER = 8
CHARS = [c for c in list(range(32, 127)) + list(range(0xa1, 0x100)) + [0x2013, 0x2014, 0x2018, 0x2019, 0x201c, 0x201d, 0x2022, 0x2026] if c != 0xad]
def path(k): return f'{F}/{FONTS[k][1]} SDF.asset'
def ref(k): return Ref(11400000, guid(path(k)), 2)
def matref(k, over=False): return mat(f'{F}/{FONTS[k][1]} Overlay.mat') if over else Ref(2180264, guid(path(k)), 2)

def pack(boxes, pad):
    """Shelf packing; returns positions or None."""
    order = sorted(range(len(boxes)), key=lambda i: -boxes[i][1]); x = y = h = 0; at = [None] * len(boxes)
    for i in order:
        w, q = boxes[i][0] + 2 * pad + 1, boxes[i][1] + 2 * pad + 1
        if x + w > SIZE: x = 0; y += h; h = 0
        if y + q > SIZE: return None
        at[i] = (x + pad, y + pad); x += w; h = max(h, q)
    return at
def kerning(font, order, k):
    """Pair adjustments from the font's own table, in atlas units."""
    if 'GPOS' not in font: return []
    G = font['GPOS'].table; want = set(order); out = {}; idx = {i for f in G.FeatureList.FeatureRecord if f.FeatureTag == 'kern' for i in f.Feature.LookupListIndex}
    for i in idx:
        for st in G.LookupList.Lookup[i].SubTable:
            st = getattr(st, 'ExtSubTable', st)
            if st.LookupType != 2: continue
            first = [g for g in st.Coverage.glyphs if g in want]
            if st.Format == 1:
                for g in first:
                    for r in st.PairSet[st.Coverage.glyphs.index(g)].PairValueRecord:
                        if r.SecondGlyph in want and r.Value1 and getattr(r.Value1, 'XAdvance', 0): out.setdefault((g, r.SecondGlyph), r.Value1.XAdvance)
            else:
                for g in first:
                    c1 = st.ClassDef1.classDefs.get(g, 0)
                    for h in order:
                        r = st.Class1Record[c1].Class2Record[st.ClassDef2.classDefs.get(h, 0)]; v = getattr(r.Value1, 'XAdvance', 0) if r.Value1 else 0
                        if v: out.setdefault((g, h), v)
    return [(a, b, v * k) for (a, b), v in out.items()]
def java(s):
    h = 5381; g = h
    return zlib.crc32(s.encode()) & 0x7fffffff
def build(k):
    src, nice = FONTS[k]; font = TTFont(f'{SRC}/{src}.woff2'); font.flavor = None; b = io.BytesIO(); font.recalcTimestamp = False; font.save(b); ttf = f'{F}/{nice}.ttf'; write(ttf, b.getvalue()); meta_font(ttf)
    cmap = font.getBestCmap(); names = font.getGlyphOrder(); gid = {n: i for i, n in enumerate(names)}; upm = font['head'].unitsPerEm; hh, o2 = font['hhea'], font['OS/2']; chars = [c for c in CHARS if c in cmap]
    for size in range(96, 40, -2):
        pad = round(size * .1); big = ImageFont.truetype(io.BytesIO(b.getvalue()), size * OVER, layout_engine=ImageFont.Layout.BASIC); box = []
        for c in chars: x0, y0, x1, y1 = big.getbbox(chr(c), anchor='ls'); e = x1 <= x0 or y1 <= y0; box.append((0, 0, 0, 0) if e else (int(np.floor(x0 / OVER)), int(np.floor(-y1 / OVER)), int(np.ceil(x1 / OVER)), int(np.ceil(-y0 / OVER))))
        at = pack([(q[2] - q[0], q[3] - q[1]) for q in box], pad)
        if at: break
    atlas = np.zeros((SIZE, SIZE), 'u1'); e = size / upm
    for c, q, (x, y) in zip(chars, box, at):
        w, h = q[2] - q[0], q[3] - q[1]
        if not w: continue
        W, H = (w + 2 * pad) * OVER, (h + 2 * pad) * OVER; im = Image.new('L', (W, H)); ImageDraw.Draw(im).text(((pad - q[0]) * OVER, H + (q[1] - pad) * OVER), chr(c), font=big, fill=255, anchor='ls'); m = np.asarray(im) > 127
        d = np.where(m, edt(m) - .5, .5 - edt(~m)) / OVER; d = d.reshape(H // OVER, OVER, W // OVER, OVER)[:, OVER // 2 - 1:OVER // 2 + 1, :, OVER // 2 - 1:OVER // 2 + 1].mean((1, 3)); v = np.clip(np.round(127.5 + d * 127.5 / (pad + 1)), 0, 255).astype('u1')[::-1]
        atlas[y - pad:y + h + pad, x - pad:x + w + pad] = np.maximum(atlas[y - pad:y + h + pad, x - pad:x + w + pad], v)
    adv = lambda c: font['hmtx'][cmap[c]][0] * e; cap = getattr(o2, 'sCapHeight', 0) * e or box[chars.index(72)][3]; xh = getattr(o2, 'sxHeight', 0) * e; post = font['post']; f = lambda v: num(v)
    face = dict(m_FaceIndex=0, m_FamilyName=nice.rsplit(' ', 1)[0], m_StyleName=nice.rsplit(' ', 1)[1], m_PointSize=size, m_Scale=1, m_UnitsPerEM=upm, m_LineHeight=(hh.ascent - hh.descent + hh.lineGap) * e, m_AscentLine=hh.ascent * e, m_CapLine=cap, m_MeanLine=xh, m_Baseline=0, m_DescentLine=hh.descent * e, m_SuperscriptOffset=hh.ascent * e, m_SuperscriptSize=.5, m_SubscriptOffset=hh.descent * e, m_SubscriptSize=.5, m_UnderlineOffset=post.underlinePosition * e, m_UnderlineThickness=post.underlineThickness * e, m_StrikethroughOffset=xh * .4, m_StrikethroughThickness=post.underlineThickness * e, m_TabWidth=adv(32))
    done = {}; gl = []; ch = []
    for c, q, (x, y) in zip(chars, box, at):
        g = gid[cmap[c]]; ch.append(dict(m_ElementType=1, m_Unicode=c, m_GlyphIndex=g, m_Scale=1))
        if g in done: continue
        done[g] = 1; w, h = q[2] - q[0], q[3] - q[1]; gl.append(dict(m_Index=g, m_Metrics=dict(m_Width=w, m_Height=h, m_HorizontalBearingX=q[0], m_HorizontalBearingY=q[3], m_HorizontalAdvance=adv(c)), m_GlyphRect=dict(m_X=x if w else 0, m_Y=y if w else 0, m_Width=w, m_Height=h), m_Scale=1, m_AtlasIndex=0, m_ClassDefinitionType=0))
    val = lambda v: dict(m_XPlacement=0, m_YPlacement=0, m_XAdvance=v, m_YAdvance=0); order = sorted({cmap[c] for c in chars if c < 127}); pairs = [dict(m_FirstAdjustmentRecord=dict(m_GlyphIndex=gid[a], m_GlyphValueRecord=val(v)), m_SecondAdjustmentRecord=dict(m_GlyphIndex=gid[h], m_GlyphValueRecord=val(0)), m_FeatureLookupFlags=0) for a, h, v in kerning(font, order, e) if abs(v) > .15]
    p = path(k); name = f'{nice} SDF'; tid = 28684132378477856; none = dict(m_ObjectHideFlags=0, m_CorrespondingSourceObject=NONE, m_PrefabInstance=NONE, m_PrefabAsset=NONE)
    asset = dict(**none, m_GameObject=NONE, m_Enabled=1, m_EditorHideFlags=0, m_Script=SCRIPT, m_Name=name, m_EditorClassIdentifier='', m_Version='1.1.0', m_FaceInfo=face, m_Material=Ref(2180264), m_SourceFontFileGUID=guid(ttf), m_CreationSettings=dict(sourceFontFileName='', sourceFontFileGUID=guid(ttf), faceIndex=0, pointSizeSamplingMode=0, pointSize=size, padding=pad, paddingMode=2, packingMode=0, atlasWidth=SIZE, atlasHeight=SIZE, characterSetSelectionMode=7, characterSequence='', referencedFontAssetGUID='', referencedTextAssetGUID='', fontStyle=0, fontStyleModifier=0, renderMode=4169, includeFontFeatures=1), m_SourceFontFile=NONE, m_SourceFontFilePath='', m_AtlasPopulationMode=0, InternalDynamicOS=0, m_GlyphTable=gl, m_CharacterTable=ch, m_AtlasTextures=[Ref(tid)], m_AtlasTextureIndex=0, m_IsMultiAtlasTexturesEnabled=0, m_GetFontFeatures=1, m_ClearDynamicDataOnBuild=0, m_AtlasWidth=SIZE, m_AtlasHeight=SIZE, m_AtlasPadding=pad, m_AtlasRenderMode=4169, m_UsedGlyphRects=[], m_FreeGlyphRects=[], m_FontFeatureTable=dict(m_MultipleSubstitutionRecords=[], m_LigatureSubstitutionRecords=[], m_GlyphPairAdjustmentRecords=pairs, m_MarkToBaseAdjustmentRecords=[], m_MarkToMarkAdjustmentRecords=[]), m_ShouldReimportFontFeatures=0, m_FallbackFontAssetTable=[], m_FontWeightTable=[dict(regularTypeface=NONE, italicTypeface=NONE) for _ in range(10)], fontWeights=[], normalStyle=0, normalSpacingOffset=0, boldStyle=.75, boldSpacing=7, italicStyle=35, tabSize=10)
    fl = dict(_ColorMask=15, _CullMode=0, _FaceDilate=0, _GradientScale=pad + 1, _MaskSoftnessX=0, _MaskSoftnessY=0, _OutlineSoftness=0, _OutlineWidth=0, _PerspectiveFilter=.875, _ScaleRatioA=pad / (pad + 1), _ScaleRatioB=1, _ScaleRatioC=.73125, _ScaleX=1, _ScaleY=1, _ShaderFlags=0, _Sharpness=0, _Stencil=0, _StencilComp=8, _StencilOp=0, _StencilReadMask=255, _StencilWriteMask=255, _TextureHeight=SIZE, _TextureWidth=SIZE, _UnderlayDilate=0, _UnderlayOffsetX=0, _UnderlayOffsetY=0, _UnderlaySoftness=0, _VertexOffsetX=0, _VertexOffsetY=0, _WeightBold=.75, _WeightNormal=0); cl = dict(_ClipRect=(-32767, -32767, 32767, 32767), _FaceColor=(1, 1, 1, 1), _OutlineColor=(0, 0, 0, 1), _UnderlayColor=(0, 0, 0, .5))
    m = f'''--- !u!21 &2180264
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name} Material
  m_Shader: {MOBILE}
  m_Parent: {{fileID: 0}}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 1
  m_EnableInstancingVariants: 0
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: -1
  stringTagMap: {{}}
  disabledShaderPasses: []
  m_LockedProperties: 
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
    - _MainTex:
        m_Texture: {{fileID: {tid}}}
        m_Scale: {{x: 1, y: 1}}
        m_Offset: {{x: 0, y: 0}}
    m_Ints: []
    m_Floats:
''' + ''.join(f'    - {a}: {num(v)}\n' for a, v in sorted(fl.items())) + '    m_Colors:\n' + ''.join(f'    - {a}: {col(v)}\n' for a, v in sorted(cl.items())) + '  m_BuildTextureStacks: []\n  m_AllowLocking: 1\n'
    t = f'''--- !u!28 &{tid}
Texture2D:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name} Atlas
  m_ImageContentsHash:
    serializedVersion: 2
    Hash: 00000000000000000000000000000000
  m_IsAlphaChannelOptional: 0
  serializedVersion: 4
  m_Width: {SIZE}
  m_Height: {SIZE}
  m_CompleteImageSize: {SIZE * SIZE}
  m_MipsStripped: 0
  m_TextureFormat: 1
  m_MipCount: 1
  m_IsReadable: 0
  m_IsPreProcessed: 0
  m_IgnoreMipmapLimit: 0
  m_MipmapLimitGroupName: 
  m_StreamingMipmaps: 0
  m_StreamingMipmapsPriority: 0
  m_VTOnly: 0
  m_AlphaIsTransparency: 0
  m_ImageCount: 1
  m_TextureDimension: 2
  m_TextureSettings:
    serializedVersion: 2
    m_FilterMode: 1
    m_Aniso: 1
    m_MipBias: 0
    m_WrapU: 1
    m_WrapV: 1
    m_WrapW: 1
  m_LightmapFormat: 0
  m_ColorSpace: 0
  m_PlatformBlob: 
  image data: {SIZE * SIZE}
  _typelessdata: {atlas.tobytes().hex()}
  m_StreamData:
    serializedVersion: 2
    offset: 0
    size: 0
    path: 
'''
    write(p, HEAD + m + '--- !u!114 &11400000\nMonoBehaviour:\n' + fields(asset) + t); meta_native(p, 11400000)
    material(f'{F}/{nice} Overlay.mat', OVERLAY, dict(_MainTex=Ref(tid, guid(p), 2)), fl, cl); return size, pad, len(ch), len(pairs), atlas
def essentials(src):
    """Unity's own TextMesh Pro resources (from the ugui package), minus the parts for other render pipelines."""
    out = 'Assets/TextMesh Pro'
    for d in sorted(os.listdir(src)):
        p = open(f'{src}/{d}/pathname').readline().strip()
        if any(q in p for q in ('HDRP', 'Surface', 'SSD', 'EmojiOne', 'Sprite Assets', '/Sprites')): continue
        write(p + '.meta', open(f'{src}/{d}/asset.meta', 'rb').read())
        if os.path.exists(f'{src}/{d}/asset'):
            b = open(f'{src}/{d}/asset', 'rb').read()
            if p.endswith('TMP Settings.asset'): t = b.decode(); t = t.replace('m_defaultFontAsset: {fileID: 11400000, guid: 8f586378b4e144a9851e7b34d9b748ee, type: 2}', f'm_defaultFontAsset: {ref("Label")}'); i = t.index('  m_defaultSpriteAsset:'); j = t.index('  m_defaultSpriteAssetPath'); t = t[:i] + '  m_defaultSpriteAsset: {fileID: 0}\n' + t[j:]; assert guid(path('Label')) in t; b = t.encode()
            write(p, b)
if __name__ == '__main__':
    import sys
    essentials(sys.argv[1]); prev = []
    for k in FONTS: r = build(k); print(k, r[:4]); prev.append(r[4][::-1])
    for f in ('barlow', 'oswald'): t = open(f'{SRC}/OFL-{f}.txt').read(); p = f'{F}/OFL {f.title()}.txt'; write(p, t); meta_text(p)
    if len(sys.argv) > 2: Image.fromarray(np.concatenate(prev, 1)).save(sys.argv[2])
