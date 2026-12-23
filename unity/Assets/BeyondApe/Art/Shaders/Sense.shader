// A soft mark that shows through walls: how a monster hears where the living are.
Shader "Beyond Ape/Sense"
{
    Properties { [PerRendererData] _Color("Light", Color) = (1.4, 0.05, 0.02, 1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+60" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Blend One One, Zero One ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct In { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v) { Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = v.uv * 2.0 - 1.0; return o; }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half r = length(i.uv), core = exp(-r * r * 9.0), ring = exp(-pow((r - 0.62) * 11.0, 2.0)) * 0.35; return half4(_Color.rgb * _Color.a * (core + ring) * saturate((1.0 - r) * 6.0), 1);
            }
            ENDHLSL
        }
    }
}
