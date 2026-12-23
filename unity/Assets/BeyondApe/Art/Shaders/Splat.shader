// Blood and claw marks thrown onto walls and floors during play. It darkens and stains whatever is under it, so it is always lit exactly like the surface it lies on.
Shader "Beyond Ape/Splat"
{
    Properties { [MainTexture] _BaseMap("Shape (alpha)", 2D) = "white" {} _Color("Stain", Color) = (0.33, 0.03, 0.025, 1) _Fade("Strength", Range(0, 1)) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-85" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero, Zero One ZWrite Off Offset -2, -5
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _Color; half _Fade;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct In { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half strength : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v)
            {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.uv = v.uv; o.strength = v.color.a * _Fade; return o;
            }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a, thick = smoothstep(0.55, 1.0, a); a = smoothstep(0.08, 0.5, a) * i.strength * exp(-distance(i.positionWS, GetCameraPositionWS()) * _AirColor.a);
                return half4(lerp(half3(1, 1, 1), _Color.rgb * lerp(1.0, 0.45, thick), a), 1);
            }
            ENDHLSL
        }
    }
}
