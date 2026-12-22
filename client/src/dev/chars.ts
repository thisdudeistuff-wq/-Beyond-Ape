// Development viewer for characters: ?char=ape  window.shot("yaw,pitch,dist,ty[,lod]")
import * as THREE from 'three';
import { Assets } from '../render/assets.ts';
import { MeshAsset, Rig } from '../render/mesh.ts';
import { G } from '../render/uber.ts';

const q = new URLSearchParams(location.search), r = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
r.setSize(innerWidth, innerHeight); r.toneMapping = THREE.ACESFilmicToneMapping; r.toneMappingExposure = Number(q.get('exp') ?? 1.1); document.body.append(r.domElement);
const scene = new THREE.Scene(), cam = new THREE.PerspectiveCamera(32, innerWidth / innerHeight, 0.02, 50), w = window as unknown as Record<string, unknown>;
scene.background = new THREE.Color(0x15171a);
try {
  const a = new Assets(r), m = await MeshAsset.load(q.get('char')!, a), rig = new Rig(m, { rim: 0.5, ...(q.get('tint') ? { tint: q.get('tint')!, tintMask: true } : {}) }).addTo(scene); rig.update();
  const env = new THREE.WebGLCubeRenderTarget(64, { type: THREE.HalfFloatType, generateMipmaps: true, minFilter: THREE.LinearMipmapLinearFilter }), es = new THREE.Scene(); es.background = new THREE.Color(0x26282c);
  for (const [x, y, z, s, c] of [[3, 4, -2, 2, 0xffffff], [-4, 2, 1, 1.4, 0x86a8d8], [0, -3, 0, 5, 0x1a1612]] as const) { const b = new THREE.Mesh(new THREE.SphereGeometry(s, 16, 12), new THREE.MeshBasicMaterial({ color: new THREE.Color(c).multiplyScalar(1.6) })); b.position.set(x, y, z); es.add(b); }
  new THREE.CubeCamera(0.1, 30, env).update(r, es); G.envMap.value = env.texture; G.envMips.value = 5; G.fogDensity.value = 0;
  [[0.75, 0.70, 0.62], [0.16, 0.20, 0.28], [1.15, 1.12, 1.05], [0.10, 0.08, 0.07], [0.20, 0.24, 0.32], [0.62, 0.58, 0.52]].forEach((c, i) => rig.amb[i]!.set(c[0]!, c[1]!, c[2]!));
  w['shot'] = (s: string) => { const [a0, grp, ox] = s.split('|') as [string, string?, string?], [yaw, pitch, dist, ty, lod] = a0.split(',').map(Number) as [number, number, number, number, number]; rig.setLod(lod || 0); for (const [g, me] of Object.entries(rig.meshes)) me.visible = !grp || grp.split('+').includes(g); rig.root.position.x = Number(ox ?? 0); rig.update(); const y = (yaw * Math.PI) / 180, p = (pitch * Math.PI) / 180; cam.position.set(Math.sin(y) * Math.cos(p) * dist, ty + Math.sin(p) * dist, -Math.cos(y) * Math.cos(p) * dist); cam.lookAt(0, ty, 0); cam.updateMatrixWorld(); r.render(scene, cam); return { tris: r.info.render.triangles }; };
  w['ready'] = true;
} catch (err) { w['ready'] = String((err as Error).stack ?? err); }
