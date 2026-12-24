// Pools and puddles: travelling ripples, splashes from hands, sky reflection, depth tint and torch glints.
Shader "Beyond Ape/Water"
{
    Properties
    {
        _Shallow("Shallow colour", Color) = (0.21, 0.65, 0.64, 1)
        _Deep("Deep colour", Color) = (0.03, 0.27, 0.30, 1)
        [HDR] _RoomLight("Average light in the map", Color) = (0.5, 0.5, 0.5, 1)
        _Waves("Wave height", Range(0, 2)) = 1
        _Body("Opacity looking straight down", Range(0, 1)) = 0.42
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep, _RoomLight; half _Waves, _Body;
            CBUFFER_END
            float4 _Splash[8]; // x, z, age in seconds, strength
            struct In { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v) { Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); return o; }
            float2 Wave(float2 p, float2 d, float f, float s, float a) { d = normalize(d); return d * cos(dot(p, d) * f + _Time.y * s) * a * f; }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 W = i.positionWS; float2 p = W.xz, q = p + 0.35 * float2(sin(p.y * 0.9 + _Time.y * 0.31), cos(p.x * 0.8 - _Time.y * 0.27));
                float2 g = (Wave(q, float2(1.0, 0.35), 2.1, 1.1, 0.010) + Wave(q, float2(-0.6, 1.0), 3.4, 1.5, 0.0065) + Wave(q, float2(0.3, -1.0), 6.2, 2.2, 0.0032) + Wave(q * 1.03, float2(-1.0, -0.4), 11.0, 3.1, 0.0016) + Wave(q, float2(0.8, 0.7), 19.0, 4.2, 0.0007)) * _Waves;
                for (int k = 0; k < 8; k++)
                {
                    float4 s = _Splash[k]; if (s.w <= 0.0) continue;
                    float2 r = p - s.xy; float d = length(r), x = (d - s.z * 1.6) * 2.4; g += r / max(d, 0.05) * cos(d * 16.0 - s.z * 26.0) * exp(-x * x) * exp(-s.z * 1.4) * s.w * 0.55;
                }
                float3 n = normalize(float3(-g.x, 1.0, -g.y)), V = normalize(GetCameraPositionWS() - W); bool under = V.y < 0.0; if (under) n = -n;
                float nv = saturate(dot(n, V)), F = 0.02 + 0.98 * pow(1.0 - nv, 5.0); float3 env = Reflection(reflect(-V, n), 0.1); env /= 1.0 + 2.0 * dot(env, float3(0.3, 0.59, 0.11)); float3 body = lerp(_Shallow.rgb, _Deep.rgb, saturate(nv * 0.75 + 0.15)) * _RoomLight.rgb; body *= 0.85 + 0.35 * pow(clamp(0.5 + 9.0 * (g.x + g.y), 0.0, 1.5), 3.0);
                float3 c = lerp(body, env, saturate(F * 1.15)); float a = lerp(_Body, 1.0, saturate(F * 1.4));
                int count = BeamCount();
                for (int j = 0; j < count; j++) { Beam b = GetBeam(j, W, n); float s = pow(saturate(dot(n, normalize(b.dir + V))), 420.0) * 26.0; c += b.light * (s + 0.05 * _Shallow.rgb); a = saturate(a + dot(b.light, 0.33) * s * 0.2); }
                c *= lerp(0.25, 1.0, Gloom(W));
                if (under) { c = lerp(env, _Shallow.rgb * _RoomLight.rgb, 0.5) * 1.1; a = 0.8; }
                return Finish(c, a, W, i.positionCS);
            }
            ENDHLSL
        }
    }
}
