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
    float4 x = _DarkX - p.x, y = _DarkY - p.y, z = _DarkZ - p.z, k = saturate(1.0 - (x * x + y * y + z * z) * _DarkI);
    return half(1.0 - saturate(dot(k * k * (3.0 - 2.0 * k), _DarkA)));
}

float Hash12(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }

/// The air, with mist lying on the floor.
float3 AddFog(float3 c, float3 positionWS)
{
    float low = exp2(-max(positionWS.y - _Mist.y, 0.0) * _Mist.z);
    return lerp(_AirColor.rgb * (1.0 + _Mist.w * low), c, exp(-distance(positionWS, GetCameraPositionWS()) * _AirColor.a * (1.0 + _Mist.x * low)));
}

/// Filmic curve (ACES, Stephen Hill's fit). Done here, per pixel, so the headset never needs an extra full-screen pass.
float3 Film(float3 c)
{
    c *= 1.25 * (1.0 + _ExposureOffset) / 0.6;
    c = float3(dot(c, float3(0.59719, 0.35458, 0.04823)), dot(c, float3(0.07600, 0.90834, 0.01566)), dot(c, float3(0.02840, 0.13383, 0.83777)));
    c = (c * (c + 0.0245786) - 0.000090537) / (c * (0.983729 * c + 0.4329510) + 0.238081);
    c = float3(dot(c, float3(1.60475, -0.53108, -0.07367)), dot(c, float3(-0.10208, 1.10813, -0.00605)), dot(c, float3(-0.00327, -0.07276, 1.07602)));
    return saturate(c);
}

/// Fog, tone curve and a touch of noise so dark gradients do not band.
half4 Finish(float3 c, half alpha, float3 positionWS, float4 positionCS)
{
    c = AddFog(c, positionWS);
    if (_ProbeCapture > 0.5) return half4(c, alpha);
    c = Film(c);
    c += (Hash12(positionCS.xy + frac(_Time.y) * 61.0) - 0.5) / 255.0 * saturate(0.15 + sqrt(max(c, 0)) * 2.0);
    return half4(max(c, 0), alpha);
}

struct Beam { float3 light; half3 dir; };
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
    float shape = 1.0;
    if (att.z > 0.0)
    {
        float outer = -att.w / att.z, inner = outer + 1.0 / att.z, c = dot(L, spot), edge = smoothstep(outer, inner, c);
        if (edge <= 0.0) return b;
        float a = 1.0 - smoothstep(inner, 1.0, c), ring = (a - 0.62) * 9.0;
        shape = edge * (0.55 + 0.75 * exp(-a * a * 7.0) + 0.14 * exp(-ring * ring));
    }
    b.light = color * (shape * reach * reach / (1.05 + dd * 0.19)) * AdditionalLightRealtimeShadow(index, positionWS + normalWS * 0.02, b.dir);
#endif
    return b;
}

float3 Reflection(float3 R, float roughness)
{
    if (_ProbeCapture > 0.5) return 0;
    half4 e = SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0, samplerunity_SpecCube0, R, roughness * 6.0);
    return DecodeHDREnvironment(e, unity_SpecCube0_HDR);
}
float3 Fresnel(float3 f0, float vh) { return f0 + (1.0 - f0) * exp2((-5.55473 * vh - 6.98316) * vh); }
float Ggx(float a2, float nl, float nv, float nh) { float d = nh * nh * (a2 - 1.0) + 1.0; float k = 0.5 / max(lerp(2.0 * nl * nv, nl + nv, sqrt(a2)), 1e-3); return a2 / (PI * d * d) * k; }

struct Surf { float3 albedo; float metal; float rough; float ao; float3 emission; float3 N; float3 n; float3 V; float rim; };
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
float3 ShadeWith(Surf s, float3 irr, float3 bakedDir, float directional, float3 positionWS, float3 look, float still)
{
    float lum = dot(irr, float3(0.3, 0.59, 0.11)); float3 dif = s.albedo * (1.0 - s.metal), f0 = lerp(0.04, s.albedo, s.metal); float nv = max(dot(s.n, s.V), 1e-3), a = s.rough * s.rough, a2 = max(a * a, 1e-3);
    // Widen highlights where the normal map changes faster than the pixels: no sparkle on wet floors.
    float3 nx = ddx(s.n), ny = ddy(s.n); a2 = min(1.0, a2 + min(0.5 * (dot(nx, nx) + dot(ny, ny)), 0.18));
    float3 c = dif * irr * s.ao;
    float3 H = normalize(bakedDir + s.V); float nl = saturate(dot(s.n, bakedDir)), nh = saturate(dot(s.n, H)), vh = saturate(dot(s.V, H));
    c += irr * directional * min(Ggx(max(a2, 0.02), nl, nv, nh), 12.0) * nl * Fresnel(f0, vh) * 1.6 * s.ao;
    // The picture of the surroundings was taken once, from one place, so a lamp in it is not a lamp in this room: keep the glow, lose the glare.
    float3 mirror = Reflection(look, s.rough); mirror /= 1.0 + lerp(3.2, 0.5, still) * dot(mirror, float3(0.3, 0.59, 0.11));
    c += mirror * Fresnel(f0, nv) * (1.0 - s.rough * 0.75) * lerp(clamp(lum * 1.6, 0.0, 1.4), clamp(0.35 + lum * 1.6, 0.0, 1.6), still) * s.ao;
    int count = BeamCount();
    for (int i = 0; i < count; i++)
    {
        Beam b = GetBeam(i, positionWS, s.N);
        if (b.light.r + b.light.g + b.light.b < 1e-4) continue;
        float l = saturate(dot(s.n, b.dir)); float3 h = normalize(b.dir + s.V);
        c += b.light * l * (dif + min(Ggx(a2, l, nv, saturate(dot(s.n, h))), 8.0) * Fresnel(f0, saturate(dot(s.V, h))) * PI);
    }
    c += s.rim * irr * pow(1.0 - nv, 3.0) * (0.5 + 0.5 * s.albedo);
    return c + s.emission;
}
float3 Shade(Surf s, float3 irr, float3 bakedDir, float directional, float3 positionWS) { return ShadeWith(s, irr, bakedDir, directional, positionWS, reflect(-s.V, s.n), 0.0); }

/// Tangent frame from screen derivatives, so meshes need no tangents.
void Frame(float3 positionWS, float2 uv, float3 N, out float3 T, out float3 B, out bool ok)
{
    float3 dx = ddx(positionWS), dy = ddy(positionWS); float2 ux = ddx(uv), uy = ddy(uv); float s = ux.x * uy.y - uy.x * ux.y >= 0 ? 1.0 : -1.0;
    T = (dx * uy.y - dy * ux.y) * s; B = (dy * ux.x - dx * uy.x) * s; T -= N * dot(N, T); B -= N * dot(N, B); float lt = dot(T, T), lb = dot(B, B);
    ok = lt > 1e-18 && lb > 1e-18; T *= rsqrt(max(lt, 1e-20)); B *= rsqrt(max(lb, 1e-20));
}
#endif
