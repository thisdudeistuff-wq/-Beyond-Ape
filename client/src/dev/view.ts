// Development viewer: ?level=yellow&shots=x,y,z,yaw,pitch;...  Exposes window.shot(i) for headless screenshots.
import * as THREE from 'three';
import { Assets } from '../render/assets.ts';
import { captureEnvironment } from '../render/env.ts';
import { LevelView } from '../render/level.ts';
import { G } from '../render/uber.ts';

const q = new URLSearchParams(location.search);
const r = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
r.setSize(innerWidth, innerHeight); r.toneMapping = THREE.ACESFilmicToneMapping; r.toneMappingExposure = Number(q.get('exp') ?? 1.0);
document.body.append(r.domElement);
const scene = new THREE.Scene(), cam = new THREE.PerspectiveCamera(Number(q.get('fov') ?? 80), innerWidth / innerHeight, 0.03, 120);
cam.rotation.order = 'YXZ';
const assets = new Assets(r);
const w = window as unknown as Record<string, unknown>;
try {
  const level = await LevelView.load(q.get('level')!, assets);
  scene.add(level.group); level.activate();
  for (const [k, v] of (q.get('pow') ?? '').split(',').filter(Boolean).map((s) => s.split(':'))) G.zonePow.value[Number(k)] = Number(v);
  const s = level.data.head.markers['spawn']?.[0]?.pos ?? [2, 0, 2];
  const e = (q.get('env') ?? `${s[0]},1.4,${s[2]}`).split(',').map(Number);
  captureEnvironment(r, scene, new THREE.Vector3(e[0], e[1], e[2]));
  w['shot'] = (spec: string) => {
    const [x, y, z, yaw, pitch, torch] = spec.split(',').map(Number) as [number, number, number, number, number, number];
    cam.position.set(x, y, z); cam.rotation.set((pitch * Math.PI) / 180, (yaw * Math.PI) / 180, 0); cam.updateMatrixWorld();
    level.cull(x, z);
    const zn = level.zone(x, z); if (zn) { G.fogColor.value.setRGB(...zn.fogColor); G.fogDensity.value = zn.fog; }
    G.flCount.value = torch ? 1 : 0;
    if (torch) { const d = new THREE.Vector3(0, 0, -1).applyEuler(cam.rotation); G.flPos.value[0]!.set(x + 0.2, y - 0.2, z, 1 / 16); G.flDir.value[0]!.set(d.x, d.y, d.z, 0.86); G.flCol.value[0]!.set(4, 3.7, 3.2, 0.95); }
    r.info.reset(); r.render(scene, cam);
    return { calls: r.info.render.calls, tris: r.info.render.triangles, chunks: level.visibleChunks, zone: zn?.name };
  };
  w['ready'] = true;
} catch (err) { w['ready'] = String((err as Error).stack ?? err); }
