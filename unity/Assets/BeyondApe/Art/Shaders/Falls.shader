// A sheet of falling water: strands that speed up on the way down, thin at the top and white where they land.
Shader "Beyond Ape/Falls"
{
    Properties
    {
        _Tint("Colour", Color) = (0.62, 0.82, 0.84, 1)
        [HDR] _RoomLight("Light on it", Color) = (0.9, 1, 0.92, 1)
        _Speed("Speed", Range(0, 3)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-40" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint, _RoomLight; half _Speed;
            CBUFFER_END
            struct In { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float2 uv : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v)
            {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 P = v.positionOS.xyz; P.z += sin(v.uv.x * 11.0 + sqrt(v.uv.y) * 9.0 - _Time.y * 7.0 * _Speed) * 0.035 * v.uv.y;
                o.positionWS = TransformObjectToWorld(P); o.positionCS = TransformWorldToHClip(o.positionWS); o.uv = v.uv; return o;
            }
            float Strand(float x, float y, float f, float s) { float w = x * f + 0.9 * sin(x * f * 0.37 + s) + 0.35 * sin(y * 3.0 + s * 2.0); float lane = floor(w), a = frac(w) - 0.5, h = Hash12(float2(lane, s)); float run = frac(y * (1.2 + h) + h * 7.0 - _Time.y * _Speed * (1.5 + h * 0.6)); return saturate(1.0 - 3.2 * a * a) * smoothstep(0.0, 0.25, run) * (1.0 - smoothstep(0.55, 1.0, run)); }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float x = i.uv.x, v = i.uv.y, y = sqrt(v) * 2.2; float s = Strand(x, y, 9.0, 1.3) * 0.55 + Strand(x, y * 1.3, 21.0, 4.1) * 0.45 + Strand(x, y * 1.7, 43.0, 7.7) * 0.35;
                float side = smoothstep(0.0, 0.10, x + 0.03 * sin(v * 21.0 - _Time.y * 5.0)) * smoothstep(0.0, 0.10, 1.0 - x + 0.03 * sin(v * 17.0 - _Time.y * 6.0)), foot = smoothstep(0.80, 1.0, v), lip = 1.0 - smoothstep(0.0, 0.08, v);
                float white = saturate(s * (0.55 + 0.7 * v) + foot * 0.6); float a = saturate(0.20 + 0.75 * white + 0.25 * lip) * side; float3 c = lerp(_Tint.rgb * 0.45, 1.0, white * 0.85) * _RoomLight.rgb * lerp(0.25, 1.0, Gloom(i.positionWS));
                return Finish(c, a * 0.92, i.positionWS, i.positionCS);
            }
            ENDHLSL
        }
    }
}
