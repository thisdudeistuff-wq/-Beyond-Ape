// What a monster is made of while it cannot be seen: a dark shape that thins out until only a shiver along its edges is left.
Shader "Beyond Ape/Vanish"
{
    Properties { _Faint("How gone it is", Range(0, 1)) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One ZWrite On Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Faint;
            CBUFFER_END
            struct In { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v)
            {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                float w = _Time.y * 6.0; o.positionWS += o.normalWS * (0.004 * _Faint * sin(o.positionWS.y * 38.0 + w) * sin(o.positionWS.x * 31.0 - w * 0.7));
                o.positionCS = TransformWorldToHClip(o.positionWS); return o;
            }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n = normalize(i.normalWS), v = normalize(GetWorldSpaceViewDir(i.positionWS)); half edge = pow(1.0 - saturate(dot(n, v)), 3.0);
                float crawl = 0.5 + 0.5 * sin(i.positionWS.y * 46.0 - _Time.y * 5.0 + sin(i.positionWS.x * 27.0 + _Time.y * 2.3) * 2.0);
                half solid = lerp(0.94, 0.03, saturate(_Faint * 1.15)), rim = edge * lerp(0.10, 0.34, crawl) * saturate(_Faint * 2.0); float3 c = lerp(float3(0.006, 0.006, 0.008), float3(0.075, 0.085, 0.10), saturate(rim * 4.0));
                return Finish(c, saturate(solid + rim), i.positionWS, i.positionCS);
            }
            ENDHLSL
        }
    }
}
