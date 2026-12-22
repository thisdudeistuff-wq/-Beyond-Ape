import { CollisionWorld, TriMesh } from '../physics/collision.ts';

export interface Marker { pos: [number, number, number]; yaw: number; [k: string]: unknown }
export interface ZoneDef { name: string; h: number; floor_y?: number; fog: number; fogColor: [number, number, number]; ambience: string; reverb: string; dark?: boolean; group?: string }
export interface MeshRec { k: 'lm' | 'vc' | 'em' | 'dc'; m: string; c: number; n: number; i: number; box: number[]; p: number; nr: number; uv: number; lm?: number; cl?: number; idx: number; w: number }
export interface WaterDef { x0: number; z0: number; x1: number; z1: number; y: number; kind: string; zone?: number }
export interface LevelHead {
  name: string; title: string; center: [number, number, number]; size: [number, number]; chunk: number; lmScale: number; tris: number; hasProps: boolean;
  materials: Record<string, { tex: string; tint?: [number, number, number]; rough?: number; metal?: number; uv: number }>;
  meshes: MeshRec[]; zones: Record<string, ZoneDef>; zoneGrid: { nx: number; nz: number; cell: number; o: number };
  lights: { p: [number, number, number]; z: number; c: [number, number, number]; e: number }[]; water: WaterDef[]; markers: Record<string, Marker[]>;
  probes: { nx: number; nz: number; ys: number[]; step: number; o: number }; nav: { step: number; nx: number; nz: number; o: number };
  pvs: { cell: number; nx: number; nz: number; cx: number; cz: number; stride: number; o: number }; col: { nv: number; nt: number; p: number; i: number; s: number; q: number };
}

/** A parsed .lvl file. Used by the client for everything and by the server for collision, navigation and markers. */
export class LevelData {
  readonly head: LevelHead;
  readonly buf: ArrayBuffer;
  readonly base: number;
  readonly zoneCells: Uint8Array;
  readonly nav: Uint8Array;
  readonly pvs: Uint8Array;
  readonly probes: Uint8Array;

  constructor(buf: ArrayBuffer) {
    const dv = new DataView(buf);
    if (dv.getUint32(0, true) !== 0x314c4142) throw new Error('not a level file');
    const n = dv.getUint32(4, true);
    this.head = JSON.parse(new TextDecoder().decode(new Uint8Array(buf, 8, n))) as LevelHead;
    this.buf = buf; this.base = 8 + n;
    const h = this.head;
    this.zoneCells = new Uint8Array(buf, this.base + h.zoneGrid.o, h.zoneGrid.nx * h.zoneGrid.nz);
    this.nav = new Uint8Array(buf, this.base + h.nav.o, h.nav.nx * h.nav.nz);
    this.pvs = new Uint8Array(buf, this.base + h.pvs.o, h.pvs.nx * h.pvs.nz * h.pvs.stride);
    this.probes = new Uint8Array(buf, this.base + h.probes.o, h.probes.nx * h.probes.nz * h.probes.ys.length * 18);
  }

  zoneAt(x: number, z: number): number {
    const g = this.head.zoneGrid, i = Math.floor(x / g.cell), j = Math.floor(z / g.cell);
    return i < 0 || j < 0 || i >= g.nx || j >= g.nz ? 0 : this.zoneCells[j * g.nx + i]!;
  }

  /** Floor height of a walkable cell, or NaN. */
  navHeight(x: number, z: number): number {
    const g = this.head.nav, i = Math.floor(x / g.step), j = Math.floor(z / g.step);
    if (i < 0 || j < 0 || i >= g.nx || j >= g.nz) return NaN;
    const v = this.nav[j * g.nx + i]!;
    return v ? (v - 100) / 20 : NaN;
  }

  /** Height of the lowest solid surface. Anything well below it has left the world. */
  get bottom(): number { if (this.low === null) { const c = this.head.col, p = new Float32Array(this.buf, this.base + c.p, c.nv * 3); let y = Infinity; for (let i = 1; i < p.length; i += 3) y = Math.min(y, p[i]!); this.low = y; } return this.low; }
  private low: number | null = null;

  /** Full collision, or only what blocks sight and sound. */
  collision(opaqueOnly = false): TriMesh {
    const c = this.head.col, b = this.base;
    const p = new Float32Array(this.buf, b + c.p, c.nv * 3), i = new Uint32Array(this.buf, b + c.i, c.nt * 3), s = new Uint8Array(this.buf, b + c.s, c.nt);
    if (!opaqueOnly) return new TriMesh(p, i, s);
    const q = new Uint8Array(this.buf, b + c.q, c.nt), ii: number[] = [];
    for (let t = 0; t < c.nt; t++) if (q[t]) ii.push(i[t * 3]!, i[t * 3 + 1]!, i[t * 3 + 2]!);
    return new TriMesh(p, ii);
  }

  world(): CollisionWorld { const w = new CollisionWorld(); w.statics.push(this.collision()); return w; }

  waterHeight(x: number, z: number, minDepth = 0.5): number {
    let y = -Infinity;
    for (const w of this.head.water) if (x > w.x0 && x < w.x1 && z > w.z0 && z < w.z1 && w.kind !== 'puddle') y = Math.max(y, w.y);
    void minDepth;
    return y;
  }
}
