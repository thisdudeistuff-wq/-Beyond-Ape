// The open face of a clean cut. What shows is looked up in a 3D scan of the whole body (see Anatomy.cs and Slicer.cs), so it is right at every place and every angle: skin, fat, muscle along its fibres, bone with its marrow, and whatever organ is there.
Shader "Beyond Ape/Cut"
{
    Properties
    {
        [NoScaleOffset] _FlowMap("Running blood: thickness, lean to the side, lean down", 2D) = "grey" {}
        _BleedAt("Middle of the cut, and how much runs", Vector) = (0, 0, 0, 0.46)
        _BleedDown("Which way it runs, and how far it has got", Vector) = (0, -1, 0, 0)
        _BleedSide("Across that, and 1 if the inside is covered over", Vector) = (1, 0, 0, 0)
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
            float4 _BleedAt, _BleedDown, _BleedSide; half4 _AmbientXP, _AmbientXN, _AmbientYP, _AmbientYN, _AmbientZP, _AmbientZN;
        CBUFFER_END
        TEXTURE2D(_FlowMap); SAMPLER(sampler_FlowMap);
        // The scan: how deep under the skin, how far from bone, from an organ, from the wall of a hollow. Then what colour that organ has and how patterned it is. Then plain noise.
        TEXTURE3D(_FleshMap); SAMPLER(sampler_FleshMap); TEXTURE3D(_FleshTone); SAMPLER(sampler_FleshTone); TEXTURE3D(_FleshGrain); SAMPLER(sampler_FleshGrain); float4 _FleshBox;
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
            struct In { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 spot : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float3 spot : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v)
            {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.spot = v.spot.xyz; return o;
            }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 q = i.spot, W = i.positionWS, N = normalize(i.normalWS); float3 along = q * float3(1.0, 0.09, 1.0);
                float4 near = SAMPLE_TEXTURE3D(_FleshMap, sampler_FleshMap, q * _FleshBox.xyz); half4 tone = SAMPLE_TEXTURE3D(_FleshTone, sampler_FleshTone, q * _FleshBox.xyz);
                // Everything patterned fades out where it would be finer than a pixel, so nothing glitters from afar. Organs have larger patterns than flesh.
                float3 fw = fwidth(q); float px0 = max(fw.x, max(fw.y, fw.z)); half show = saturate(1.6 - px0 / 0.0022), broadShow = saturate(1.6 - px0 / 0.009); bool part = near.b < 0.375;
                half grain = lerp(0.5, SAMPLE_TEXTURE3D(_FleshGrain, sampler_FleshGrain, along * 13.0).r, show), fine = lerp(0.5, SAMPLE_TEXTURE3D(_FleshGrain, sampler_FleshGrain, q * (part ? 2.7 : 8.6) + 0.37).r, part ? broadShow : show), wide = lerp(0.62, SAMPLE_TEXTURE3D(_FleshGrain, sampler_FleshGrain, along * float3(1.0, 2.0, 1.0) * 2.1 + 0.11).r, broadShow);
                float skin = near.r * 0.064 - 0.012, bone = near.g * 0.032 - 0.012, organ = near.b * 0.032 - 0.012, hollow = near.a * 0.032 - 0.012, w = max(0.0007, fwidth(skin) * 0.7);

                // Muscle: fibres in bundles, with pale sheets between them. A cut across shows their ends, a cut along them shows streaks.
                half sheet = 1.0 - smoothstep(0.0, 0.050, abs(wide - 0.5)), deep = smoothstep(0.006, 0.020, skin); float3 c = lerp(float3(0.205, 0.0072, 0.0092), float3(0.42, 0.040, 0.034), saturate(grain * 1.5 - 0.25)); c = lerp(c, float3(0.62, 0.34, 0.26), sheet * 0.55); half rough = 0.42, ao = 1.0; float high = grain * 0.0007 - sheet * 0.0006;
                // Fat under the skin, and the skin itself.
                float d = skin + (fine - 0.5) * 0.0026; half fat = 1.0 - smoothstep(0.0072 - w, 0.0072 + w, d), hide = 1.0 - smoothstep(0.0036 - w, 0.0036 + w, d);
                c = lerp(c, float3(0.74, 0.47, 0.17) * (0.72 + 0.5 * fine), fat); c = lerp(c, float3(0.37, 0.155, 0.110), hide); c = lerp(c, float3(0.040, 0.019, 0.013), 1.0 - smoothstep(0.0008, 0.0024, d)); rough = lerp(rough, 0.36, fat); high += fat * (0.0010 + fine * 0.0009);
                // The hollows of the chest and the belly, and what lies in them.
                half gap = 1.0 - smoothstep(-w, w, hollow); c = lerp(c, float3(0.022, 0.0020, 0.0024), gap); ao = lerp(ao, 0.55, gap); high -= gap * min(0.012, -hollow * 0.8);
                half folds = (1.0 - smoothstep(0.015, 0.085, abs(fine - 0.5))) * broadShow; half in_ = 1.0 - smoothstep(-w, w, organ); float3 t = tone.rgb * tone.rgb; t *= lerp(1.0, 0.40, folds * saturate(tone.a * 1.3)) * (0.88 + 0.24 * grain) * lerp(1.0, 0.80 + 0.4 * fine, tone.a);
                c *= 1.0 - 0.75 * (1.0 - smoothstep(0.0002, 0.0026, organ)); c = lerp(c, t, in_); c = lerp(c, t * float3(0.62, 0.34, 0.36), in_ * smoothstep(-0.0024, -0.0004, organ)); rough = lerp(rough, 0.30, in_); ao = lerp(ao, 1.0, in_); high += in_ * (min(0.008, -organ) * 0.45 + 0.004 - folds * tone.a * 0.0016);
                // Bone: a hard shell, and red sponge inside it.
                half hard = 1.0 - smoothstep(-w * 0.8, w * 0.8, bone), core = smoothstep(0.0026, 0.0046, -bone); c *= 1.0 - 0.72 * (1.0 - smoothstep(0.0004, 0.0030, bone)); float3 k = lerp(float3(0.80, 0.70, 0.50) * (0.92 + 0.12 * grain), float3(0.33, 0.040, 0.030) * (0.55 + 1.1 * fine), core); c = lerp(c, k, hard); rough = lerp(rough, lerp(0.34, 0.55, core), hard); ao = lerp(ao, 1.0, hard); high += hard * 0.0016 * (1.0 - core * (0.55 + fine * 0.5));

                // What stands out catches the light.
                Surf s; float3 px = ddx(W), py = ddy(W), r1 = cross(py, N), r2 = cross(N, px); float det = dot(px, r1); float3 lean3 = (ddx(high) * r1 + ddy(high) * r2) * (det < 0.0 ? -1.0 : 1.0); float3 bent = abs(det) * N - lean3; float size = length(bent); s.N = N; s.n = size > 1e-12 ? normalize(lerp(N, bent / size, 0.85)) : N; s.V = normalize(GetCameraPositionWS() - W); s.albedo = c; s.rough = rough; s.metal = 0.0; s.ao = ao; s.rim = 0.0; s.emission = 0.0;
                {
                    // Two sheets of blood slide over the cut, straight down it, however it is turned: the same as on everything else that is open (see Character.shader).
                    float3 dn = _BleedDown.xyz - N * dot(N, _BleedDown.xyz); float st = length(dn); dn = st > 0.12 ? dn / st : normalize(cross(N, abs(N.y) > 0.7 ? float3(0, 0, 1) : float3(0, 1, 0))); float3 sd = cross(N, dn);     // every face of a piece has its own way down
                    float3 r = W - _BleedAt.xyz; float2 f = float2(dot(r, sd), dot(r, dn)); float run = _BleedDown.w; half hidden = _BleedSide.w, much = _BleedAt.w;
                    half3 h = SAMPLE_TEXTURE2D(_FlowMap, sampler_FlowMap, f * float2(4.6, 2.3) - float2(0, run)).rgb, j = SAMPLE_TEXTURE2D(_FlowMap, sampler_FlowMap, f * float2(9.4, 4.1) + float2(0.37, -run * 1.6)).rgb; half broad = SAMPLE_TEXTURE2D(_FlowMap, sampler_FlowMap, f.yx * float2(1.9, 1.3) + float2(-run * 0.4, 0.61)).r;
                    half tall = h.r * 0.48 + j.r * 0.20 + broad * 0.32, thick = saturate((tall - 1.0 + much * 1.06) * 2.1); half2 lean = (h.gb - 0.5) * 1.5 + (j.gb - 0.5) * 0.7; half wet = saturate(thick * 5.0);
                    s.albedo *= exp2(-(0.42 * min(much, 0.6) + 1.5 * thick) * half3(0.55, 3.6, 3.9)); s.albedo = lerp(s.albedo, half3(0.150, 0.0062, 0.0050), smoothstep(0.30, 0.85, thick) * 0.94);
                    s.n = normalize(s.n * (1.0 - 0.45 * wet) + s.N * 0.45 * wet - (sd * lean.x + dn * lean.y) * wet * 0.6); s.rough = lerp(s.rough * 0.62, 0.13, wet); s.ao = lerp(s.ao, 1.0, thick * 0.6);
                    s.albedo = lerp(s.albedo, half3(0.105, 0.0070, 0.0058) * (0.75 + 0.5 * tall), hidden); s.n = normalize(lerp(s.n, s.N, hidden * 0.7)); s.rough = lerp(s.rough, 0.34, hidden);
                }
                float3 nn = s.n * s.n, irr = nn.x * (s.n.x > 0 ? _AmbientXP.rgb : _AmbientXN.rgb) + nn.y * (s.n.y > 0 ? _AmbientYP.rgb : _AmbientYN.rgb) + nn.z * (s.n.z > 0 ? _AmbientZP.rgb : _AmbientZN.rgb);
                const float3 lw = float3(0.3, 0.6, 0.1); float3 D = float3(dot(_AmbientXP.rgb - _AmbientXN.rgb, lw), dot(_AmbientYP.rgb - _AmbientYN.rgb, lw), dot(_AmbientZP.rgb - _AmbientZN.rgb, lw)); float dl = length(D), sum = dot(_AmbientXP.rgb + _AmbientXN.rgb + _AmbientYP.rgb + _AmbientYN.rgb + _AmbientZP.rgb + _AmbientZN.rgb, lw) / 6.0;
                float directional = saturate(dl / max(sum * 3.0, 1e-3)); D = dl > 1e-4 ? D / dl : float3(0, 1, 0);
                return Finish(Shade(s, irr, D, directional, W), 1.0, W, i.positionCS);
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
