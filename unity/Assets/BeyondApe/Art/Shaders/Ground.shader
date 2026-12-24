// Open ground: grass, with gravel, mud and rock painted over it. The higher parts of each layer win, so edges look like stones in soil and not like a blur.
Shader "Beyond Ape/Ground"
{
    Properties
    {
        [MainTexture] _BaseMap("Grass", 2D) = "white" {}
        [Normal][NoScaleOffset] _BumpMap("Grass normal", 2D) = "bump" {}
        [NoScaleOffset] _Layer1Map("Gravel (red)", 2D) = "white" {}
        [Normal][NoScaleOffset] _Layer1Normal("Gravel normal", 2D) = "bump" {}
        [NoScaleOffset] _Layer2Map("Mud (green)", 2D) = "white" {}
        [Normal][NoScaleOffset] _Layer2Normal("Mud normal", 2D) = "bump" {}
        [NoScaleOffset] _Layer3Map("Rock (blue)", 2D) = "white" {}
        [Normal][NoScaleOffset] _Layer3Normal("Rock normal", 2D) = "bump" {}
        _Tint("Colour of the grass", Color) = (1, 1, 1, 1)
        _UVScale("Texture tiles across the UV range", Float) = 1
        _RockScale("Rock tiles per metre", Float) = 0.29
        [NoScaleOffset] _MacroMap("Large-scale patches", 2D) = "black" {}
        _Wet("Puddles in the mud", Range(0, 1)) = 0.8
        [NoScaleOffset] _BakedMap("Light", 2D) = "grey" {}
        [NoScaleOffset] _BakedDirection("Light direction", 2D) = "grey" {}
        _LightScale("Light strength", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Beyond.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _Tint; float _UVScale, _LightScale, _RockScale; half _Wet;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_Layer1Map); TEXTURE2D(_Layer1Normal); TEXTURE2D(_Layer2Map); TEXTURE2D(_Layer2Normal); TEXTURE2D(_Layer3Map); TEXTURE2D(_Layer3Normal);
        TEXTURE2D(_MacroMap); SAMPLER(sampler_MacroMap); TEXTURE2D(_BakedMap); SAMPLER(sampler_BakedMap); TEXTURE2D(_BakedDirection);
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            struct In { float4 positionOS : POSITION; float4 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; half3 power : TEXCOORD3; float2 baked : TEXCOORD4; half3 layers : TEXCOORD5; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v)
            {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS.xyz); o.uv = v.uv * _UVScale; o.power = ZoneLight(v.normalOS.w * 127.0); o.baked = v.uv1; o.layers = v.color.rgb; return o;
            }
            half Tall(half3 c) { return sqrt(dot(c, half3(0.3, 0.59, 0.11))); }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 W = i.positionWS, N = normalize(i.normalWS), T, B; bool ok; Frame(W, i.uv, N, T, B, ok); float2 gx = ddx(i.uv), gy = ddy(i.uv);
                half3 mc = SAMPLE_TEXTURE2D(_MacroMap, sampler_MacroMap, W.xz * 0.061).rgb, md = SAMPLE_TEXTURE2D(_MacroMap, sampler_MacroMap, W.zx * 0.23 + 0.31).rgb;
                half3 w = saturate(i.layers + (md.b - 0.5) * 0.35 * saturate(i.layers * 6.0)); half g = saturate(1.0 - w.r - w.g - w.b);
                // Grass, looked at twice at different sizes so that the pattern never shows. Dry and lush patches come from the slow map.
                half3 c0 = 0, c1 = 0, c2 = 0, c3 = 0; half3 grass = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb, far = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.yx * 0.37 + 0.21).rgb; c0 = lerp(grass, far, 0.40) * _Tint.rgb * lerp(half3(0.72, 0.86, 0.70), half3(1.42, 1.16, 0.82), saturate(mc.r * 0.9 + md.b * 0.45)); float3 n0 = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, i.uv), 1.0);
                float3 n1 = float3(0, 0, 1), n2 = n1, n3 = n1; bool side = abs(N.x) > abs(N.z); bool steep = abs(N.y) < 0.72; float2 ur = (steep ? (side ? W.zy : W.xy) : W.xz) * _RockScale, rx = (steep ? (side ? ddx(W).zy : ddx(W).xy) : ddx(W).xz) * _RockScale, ry = (steep ? (side ? ddy(W).zy : ddy(W).xy) : ddy(W).xz) * _RockScale;
                [branch] if (w.r > 0.01) { c1 = SAMPLE_TEXTURE2D_GRAD(_Layer1Map, sampler_BaseMap, i.uv, gx, gy).rgb; n1 = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_Layer1Normal, sampler_BaseMap, i.uv, gx, gy), 1.0); }
                [branch] if (w.g > 0.01) { c2 = SAMPLE_TEXTURE2D_GRAD(_Layer2Map, sampler_BaseMap, i.uv, gx, gy).rgb; n2 = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_Layer2Normal, sampler_BaseMap, i.uv, gx, gy), 1.0); }
                [branch] if (w.b > 0.01) { c3 = SAMPLE_TEXTURE2D_GRAD(_Layer3Map, sampler_BaseMap, ur, rx, ry).rgb; n3 = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_Layer3Normal, sampler_BaseMap, ur, rx, ry), 1.0); }
                half4 q = half4(g + Tall(c0) * 0.55, w.r + Tall(c1) * 0.75, w.g + Tall(c2) * 0.65, w.b + Tall(c3) * 0.75) * step(0.01, half4(g, w)); half top = max(max(q.x, q.y), max(q.z, q.w)) - 0.22; q = max(q - top, 0.0); q /= dot(q, 1.0);
                Surf s; s.N = N; s.V = normalize(GetCameraPositionWS() - W); s.albedo = c0 * q.x + c1 * q.y + c2 * q.z + c3 * q.w; s.metal = 0; s.emission = 0; s.rim = 0; s.rough = dot(q, half4(0.88, 0.82, 0.62, 0.74)); s.ao = saturate(0.55 + Tall(s.albedo) * 0.9);
                float3 rock = steep ? (side ? float3(0, n3.y, n3.x) : float3(n3.x, n3.y, 0)) : float3(n3.x, 0, n3.y), flat = n0 * q.x + n1 * q.y + n2 * q.z; float3 n = normalize(N * max(flat.z + n3.z * q.w, 0.05) + (ok ? T * flat.x + B * flat.y : 0) + rock * q.w);
                // Rain stands in the mud.
                float pool = smoothstep(0.30, 0.52, md.r * 0.75 + mc.r * 0.5 - Tall(c2) * 0.35) * q.z * _Wet * smoothstep(0.90, 0.98, N.y); s.albedo *= 1.0 - 0.50 * pool - 0.22 * q.z * _Wet; s.rough = lerp(s.rough, 0.05, pool); n = normalize(lerp(n, N, pool * 0.95)); s.ao = lerp(s.ao, 1.0, pool); s.n = n;
                const float3 B0 = float3(0.8164966, 0.0, 0.5773503), B1 = float3(-0.4082483, 0.7071068, 0.5773503), B2 = float3(-0.4082483, -0.7071068, 0.5773503); float3 tn = ok ? float3(dot(n, T), dot(n, B), dot(n, N)) : float3(0, 0, 1);
                float3 lm = SAMPLE_TEXTURE2D_LOD(_BakedMap, sampler_BakedMap, i.baked, 0).rgb * _LightScale, r = SAMPLE_TEXTURE2D_LOD(_BakedDirection, sampler_BakedMap, i.baked, 0).rgb; float mean = max((r.x + r.y + r.z) / 3.0, 0.02);
                float3 k = max(float3(dot(tn, B0), dot(tn, B1), dot(tn, B2)), 0.0); k *= k; k /= max(k.x + k.y + k.z, 1e-3); float3 irr = lm * clamp(dot(r, k) / mean, 0.0, 2.4);
                float3 dt = B0 * r.x + B1 * r.y + B2 * r.z; float directional = saturate((max(r.x, max(r.y, r.z)) - min(r.x, min(r.y, r.z))) / (mean * 1.6)); dt = normalize(dt + float3(0, 0, 0.02)); float3 D = ok ? normalize(T * dt.x + B * dt.y + N * dt.z) : N;
                return Finish(Shade(s, irr * i.power * Gloom(W) + _Night.rgb * (0.75 + 0.25 * s.n.y), D, directional, W), 1, W, i.positionCS);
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
            half4 Frag(ShadowOut i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); return i.positionCS.z; }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
