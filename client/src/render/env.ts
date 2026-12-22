import * as THREE from 'three';
import { G } from './uber.ts';

let rt: THREE.WebGLCubeRenderTarget | null = null;
/** Capture the room around a point into a small mip-mapped cube used for glossy reflections. */
export function captureEnvironment(r: THREE.WebGLRenderer, scene: THREE.Scene, at: THREE.Vector3, size = 128): void {
  const old = rt;
  rt = new THREE.WebGLCubeRenderTarget(size, { type: THREE.HalfFloatType, generateMipmaps: true, minFilter: THREE.LinearMipmapLinearFilter });
  const cam = new THREE.CubeCamera(0.05, 80, rt);
  cam.position.copy(at); cam.updateMatrixWorld();
  const xr = r.xr.enabled; r.xr.enabled = false;
  G.envGain.value = 0;
  cam.update(r, scene);
  r.xr.enabled = xr;
  G.envMap.value = rt.texture; G.envMips.value = Math.log2(size) - 1; G.envGain.value = 1;
  old?.dispose();
}
