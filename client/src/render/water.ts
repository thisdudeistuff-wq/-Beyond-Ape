import * as THREE from 'three';
import type { LevelData } from '../../../shared/level/format.ts';
import { G, LIGHT_PARS, MAX_ZONES } from './uber.ts';

/** Animated water: travelling ripples, Fresnel sky reflection, depth tint and torch glints. */
export function waterMaterial(kind: string, level: LevelData): THREE.ShaderMaterial {
  const still = kind === 'puddle', dark = kind === 'dark';
  const light = averageLight(level);
  return new THREE.ShaderMaterial({
    transparent: true, depthWrite: false, side: THREE.DoubleSide,
    uniforms: {
      ...G, shallow: { value: new THREE.Color(still ? 0x3a3216 : dark ? 0x05161a : 0x35a7a4) }, deep: { value: new THREE.Color(still ? 0x14110a : dark ? 0x010607 : 0x07444c) },
      amp: { value: still ? 0.25 : dark ? 0.7 : 1 }, base: { value: still ? 0.32 : dark ? 0.8 : 0.42 }, lit: { value: light }, splash: { value: Array.from({ length: 8 }, () => new THREE.Vector4(0, 0, -99, 0)) },
    },
    vertexShader: `varying vec3 vW; void main(){ vec4 w = modelMatrix * vec4(position,1.0); vW = w.xyz; gl_Position = projectionMatrix * viewMatrix * w; }`,
    fragmentShader: /* glsl */ `
#include <common>
varying vec3 vW; uniform samplerCube envMap; uniform float envMips; uniform float envGain; uniform vec3 shallow, deep, lit; uniform float amp, base; uniform vec4 splash[8]; uniform float zonePow[${MAX_ZONES}];
${LIGHT_PARS}
vec2 wave(vec2 p, vec2 d, float f, float s, float a) { float t = dot(p, d) * f + time * s; return d * cos(t) * a * f; }
void main() {
  vec2 p = vW.xz; vec2 q = p + 0.35 * vec2(sin(p.y * 0.9 + time * 0.31), cos(p.x * 0.8 - time * 0.27));
  vec2 g = wave(q, normalize(vec2(1.0, 0.35)), 2.1, 1.1, 0.010) + wave(q, normalize(vec2(-0.6, 1.0)), 3.4, 1.5, 0.0065) + wave(q, normalize(vec2(0.3, -1.0)), 6.2, 2.2, 0.0032) + wave(q * 1.03, normalize(vec2(-1.0, -0.4)), 11.0, 3.1, 0.0016) + wave(q, normalize(vec2(0.8, 0.7)), 19.0, 4.2, 0.0007);
  g *= amp;
  for (int i = 0; i < 8; i++) { float age = time - splash[i].z; if (age > 3.0) continue; vec2 r = p - splash[i].xy; float d = length(r); float ph = d * 16.0 - age * 26.0; float env = exp(-pow((d - age * 1.6) * 2.4, 2.0)) * exp(-age * 1.4) * splash[i].w; g += r / max(d, 0.05) * cos(ph) * env * 0.55; }
  vec3 n = normalize(vec3(-g.x, 1.0, -g.y)); vec3 V = cameraPosition - vW; float dist = length(V); V /= dist; float under = step(V.y, 0.0); if (under > 0.5) n = -n;
  float nv = clamp(dot(n, V), 0.0, 1.0); float F = 0.02 + 0.98 * pow(1.0 - nv, 5.0); vec3 R = reflect(-V, n);
  vec3 env = textureLod(envMap, R, 0.6).rgb * envGain; vec3 body = mix(shallow, deep, clamp(nv * 0.75 + 0.15, 0.0, 1.0)) * lit;
  float caust = pow(clamp(0.5 + 9.0 * (g.x + g.y), 0.0, 1.5), 3.0); body *= 0.85 + 0.35 * caust;
  vec3 c = mix(body, env, clamp(F * 1.15, 0.0, 1.0)); float a = mix(base, 1.0, clamp(F * 1.4, 0.0, 1.0));
  for (int i = 0; i < 4; i++) { if (i >= flCount) break; vec3 L; vec3 e = torch(i, vW, L); vec3 h = normalize(L + V); float s = pow(max(dot(n, h), 0.0), 420.0) * 26.0; c += e * (s + 0.05 * shallow); a = clamp(a + dot(e, vec3(0.33)) * s * 0.2, 0.0, 1.0); }
  if (under > 0.5) { c = mix(env, shallow * lit, 0.5) * 1.1; a = 0.8; }
  gl_FragColor = vec4(applyFog(c, vW), a);
  #include <tonemapping_fragment>
  #include <colorspace_fragment>
}`,
  });
}
function averageLight(l: LevelData): THREE.Vector3 {
  const v = new THREE.Vector3(); const D = l.probes; let n = 0;
  for (let i = 0; i + 17 < D.length; i += 18 * 7) { const a = D[i + 6]! / 255, b = D[i + 7]! / 255, c = D[i + 8]! / 255; if (a + b + c < 0.02) continue; v.x += a * a; v.y += b * b; v.z += c * c; n++; }
  return v.multiplyScalar(l.head.lmScale / Math.max(n, 1));
}
