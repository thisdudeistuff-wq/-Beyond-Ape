// Unity UI that must never sink into a wall: messages, the wrist menu and the loading card. Otherwise the same as UI/Default.
Shader "Beyond Ape/UI Overlay"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite", 2D) = "white" {} _Color("Tint", Color) = (1, 1, 1, 1)
        _StencilComp("Stencil comparison", Float) = 8 _Stencil("Stencil id", Float) = 0 _StencilOp("Stencil operation", Float) = 0 _StencilWriteMask("Stencil write mask", Float) = 255 _StencilReadMask("Stencil read mask", Float) = 255 _ColorMask("Colour mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue" = "Overlay" "IgnoreProjector" = "True" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off ZWrite Off ZTest Always ColorMask [_ColorMask]
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            Name "Default"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); half4 _Color, _TextureSampleAdd; float4 _ClipRect;
            struct In { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 at : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v) { Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.color = v.color * _Color; o.uv = v.uv; o.at = v.positionOS.xy; return o; }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 c = (SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) + _TextureSampleAdd) * i.color;
            #if defined(UNITY_UI_CLIP_RECT)
                float2 inside = step(_ClipRect.xy, i.at) * step(i.at, _ClipRect.zw); c.a *= inside.x * inside.y;
            #endif
                return c;
            }
            ENDHLSL
        }
    }
}
