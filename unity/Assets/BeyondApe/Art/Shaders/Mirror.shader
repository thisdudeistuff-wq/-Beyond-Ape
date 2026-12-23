// The big lobby mirror. MirrorSurface renders the reflected room once per eye into the two textures.
Shader "Beyond Ape/Mirror"
{
    Properties { [NoScaleOffset] _LeftTex("Left eye", 2D) = "black" {} [NoScaleOffset] _RightTex("Right eye", 2D) = "black" {} [NoScaleOffset] _MacroMap("Smudges", 2D) = "black" {} _Live("Live", Range(0, 1)) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+20" }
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
                half _Live;
            CBUFFER_END
            TEXTURE2D(_LeftTex); TEXTURE2D(_RightTex); SAMPLER(sampler_LeftTex); TEXTURE2D(_MacroMap); SAMPLER(sampler_MacroMap);
            float4x4 _MirrorVP[2]; // each eye's reflected view-projection, so the picture lands exactly whatever the headset's lenses do
            struct In { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v) { Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.uv = v.uv; return o; }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            #if defined(USING_STEREO_MATRICES) || defined(UNITY_STEREO_MULTIVIEW_ENABLED) || defined(UNITY_STEREO_INSTANCING_ENABLED)
                int eye = unity_StereoEyeIndex;
            #else
                int eye = 0;
            #endif
                float4 h = mul(_MirrorVP[eye], float4(i.positionWS, 1)); float2 s = h.xy / h.w * 0.5 + 0.5;
                half3 c = eye == 0 ? SAMPLE_TEXTURE2D(_LeftTex, sampler_LeftTex, s).rgb : SAMPLE_TEXTURE2D(_RightTex, sampler_LeftTex, s).rgb;
                c = lerp(Film(_AirColor.rgb + 0.02), c, _Live);
                half3 m = SAMPLE_TEXTURE2D(_MacroMap, sampler_MacroMap, i.uv * float2(1.9, 0.9)).rgb; float2 u = i.uv; float e = min(min(u.x, 1.0 - u.x) * 2.1, min(u.y, 1.0 - u.y));
                return half4(lerp(c, half3(0.022, 0.027, 0.025), saturate(0.035 + 0.10 * m.r * m.r + 0.42 * exp(-e * 30.0) * (0.5 + m.g))), 1);
            }
            ENDHLSL
        }
    }
}
