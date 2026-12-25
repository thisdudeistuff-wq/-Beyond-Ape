// Blood on walls and floors. The first pass darkens and stains whatever is under it, so it is always lit exactly like the surface it lies on;
// the second adds the shine of what is still wet. It spreads when it lands, runs down walls, and dries dark from the edges inwards.
Shader "Beyond Ape/Splat"
{
    Properties { [MainTexture] _BaseMap("Shapes (alpha), four by four", 2D) = "white" {} _Color("Fresh", Color) = (0.46, 0.021, 0.017, 1) _Dry("Dry", Color) = (0.27, 0.060, 0.040, 1) _Shine("Wet shine", Range(0, 3)) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-85" }
        HLSLINCLUDE
        #include "Beyond.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _Color, _Dry; half _Shine;
        CBUFFER_END
        float _BloodTime;
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        struct In { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float4 map : TEXCOORD0; float4 time : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID }; // map: atlas and own place. time: born, seconds to spread, room, how wet.  color: light here, runs down, -, strength
        struct Out { float4 positionCS : SV_POSITION; float4 map : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; half4 tone : TEXCOORD3; half4 age : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
        Out Vert(In v)
        {
            Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = v.normalOS; o.map = v.map; o.tone = v.color;
            float age = max(0.0, _BloodTime - v.time.x), k = 1.0 - saturate(age / max(v.time.y, 0.01)); o.age = half4(1.0 - k * k * k, saturate(age / 6.0), saturate(age / 75.0), v.time.w * (1.0 - saturate(age / 48.0))); o.tone.r *= ZoneLight(v.time.z).g; return o;
        }
        /// How much blood there is at a point by now: nothing below a quarter, thicker towards one.
        half Amount(Out i, float2 shift)
        {
            half m = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.map.xy + shift).a, front = lerp(0.62, -0.05, 1.0 - (1.0 - i.age.y) * (1.0 - i.age.y)); m *= lerp(1.0, smoothstep(front - 0.05, front + 0.03, i.map.w), i.tone.g);
            half off = (1.0 - i.age.x) * 0.72; return saturate(min(m, (m - off) * (1.0 + 8.0 * off))); // while it spreads its edge stays as sharp as it ends up
        }
        ENDHLSL
        Pass
        {
            Name "Stain" Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend DstColor Zero, Zero One ZWrite Off Cull Off Offset -2, -5
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half m = Amount(i, 0), thick = smoothstep(0.50, 1.0, m), a = smoothstep(0.08, 0.42, m) * i.tone.a * exp(-distance(i.positionWS, GetCameraPositionWS()) * _AirColor.a), rim = 1.0 - smoothstep(0.30, 0.52, m); // it dries first, and darkest, along its edge
                half3 c = lerp(_Color.rgb, _Dry.rgb, i.age.z) * lerp(1.0, 0.30, thick) * lerp(1.0, 0.62, rim * i.age.z);
                return half4(exp2(log2(max((float3)c, 1e-4)) * a), 1); // it filters the light: a thin film is a clear red on any floor, not a mix of red and carpet
            }
            ENDHLSL
        }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Blend One One, Zero One ZWrite Off Cull Off Offset -2, -6
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_instancing
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                const float e = 0.0022; half m = Amount(i, 0), wet = smoothstep(0.32, 0.62, m) * i.age.w * i.tone.a; half2 slope = half2(Amount(i, float2(e, 0)) - m, Amount(i, float2(0, e)) - m);
                float2 fx = ddx(i.map.xy), fy = ddy(i.map.xy); float near = saturate(e * 1.2 / max(sqrt(max(dot(fx, fx), dot(fy, fy))), 1e-6)); slope *= near / max(1.0, length(slope) * 5.0); wet *= 0.35 + 0.65 * near; // drops too small to make out do not glitter
                half2 sx = ddx(slope), sy = ddy(slope); float a2 = 0.012 + min((dot(sx, sx) + dot(sy, sy)) * 2.9, 0.18); // and where the surface changes from pixel to pixel the shine is spread out, so it does not sparkle when the head moves
                if (wet < 0.01) return 0;
                float3 N = normalize(i.normalWS), T, B; bool ok; Frame(i.positionWS, i.map.xy, N, T, B, ok); float3 n = ok ? normalize(N - (T * slope.x + B * slope.y) * 2.4) : N, V = normalize(GetCameraPositionWS() - i.positionWS); float nv = max(0.5 * (abs(dot(N, V)) + saturate(dot(n, V))), 1e-3); // a thin film: its edges lean a little, they never turn into a mirror
                half3 deep = half3(0.030, 0.0011, 0.0009) * smoothstep(0.50, 0.95, m); float3 glow = deep * i.tone.r * 1.4; // however thick it lies, or however much of it lies on top of each other, light finds its way back out: it is deep red, never black
                float3 c = Reflection(reflect(-V, n), 0.16) * Fresnel(0.045, nv) * clamp(i.tone.r * 1.6, 0.0, 1.3) * 1.5; int count = BeamCount();
                for (int k = 0; k < count; k++) { Beam b = GetBeam(k, i.positionWS, N); if (b.light.r + b.light.g < 1e-4) continue; glow += deep * b.light * saturate(dot(N, b.dir)); float3 h = normalize(b.dir + V); c += b.light * saturate(dot(n, b.dir)) * min(Ggx(a2, saturate(dot(n, b.dir)), nv, saturate(dot(n, h))), 4.0) * Fresnel(0.045, saturate(dot(V, h))) * PI; }
                c = c / (1.0 + 3.5 * max(c.r, max(c.g, c.b))); // a torch straight in front of it makes a glint, not a white patch
                return half4(Film((c * float3(1.0, 0.70, 0.66) * _Shine + glow) * wet * exp(-distance(i.positionWS, GetCameraPositionWS()) * _AirColor.a)), 0);
            }
            ENDHLSL
        }
    }
}
