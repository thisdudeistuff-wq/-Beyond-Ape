// Pools and puddles. The sheet knows how deep it is under every corner, so it can thin out at the shore, thicken over the deep end
// and let light dance on the floor where a bent ray would meet it. Everything is worked out in one pass, without reading the screen back.
Shader "Beyond Ape/Water"
{
    Properties
    {
        _Shallow("Colour of thin water", Color) = (0.21, 0.65, 0.64, 1)
        _Deep("Colour of deep water", Color) = (0.03, 0.27, 0.30, 1)
        [HDR] _RoomLight("Average light in the map", Color) = (0.5, 0.5, 0.5, 1)
        _Waves("Wave height", Range(0, 2)) = 1
        _Murk("How much a metre of it hides", Range(0, 6)) = 1
        _Dance("Light on the floor", Range(0, 2)) = 0.8
        _Foam("Foam at the shore", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_instancing
            #include "Beyond.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep, _RoomLight; half _Waves, _Murk, _Dance, _Foam;
            CBUFFER_END
            float4 _Splash[8]; // x, z, age in seconds, strength
            // ---- rays (see WaterMirror.cs): how far it is to the nearest wall, the apes and monsters nearby, and what the room looks like from over the middle of this pool
            float4 _EchoBody[12], _EchoTone[12]; TEXTURECUBE(_PoolView); SAMPLER(sampler_PoolView); float4 _PoolView_HDR, _PoolAt;
            /// Follow one ray from the water until it meets something, and bring back the light from there.
            float3 Traced(float3 o, float3 d)
            {
                if (_PoolAt.w < 0.5 || _EchoCount.y < 0.5) return Reflection(d, 0.08); // no picture yet
                float t = 0.10, gone = 0.0, last = 0.0; int jumps = (int)_EchoCount.y;
                [loop] for (int k = 0; k < jumps; k++)
                {
                    float3 u = (o + d * t - _EchoLow.xyz) * _EchoSize.xyz; if (any(abs(u - 0.5) > 0.5)) { gone = 1.0; break; } // out over the edge: open sky
                    float s = SAMPLE_TEXTURE3D_LOD(_EchoMap, sampler_EchoMap, u, 0).r * _EchoLow.w; last = s; if (s < 0.13) break; t += max(s * 0.96, 0.09 + t * _EchoCount.z);
                }
                t = lerp(t + last * step(0.13, last), 90.0, gone); float3 hit = o + d * t - _PoolAt.xyz; half4 e = SAMPLE_TEXTURECUBE_LOD(_PoolView, sampler_PoolView, hit, min(0.4 + t * 0.09, 1.8)); float3 c = DecodeHDREnvironment(e, _PoolView_HDR);
                int bodies = (int)_EchoCount.x; [loop] for (int j = 0; j < bodies; j++)
                {
                    float3 q = _EchoBody[j].xyz - o; float r = _EchoBody[j].w, b = dot(q, d), h = r * r - dot(q, q) + b * b; if (h <= 0.0 || b < 0.0 || b > t + r) continue;
                    float3 n = (d * (b - sqrt(h)) - q) / r; c = lerp(c, _EchoTone[j].rgb * (0.75 + 0.55 * n.y), smoothstep(0.0, 0.35, h / (r * r))); // fur has a soft edge
                }
                return c;
            }
            struct In { float4 positionOS : POSITION; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Out { float4 positionCS : SV_POSITION; float4 positionWS : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Out Vert(In v)
            {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 W = TransformObjectToWorld(v.positionOS.xyz); float depth = v.color.r * 4.0;
                W.y += (sin(dot(W.xz, float2(0.944, 0.330)) * 2.1 + _Time.y * 1.1) * 0.016 + sin(dot(W.xz, float2(-0.514, 0.857)) * 3.4 + _Time.y * 1.5) * 0.009) * _Waves * saturate(depth * 1.5); // it lies still where it touches the shore
                o.positionWS = float4(W, depth); o.positionCS = TransformWorldToHClip(W); return o;
            }
            float2 Wave(float2 p, float2 d, float f, float s, float a) { d = normalize(d); return d * cos(dot(p, d) * f + _Time.y * s) * a * f; }
            // Bright lines where the surface gathers light, like a net that is never still.
            float Net(float2 p, float t) { float2 q = p + 0.45 * float2(sin(p.y * 1.7 + t), cos(p.x * 1.5 - t * 0.8)); float a = sin(q.x * 2.3 + sin(q.y * 1.9 + t * 1.1)), b = sin(q.y * 2.6 + sin(q.x * 2.1 - t * 0.9)); float l = 1.0 - saturate(abs(a + b) * 1.05); l *= l; return l * l; }
            half4 Frag(Out i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 W = i.positionWS.xyz; float depth = max(i.positionWS.w, 0.0); float2 p = W.xz, q = p + 0.35 * float2(sin(p.y * 0.9 + _Time.y * 0.31), cos(p.x * 0.8 - _Time.y * 0.27));
                float2 g = (Wave(q, float2(1.0, 0.35), 2.1, 1.1, 0.012) + Wave(q, float2(-0.6, 1.0), 3.4, 1.5, 0.0075) + Wave(q, float2(0.3, -1.0), 6.2, 2.2, 0.0036) + Wave(q * 1.03, float2(-1.0, -0.4), 11.0, 3.1, 0.0019) + Wave(q, float2(0.8, 0.7), 19.0, 4.2, 0.0009)) * _Waves;
                for (int k = 0; k < 8; k++)
                {
                    float4 s = _Splash[k]; if (s.w <= 0.0) continue;
                    float2 r = p - s.xy; float d = length(r), x = (d - s.z * 1.6) * 2.4; g += r / max(d, 0.05) * cos(d * 16.0 - s.z * 26.0) * exp(-x * x) * exp(-s.z * 1.4) * s.w * 0.55;
                }
                float away = distance(GetCameraPositionWS(), W); float3 n = normalize(float3(-g.x, 1.0, -g.y)), V = (GetCameraPositionWS() - W) / max(away, 0.01); bool under = V.y < 0.0; if (under) n = -n;
                half nv = half(saturate(dot(n, V))), F = saturate((0.03 + 0.97 * pow(1.0 - nv, 5.0)) * 1.15); half3 env;
                if (under) env = Reflection(reflect(-V, n), 0.08);
                else { float calm = 1.0 / (1.0 + away * 0.10); float3 m = reflect(-V, normalize(float3(-g.x * calm, 1.0, -g.y * calm))); m.y = max(m.y, 0.015); env = Traced(W, normalize(m)); } // far off, the small waves even out
                half bright = dot(env, half3(0.3, 0.59, 0.11)); env *= lerp(0.80, 1.9, saturate(bright * 1.8)) / (1.0 + 0.9 * bright); half3 room = half3(_RoomLight.rgb), pale = half3(_Shallow.rgb), dark = half3(_Deep.rgb), c; half a;
                if (under)
                {
                    half window = smoothstep(0.60, 0.74, nv); c = lerp(lerp(dark, pale, 0.35) * room, env + pale * room * 0.35, window); a = lerp(0.97, 0.62, window); // the world above, seen through a round window
                }
                else
                {
                    float3 R = refract(-V, n, 0.75); float down = max(-R.y, 0.42), path = depth / down; half hidden = half(1.0 - exp(-path * _Murk));
                    float2 bed = p + R.xz * (depth / down) + g * depth * 1.6; half light = (Net(bed * 1.15, _Time.y * 0.9) * 0.75 + Net(bed * 2.1 + 3.7, _Time.y * 1.3) * 0.45) * _Dance * saturate(depth * 2.5) * exp(-depth * 0.45);
                    half3 body = lerp(pale, dark, half(saturate(path * _Murk * 0.42))) * room; body *= 0.88 + 0.30 * pow(clamp(0.5 + 9.0 * (g.x + g.y), 0.0, 1.5), 3.0);
                    half3 k = body * hidden + (pale + 0.25) * room * light * (1.0 - hidden * 0.75); a = saturate(hidden + light * 0.30);
                    half edge = 1.0 - smoothstep(0.0, 0.30, depth), froth = edge * smoothstep(0.35, 0.95, Net(p * 2.6 + g * 6.0, _Time.y * 0.7) + 0.55 * edge + 0.25 * sin(depth * 34.0 - _Time.y * 1.3)) * _Foam;
                    k = lerp(k, (pale * 0.4 + 0.6) * room * 0.8, froth); a = max(a, froth * 0.85);
                    k = k * (1.0 - F) + env * F; a = a + F - a * F; c = k / max(a, 0.02);
                }
                int count = BeamCount();
                for (int j = 0; j < count; j++) { Beam b = GetBeam(j, W, n); float s = pow(saturate(dot(n, normalize(b.dir + V))), 420.0) * 26.0; c += b.light * (s + 0.05 * pale); a = saturate(a + (b.light.r + b.light.g + b.light.b) * 0.33 * s * 0.2); }
                c *= lerp(0.25, 1.0, Gloom(W));
                return Finish(c, a, W, i.positionCS);
            }
            ENDHLSL
        }
    }
}
