// Walls, floors, pipes and furniture. Large surfaces use baked light maps with direction; small ones carry their light in vertex colours.
Shader "Beyond Ape/World"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        [Normal][NoScaleOffset] _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Range(0, 2)) = 1
        [NoScaleOffset] _MaskMap("Occlusion, roughness, metal", 2D) = "white" {}
        _RoughnessOffset("Roughness offset", Range(-1, 1)) = 0
        _MetallicOffset("Metal offset", Range(-1, 1)) = 0
        _UVScale("Texture tiles across the UV range", Float) = 1
        [NoScaleOffset] _MacroMap("Large-scale grime", 2D) = "black" {}
        _Grime("Grime", Range(0, 1.5)) = 0.8
        _Wet("Puddles on the floor", Range(0, 1)) = 0
        _Decay("Rot: torn wallpaper, soaked carpet, brown ceilings", Range(0, 1)) = 0
        [Toggle(_VERTEXLIT)] _VertexLit("Light stored in vertex colours", Float) = 0
        [NoScaleOffset] _BakedMap("Light", 2D) = "grey" {}
        [NoScaleOffset] _BakedDirection("Light direction", 2D) = "grey" {}
        _LightScale("Light strength", Float) = 1
        [Toggle(_ALPHATEST_ON)] _AlphaClip("Cut out holes", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Beyond.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; float _UVScale, _LightScale; half _BumpScale, _RoughnessOffset, _MetallicOffset, _Grime, _Wet, _Decay, _VertexLit, _AlphaClip, _Cull;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap); TEXTURE2D(_MacroMap); SAMPLER(sampler_MacroMap);
        TEXTURE2D(_BakedMap); SAMPLER(sampler_BakedMap); TEXTURE2D(_BakedDirection); SAMPLER(sampler_BakedDirection);
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _VERTEXLIT
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            // normal.w holds the room number, in 1/127 steps
            struct In { float4 positionOS : POSITION; float4 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; half3 power : TEXCOORD3; half4 baked : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v)
            {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS.xyz); o.uv = v.uv * _UVScale; o.power = ZoneLight(v.normalOS.w * 127.0);
            #if defined(_VERTEXLIT)
                o.baked = v.color;
            #else
                o.baked = half4(v.uv1, 0, 1);
            #endif
                return o;
            }
            half4 Frag(Out i, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
            #if defined(_ALPHATEST_ON)
                clip(tex.a - 0.45);
            #endif
                float3 W = i.positionWS, N = normalize(i.normalWS); N = IS_FRONT_VFACE(facing, true, false) ? N : -N;
                half3 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv).rgb; float3 T, B; bool ok; Frame(W, i.uv, N, T, B, ok);
                float3 tn = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale); tn = normalize(tn);
                Surf s; s.N = N; s.n = ok ? normalize(T * tn.x + B * tn.y + N * tn.z) : N; s.V = normalize(GetCameraPositionWS() - W); s.albedo = tex.rgb * _BaseColor.rgb; s.rough = clamp(mask.g + _RoughnessOffset, 0.05, 1.0); s.metal = saturate(mask.b + _MetallicOffset); s.ao = mask.r; s.emission = 0; s.rim = 0;
                // Slow grime over whole walls, heavier near the floor, so tiling never shows.
                bool flat = abs(N.y) > 0.6; half3 mc = SAMPLE_TEXTURE2D(_MacroMap, sampler_MacroMap, (flat ? W.xz : float2(W.x + W.z, W.y * 0.7)) * 0.115).rgb; float low = flat ? 0.0 : smoothstep(0.9, 0.0, frac(W.y / 40.0) * 40.0);
                float g = saturate(mc.r * 0.75 + mc.g * 0.35 * (1.0 - abs(N.y)) + low * 0.35) * _Grime; s.albedo *= lerp(1.0, float3(0.60, 0.53, 0.42), g * 0.75) * (0.90 + 0.2 * mc.b); s.rough = clamp(s.rough + (mc.b - 0.5) * 0.22 + g * 0.12, 0.05, 1.0);
                // Wallpaper that has given up: torn off down to the plaster, damp creeping up from the floor, brown runs from the ceiling.
                if (_Decay > 0.0 && !flat)
                {
                    float h = frac(W.y / 40.0) * 40.0; half3 rot = SAMPLE_TEXTURE2D(_MacroMap, sampler_MacroMap, float2(W.x + W.z, W.y * 0.42) * 0.47).rgb; float torn = mc.r * 0.56 + rot.r * 0.60, bare = smoothstep(0.66, 0.675, torn) * _Decay, curl = (smoothstep(0.58, 0.66, torn) - smoothstep(0.66, 0.675, torn)) * _Decay;
                    float line1 = 0.16 + rot.r * 0.75 + mc.r * 0.35, rise = smoothstep(line1, line1 - 0.30, h) * _Decay, edge = saturate(1.0 - abs(h - line1) * 28.0) * _Decay, run = smoothstep(0.04, 0.45, rot.g) * _Decay;
                    s.albedo = lerp(s.albedo * (1.0 - 0.50 * curl), float3(0.225, 0.185, 0.130) * (0.55 + 0.9 * rot.b), bare); s.albedo *= lerp(1.0, float3(0.46, 0.38, 0.27), saturate(rise * 0.85 + run * 0.75)) * (1.0 - 0.30 * edge);
                    s.n = normalize(lerp(s.n, N, bare * 0.7)); s.ao *= 1.0 - 0.35 * curl; s.rough = clamp(s.rough + bare * 0.15 - rise * 0.10, 0.05, 1.0);
                }
                // Carpets and ceilings soak it up: broad dark patches with a darker rim where they dried.
                else if (_Decay > 0.0)
                {
                    half3 rot = SAMPLE_TEXTURE2D(_MacroMap, sampler_MacroMap, W.xz * 0.29 + 0.37).rgb; float soak = mc.r * 0.55 + rot.r * 0.55, patch0 = smoothstep(0.36, 0.47, soak), rim0 = saturate(1.0 - abs(soak - 0.40) * 32.0), deep0 = smoothstep(0.62, 0.70, soak);
                    s.albedo *= lerp(1.0, float3(0.55, 0.46, 0.34), patch0 * _Decay) * (1.0 - (0.34 * rim0 + 0.45 * deep0) * _Decay); s.rough = clamp(s.rough - 0.12 * deep0 * _Decay, 0.05, 1.0);
                }
                // Standing water: damp round the edge, then a clean line, and flat and shining inside it. It follows its reflection to the walls of this room.
                float still = 0.0; float3 look = reflect(-s.V, s.n);
                if (_Wet > 0.0 && N.y > 0.6) { float edge = lerp(0.12, 0.02, saturate(_Wet * 1.6 - 0.5)), damp = smoothstep(0.02, 0.32, mc.r) * _Wet, pool = smoothstep(0.37 - edge, 0.37 + edge, mc.r + (mask.r - 0.8) * 0.22) * _Wet; s.albedo *= (1.0 - 0.38 * damp) * (1.0 - 0.45 * pool); s.rough = lerp(s.rough * (1.0 - 0.25 * damp), 0.06, pool * 0.95); s.n = normalize(lerp(s.n, N, pool * 0.93)); s.ao = lerp(s.ao, 1.0, pool); look = reflect(-s.V, s.n); still = saturate(pool * 1.7 - 0.5); if (still > 0.02) look = Bent(W, look); }
                float3 irr, D; float directional;
            #if defined(_VERTEXLIT)
                const float3 up = float3(0.18, 0.95, 0.22); irr = i.baked.rgb * i.baked.rgb * _LightScale * (0.78 + 0.22 * clamp(1.0 + 2.2 * (dot(s.n, up) - dot(N, up)), 0.0, 2.0)); D = up; directional = 0.25;
            #else
                const float3 B0 = float3(0.8164966, 0.0, 0.5773503), B1 = float3(-0.4082483, 0.7071068, 0.5773503), B2 = float3(-0.4082483, -0.7071068, 0.5773503);
                float3 lm = SAMPLE_TEXTURE2D_LOD(_BakedMap, sampler_BakedMap, i.baked.xy, 0).rgb * _LightScale, r = SAMPLE_TEXTURE2D_LOD(_BakedDirection, sampler_BakedDirection, i.baked.xy, 0).rgb; float mean = max((r.x + r.y + r.z) / 3.0, 0.02);
                float3 w = max(float3(dot(tn, B0), dot(tn, B1), dot(tn, B2)), 0.0); w *= w; w /= max(w.x + w.y + w.z, 1e-3); irr = lm * clamp(dot(r, w) / mean, 0.0, 2.4);
                float3 dt = B0 * r.x + B1 * r.y + B2 * r.z; directional = saturate((max(r.x, max(r.y, r.z)) - min(r.x, min(r.y, r.z))) / (mean * 1.6)); dt = normalize(dt + float3(0, 0, 0.02)); D = normalize(T * dt.x + B * dt.y + N * dt.z);
            #endif
                return Finish(ShadeWith(s, irr * i.power * Gloom(W) + _Night.rgb * (0.75 + 0.25 * s.n.y), D, directional, W, look, still), 1, W, i.positionCS);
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
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "BeyondShadow.hlsl"
            half4 Frag(ShadowOut i) : SV_Target
            {
            #if defined(_ALPHATEST_ON)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv * _UVScale).a - 0.45);
            #endif
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_instancing
            #include "BeyondShadow.hlsl"
            half4 Frag(ShadowOut i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            #if defined(_ALPHATEST_ON)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv * _UVScale).a - 0.45);
            #endif
                return i.positionCS.z;
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
