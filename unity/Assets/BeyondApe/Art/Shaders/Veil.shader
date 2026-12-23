// Inside-out ball around the eyes: comfort vignette, fades to black, the red pulse when something has you, the cold sight of the dead, the red edges of a monster's, and drops of blood that got too close.
Shader "Beyond Ape/Veil"
{
    Properties { _Vignette("Vignette", Range(0, 1)) = 0 _Fade("Fade", Range(0, 1)) = 0 _Hurt("Hurt", Range(0, 1)) = 0 _Spirit("Dead", Range(0, 1)) = 0 _Beast("Monster", Range(0, 1)) = 0 _Spatter("Blood on the view", Range(0, 1)) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Overlay+100" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Vignette, _Fade, _Hurt, _Spirit, _Beast, _Spatter;
            CBUFFER_END
            struct In { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v) { Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.dir = v.positionOS.xyz; return o; }
            float2 Hash22(float2 p) { float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }
            /// Round drops of different sizes, more of them towards the edge, that shrink as they go.
            half Drops(float2 p, float c, float cells, half most)
            {
                float2 g = p * cells, id = floor(g), r = Hash22(id + cells), f = frac(g) - 0.5 - (r - 0.5) * 0.55; float size = r.x * r.y; half here = step(1.0 - saturate((c - 0.42) * 1.15) * most, frac(r.x * 7.31 + r.y * 3.7)); float d = length(f * float2(1.0, 0.86)) + 0.05 * sin(atan2(f.y, f.x) * 3.0 + r.x * 30.0);
                float w = (0.10 + 0.30 * size) * saturate(_Spatter * 1.7 - r.y * 0.5); return here * (1.0 - smoothstep(w * 0.72, w, d)) * step(0.02, w);
            }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float c = acos(clamp(normalize(i.dir).z, -1.0, 1.0)), e = lerp(1.25, 0.42, _Vignette); half a = _Vignette > 0.01 ? smoothstep(e, e + 0.30, c) : 0.0, red = _Hurt * smoothstep(0.25, 1.0, c);
                half3 col = half3(0.085, 0.001, 0.0) * red; half al = max(a, red * 0.85);
                if (_Spirit + _Beast > 0.004)
                {
                    float3 d = normalize(i.dir); float t = _Time.y, w = sin(d.x * 5.0 + t * 0.7 + sin(d.y * 7.0 - t * 0.5) * 1.6) * sin(d.y * 6.0 - t * 0.9 + sin(d.x * 4.0 + t * 0.3) * 1.9); // slow smoke
                    half cold = _Spirit * saturate(0.20 + 0.75 * smoothstep(0.35, 1.25, c) + 0.10 * w), pulse = 0.85 + 0.15 * sin(t * 2.4), rage = _Beast * smoothstep(0.55 - 0.05 * w, 1.35, c) * pulse * 0.92;
                    col = lerp(col, half3(0.10, 0.155, 0.21), cold * (1.0 - al)); al = max(al, cold); col = lerp(col, half3(0.055, 0.003, 0.0), rage * (1.0 - al)); al = max(al, rage);
                }
                if (_Spatter > 0.004) { float2 p = i.dir.xy / max(0.05, length(i.dir)) * 2.0; half s = max(Drops(p, c, 5.0, 0.55), Drops(p + 3.7, c, 11.0, 0.65)); s *= 0.86; col = lerp(col, half3(0.060, 0.0025, 0.002), s); al = max(al, s); }
                return half4(col * (1.0 - _Fade), max(al, _Fade));
            }
            ENDHLSL
        }
    }
}
