Shader "WarmFront/Impact Plume"
{
    Properties
    {
        [HideInInspector] _Age ("Age in seconds", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+60" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Airframe burst"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Age;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 motion : TEXCOORD0;
                float4 life : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 surface : TEXCOORD0;
                half3 tint : TEXCOORD1;
            };

            float EaseOut(float t)
            {
                float remaining = 1.0 - saturate(t);
                return 1.0 - remaining * remaining * remaining;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float elapsed = _Age - input.life.x;
                float t = saturate(elapsed / input.life.y);
                float kind = input.life.z;
                float accent = input.life.w;
                float3 p = input.positionOS;
                float4 motion = input.motion;
                float3 local;
                output.surface = half4(0, 0, 0, -2);
                output.tint = 0;

                if (kind < 0.5)
                {
                    float expand = EaseOut(t * 3.35);
                    float collapse = 1.0 - smoothstep(0.47, 1.0, t);
                    float facet = p.x * p.y * 1.17 - p.y * p.z * 0.77 + p.z * p.x * 0.83;
                    float rim = (p.x * p.x - p.y * p.y) * p.z - p.x * p.y * 0.75;
                    float ripple = sin(facet * 8.6 + motion.x * 2.5 + t * 9.0);
                    float radius = motion.w * expand * collapse * (1.0 + ripple * 0.095 + rim * 0.16);
                    float lift = lerp(6.7, 2.45, saturate(accent)) * t * t;
                    local = motion.xyz * EaseOut(t * 1.56) + float3(0, lift, 0) + p * radius;
                    local.x += p.y * p.y * expand * collapse * 0.35;
                    output.surface = half4(p, accent - 1.26 * t - 0.13 * ripple - 0.15 * rim);
                }
                else if (kind < 1.5)
                {
                    float scale = (0.24 + 0.76 * EaseOut(t * 2.55)) * (1.0 - smoothstep(0.32, 1.0, t));
                    local = float3(p.xy * scale, motion.z);
                    output.tint = lerp(half3(1.05, 0.052, 0.009), half3(2.6, 1.66, 0.23), accent);
                }
                else if (kind < 2.5)
                {
                    float2 ring = (motion.xy * EaseOut(t) - p.z * (1.0 - t) * (1.0 - t)) * p.xy;
                    local = float3(ring.x, ring.y + ring.x * motion.w * 0.34, motion.z - ring.y * motion.w);
                    output.tint = lerp(half3(2.3, 1.7, 0.61), half3(1.45, 1.38, 1.12), accent);
                }
                else
                {
                    local = motion.xyz * (t * (1.84 - 0.84 * t)) + p * (1.0 - t);
                    local.y -= t * t * 7.6;
                    output.tint = lerp(half3(1.6, 0.19, 0.008), half3(3.1, 2.1, 0.45), accent);
                }

                local *= step(0, elapsed) * (1.0 - step(1.0, t));
                output.positionCS = TransformObjectToHClip(local);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                if (input.surface.w < -1.5h)
                    return half4(input.tint, 1);

                half3 n = normalize(input.surface.xyz);
                half face = abs(n.z);
                half light = dot(n, half3(-0.43, 0.73, -0.5));
                half heat = input.surface.w + 0.22h * light + face * 0.13h;
                half3 ink = half3(0.012, 0.014, 0.031);
                half3 cool = lerp(half3(0.029, 0.037, 0.061), half3(0.094, 0.11, 0.157), step(0.06h, light));
                cool = lerp(cool, half3(0.21, 0.245, 0.284), step(0.71h, light));
                half3 color = lerp(cool, half3(0.31, 0.043, 0.027), step(-0.028h, heat));
                color = lerp(color, half3(0.91, 0.074, 0.011), step(0.14h, heat));
                color = lerp(color, half3(1.54, 0.27, 0.014), step(0.36h, heat));
                color = lerp(color, half3(1.92, 0.68, 0.052), step(0.57h, heat));
                color = lerp(color, half3(2.3, 1.54, 0.32), step(0.815h, heat));
                color = lerp(color, half3(3.1, 2.8, 1.71), step(1.22h, heat));
                half3 rim = lerp(ink, half3(0.97, 0.085, 0.015), step(0.37h, heat));
                return half4(lerp(rim, color, smoothstep(0.19h, 0.25h, face)), 1.0h);
            }
            ENDHLSL
        }
    }
}
