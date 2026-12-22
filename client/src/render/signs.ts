import * as THREE from 'three';

const DEF: Record<string, { w: number; h: number; draw: (c: CanvasRenderingContext2D, w: number, h: number) => void }> = {};
const FONT = '"Oswald","Arial Narrow",Impact,sans-serif';
function label(bg: string, fg: string, text: string, opt: { w?: number; h?: number; size?: number; font?: string; glow?: string; spacing?: number } = {}) {
  return {
    w: opt.w ?? 768, h: opt.h ?? 128, draw: (c: CanvasRenderingContext2D, w: number, h: number) => {
      c.fillStyle = bg; c.fillRect(0, 0, w, h); c.fillStyle = fg; c.textAlign = 'center'; c.textBaseline = 'middle';
      c.font = `${opt.font ?? '700'} ${opt.size ?? h * 0.72}px ${FONT}`; if (opt.glow) { c.shadowColor = opt.glow; c.shadowBlur = h * 0.22; }
      (c as unknown as { letterSpacing: string }).letterSpacing = `${opt.spacing ?? 6}px`;
      const lines = text.split('\n'); lines.forEach((l, i) => c.fillText(l, w / 2, h * ((i + 0.5) / lines.length) + h * 0.03)); if (opt.glow) lines.forEach((l, i) => c.fillText(l, w / 2, h * ((i + 0.5) / lines.length) + h * 0.03));
    },
  };
}
DEF['exit'] = label('#0b2a14', '#b9ffd0', 'EXIT', { glow: '#4dff8a', spacing: 40 });
DEF['yellow'] = label('#1a1405', '#ffe9a0', 'THE YELLOW HALLS', { glow: '#ffbf2a', w: 1024 });
DEF['pipes'] = label('#160a05', '#ffc8a0', 'THE PIPEWORKS', { glow: '#ff6a1a', w: 1024 });
DEF['baths'] = label('#04161a', '#c8fbff', 'THE DROWNED BATHS', { glow: '#20d6e6', w: 1024 });
DEF['shop'] = label('#1c0812', '#ffd3e4', 'ODDITIES', { glow: '#ff3b86', w: 1024, h: 192, spacing: 26 });
DEF['mirror'] = label('#0d0d14', '#e6e4ff', 'LOOK AT YOU', { glow: '#8a7dff', w: 1024 });
DEF['settings'] = label('#0b1014', '#d5ecff', 'SETTINGS', { glow: '#58a9ff' });
DEF['title'] = label('#0a0c08', '#f6ecd2', 'BEYOND APE', { glow: '#e8a33a', w: 1536, h: 256, spacing: 34 });
DEF['danger'] = label('#2a0503', '#ffb8a8', 'HIGH PRESSURE', { glow: '#ff3a1c' });
DEF['control'] = label('#141005', '#ffe2a6', 'CONTROL', { glow: '#ffae2e' });
DEF['depth'] = label('#e9efe9', '#17424c', 'DEPTH 4 M', { spacing: 10 });
DEF['nodive'] = label('#e9efe9', '#8d1d14', 'NO LIFEGUARD ON DUTY', { size: 66, spacing: 4 });

const cache = new Map<string, THREE.Texture>();
export function signTexture(id: string): THREE.Texture {
  let t = cache.get(id);
  if (!t) {
    const d = DEF[id] ?? label('#111', '#fff', id.toUpperCase());
    const c = document.createElement('canvas'); c.width = d.w; c.height = d.h;
    const paint = () => { d.draw(c.getContext('2d')!, d.w, d.h); if (t) t.needsUpdate = true; };
    t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.flipY = false; t.anisotropy = 4; paint();
    void document.fonts?.ready.then(paint);
    cache.set(id, t);
  }
  return t;
}
