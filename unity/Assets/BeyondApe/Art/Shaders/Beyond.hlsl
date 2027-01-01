// Shared by every Beyond Ape shader: fog, film tone curve, torch beams, glossy reflections.
#ifndef BEYOND_INCLUDED
#define BEYOND_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// ---- set once per frame by Level and Atmosphere. All zero means "full light, no fog", so materials also look right outside a map.
float4 _ZoneDim[24];        // rgb: how far each room's light is below full strength
float4 _AirColor;           // rgb: fog colour, a: density
float _ExposureOffset;      // brightness setting, relative to 1
float _ProbeCapture;        // 1 while the reflection probe is being rendered
float4 _DarkX, _DarkY, _DarkZ, _DarkI, _DarkA; // four moving pools of darkness, one per column: centre, 1 / radius squared, how much light each swallows
float4 _Mist;               // x: how much thicker the air is at the floor, y: floor height, z: how fast that fades going up, w: how much paler it is
float _TvFace;              // 0 to 1: something looks out of every television

half3 ZoneLight(float zone) { return half3(1.0 - _ZoneDim[(int)(zone + 0.5)].rgb); }

/// What little light a clear night leaves everywhere, so that no shadow outdoors is quite black.
float4 _Night;
/// What the pools of darkness leave of the light at a point. Dying lamps, monsters and worse things use these.
half Gloom(float3 p)
{
    [branch] if (dot(_DarkA, 1.0) < 1e-4) return 1.0; // mostly there are none
    float4 x = _DarkX - p.x, y = _DarkY - p.y, z = _DarkZ - p.z; half4 k = half4(saturate(1.0 - (x * x + y * y + z * z) * _DarkI));
    return 1.0 - saturate(dot(k * k * (3.0 - 2.0 * k), half4(_DarkA)));
}

float Hash12(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }

// Headsets do sums on short numbers (half) twice as fast as on long ones (float). Colours, directions and shares are short everywhere below; places, texture
// coordinates and anything that is squared until it is tiny stay long, or are written so that a short number is enough.

// Your own lamp in the air: where it is (w: 1 while it shines), where it points (w: cosine of its edge) and how much light the air gives back.
float4 _TorchAt, _TorchWay, _TorchTint;
/// What the air gives back of your own lamp: more the deeper you look into the beam, and never quite even. A wall that is too far away ends in this and not in black.
half3 Haze(float3 positionWS, half thick)
{
    float3 eye = GetCameraPositionWS(), v = positionWS - eye; float far = max(length(v), 1e-3); v /= far;
    float3 p = eye + v * min(far, 2.6), d = p - _TorchAt.xyz; half c = half(dot(d * rsqrt(max(dot(d, d), 1e-4)), _TorchWay.xyz)), k = smoothstep(half(_TorchWay.w), 1.0, c);
    float t = _Time.y; half wisp = half(0.84 + 0.16 * sin(dot(p, float3(2.3, 3.1, 1.7)) + t * 0.55) + 0.14 * sin(dot(p, float3(-3.7, 2.2, 4.1)) - t * 0.38));
    return half3(_TorchTint.rgb) * (k * k * k * wisp * (1.0 - half(exp(-far * (0.06 + 0.9 * thick)))) * min(0.35 + 6.0 * thick, 1.2));
}
/// The air, with mist lying on the floor.
half3 AddFog(half3 c, float3 positionWS)
{
    half low = half(exp2(-max(positionWS.y - _Mist.y, 0.0) * _Mist.z)), away = half(distance(positionWS, GetCameraPositionWS()) * _AirColor.a), left = exp(-away * (1.0 + half(_Mist.x) * low));
    half3 o = lerp(half3(_AirColor.rgb) * (1.0 + half(_Mist.w) * low), c, left);
    [branch] if (_TorchAt.w > 0.5 && _ProbeCapture < 0.5) o += Haze(positionWS, half(_AirColor.a));
    return o;
}

/// Filmic curve (ACES, Stephen Hill's fit). Done here, per pixel, so the headset never needs an extra full-screen pass.
half3 Film(half3 c)
{
    c = min(c * half(1.25 / 0.6 * (1.0 + _ExposureOffset)), 60.0);
    c = half3(dot(c, half3(0.59719, 0.35458, 0.04823)), dot(c, half3(0.07600, 0.90834, 0.01566)), dot(c, half3(0.02840, 0.13383, 0.83777)));
    // Both halves of the fraction are sixteen times what they are in the book, so that the darkest shades do not drown in a short number.
    c = (c * (16.0 * c + 0.3932576) - 0.001448592) / (c * (15.739664 * c + 6.927216) + 3.809296);
    c = half3(dot(c, half3(1.60475, -0.53108, -0.07367)), dot(c, half3(-0.10208, 1.10813, -0.00605)), dot(c, half3(-0.00327, -0.07276, 1.07602)));
    return saturate(c);
}

/// Fog, tone curve and a touch of noise so dark gradients do not band.
half4 Finish(half3 c, half alpha, float3 positionWS, float4 positionCS)
{
    c = AddFog(c, positionWS);
    if (_ProbeCapture > 0.5) return half4(c, alpha);
    c = Film(c);
    c += half((Hash12(positionCS.xy + frac(_Time.y) * 61.0) - 0.5) / 255.0) * saturate(0.15 + sqrt(c) * 2.0);
    return half4(max(c, 0.0), alpha);
}

struct Beam { half3 light; half3 dir; };
int BeamCount()
{
#if defined(_ADDITIONAL_LIGHTS)
    return GetAdditionalLightsCount();
#else
    return 0;
#endif
}
/// One of Unity's spot lights, shaped like a real torch: hot centre, soft ring, crisp-ish edge.
Beam GetBeam(uint i, float3 positionWS, float3 normalWS)
{
    Beam b; b.light = 0; b.dir = half3(0, 1, 0);
#if defined(_ADDITIONAL_LIGHTS) && !USE_CLUSTER_LIGHT_LOOP
    int index = GetPerObjectLightIndex(i);
    #if USE_STRUCTURED_BUFFER_FOR_LIGHT_DATA
        float4 at = _AdditionalLightsBuffer[index].position; float3 color = _AdditionalLightsBuffer[index].color.rgb; float4 att = _AdditionalLightsBuffer[index].attenuation; float3 spot = _AdditionalLightsBuffer[index].spotDirection.xyz;
    #else
        float4 at = _AdditionalLightsPosition[index]; float3 color = _AdditionalLightsColor[index].rgb; float4 att = _AdditionalLightsAttenuation[index]; float3 spot = _AdditionalLightsSpotDir[index].xyz;
    #endif
    float3 d = at.xyz - positionWS * at.w; float dd = dot(d, d); float3 L = d * rsqrt(max(dd, 1e-6)); b.dir = half3(L);
    float reach = saturate(1.0 - dd * att.x);
    if (reach <= 0.0) return b;
    half shape = 1.0;
    if (att.z > 0.0)
    {
        float outer = -att.w / att.z, inner = outer + 1.0 / att.z, c = dot(L, spot); half edge = half(smoothstep(outer, inner, c));
        if (edge <= 0.0) return b;
        half a = 1.0 - half(smoothstep(inner, 1.0, c)), ring = (a - 0.62) * 9.0;
        shape = edge * (0.55 + 0.75 * exp(-a * a * 7.0) + 0.14 * exp(-ring * ring));
    }
    b.light = half3(color * (reach * reach / (1.05 + dd * 0.19))) * (shape * AdditionalLightRealtimeShadow(index, positionWS + normalWS * 0.02, b.dir));
#endif
    return b;
}

half3 Reflection(float3 R, half roughness)
{
    if (_ProbeCapture > 0.5) return 0;
    half4 e = SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0, samplerunity_SpecCube0, R, roughness * 6.0);
    return half3(DecodeHDREnvironment(e, unity_SpecCube0_HDR));
}
half3 Fresnel(half3 f0, half vh) { return f0 + (1.0 - f0) * exp2((-5.55473 * vh - 6.98316) * vh); }
/// How strongly a rough surface shines at the viewer. 1 - (n.h)^2 is taken from the cross product, which stays exact in short numbers where the difference would be all rounding error.
half Ggx(half a2, half nl, half nv, half3 n, half3 h) { half3 x = cross(n, h); half nh = saturate(dot(n, h)), a = sqrt(a2), d = a / (dot(x, x) + nh * nh * a2), k = 0.5 / max(lerp(2.0 * nl * nv, nl + nv, a), 1e-3); return min(d * d * 0.318310, 2000.0) * k; }

struct Surf { half3 albedo; half metal; half rough; half ao; half3 emission; half3 N; half3 n; half3 V; half rim; };
// How far it is to the nearest wall, for every spot in the map (see WaterMirror.cs), and where the picture of the surroundings was taken.
TEXTURE3D(_EchoMap); SAMPLER(sampler_EchoMap); float4 _EchoLow, _EchoSize, _EchoCount, _ShineAt;
/// Which way to look in the picture of the surroundings for what a puddle shows: follow the ray to the wall it meets, then look at that spot from where the picture was taken.
float3 Bent(float3 o, float3 d)
{
    d.y = max(d.y, 0.02); if (_EchoCount.y < 0.5 || _ShineAt.w < 0.5 || _ProbeCapture > 0.5) return d;
    float t = 0.10; int jumps = (int)_EchoCount.y;
    [loop] for (int i = 0; i < jumps; i++)
    {
        float3 u = (o + d * t - _EchoLow.xyz) * _EchoSize.xyz; if (any(abs(u - 0.5) > 0.5)) return d;
        float s = SAMPLE_TEXTURE3D_LOD(_EchoMap, sampler_EchoMap, u, 0).r * _EchoLow.w; if (s < 0.13) break; t += max(s * 0.96, 0.09 + t * _EchoCount.z);
    }
    return o + d * t - _ShineAt.xyz;
}
/// Baked light from one dominant direction, room reflections and torches on one surface. `look` is where its reflection comes from, `still` how much of it is standing water.
half3 ShadeWith(Surf s, half3 irr, half3 bakedDir, half directional, float3 positionWS, float3 look, half still)
{
    const half3 eye = half3(0.3, 0.59, 0.11); half lum = dot(irr, eye); half3 dif = s.albedo * (1.0 - s.metal), f0 = lerp(half3(0.04, 0.04, 0.04), s.albedo, s.metal); half nv = max(dot(s.n, s.V), 1e-3), a = s.rough * s.rough, a2 = max(a * a, 1e-3);
    // Widen highlights where the normal map changes faster than the pixels: no sparkle on wet floors.
    half3 nx = ddx(s.n), ny = ddy(s.n); a2 = min(1.0, a2 + min(0.5 * (dot(nx, nx) + dot(ny, ny)), 0.18));
    half3 H = SafeNormalize(bakedDir + s.V); half nl = saturate(dot(s.n, bakedDir)), vh = saturate(dot(s.V, H));
    half3 c = irr * (dif + (directional * min(Ggx(max(a2, 0.02), nl, nv, s.n, H), 12.0) * nl * 1.6) * Fresnel(f0, vh));
    // The picture of the surroundings was taken once, from one place, so a lamp in it is not a lamp in this room: keep the glow, lose the glare.
    half3 mirror = Reflection(look, s.rough); mirror /= 1.0 + lerp(3.2, 0.5, still) * dot(mirror, eye);
    c = (c + mirror * Fresnel(f0, nv) * ((1.0 - s.rough * 0.75) * lerp(min(lum * 1.6, 1.4), min(0.35 + lum * 1.6, 1.6), still))) * s.ao;
    int count = BeamCount();
    for (int i = 0; i < count; i++)
    {
        Beam b = GetBeam(i, positionWS, s.N);
        if (b.light.r + b.light.g + b.light.b < 1e-4) continue;
        half l = saturate(dot(s.n, b.dir)); half3 h = SafeNormalize(b.dir + s.V);
        c += b.light * l * (dif + (min(Ggx(a2, l, nv, s.n, h), 8.0) * 3.14159) * Fresnel(f0, saturate(dot(s.V, h))));
    }
    half edge = 1.0 - nv; c += irr * ((s.rim * edge * edge * edge) * (0.5 + 0.5 * s.albedo));
    return c + s.emission;
}
half3 Shade(Surf s, half3 irr, half3 bakedDir, half directional, float3 positionWS) { return ShadeWith(s, irr, bakedDir, directional, positionWS, reflect(-s.V, s.n), 0.0); }

/// Tangent frame from screen derivatives, so meshes need no tangents. The tiny differences are long numbers; as soon as they have been brought to length one they are short.
void Frame(float3 positionWS, float2 uv, half3 N, out half3 T, out half3 B, out bool ok)
{
    float3 dx = ddx(positionWS), dy = ddy(positionWS); float2 ux = ddx(uv), uy = ddy(uv); float s = ux.x * uy.y - uy.x * ux.y >= 0 ? 1.0 : -1.0;
    float3 t = dx * uy.y - dy * ux.y, b = dy * ux.x - dx * uy.x; float lt = dot(t, t), lb = dot(b, b); ok = lt > 1e-18 && lb > 1e-18;
    T = half3(t * (s * rsqrt(max(lt, 1e-20)))); B = half3(b * (s * rsqrt(max(lb, 1e-20)))); T = SafeNormalize(T - N * dot(N, T)); B = SafeNormalize(B - N * dot(N, B));
}
/// The light round something that moves, from six sides: what falls on it, and where most of it comes from.
half3 Around(half3 n, half3 xp, half3 xn, half3 yp, half3 yn, half3 zp, half3 zn, out half3 dir, out half directional)
{
    const half3 lw = half3(0.3, 0.6, 0.1); half3 nn = n * n, a = half3(dot(xp, lw), dot(yp, lw), dot(zp, lw)), b = half3(dot(xn, lw), dot(yn, lw), dot(zn, lw)); dir = a - b; half len = length(dir); a += b;
    directional = saturate(len / max((a.x + a.y + a.z) * 0.5, 1e-3)); dir = len > 1e-3 ? dir / len : half3(0.0, 1.0, 0.0);
    return nn.x * (n.x > 0.0 ? xp : xn) + nn.y * (n.y > 0.0 ? yp : yn) + nn.z * (n.z > 0.0 ? zp : zn);
}
/// The light that was baked, from the three directions it came from: what falls on a bump, and where most of it came from. `dir` is in the frame of the surface.
half3 Baked(half3 light, half3 r, half3 tn, out half3 dir, out half directional)
{
    const half3 B0 = half3(0.8164966, 0.0, 0.5773503), B1 = half3(-0.4082483, 0.7071068, 0.5773503), B2 = half3(-0.4082483, -0.7071068, 0.5773503);
    half mean = max((r.x + r.y + r.z) / 3.0, 0.02); half3 w = max(half3(dot(tn, B0), dot(tn, B1), dot(tn, B2)), 0.0); w *= w; w /= max(w.x + w.y + w.z, 1e-3);
    directional = saturate((max(r.x, max(r.y, r.z)) - min(r.x, min(r.y, r.z))) / (mean * 1.6)); dir = normalize(B0 * r.x + B1 * r.y + B2 * r.z + half3(0.0, 0.0, 0.02)); return light * min(dot(r, w) / mean, 2.4);
}
#endif
