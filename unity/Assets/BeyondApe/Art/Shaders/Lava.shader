// Molten rock: plates of dark crust that drift, split and close again over something very bright. All of it is worked out from the place in the room, so nothing repeats.
Shader "Beyond Ape/Lava"
{
    Properties
    {
        _Crust("Crust", Color) = (0.03, 0.012, 0.009, 1)
        [HDR] _Hot("Glow in the cracks", Color) = (1.9, 0.34, 0.028, 1)
        [HDR] _White("Hottest places", Color) = (3, 1.55, 0.36, 1)
        _Speed("Speed", Range(0, 3)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+20" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Crust, _Hot, _White; half _Speed;
            CBUFFER_END
            struct In { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v)
            {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 W = TransformObjectToWorld(v.positionOS.xyz); float t = _Time.y * _Speed;
                if (v.positionOS.y > -1.0) W.y += sin(W.x * 0.9 + t * 0.8) * cos(W.z * 1.1 - t * 0.6) * 0.035 + sin((W.x + W.z) * 2.3 + t * 1.3) * 0.012; // it heaves, slowly
                o.positionWS = W; o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.positionCS = TransformWorldToHClip(W); return o;
            }
            float Smooth(float2 p) { float2 i = floor(p), f = p - i; f = f * f * (3.0 - 2.0 * f); return lerp(lerp(Hash12(i), Hash12(i + float2(1, 0)), f.x), lerp(Hash12(i + float2(0, 1)), Hash12(i + 1.0), f.x), f.y); }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 W = i.positionWS; float t = _Time.y * _Speed, far = distance(GetCameraPositionWS(), W); bool side = i.normalWS.y < 0.5; float2 p = side ? float2(W.x + W.z, W.y * 1.4 + t * 0.35) : W.xz;
                float2 bend = float2(Smooth(p * 0.42 + float2(t * 0.05, 3.1)), Smooth(p * 0.42 + float2(7.7, -t * 0.045))) - 0.5; float2 q = p + bend * 1.5;
                float big = Smooth(q * 0.95 + t * 0.03), mid = Smooth(q * 2.3 - float2(t * 0.06, big * 1.3)), fine = Smooth(q * 6.1 + bend * 3.0), grain = Smooth(q * 19.0); // plates, the splits between them, and the grain of the rock
                float rock = fine * 0.6 + grain * 0.4, split = abs(big + mid * 0.62 - 0.80) * 2.5 + (rock - 0.5) * 0.34, small = abs(mid * 0.7 + fine * 0.6 - 0.62) * 3.4 + (grain - 0.5) * 0.3; // wide cracks, and hair cracks inside the plates
                float open = 1.0 - smoothstep(0.02, 0.30, split), core = 1.0 - smoothstep(0.0, 0.13, split), hair = (1.0 - smoothstep(0.0, 0.20, small)) * smoothstep(1.35, 0.25, split); float pulse = 0.82 + 0.18 * sin(t * 1.7 + big * 9.0);
                float edge = saturate(0.62 - split) * saturate(0.62 - split); // near a crack the crust itself is still hot
                float3 c = _Crust.rgb * (0.25 + 2.6 * rock * rock) + _Hot.rgb * (open * pulse + edge * 0.35 + hair * 0.30 * pulse) + _White.rgb * core * core * pulse * 0.8;
                float3 V = (GetCameraPositionWS() - W) / max(far, 0.01); c += _Hot.rgb * 0.035 * pow(1.0 - saturate(abs(dot(V, i.normalWS))), 3.0); // the air over it glows when you look along it
                return Finish(c, 1, W, i.positionCS);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Crust, _Hot, _White; half _Speed;
            CBUFFER_END
            struct In { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v)
            {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 W = TransformObjectToWorld(v.positionOS.xyz); float t = _Time.y * _Speed;
                if (v.positionOS.y > -1.0) W.y += sin(W.x * 0.9 + t * 0.8) * cos(W.z * 1.1 - t * 0.6) * 0.035 + sin((W.x + W.z) * 2.3 + t * 1.3) * 0.012;
                o.positionCS = TransformWorldToHClip(W); return o;
            }
            half4 Frag(Out i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
    }
}
