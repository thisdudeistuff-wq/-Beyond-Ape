// The four singing tiles in the Drowned Baths. Each also shows one to four dots, so nobody needs colour vision.
Shader "Beyond Ape/Tone Pad"
{
    Properties { [HDR] _Tint("Colour", Color) = (1, 1, 1, 1) _Glow("Glow", Range(0, 1.5)) = 0.12 _Dots("Dots minus one", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-40" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Blend One One, Zero One ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint; float _Glow, _Dots;
            CBUFFER_END
            struct In { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v) { Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = v.uv * 2.0 - 1.0; return o; }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float r = length(i.uv), x = (r - 0.86) * 22.0, ring = exp(-x * x), dots = 0;
                for (float k = 0; k <= 3.0; k++) if (k < _Dots + 0.5) dots += smoothstep(0.13, 0.08, length(i.uv - float2((k - _Dots * 0.5) * 0.34, 0)));
                return half4(_Tint.rgb * (ring * (0.35 + _Glow * 2.0) + dots * (0.45 + _Glow * 2.0) + smoothstep(0.88, 0.2, r) * _Glow * 0.9), 1);
            }
            ENDHLSL
        }
    }
}
