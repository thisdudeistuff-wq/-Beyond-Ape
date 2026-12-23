// Everything that moves: apes, monsters, cosmetics, tools. Lit by six ambient colours sampled from the map's light probes (see ProbeLit).
Shader "Beyond Ape/Character"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour (alpha: tint mask or cut-out)", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        [Normal][NoScaleOffset] _BumpMap("Normal", 2D) = "bump" {}
        [NoScaleOffset] _MaskMap("Occlusion, roughness, metal", 2D) = "white" {}
        _RoughnessOffset("Roughness offset", Range(-1, 1)) = 0
        _MetallicOffset("Metal offset", Range(-1, 1)) = 0
        [HDR] _EmissionColor("Glow", Color) = (0, 0, 0, 1)
        [NoScaleOffset] _EmissionMap("Glow map", 2D) = "white" {}
        _Rim("Fur rim light", Range(0, 2)) = 0
        [Toggle(_TINTMASK)] _TintMask("Tint only where alpha is high", Float) = 0
        [Toggle(_ALPHABLEND)] _AlphaBlend("Transparent", Float) = 0
        [Toggle(_GORE)] _Gore("Can get blood on it", Float) = 0
        [NoScaleOffset] _GoreMap("Blood pattern", 2D) = "grey" {}
        _GoreAt("Blood on hands, mouth, chest, all over", Vector) = (0, 0, 0, 0)
        [HideInInspector] _SrcBlend("", Float) = 1
        [HideInInspector] _DstBlend("", Float) = 0
        [HideInInspector] _ZWrite("", Float) = 1
        _AmbientXP("+X", Vector) = (0.30, 0.30, 0.30, 1)
        _AmbientXN("-X", Vector) = (0.30, 0.30, 0.30, 1)
        _AmbientYP("+Y", Vector) = (0.42, 0.42, 0.42, 1)
        _AmbientYN("-Y", Vector) = (0.18, 0.18, 0.18, 1)
        _AmbientZP("+Z", Vector) = (0.30, 0.30, 0.30, 1)
        _AmbientZN("-Z", Vector) = (0.30, 0.30, 0.30, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Beyond.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor, _EmissionColor, _AmbientXP, _AmbientXN, _AmbientYP, _AmbientYN, _AmbientZP, _AmbientZN, _GoreAt; half _RoughnessOffset, _MetallicOffset, _Rim, _TintMask, _AlphaBlend, _SrcBlend, _DstBlend, _ZWrite, _Gore;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap); TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap); TEXTURE2D(_GoreMap); SAMPLER(sampler_GoreMap);
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend] ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _TINTMASK
            #pragma shader_feature_local_fragment _ALPHABLEND
            #pragma shader_feature_local _GORE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            struct In
            {
                float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0;
            #if defined(_GORE)
                half4 color : COLOR; // where blood gets on it
            #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Out
            {
                float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2;
            #if defined(_GORE)
                half gore : TEXCOORD3;
            #endif
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Out Vert(In v)
            {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.uv = v.uv;
            #if defined(_GORE)
                half4 g = v.color * _GoreAt; o.gore = saturate(max(max(g.x, g.y), max(g.z, g.w)));
            #endif
                return o;
            }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); float3 W = i.positionWS, N = normalize(i.normalWS); half3 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv).rgb;
                float3 T, B; bool ok; Frame(W, i.uv, N, T, B, ok); float3 tn = normalize(UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv)));
                Surf s; s.N = N; s.n = ok ? normalize(T * tn.x + B * tn.y + N * tn.z) : N; s.V = normalize(GetCameraPositionWS() - W); s.rough = clamp(mask.g + _RoughnessOffset, 0.05, 1.0); s.metal = saturate(mask.b + _MetallicOffset); s.ao = mask.r; s.rim = _Rim;
            #if defined(_TINTMASK)
                s.albedo = tex.rgb * lerp(1.0, _BaseColor.rgb, tex.a);
            #else
                s.albedo = tex.rgb * _BaseColor.rgb;
            #endif
            #if defined(_GORE)
                if (i.gore > 0.01)
                {
                    half p = SAMPLE_TEXTURE2D(_GoreMap, sampler_GoreMap, i.uv * 3.0).r, b = smoothstep(1.02 - i.gore * 0.90, 1.32 - i.gore * 0.95, p); // the more there is, the more of the pattern fills in
                    s.albedo = lerp(s.albedo, float3(0.062, 0.0036, 0.0032) * (0.45 + 1.6 * tex.g), b * 0.94); s.rough = lerp(s.rough, 0.30, b * 0.85); s.rim *= 1.0 - 0.8 * b; s.metal *= 1.0 - b;
                }
            #endif
                s.emission = _EmissionColor.rgb * SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).rgb;
                float3 nn = s.n * s.n, irr = nn.x * (s.n.x > 0 ? _AmbientXP.rgb : _AmbientXN.rgb) + nn.y * (s.n.y > 0 ? _AmbientYP.rgb : _AmbientYN.rgb) + nn.z * (s.n.z > 0 ? _AmbientZP.rgb : _AmbientZN.rgb);
                const float3 lw = float3(0.3, 0.6, 0.1); float3 D = float3(dot(_AmbientXP.rgb - _AmbientXN.rgb, lw), dot(_AmbientYP.rgb - _AmbientYN.rgb, lw), dot(_AmbientZP.rgb - _AmbientZN.rgb, lw)); float dl = length(D), sum = dot(_AmbientXP.rgb + _AmbientXN.rgb + _AmbientYP.rgb + _AmbientYN.rgb + _AmbientZP.rgb + _AmbientZN.rgb, lw) / 6.0;
                float directional = saturate(dl / max(sum * 3.0, 1e-3)); D = dl > 1e-4 ? D / dl : float3(0, 1, 0); half alpha = 1;
            #if defined(_ALPHABLEND)
                alpha = tex.a * _BaseColor.a;
            #endif
                return Finish(Shade(s, irr, D, directional, W), alpha, W, i.positionCS);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "BeyondShadow.hlsl"
            half4 Frag(ShadowOut i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "BeyondShadow.hlsl"
            half4 Frag(ShadowOut i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
