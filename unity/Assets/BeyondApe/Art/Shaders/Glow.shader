// Self-lit panels: fluorescent lenses, lamps, television static and back-lit signs. Vertex alpha carries strength; rooms can cut the power.
Shader "Beyond Ape/Glow"
{
    Properties
    {
        [MainTexture] _BaseMap("Picture", 2D) = "white" {}
        [KeywordEnum(Plain, Panel, Static)] _Kind("Kind", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _KIND_PLAIN _KIND_PANEL _KIND_STATIC
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half _Kind;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct In { float4 positionOS : POSITION; float4 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 power : TEXCOORD2; half3 color : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v)
            {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.uv = v.uv; o.power = ZoneLight(v.normalOS.w * 127.0); o.color = v.color.rgb * v.color.a * 8.0; return o;
            }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 q = i.uv; float3 c = i.color * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, q).rgb, p = max(i.power * Gloom(i.positionWS), 0.012);
            #if defined(_KIND_PANEL)
                float ta = (q.y - 0.28) * 7.5, tb = (q.y - 0.72) * 7.5; float tube = exp(-ta * ta) + exp(-tb * tb); float2 pr = abs(frac(q * float2(56.0, 28.0)) - 0.5); float ends = smoothstep(0.0, 0.07, q.x) * smoothstep(1.0, 0.93, q.x);
                c *= (0.62 + 0.75 * tube * lerp(0.55, 1.0, ends)) * (0.86 + 0.30 * (pr.x + pr.y)) * 2.1;
            #elif defined(_KIND_STATIC)
                float nz = Hash12(floor(q * float2(150.0, 110.0)) + floor(frac(_Time.y / 60.0) * 1440.0)), roll = smoothstep(0.0, 0.18, abs(frac(q.y + _Time.y * 0.13) - 0.5)); float2 e = q * (1.0 - q);
                c *= (0.25 + 0.95 * nz) * (0.75 + 0.25 * sin(q.y * 640.0)) * lerp(0.55, 1.0, roll) * pow(saturate(16.0 * e.x * e.y), 0.35) * 0.8; p = max(p, 0.6);
                if (_TvFace > 0.0)
                {   // a pale face with nothing in its eyes, pressed up against the glass
                    float2 f = (q - float2(0.5, 0.50)) * float2(1.18, 1.0) + (nz - 0.5) * 0.018; f.x += sin(q.y * 46.0 + _Time.y * 31.0) * 0.006; float head = smoothstep(0.50, 0.30, length(f * float2(1.22, 0.98))), eyes = smoothstep(0.092, 0.052, length(float2(abs(f.x) - 0.150, f.y - 0.105) * float2(1.0, 0.82))), open = 0.62 + 0.38 * _TvFace, jaw = smoothstep(0.150, 0.095, length((f + float2(0.0, 0.185)) * float2(1.15, 1.0 / open))), brow = smoothstep(0.02, 0.09, abs(f.x)) * 0.25 + 0.75;
                    c = lerp(c, i.color * head * (1.0 - max(eyes, jaw)) * brow * (0.75 + 0.55 * nz) * 1.7, saturate(_TvFace * 1.6)); p = max(p, 0.9);
                }
            #endif
                return Finish(c * p, 1, i.positionWS, i.positionCS);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half _Kind;
            CBUFFER_END
            #include "BeyondShadow.hlsl"
            half4 Frag(ShadowOut i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
    }
}
