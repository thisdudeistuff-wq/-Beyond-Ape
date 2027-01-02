// Stains, posters, leaks and cracks laid over baked surfaces.
Shader "Beyond Ape/Decal"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour and alpha", 2D) = "white" {}
        [Normal][NoScaleOffset] _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Range(0, 2)) = 0.15
        [NoScaleOffset] _MaskMap("Occlusion, roughness, metal", 2D) = "white" {}
        [NoScaleOffset] _BakedMap("Light", 2D) = "grey" {}
        [NoScaleOffset] _BakedDirection("Light direction", 2D) = "grey" {}
        _LightScale("Light strength", Float) = 1
        _Tinted("Colour and age from the vertices", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-90" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One ZWrite Off Offset -1, -4
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float _LightScale; half _BumpScale, _Tinted;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap); TEXTURE2D(_BakedMap); SAMPLER(sampler_BakedMap); TEXTURE2D(_BakedDirection); SAMPLER(sampler_BakedDirection);
            struct In { float4 positionOS : POSITION; float4 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float4 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; half4 power : TEXCOORD3; half3 tint : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v)
            {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS.xyz); o.uv = float4(v.uv, v.uv1); o.power = half4(ZoneLight(v.normalOS.w * 127.0), v.color.a); o.tint = lerp(1.0, v.color.rgb, _Tinted); return o;
            }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy); float3 W = i.positionWS; half3 N = half3(normalize(i.normalWS)), mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv.xy).rgb, T, B; bool ok; Frame(W, i.uv.xy, N, T, B, ok); half3 tn = normalize(UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv.xy), _BumpScale));
                Surf s; s.N = N; s.n = ok ? normalize(T * tn.x + B * tn.y + N * tn.z) : N; s.V = half3(normalize(GetCameraPositionWS() - W)); s.albedo = tex.rgb * i.tint; s.rough = clamp(mask.g + (1.0 - i.tint.r) * 0.7, 0.05, 1.0);      // old blood is dark and has lost its shine
                s.metal = 0; s.ao = mask.r; s.emission = 0; s.rim = 0;
                half3 irr = SAMPLE_TEXTURE2D_LOD(_BakedMap, sampler_BakedMap, i.uv.zw, 0).rgb * half(_LightScale) * i.power.rgb * Gloom(W);
                return Finish(Shade(s, irr, N, 0.1, W), tex.a * i.power.a, W, i.positionCS);
            }
            ENDHLSL
        }
    }
}
