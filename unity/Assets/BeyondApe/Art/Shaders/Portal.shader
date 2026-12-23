// Doorway into another place: a slow whirlpool of its colours behind rippling glass.
Shader "Beyond Ape/Portal"
{
    Properties { [HDR] _Tint("Colour", Color) = (1, 0.7, 0.2, 1) _Seed("Seed", Float) = 0 _Open("Awake", Range(0, 1)) = 0.35 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint; float _Seed, _Open;
            CBUFFER_END
            struct In { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v) { Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.uv = v.uv; return o; }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f); return lerp(lerp(Hash12(i), Hash12(i + float2(1, 0)), f.x), lerp(Hash12(i + float2(0, 1)), Hash12(i + float2(1, 1)), f.x), f.y); }
            float Cloud(float2 p) { return Noise(p) * 0.55 + Noise(p * 2.1 + 3.7) * 0.28 + Noise(p * 4.3 + 9.1) * 0.17; }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 u = i.uv; float3 N = normalize(i.normalWS), V = normalize(GetCameraPositionWS() - i.positionWS), T = normalize(cross(N, float3(0, 1, 0))), c = 0; float2 par = float2(dot(V, T), V.y) / max(dot(V, N), 0.25); float t = _Time.y * 0.12;
                // Three receding layers give the frame real depth as you move past it.
                for (int k = 0; k < 3; k++)
                {
                    float2 q = (u - 0.5) * float2(0.82, 1.0) - par * (0.10 + k * 0.22) * 0.42; float r = length(q), a = atan2(q.y, q.x) + (1.6 - r * 2.2) * (0.7 + k * 0.4) + t * (1.0 + k); float2 s = float2(cos(a), sin(a)) * r * (3.0 + k * 2.0);
                    c += _Tint.rgb * pow(Cloud(s + _Seed + k * 5.0), 2.6) * (1.9 - k * 0.45) * smoothstep(0.75, 0.12, r); c += _Tint.rgb * 0.35 * smoothstep(0.985, 1.0, Noise(s * 9.0 + t * 7.0));
                }
                float e = min(min(u.x, 1.0 - u.x) * 0.82, min(u.y, 1.0 - u.y)); c *= 0.35 + _Open; c += _Tint.rgb * ((0.55 + _Open * 1.4) * exp(-e * 34.0) + 0.10);
                return Finish(c, 1, i.positionWS, i.positionCS);
            }
            ENDHLSL
        }
    }
}
