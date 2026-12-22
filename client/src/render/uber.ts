import * as THREE from 'three';

/** Uniforms shared by every lit surface; updated once per frame. */
export const MAX_ZONES = 24;
export const MAX_LIGHTS = 4;
const v4s = (n: number) => Array.from({ length: n }, () => new THREE.Vector4());
export const G = {
  lmMap: { value: null as THREE.Texture | null },
  dirMap: { value: null as THREE.Texture | null },
  lmScale: { value: 1 },
  macroMap: { value: null as THREE.Texture | null },
  envMap: { value: null as THREE.CubeTexture | null },
  envMips: { value: 6 },
  envGain: { value: 1 },
  zonePow: { value: new Float32Array(MAX_ZONES).fill(1) },
  zoneTint: { value: Array.from({ length: MAX_ZONES }, () => new THREE.Color(1, 1, 1)) },
  fogColor: { value: new THREE.Color(0.1, 0.09, 0.05) },
  fogDensity: { value: 0.02 },
  time: { value: 0 },
  flPos: { value: v4s(MAX_LIGHTS) }, // xyz, 1/range
  flDir: { value: v4s(MAX_LIGHTS) }, // xyz, cos outer
  flCol: { value: v4s(MAX_LIGHTS) }, // rgb, cos inner
  flCount: { value: 0 },
  shMap: { value: null as THREE.Texture | null },
  shMat: { value: new THREE.Matrix4() },
  shOn: { value: 0 },
  wet: { value: 0 },
};

const COMMON_VERT = /* glsl */ `
#include <common>
#include <skinning_pars_vertex>
varying vec2 vUv; varying vec3 vW; varying vec3 vN; varying vec3 vPow; varying vec4 vCol;
uniform float zonePow[${MAX_ZONES}]; uniform vec3 zoneTint[${MAX_ZONES}]; uniform vec2 uvScale;
#ifdef USE_LM
attribute vec2 lm; varying vec2 vLm;
#endif
#if defined(USE_LM) || defined(USE_VC)
attribute float zone;
#endif
#if defined(USE_VC) || defined(USE_DECAL) || defined(USE_TINTATTR)
attribute vec4 cl;
#endif
#ifdef IS_INSTANCED
attribute vec4 iAmb;
#endif
void main() {
  vec3 objectNormal = normal; vec3 transformed = position;
  #include <skinbase_vertex>
  #include <skinnormal_vertex>
  #include <skinning_vertex>
  mat4 mm = modelMatrix;
  #ifdef USE_INSTANCING
    mm = modelMatrix * instanceMatrix;
  #endif
  vec4 wp = mm * vec4(transformed, 1.0);
  vN = mat3(mm) * objectNormal;
  vW = wp.xyz; vUv = uv * uvScale; vCol = vec4(1.0); vPow = vec3(1.0);
  #ifdef USE_LM
    vLm = lm;
  #endif
  #if defined(USE_LM) || defined(USE_VC)
    int zi = int(zone + 0.5); vPow = zonePow[zi] * zoneTint[zi];
  #endif
  #if defined(USE_VC) || defined(USE_DECAL) || defined(USE_TINTATTR)
    vCol = cl;
  #endif
  gl_Position = projectionMatrix * viewMatrix * wp;
}`;

export const LIGHT_PARS = /* glsl */ `
uniform vec4 flPos[${MAX_LIGHTS}]; uniform vec4 flDir[${MAX_LIGHTS}]; uniform vec4 flCol[${MAX_LIGHTS}]; uniform int flCount;
uniform highp sampler2DShadow shMap; uniform mat4 shMat; uniform float shOn;
uniform vec3 fogColor; uniform float fogDensity; uniform float time;
float flashShadow(vec3 w, vec3 n) {
  if (shOn < 0.5) return 1.0;
  vec4 p = shMat * vec4(w + n * 0.025, 1.0); vec3 q = p.xyz / p.w;
  if (q.x < 0.0 || q.x > 1.0 || q.y < 0.0 || q.y > 1.0) return 1.0;
  vec2 t = vec2(1.0) / vec2(textureSize(shMap, 0)); float z = q.z - 0.0006;
  return 0.25 * (texture(shMap, vec3(q.xy + t * vec2(-0.6, -0.6), z)) + texture(shMap, vec3(q.xy + t * vec2(0.6, -0.6), z)) + texture(shMap, vec3(q.xy + t * vec2(-0.6, 0.6), z)) + texture(shMap, vec3(q.xy + t * vec2(0.6, 0.6), z)));
}
/* Torch beam: hot centre, soft ring, crisp-ish edge. */
vec3 torch(int i, vec3 w, out vec3 L) {
  vec3 d = flPos[i].xyz - w; float dist = length(d); L = d / max(dist, 1e-4);
  float c = dot(-L, flDir[i].xyz); float edge = smoothstep(flDir[i].w, flCol[i].w, c);
  if (edge <= 0.0) return vec3(0.0);
  float a = 1.0 - smoothstep(flCol[i].w, 1.0, c); float core = 0.55 + 0.75 * exp(-a * a * 7.0) + 0.14 * exp(-pow((a - 0.62) * 9.0, 2.0));
  float fall = max(1.0 - pow(dist * flPos[i].w, 2.0), 0.0); return flCol[i].rgb * edge * core * fall * fall / (1.05 + dist * dist * 0.19);
}
vec3 applyFog(vec3 c, vec3 w) { float d = length(w - cameraPosition); return mix(fogColor, c, exp(-d * fogDensity)); }
float hash12(vec2 p) { vec3 p3 = fract(vec3(p.xyx) * .1031); p3 += dot(p3, p3.yzx + 33.33); return fract((p3.x + p3.y) * p3.z); }
`;

const FRAG = /* glsl */ `
#include <common>
varying vec2 vUv; varying vec3 vW; varying vec3 vN; varying vec3 vPow; varying vec4 vCol;
uniform sampler2D map; uniform sampler2D normalMap; uniform sampler2D ormMap; uniform vec3 tint; uniform vec2 rm; uniform float normalAmt; uniform float opacity;
uniform sampler2D macroMap; uniform samplerCube envMap; uniform float envMips; uniform float envGain; uniform float lmScale; uniform float grime;
uniform vec3 emissive; uniform float rim;
#ifdef USE_EMAP
uniform sampler2D emissiveMap;
#endif
#ifdef USE_LM
varying vec2 vLm; uniform sampler2D lmMap; uniform sampler2D dirMap;
#endif
#ifdef USE_PROBE
uniform vec3 amb[6];
#endif
#ifdef USE_FUR
uniform float furDepth; uniform sampler2D furMap;
#endif
${LIGHT_PARS}
const vec3 B0 = vec3(0.8164966, 0.0, 0.5773503); const vec3 B1 = vec3(-0.4082483, 0.7071068, 0.5773503); const vec3 B2 = vec3(-0.4082483, -0.7071068, 0.5773503);
vec3 fres(vec3 f0, float vh) { return f0 + (1.0 - f0) * exp2((-5.55473 * vh - 6.98316) * vh); }
float ggx(float a2, float nl, float nv, float nh) { float d = nh * nh * (a2 - 1.0) + 1.0; float k = 0.5 / max(mix(2.0 * nl * nv, nl + nv, sqrt(a2)), 1e-3); return a2 / (PI * d * d) * k; }
void main() {
  vec4 tx = texture2D(map, vUv);
  #ifdef ALPHA_TEST
    if (tx.a < 0.45) discard;
  #endif
  #ifdef USE_TINTMASK
    vec3 alb = tx.rgb * mix(vec3(1.0), tint, tx.a);
  #else
    vec3 alb = tx.rgb * tint;
  #endif
  vec3 orm = texture2D(ormMap, vUv).rgb;
  float rough = clamp(orm.g + rm.x, 0.05, 1.0), metal = clamp(orm.b + rm.y, 0.0, 1.0), ao = orm.r;
  vec3 N = normalize(vN);
  #ifdef DOUBLE_SIDED
    if (!gl_FrontFacing) N = -N;
  #endif
  vec3 V = normalize(cameraPosition - vW);
  // Tangent frame from screen derivatives; V runs down the image, so the bitangent is negated.
  vec3 dx = dFdx(vW), dy = dFdy(vW); vec2 ux = dFdx(vUv), uy = dFdy(vUv);
  vec3 T = dx * uy.y - dy * ux.y, B = dx * uy.x - dy * ux.x; float s = sign(ux.x * uy.y - uy.x * ux.y + 1e-20); T *= s; B *= s;
  T -= N * dot(N, T); B -= N * dot(N, B); float lt = dot(T, T), lb = dot(B, B); T *= inversesqrt(max(lt, 1e-20)); B *= inversesqrt(max(lb, 1e-20));
  vec3 tn = texture2D(normalMap, vUv).xyz * 2.0 - 1.0; tn.xy *= normalAmt; tn = normalize(tn);
  vec3 n = (lt < 1e-18 || lb < 1e-18) ? N : normalize(T * tn.x + B * tn.y + N * tn.z);
  #ifndef NO_MACRO
    vec3 mc = texture2D(macroMap, (abs(N.y) > 0.6 ? vW.xz : vec2(vW.x + vW.z, vW.y * 0.7)) * 0.115).rgb;
    float low = abs(N.y) > 0.6 ? 0.0 : smoothstep(0.9, 0.0, fract(vW.y / 40.0) * 40.0);
    float g = clamp(mc.r * 0.75 + mc.g * 0.35 * (1.0 - abs(N.y)) + low * 0.35, 0.0, 1.0) * grime;
    alb *= mix(vec3(1.0), vec3(0.60, 0.53, 0.42), g * 0.75) * (0.90 + 0.2 * mc.b); rough = clamp(rough + (mc.b - 0.5) * 0.22 + g * 0.12, 0.05, 1.0);
  #endif
  vec3 irr; vec3 D = N; float dirn = 0.0;
  #ifdef USE_LM
    vec3 lmv = texture2D(lmMap, vLm).rgb * lmScale; vec3 r = texture2D(dirMap, vLm).rgb; float mr = max((r.x + r.y + r.z) / 3.0, 0.02);
    vec3 w = max(vec3(dot(tn, B0), dot(tn, B1), dot(tn, B2)), 0.0); w *= w; w /= max(w.x + w.y + w.z, 1e-3);
    irr = lmv * clamp(dot(r, w) / mr, 0.0, 2.4);
    vec3 dts = B0 * r.x + B1 * r.y + B2 * r.z; dirn = clamp((max(r.x, max(r.y, r.z)) - min(r.x, min(r.y, r.z))) / (mr * 1.6), 0.0, 1.0); dts = normalize(dts + vec3(0.0, 0.0, 0.02)); D = normalize(T * dts.x + B * dts.y + N * dts.z);
  #elif defined(USE_VC)
    irr = vCol.rgb * vCol.rgb * lmScale * (0.78 + 0.22 * clamp(1.0 + 2.2 * (dot(n, vec3(0.18, 0.95, 0.22)) - dot(N, vec3(0.18, 0.95, 0.22))), 0.0, 2.0)); D = vec3(0.18, 0.95, 0.22); dirn = 0.25;
  #elif defined(USE_PROBE)
    vec3 nn = n * n; irr = nn.x * (n.x > 0.0 ? amb[0] : amb[1]) + nn.y * (n.y > 0.0 ? amb[2] : amb[3]) + nn.z * (n.z > 0.0 ? amb[4] : amb[5]);
    vec3 lw = vec3(0.3, 0.6, 0.1); D = vec3(dot(amb[0] - amb[1], lw), dot(amb[2] - amb[3], lw), dot(amb[4] - amb[5], lw)); float dl = length(D); float sm = dot(amb[0] + amb[1] + amb[2] + amb[3] + amb[4] + amb[5], lw) / 6.0; dirn = clamp(dl / max(sm * 3.0, 1e-3), 0.0, 1.0); D = dl > 1e-4 ? D / dl : vec3(0.0, 1.0, 0.0);
  #else
    irr = vec3(0.6);
  #endif
  irr *= vPow;
  float lum = dot(irr, vec3(0.3, 0.59, 0.11));
  vec3 dif = alb * (1.0 - metal), f0 = mix(vec3(0.04), alb, metal); float nv = max(dot(n, V), 1e-3), a = rough * rough, a2 = max(a * a, 1e-3);
  // Widen highlights where the normal map changes faster than the pixels: no sparkle on wet floors.
  { vec3 dx = dFdx(n), dy = dFdy(n); a2 = min(1.0, a2 + min(0.5 * (dot(dx, dx) + dot(dy, dy)), 0.18)); }
  vec3 col = dif * irr * ao;
  // Specular from the dominant baked direction, then a box of reflected room scaled by local brightness.
  vec3 H = normalize(D + V); float nl = max(dot(n, D), 0.0), nh = max(dot(n, H), 0.0), vh = max(dot(V, H), 0.0);
  col += irr * dirn * min(ggx(max(a2, 0.02), nl, nv, nh), 12.0) * nl * fres(f0, vh) * 1.6 * ao;
  vec3 R = reflect(-V, n); vec3 env = textureLod(envMap, R, rough * envMips).rgb * envGain; vec3 F = fres(f0, nv) * (1.0 - rough * 0.75);
  col += env * F * clamp(lum * 1.6, 0.0, 1.4) * ao;
  for (int i = 0; i < ${MAX_LIGHTS}; i++) {
    if (i >= flCount) break;
    vec3 L; vec3 e = torch(i, vW, L); if (e.r + e.g + e.b < 1e-4) continue;
    if (i == 0) e *= flashShadow(vW, N);
    float l = max(dot(n, L), 0.0); vec3 h = normalize(L + V); col += e * l * (dif + min(ggx(a2, l, nv, max(dot(n, h), 0.0)), 8.0) * fres(f0, max(dot(V, h), 0.0)) * PI);
  }
  if (rim > 0.0) col += rim * irr * pow(1.0 - nv, 3.0) * (0.5 + 0.5 * alb);
  #ifdef USE_EMAP
    col += emissive * texture2D(emissiveMap, vUv).rgb;
  #else
    col += emissive;
  #endif
  float al = opacity;
  #ifdef USE_DECAL
    al *= tx.a * vCol.a;
  #endif
  #ifdef USE_ALPHA
    al *= tx.a;
  #endif
  col = applyFog(col, vW);
  gl_FragColor = vec4(col, al);
  #include <tonemapping_fragment>
  #include <colorspace_fragment>
  gl_FragColor.rgb += (hash12(gl_FragCoord.xy + fract(time) * 61.0) - 0.5) / 255.0;
}`;

export interface UberOpts {
  mode: 'lm' | 'vc' | 'probe';
  map: THREE.Texture; normalMap: THREE.Texture; ormMap: THREE.Texture;
  tint?: THREE.ColorRepresentation | [number, number, number]; rough?: number; metal?: number; normal?: number; grime?: number; uvScale?: [number, number];
  decal?: boolean; alphaTest?: boolean; doubleSided?: boolean; macro?: boolean; emissive?: THREE.ColorRepresentation; emissiveMap?: THREE.Texture; rim?: number; opacity?: number; tintMask?: boolean; alpha?: boolean;
}

export type Ambient = THREE.Vector3[];
export const newAmbient = (): Ambient => Array.from({ length: 6 }, () => new THREE.Vector3(0.3, 0.3, 0.3));

export function uber(o: UberOpts, ambient?: Ambient): THREE.ShaderMaterial {
  const defines: Record<string, string> = {};
  if (o.mode === 'lm') defines['USE_LM'] = ''; if (o.mode === 'vc') defines['USE_VC'] = ''; if (o.mode === 'probe') defines['USE_PROBE'] = '';
  if (o.decal) defines['USE_DECAL'] = ''; if (o.alphaTest) defines['ALPHA_TEST'] = ''; if (o.doubleSided) defines['DOUBLE_SIDED'] = ''; if (o.emissiveMap) defines['USE_EMAP'] = '';
  if (o.tintMask) defines['USE_TINTMASK'] = ''; if (o.alpha) defines['USE_ALPHA'] = '';
  if (o.macro === false || o.mode === 'probe') defines['NO_MACRO'] = '';
  const t = o.tint ?? [1, 1, 1];
  const m = new THREE.ShaderMaterial({
    vertexShader: COMMON_VERT, fragmentShader: FRAG, defines,
    side: o.doubleSided ? THREE.DoubleSide : THREE.FrontSide, transparent: !!o.decal || !!o.alpha || (o.opacity ?? 1) < 1, depthWrite: !o.decal && !o.alpha,
    uniforms: {
      ...G, map: { value: o.map }, normalMap: { value: o.normalMap }, ormMap: { value: o.ormMap },
      tint: { value: Array.isArray(t) ? new THREE.Color().setRGB(t[0], t[1], t[2]) : new THREE.Color(t) }, rm: { value: new THREE.Vector2(o.rough ?? 0, o.metal ?? 0) },
      normalAmt: { value: o.normal ?? 1 }, grime: { value: o.grime ?? 0.8 }, uvScale: { value: new THREE.Vector2(...(o.uvScale ?? [1, 1])) }, opacity: { value: o.opacity ?? 1 },
      emissive: { value: new THREE.Color(o.emissive ?? 0) }, emissiveMap: { value: o.emissiveMap ?? null }, rim: { value: o.rim ?? 0 }, amb: { value: ambient ?? newAmbient() },
    },
  });
  if (o.decal || o.alpha) { m.polygonOffset = true; m.polygonOffsetFactor = -1; m.polygonOffsetUnits = -4; }
  return m;
}

/** Self-lit panels: fluorescent lenses, screens, signs. Vertex alpha carries strength. */
export function emissiveMaterial(map: THREE.Texture | null, kind: 'panel' | 'crt' | 'plain'): THREE.ShaderMaterial {
  return new THREE.ShaderMaterial({
    defines: { USE_VC: '', ['K_' + kind.toUpperCase()]: '', ...(map ? { HAS_MAP: '' } : {}) },
    vertexShader: COMMON_VERT,
    fragmentShader: /* glsl */ `
#include <common>
varying vec2 vUv; varying vec3 vW; varying vec3 vN; varying vec3 vPow; varying vec4 vCol; uniform sampler2D map;
${LIGHT_PARS}
void main() {
  vec3 c = vCol.rgb * vCol.a * 8.0; vec3 p = max(vPow, vec3(0.012));
  #ifdef HAS_MAP
    c *= texture2D(map, vUv).rgb;
  #endif
  #ifdef K_PANEL
    vec2 q = vUv; float tube = exp(-pow((q.y - 0.28) * 7.5, 2.0)) + exp(-pow((q.y - 0.72) * 7.5, 2.0)); vec2 pr = abs(fract(q * vec2(56.0, 28.0)) - 0.5); float ends = smoothstep(0.0, 0.07, q.x) * smoothstep(1.0, 0.93, q.x);
    c *= (0.62 + 0.75 * tube * mix(0.55, 1.0, ends)) * (0.86 + 0.30 * (pr.x + pr.y)) * 2.1;
  #endif
  #ifdef K_CRT
    vec2 q = vUv; float nz = hash12(floor(q * vec2(150.0, 110.0)) + floor(time * 24.0)); float roll = smoothstep(0.0, 0.18, abs(fract(q.y + time * 0.13) - 0.5)); vec2 e = q * (1.0 - q); c *= (0.25 + 0.95 * nz) * (0.75 + 0.25 * sin(q.y * 640.0)) * mix(0.55, 1.0, roll) * pow(clamp(16.0 * e.x * e.y, 0.0, 1.0), 0.35) * 0.8; p = max(p, vec3(0.6));
  #endif
  c = applyFog(c * p, vW); gl_FragColor = vec4(c, 1.0);
  #include <tonemapping_fragment>
  #include <colorspace_fragment>
}`,
    uniforms: { ...G, map: { value: map }, uvScale: { value: new THREE.Vector2(1, 1) } },
  });
}
