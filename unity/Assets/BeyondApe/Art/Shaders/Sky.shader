// The night outside: a moon behind drifting cloud, a few stars, and the black edge of a forest. Always as far away as can be, whichever eye looks.
Shader "Beyond Ape/Sky"
{
    Properties
    {
        [NoScaleOffset] _MacroMap("Cloud shapes", 2D) = "black" {}
        _Moon("Direction to the moon, and its size", Vector) = (0.42, 0.62, 0.66, 0.030)
        [HDR] _MoonColor("Moon", Color) = (0.95, 0.98, 1.0, 1)
        _High("Sky overhead", Color) = (0.05, 0.08, 0.14, 1)
        _Low("Sky near the ground", Color) = (0.12, 0.16, 0.22, 1)
        _Strength("Brightness", Float) = 1
        _Veil("Fog in front of it", Range(0, 1)) = 0
        _Trees("How far the trees reach up", Range(0, 0.4)) = 0.10
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+450" "PreviewType" = "Skybox" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Moon; half4 _MoonColor, _High, _Low; float _Strength, _Trees, _Veil;
            CBUFFER_END
            TEXTURE2D(_MacroMap); SAMPLER(sampler_MacroMap);
            struct In { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float3 way : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v)
            {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.way = v.positionOS.xyz; o.positionCS = TransformWorldToHClip(GetCameraPositionWS() + normalize(v.positionOS.xyz) * 50.0);
            #if UNITY_REVERSED_Z
                o.positionCS.z = o.positionCS.w * 1e-5;
            #else
                o.positionCS.z = o.positionCS.w * 0.99999;
            #endif
                return o;
            }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.way), m = normalize(_Moon.xyz); float up = saturate(d.y), off = acos(clamp(dot(d, m), -1.0, 1.0));
                // Two sheets of cloud on a flat ceiling, sliding past each other.
                float2 at = d.xz / (d.y + 0.16); half3 a = SAMPLE_TEXTURE2D_LOD(_MacroMap, sampler_MacroMap, at * 0.085 + _Time.y * float2(0.0011, 0.0006), 1).rgb, b = SAMPLE_TEXTURE2D_LOD(_MacroMap, sampler_MacroMap, at.yx * 0.19 - _Time.y * float2(0.0007, 0.0013), 1).rgb;
                float cover = saturate(a.b * 0.95 + b.b * 0.55 - 0.42) * smoothstep(0.0, 0.16, d.y), thin = 1.0 - smoothstep(0.10, 0.62, cover), glow = exp(-off * 5.2), wide = exp(-off * 1.7);
                float3 c = lerp(_Low.rgb, _High.rgb, sqrt(up)) * (0.55 + 0.9 * wide); c = lerp(c, _Low.rgb * (0.40 + 2.2 * wide * (0.35 + b.b)) + _MoonColor.rgb * glow * 0.30 * (1.0 - cover), cover);
                // The moon, with its seas, and the ring of light round it.
                float disc = smoothstep(_Moon.w, _Moon.w * 0.94, off); float3 x = normalize(cross(float3(0, 1, 0), m)), y = cross(m, x); float2 f = float2(dot(d, x), dot(d, y)) / _Moon.w; half3 sea = SAMPLE_TEXTURE2D_LOD(_MacroMap, sampler_MacroMap, f * 0.11 + 0.4, 0).rgb; float face = (0.62 + 0.55 * sea.b) * sqrt(saturate(1.15 - dot(f, f) * 0.45));
                c += _MoonColor.rgb * (disc * face * 5.0 * (0.18 + 0.82 * thin) + (glow * glow * 0.55 + exp(-off * 26.0) * 0.9) * (0.35 + 0.65 * thin));
                // Stars where the cloud is open.
                float2 g = at * 46.0, cell = floor(g); float h = Hash12(cell), r = length(frac(g) - 0.5 - (float2(Hash12(cell + 7.0), Hash12(cell + 19.0)) - 0.5) * 0.7); c += step(0.972, h) * smoothstep(0.10, 0.0, r) * thin * smoothstep(0.05, 0.4, d.y) * (0.5 + 0.5 * sin(_Time.y * (1.0 + h * 40.0 - 38.0) + h * 900.0)) * 0.55;
                // A forest all round, and the mist it stands in.
                float turn = atan2(d.x, d.z) * 0.159155; float edge = _Trees * (0.42 + 0.62 * SAMPLE_TEXTURE2D_LOD(_MacroMap, sampler_MacroMap, float2(turn * 3.0, 0.21), 0).b + 0.32 * abs(frac(turn * 74.0) * 2.0 - 1.0) * SAMPLE_TEXTURE2D_LOD(_MacroMap, sampler_MacroMap, float2(turn * 9.0, 0.63), 0).b); float wood = smoothstep(edge + 0.012, edge - 0.004, d.y);
                c = lerp(c * _Strength, float3(0.0025, 0.0035, 0.0045), wood); c = lerp(c, max(_AirColor.rgb, _Low.rgb * 0.10 * _Strength), saturate(exp(-max(d.y, 0.0) * 13.0) * 0.80));
                // Standing in fog: no stars, no edge to the forest, and the moon only a pale patch that is brighter than the rest.
                float veil = _Veil * (0.86 + 0.12 * exp(-max(d.y, 0.0) * 3.0)); c = lerp(c, _AirColor.rgb * (0.62 + 1.5 * wide + 0.35 * b.b) + _MoonColor.rgb * (glow * glow * 0.20 + glow * 0.055), veil);
                if (_ProbeCapture < 0.5) { c = Film(c); c += (Hash12(i.positionCS.xy + frac(_Time.y) * 61.0) - 0.5) / 255.0; }
                return half4(max(c, 0), 1);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
