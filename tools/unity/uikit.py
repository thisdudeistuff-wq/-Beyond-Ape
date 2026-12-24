"""A small layout kit for Unity UI. Everything is placed in panel pixels from the top left corner; it comes out as ordinary
RectTransforms, Images, TextMeshPro texts, Buttons, Sliders and Toggles on a world-space Canvas."""
import numpy as np
from ub import *
from ub import Node as _N
import fonts as FT
import pieces as PC

GROUND, CARD, LINE, TEXT, DIM, ACCENT, INK, GOOD, BAD, INFO, CHOSEN, EMPTY, FAINT, OFF, AMBER = '12130f 1d1e18 3a3a2d f3efdf a9a58f f0c430 17160d 7fd08a f0674a 7fc4d8 2a2817 15160f 45443a 2b2c23 ff9d1e'.split()
MAPS = ['f0c430', 'ff7a33', '63d8ea', '8fd06a']      # and the Sanctuary
ALL_TEXT = set()                     # every character the screens use, for the font check
def rgba(h, a=1.0):
    if not isinstance(h, str): return C(tuple(h) + ((a,) if len(h) == 3 else ()))
    h = h.lstrip('#'); return C([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)] + [a if len(h) == 6 else int(h[6:], 16) / 255])
CAP = dict(Head=.405, Label=.35, Body=.35); ASC = dict(Head=1.193, Label=1.0, Body=1.0); LINEH = dict(Head=1.482, Label=1.2, Body=1.2)
STYLE = dict(plain=0, main=1, danger=2, card=3, tube=4); FACE = [OFF, ACCENT, '3a1d15', CARD, 'ffb93812']; EDGE = ['4c4c3b', 'ffe07a', '7a3a29', LINE, '5a3c14']; INKS = [TEXT, INK, 'ffb09e', TEXT, 'd59a3a']
NAV = dict(m_Mode=0, m_WrapAround=0, m_SelectOnUp=None, m_SelectOnDown=None, m_SelectOnLeft=None, m_SelectOnRight=None)

class Ui:
    """One panel. `with ui.group(...)` nests; coordinates stay in the panel's own pixels."""
    def __init__(s, name, px, metres, script=None, order=0, over=False, layer=None, bg=GROUND, bga=1.0, r=26, rim=True, press=True, node=None, gap=None):
        s.w, s.h = px; s.over = over; s.root = node or Node(name, scale=metres / px[0], layer=layer, rect=(0, 0, *px)); s.root.abs = (0, 0); s.at = s.root; s.stack = []
        s.canvas = s.root.comp('Canvas', m_SortingOrder=order)
        if press: s.root.comp('GraphicRaycaster', m_IgnoreReversedGraphics=1); s.root.comp('TrackedDeviceGraphicRaycaster', m_IgnoreReversedGraphics=1)
        s.script = s.root.comp(script) if script else None
        if bg:
            s.box(0, 0, s.w, s.h, bg, r, a=bga, name='Back', ray=press)
            if rim: s.edge(3, 3, s.w - 6, s.h - 6, LINE, r - 2, name='Rim')
    # ---- containers
    def node(s, name, x, y, w, h, **k):
        a = s.at.abs; n = s.at.node(name, rect=(x - a[0], y - a[1], w, h), **k); n.abs = (x, y); return n
    def group(s, name, x=0, y=0, w=None, h=None, active=True): return _In(s, s.node(name, x, y, s.w if w is None else w, s.h if h is None else h, active=active))
    def inside(s, node): return _In(s, node)
    # ---- pictures
    def graphic(s, n, **f):
        n.comp('CanvasRenderer')
        if s.over: f['m_Material'] = OVER
        return n.comp('Image', m_RaycastTarget=f.pop('ray', 0), **f)
    def sliced(s, n, sprite, r, color, fill=1, **f): return s.graphic(n, m_Sprite=PC.icon(sprite), m_Type=1, m_FillCenter=fill, m_PixelsPerUnitMultiplier=round(32 / r, 4), m_Color=color, **f)
    def box(s, x, y, w, h, fill, r=12, stroke=None, a=1.0, name='Box', ray=0):
        """A filled rounded box; returns its Image. With `stroke`, the Image of the line round it is `.line`."""
        r = min(r, w / 2, h / 2); n = s.node(name, x, y, w, h); q = s.sliced(n, 'box', r, rgba(fill, a), ray=ray) if r else s.graphic(n, m_Sprite=PC.icon('white'), m_Color=rgba(fill, a), ray=ray); q.line = None
        if stroke: q.line = s.rim(n, stroke, r)
        return q
    def rim(s, n, color, r=12): e = n.node('Edge', rect=(0, 0, *n.rect[2:])); e.abs = getattr(n, 'abs', (0, 0)); stretch(e); return s.sliced(e, 'edge' if r <= 16 else 'edge_thin', r, rgba(color), 0)
    def edge(s, x, y, w, h, color, r, name='Edge'): return s.sliced(s.node(name, x, y, w, h), 'edge' if r <= 16 else 'edge_thin', min(r, h / 2), rgba(color), 0)
    def icon(s, k, cx, cy, size, color, name=None, a=1.0):
        d = size * 25.6 / 24; return s.graphic(s.node(name or 'Icon', cx - d / 2, cy - d / 2, d, d), m_Sprite=PC.icon(('' if k.startswith('shape') else 'icon_') + k), m_PreserveAspect=1, m_Color=rgba(color, a))
    def picture(s, k, x, y, w, h, name='Picture', a=1.0): return s.graphic(s.node(name, x, y, w, h), m_Sprite=PC.picture(k) if k else None, m_PreserveAspect=1, m_Color=rgba('ffffff', a))
    # ---- words
    def words(s, n, t, size, color=TEXT, kind='Label', align='left', space=None, fit=None, wrap=False, lead=None, dots=False, rich=False, top=False, middle=False):
        ALL_TEXT.update(t); space = (1 if kind == 'Head' else 0) if space is None else space; c = rgba(color); b = [int(round(max(0, min(1, v)) * 255)) for v in c]; n.comp('CanvasRenderer')
        f = dict(m_text=t, m_fontAsset=FT.ref(kind), m_sharedMaterial=FT.matref(kind, s.over), m_fontColor=c, m_fontColor32=dict(serializedVersion=2, rgba=b[0] | b[1] << 8 | b[2] << 16 | b[3] << 24), m_fontSize=size, m_fontSizeBase=size, m_HorizontalAlignment=dict(left=1, center=2, right=4)[align], m_VerticalAlignment=256 if top else 512 if middle else 8192,
                 m_characterSpacing=round(space / size * 100, 3), m_TextWrappingMode=1 if wrap else 0, m_overflowMode=1 if dots else 0, m_RaycastTarget=0, m_isRichText=int(rich), m_enableKerning=1)
        if fit: f.update(m_enableAutoSizing=1, m_fontSizeMin=round(size * fit, 1), m_fontSizeMax=size)
        if wrap: f['m_lineSpacing'] = round(((lead or size * 1.36) / size - LINEH[kind]) * 100, 2)
        n.kind, n.text = kind, True; return n.comp('TextMeshProUGUI', **f)
    def text(s, t, x, y, size, color=TEXT, kind='Label', align='left', max=None, fit=None, name=None, **k):
        """One line whose capitals are centred on y."""
        w = max or (s.w - x - 8 if align == 'left' else x - 8 if align == 'right' else 2 * min(x, s.w - x) - 16); h = size * 1.5
        return s.words(s.node(name or (t[:24].strip() or 'Text'), x if align == 'left' else x - w if align == 'right' else x - w / 2, y - h / 2, w, h), t, size, color, kind, align, dots=bool(max) and not fit, fit=fit, **k)
    def wrap(s, t, x, y, w, size, color=DIM, lead=None, kind='Body', align='left', lines=9, name=None, rich=False):
        """Wrapped text; y is the middle of the first line's capitals."""
        lead = lead or size * 1.36; top = y - (ASC[kind] - CAP[kind]) * size; h = lead * lines + size * .1
        return s.words(s.node(name or (t[:24].strip() or 'Text'), x if align == 'left' else x - w / 2, top, w, h), t, size, color, kind, align, wrap=True, lead=lead, dots=True, top=True, rich=rich)
    # ---- things to press
    def button(s, label, x, y, w, h, kind='plain', size=None, icon=None, sub=None, name=None, silent=0, r=12, keep=False, active=True):
        """A UiButton. `keep`: make room for an icon that a script switches on later."""
        k = STYLE[kind]; size = size or min(38, h * .46); n = s.node(name or label or (icon or 'Button').title(), x, y, w, h, active=active); face = s.sliced(n, 'box', min(r, h / 2), rgba(FACE[k]), ray=1); line = s.rim(n, EDGE[k], r)
        b = n.comp('Button', m_Transition=0, m_TargetGraphic=face, m_Navigation=dict(NAV)); u = n.comp('UiButton', button=b, face=face, edge=line, style=k, silent=silent); cy = y + h / 2 - (size * .36 if sub is not None else 0)
        with s.inside(n):
            if icon or keep:
                if label or keep:
                    row = s.node('Content', x + 8, cy - size * .75, w - 16, size * 1.5); u.row = row; row.comp('HorizontalLayoutGroup', m_Spacing=round(size * .3, 1), m_ChildAlignment=4, m_ChildControlWidth=1, m_ChildControlHeight=1, m_ChildForceExpandWidth=0, m_ChildForceExpandHeight=0)
                    with s.inside(row):
                        q = s.icon(icon or 'check', row.abs[0] + size / 2, cy, size, INKS[k]); d = q.node.rect[2]; q.node.active = bool(icon); q.node.comp('LayoutElement', m_MinWidth=d, m_MinHeight=d, m_PreferredWidth=d, m_PreferredHeight=d); u.set(icon=q, label=s.text(label, row.abs[0], cy, size, INKS[k], align='left', name='Label', max=w - 16))
                else: u.set(icon=s.icon(icon, x + w / 2, cy, size, INKS[k]))
            elif label: u.set(label=s.text(label, x + w / 2, cy, size, INKS[k], align='center', max=w - 12, name='Label'))
            if sub is not None: u.set(sub=s.text(sub, x + w / 2, y + h / 2 + size * .62, size * .62, INKS[k], align='center', max=w - 14, name='Sub'))
        return u
    def card(s, name, x, y, w, h, r=16):
        n = s.node(name, x, y, w, h); face = s.sliced(n, 'box', r, rgba(CARD), ray=1); line = s.rim(n, LINE, r); b = n.comp('Button', m_Transition=0, m_TargetGraphic=face, m_Navigation=dict(NAV)); return n.comp('UiButton', button=b, face=face, edge=line, style=3)
    def choice(s, labels, X, y, W, h=54, size=28, gap=8): w = W / len(labels); return dict(options=[s.button(l, X + i * w, y, w - gap, h, size=size) for i, l in enumerate(labels)])
    def row(s, label, x, y, w, labels, name=None):
        """Label on the left, choices on the right."""
        with s.group(name or label, x, y - 32, w, 64) as g: s.text(label, x, y, 34, max=w * .41); c = s.choice(labels, x + w * .42, y - 27, w * .58)
        return g, c
    def slide(s, label, x, y, w, name=None):
        with s.group(name or label, x, y - 32, w, 64) as g:
            s.text(label, x, y, 34, max=w * .4); X, W = x + w * .42, w * .46; n = s.node('Slider', X, y - 32, W, 64)
            with s.inside(n):
                rail = s.box(X, y - 8, W, 16, OFF, 8, '4c4c3b', name='Rail', ray=1); rail.set(m_RaycastPadding=(-24, -24, -24, -24)); R = rail.node; fill = R.node('Fill', rect=(0, 0, W, 16)); fill.ui.update(m_AnchorMin=(0, 0), m_AnchorMax=(.5, 1), m_AnchoredPosition=(0, 0), m_SizeDelta=(0, 0), m_Pivot=(0, .5)); s.sliced(fill, 'box', 8, rgba(ACCENT)); hand = R.node('Handle', rect=(0, 0, 38, 38)); hand.ui.update(m_AnchorMin=(.5, 0), m_AnchorMax=(.5, 1), m_AnchoredPosition=(0, 0), m_SizeDelta=(38, 22), m_Pivot=(.5, .5)); hg = s.sliced(hand, 'box', 19, rgba(TEXT), ray=1)
            sl = n.comp('Slider', m_Transition=0, m_TargetGraphic=hg, m_Navigation=dict(NAV), m_FillRect=fill, m_HandleRect=hand, m_MinValue=0, m_MaxValue=1, m_Value=.5); v = s.text('50%', x + w, y, 30, DIM, align='right', max=w * .11, fit=.6, name='Value')
        return dict(row=g, slider=sl, value=v)
    def switch(s, label, x, y, w, sub=None, name=None):
        with s.group(name or label, x, y - 32, w, 64):
            s.text(label, x, y - (12 if sub is not None else 0), 34, max=w - 120); u = s.text(sub, x, y + 20, 23, DIM, 'Body', max=w - 120, name='Sub') if sub is not None else None; X = x + w - 96; track = s.box(X, y - 25, 96, 50, OFF, 25, '4c4c3b', name='Switch', ray=1); track.set(m_RaycastPadding=(-10, -7, -10, -7)); n = track.node; knob = n.node('Knob', rect=(0, 0, 34, 34)); knob.ui.update(m_AnchorMin=(.26, .5), m_AnchorMax=(.26, .5), m_AnchoredPosition=(0, 0), m_SizeDelta=(34, 34), m_Pivot=(.5, .5)); s.sliced(knob, 'box', 17, rgba(DIM))
            t = n.comp('Toggle', m_Transition=0, m_TargetGraphic=track, m_Navigation=dict(NAV), m_IsOn=0, toggleTransition=0)
        return dict(toggle=t, track=track, knob=knob, sub=u)
    def bar(s, x, y, w, h, back, fill, stroke=None, name='Bar', at=.5):
        """A progress bar; returns the RectTransform whose anchorMax.x is the amount."""
        b = s.box(x, y, w, h, back, h / 2, stroke, name=name); return s.part(b.node, fill, h / 2, at)
    def part(s, rail, fill, r, at, name='Fill'): n = rail.node(name, rect=(0, 0, *rail.rect[2:])); stretch(n, (at, 1)); s.sliced(n, 'box', r, rgba(fill)); return n
def stretch(n, hi=(1, 1), pad=(0, 0, 0, 0)): n.ui.update(m_AnchorMin=(0, 0), m_AnchorMax=hi, m_AnchoredPosition=(0, 0), m_SizeDelta=(0, 0), m_Pivot=(.5, .5)); return n
class _In:
    def __init__(s, ui, node): s.ui, s.n = ui, node
    def __enter__(s): s.ui.stack.append(s.ui.at); s.ui.at = s.n; return s.n
    def __exit__(s, *a): s.ui.at = s.ui.stack.pop()
OVER = mat(PC.M + '/UI/Overlay.mat')
