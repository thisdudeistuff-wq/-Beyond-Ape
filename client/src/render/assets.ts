import * as THREE from 'three';
import { GLTFLoader, type GLTF } from 'three/addons/loaders/GLTFLoader.js';
import { KTX2Loader } from 'three/addons/loaders/KTX2Loader.js';

const BASE = 'assets/';

/** One place that fetches, caches and reports progress for every downloadable asset. */
export class Assets {
  private readonly ktx: KTX2Loader;
  private readonly gltf: GLTFLoader;
  private readonly tex = new Map<string, Promise<THREE.Texture>>();
  private readonly models = new Map<string, Promise<GLTF>>();
  private readonly aniso: number;
  onProgress: (done: number, total: number) => void = () => {};
  private done = 0; private total = 0;

  constructor(renderer: THREE.WebGLRenderer) {
    this.ktx = new KTX2Loader().setTranscoderPath('basis/').detectSupport(renderer);
    this.gltf = new GLTFLoader().setKTX2Loader(this.ktx);
    this.aniso = Math.min(4, renderer.capabilities.getMaxAnisotropy());
  }

  /** Remember this, and later ask `since` how much of what was requested after it has arrived. */
  get count(): number { return this.total; }
  since(at: number): number { const n = this.total - at; return n > 0 ? Math.max(0, 1 - (this.total - this.done) / n) : 0; }

  private track<T>(p: Promise<T>): Promise<T> {
    this.total++; this.onProgress(this.done, this.total);
    return p.finally(() => { this.done++; this.onProgress(this.done, this.total); });
  }

  texture(path: string, o: { srgb?: boolean; repeat?: boolean; keep?: boolean } = {}): Promise<THREE.Texture> {
    let p = this.tex.get(path);
    if (!p) {
      p = this.track(this.ktx.loadAsync(BASE + path + '.ktx2').then((t) => {
        t.colorSpace = o.srgb ? THREE.SRGBColorSpace : THREE.NoColorSpace;
        t.wrapS = t.wrapT = o.repeat === false ? THREE.ClampToEdgeWrapping : THREE.RepeatWrapping;
        t.magFilter = THREE.LinearFilter;
        t.minFilter = (t.mipmaps?.length ?? 0) > 1 ? THREE.LinearMipmapLinearFilter : THREE.LinearFilter;
        t.anisotropy = this.aniso; t.needsUpdate = true;
        return t as THREE.Texture;
      }));
      this.tex.set(path, p);
    }
    return p;
  }

  async pbr(name: string): Promise<{ map: THREE.Texture; normalMap: THREE.Texture; ormMap: THREE.Texture }> {
    const [map, normalMap, ormMap] = await Promise.all([this.texture(name + '_c', { srgb: true }), this.texture(name + '_n'), this.texture(name + '_r')]);
    return { map, normalMap, ormMap };
  }

  model(path: string): Promise<GLTF> {
    let p = this.models.get(path);
    if (!p) { p = this.track(this.gltf.loadAsync(BASE + path + '.glb')); this.models.set(path, p); }
    return p;
  }

  binary(path: string): Promise<ArrayBuffer> {
    return this.track(fetch(BASE + path).then((r) => { if (!r.ok) throw new Error(`${path}: HTTP ${r.status}`); return r.arrayBuffer(); }));
  }

  /** Free GPU copies of everything under a prefix (called when leaving a level). */
  async release(prefix: string): Promise<void> {
    for (const [k, p] of this.tex) if (k.startsWith(prefix)) { this.tex.delete(k); (await p).dispose(); }
  }
}
