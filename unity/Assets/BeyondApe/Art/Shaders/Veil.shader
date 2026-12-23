// Inside-out ball around the eyes: comfort vignette, fades to black and the red pulse when something has you.
Shader "Beyond Ape/Veil"
{
    Properties { _Vignette("Vignette", Range(0, 1)) = 0 _Fade("Fade", Range(0, 1)) = 0 _Hurt("Hurt", Range(0, 1)) = 0 }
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
                half _Vignette, _Fade, _Hurt;
            CBUFFER_END
            struct In { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v) { Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.dir = v.positionOS.xyz; return o; }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float c = acos(clamp(normalize(i.dir).z, -1.0, 1.0)), e = lerp(1.25, 0.42, _Vignette); half a = _Vignette > 0.01 ? smoothstep(e, e + 0.30, c) : 0.0, red = _Hurt * smoothstep(0.25, 1.0, c);
                return half4(half3(0.085, 0.001, 0.0) * red * (1.0 - _Fade), max(max(a, _Fade), red * 0.85));
            }
            ENDHLSL
        }
    }
}
