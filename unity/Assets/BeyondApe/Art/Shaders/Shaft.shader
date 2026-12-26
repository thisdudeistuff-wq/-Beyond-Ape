// Light hanging in dusty air under a lamp. Added on top of the picture, so it costs no sorting and needs no depth texture.
Shader "Beyond Ape/Shaft"
{
    Properties
    {
        _Strength("Strength", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Blend One One, Zero One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Strength;
            CBUFFER_END
            // normal.w: the room. uv.y: 0 at the lamp, 1 where the light runs out.
            struct In { float4 positionOS : POSITION; float4 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; half3 light : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v)
            {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS.xyz); o.uv = v.uv; o.light = v.color.rgb * v.color.a * 2.0 * ZoneLight(v.normalOS.w * 127.0) * _Strength; return o;
            }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (_ProbeCapture > 0.5) return 0;
                float3 W = i.positionWS, V = GetCameraPositionWS() - W; float d = length(V), f = abs(dot(normalize(i.normalWS), V / max(d, 1e-3))), fall = 1.0 - i.uv.y;
                float dust = 0.80 + 0.12 * sin(W.y * 2.6 - _Time.y * 0.33 + W.x * 1.7) + 0.08 * sin(W.x * 4.1 + W.z * 3.3 + _Time.y * 0.21);
                // Soft at the edges of the cone, gone at the floor and when the eye is inside it.
                float a = f * f * fall * sqrt(fall) * dust * smoothstep(0.15, 1.5, d) * exp(-d * _AirColor.a * 0.6) * 0.085;
                half3 c = Film(i.light * a * Gloom(W)); c += half((Hash12(i.positionCS.xy + frac(_Time.y) * 61.0) - 0.5) / 255.0) * saturate((c.r + c.g + c.b) * 8.0);
                return half4(max(c, 0), 0);
            }
            ENDHLSL
        }
    }
}
