// One captured corner of a horror map. The picture is thrown back along the lines it was seen by, so it stays straight however large a triangle is.
Shader "Beyond Ape/Loading Room"
{
    Properties { [MainTexture][NoScaleOffset] _BaseMap("Six views, 3 by 2", 2D) = "black" {} _Power("Power", Range(0, 1)) = 1 _Fade("Fade in", Range(0, 1)) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Power, _Fade;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct In { float4 positionOS : POSITION; float3 ray : TEXCOORD0; float2 cell : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float3 ray : TEXCOORD0; float2 cell : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v) { Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.ray = v.ray; o.cell = v.cell; return o; }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, (i.cell + i.ray.xy / i.ray.z) / float2(3, 2)).rgb; half l = max(c.r, max(c.g, c.b));
                c *= lerp(0.018 + 0.982 * _Power, _Power, smoothstep(0.62, 0.95, l)); // lamps go out completely, the room keeps a trace of light
                c *= 0.96 + 0.08 * Hash12(i.positionCS.xy + frac(_Time.y) * 61.0); return half4(c * _Fade, 1);
            }
            ENDHLSL
        }
    }
}
