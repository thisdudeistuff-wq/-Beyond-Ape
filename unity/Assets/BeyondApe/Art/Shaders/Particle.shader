// Dust, steam, sparks, drops and chips. Colour alpha fades; _Additive goes from ordinary blending (0) to pure light (1).
Shader "Beyond Ape/Particle"
{
    Properties { [MainTexture] _BaseMap("Shape", 2D) = "white" {} _Additive("Additive", Range(0, 1)) = 0 _Gain("Brightness", Float) = 1 _Bead("Wet highlight", Range(0, 1)) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "PreviewType" = "Plane" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha, Zero One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half _Additive, _Gain, _Bead;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct In { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v)
            {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.color = v.color; o.uv = v.uv;
                o.color.a *= smoothstep(0.12, 0.5, distance(o.positionWS, GetCameraPositionWS())); // nothing pops in your face
            #if defined(_ADDITIONAL_LIGHTS)
                // Drops shine when somebody's lamp is on them, also where the room itself is dark.
                if (_Bead > 0.5) { float3 V = normalize(GetCameraPositionWS() - o.positionWS); int n = BeamCount(); for (int k = 0; k < n; k++) { Beam b = GetBeam(k, o.positionWS, V); o.color.rgb += half3(0.150, 0.0058, 0.0046) * b.light * (0.35 + 0.65 * saturate(dot(V, b.dir))); } }
            #endif
                return o;
            }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * i.color.a; half3 c = i.color.rgb * _Gain;
                if (_Bead > 0.5) { half2 q = (i.uv - 0.5) * 2.2; half z = sqrt(saturate(1.0 - dot(q, q))); c *= 0.30 + 0.62 * z + 1.1 * saturate(0.35 * q.x - 0.80 * q.y) * (1.0 - z) * z * 2.0; c += i.color.r * 0.85 * (1.0 - smoothstep(0.035, 0.115, length((i.uv - half2(0.38, 0.65)) * half2(1.0, 0.72)))); } // round, clear and dark: the light comes in at the top left and gathers low on the other side
                c = Film(AddFog(c, i.positionWS)); return half4(c * a, a * (1.0 - _Additive));
            }
            ENDHLSL
        }
    }
}
