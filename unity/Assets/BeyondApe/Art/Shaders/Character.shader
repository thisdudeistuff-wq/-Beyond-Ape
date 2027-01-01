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
        _SoakAt("Middle of a cut that soaks the fur, and how much", Vector) = (0, 0, 0, 0)
        _SoakOut("Which way that cut faces, and how wide it is", Vector) = (0, 1, 0, 0.05)
        _SoakAt2("The second cut", Vector) = (0, 0, 0, 0)
        _SoakOut2("The second cut", Vector) = (0, 1, 0, 0.05)
        [Toggle(_BLEED)] _Bleeds("Blood runs over it", Float) = 0
        [NoScaleOffset] _FlowMap("Running blood: thickness, lean to the side, lean down", 2D) = "grey" {}
        _BleedAt("Middle of the cut, and how much runs", Vector) = (0, 0, 0, 0.46)
        _BleedDown("Which way it runs, and how far it has got", Vector) = (0, -1, 0, 0)
        _BleedSide("Across that, and 1 if the inside is covered over", Vector) = (1, 0, 0, 0)
        [Toggle(_SHADED)] _Shaded("The shade of its corners is in the mesh", Float) = 0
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
            float4 _BaseMap_ST, _BleedAt, _BleedDown, _BleedSide, _SoakAt, _SoakOut, _SoakAt2, _SoakOut2; half4 _BaseColor, _EmissionColor, _AmbientXP, _AmbientXN, _AmbientYP, _AmbientYN, _AmbientZP, _AmbientZN, _GoreAt; half _RoughnessOffset, _MetallicOffset, _Rim, _Shaded, _TintMask, _AlphaBlend, _SrcBlend, _DstBlend, _ZWrite, _Gore, _Bleeds;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap); TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap); TEXTURE2D(_GoreMap); SAMPLER(sampler_GoreMap); TEXTURE2D(_FlowMap); SAMPLER(sampler_FlowMap);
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
            #pragma shader_feature_local _SHADED
            #pragma shader_feature_local_fragment _BLEED
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            struct In
            {
                float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0;
            #if defined(_GORE) || defined(_SHADED)
                half4 color : COLOR; // where blood gets on it, or how much light reaches it
            #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Out
            {
                float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2;
            #if defined(_GORE)
                half gore : TEXCOORD3;
            #endif
            #if defined(_SHADED)
                half shade : TEXCOORD4;
            #endif
                UNITY_VERTEX_OUTPUT_STEREO
            };
            // Blood creeps into the fur around a cut: a hand's width along it, and further where it can run down.
            half Soaked(float3 W, float4 at, float4 face)
            {
                float3 r = W - at.xyz; float u = dot(r, face.xyz), d = length(r - face.xyz * u), reach = 0.045 + 0.10 * at.w;
                float k = max(abs(u) / reach, (d - face.w) / reach) * lerp(1.0, 0.6, saturate(-r.y * 14.0)); return min(1.0, at.w * 1.5) * saturate(1.5 - k * 1.25);
            }
            Out Vert(In v)
            {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.uv = v.uv;
            #if defined(_GORE)
                half4 g = v.color * _GoreAt; o.gore = saturate(max(max(max(g.x, g.y), max(g.z, g.w)), max(Soaked(o.positionWS, _SoakAt, _SoakOut), Soaked(o.positionWS, _SoakAt2, _SoakOut2))));
            #endif
            #if defined(_SHADED)
                o.shade = v.color.r;
            #endif
                return o;
            }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); float3 W = i.positionWS; half3 N = half3(normalize(i.normalWS)), mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv).rgb;
                half3 T, B; bool ok; Frame(W, i.uv, N, T, B, ok); half3 tn = normalize(UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv)));
                Surf s; s.N = N; s.n = ok ? normalize(T * tn.x + B * tn.y + N * tn.z) : N; s.V = half3(normalize(GetCameraPositionWS() - W)); s.rough = clamp(mask.g + _RoughnessOffset, 0.05, 1.0); s.metal = saturate(mask.b + _MetallicOffset); s.ao = mask.r; s.rim = _Rim;
            #if defined(_TINTMASK)
                s.albedo = tex.rgb * lerp(half3(1.0, 1.0, 1.0), _BaseColor.rgb, tex.a);
            #else
                s.albedo = tex.rgb * _BaseColor.rgb;
            #endif
            #if defined(_SHADED)
                s.albedo *= i.shade;
            #endif
            #if defined(_GORE)
                if (i.gore > 0.01)
                {
                    // The more there is, the more of the pattern fills in. It creeps along the hairs, so its edge is never a clean line. Thin, it only dyes what is under it; where it lies thick it is nearly black, and wet.
                    half p = SAMPLE_TEXTURE2D(_GoreMap, sampler_GoreMap, i.uv * 3.0).r * 0.66 + SAMPLE_TEXTURE2D(_GoreMap, sampler_GoreMap, i.uv.yx * 13.0).r * 0.34 + (tn.x + tn.y) * 0.16, from = 1.02 - i.gore * 0.90, dye = smoothstep(from - 0.05, from + 0.13, p), b = smoothstep(from + 0.10, from + 0.42, p);
                    s.albedo *= exp2(-dye * half3(0.62, 3.7, 4.0)); s.albedo = lerp(s.albedo, half3(0.074, 0.0036, 0.0030) * (0.45 + 1.5 * tex.g), b * 0.92); s.n = normalize(lerp(s.n, s.N, b * 0.35)); s.rough = lerp(lerp(s.rough, 0.46, dye * 0.8), 0.20, b * 0.9); s.rim *= 1.0 - 0.8 * dye; s.metal *= 1.0 - dye;
                }
            #endif
            #if defined(_BLEED)
                {
                    // Two sheets of blood slide over the cut at different speeds, straight down it, however it is turned. Thin, it stains what is under it; thick, it hides it.
                    float3 r = W - _BleedAt.xyz; float2 f = float2(dot(r, _BleedSide.xyz), dot(r, _BleedDown.xyz)); float run = _BleedDown.w; half hidden = _BleedSide.w, much = _BleedAt.w;
                    half3 h = SAMPLE_TEXTURE2D(_FlowMap, sampler_FlowMap, f * float2(4.6, 2.3) - float2(0, run)).rgb, k = SAMPLE_TEXTURE2D(_FlowMap, sampler_FlowMap, f * float2(9.4, 4.1) + float2(0.37, -run * 1.6)).rgb; half wide = SAMPLE_TEXTURE2D(_FlowMap, sampler_FlowMap, f.yx * float2(1.9, 1.3) + float2(-run * 0.4, 0.61)).r;
                    half high = h.r * 0.48 + k.r * 0.20 + wide * 0.32, thick = saturate((high - 1.0 + much * 1.06) * 2.1); half2 lean = (h.gb - 0.5) * 1.5 + (k.gb - 0.5) * 0.7; half wet = saturate(thick * 5.0);
                    s.albedo *= exp2(-(0.76 * min(much, 0.6) + 1.5 * thick) * half3(0.55, 3.6, 3.9)); s.albedo = lerp(s.albedo, half3(0.150, 0.0062, 0.0050), smoothstep(0.30, 0.85, thick) * 0.94);
                    s.n = normalize(s.n * (1.0 - 0.45 * wet) + s.N * 0.45 * wet - (_BleedSide.xyz * lean.x + _BleedDown.xyz * lean.y) * wet * 0.6); s.rough = lerp(s.rough * 0.62, 0.13, wet); s.ao = lerp(s.ao, 1.0, thick * 0.6);
                    s.albedo = lerp(s.albedo, half3(0.105, 0.0070, 0.0058) * (0.75 + 0.5 * high), hidden); s.n = normalize(lerp(s.n, s.N, hidden * 0.7)); s.rough = lerp(s.rough, 0.34, hidden); s.rim *= 1.0 - 0.7 * wet; s.metal = 0;
                }
            #endif
                s.emission = _EmissionColor.rgb * SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).rgb;
                half3 D; half directional; half3 irr = Around(s.n, half3(_AmbientXP.rgb), half3(_AmbientXN.rgb), half3(_AmbientYP.rgb), half3(_AmbientYN.rgb), half3(_AmbientZP.rgb), half3(_AmbientZN.rgb), D, directional); half alpha = 1;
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
