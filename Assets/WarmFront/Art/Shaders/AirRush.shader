Shader "Warm Front/Air Rush"
{
    Properties
    {
        [HideInInspector] _Flow ("Travel, intensity, drift", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Airflow"
            Tags { "LightMode"="UniversalForward" }
            ZTest Always
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Flow;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 lane : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half2 edgeOpacity : TEXCOORD0;
                half3 tint : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                float id = input.lane.x + 1.0;
                float split = input.lane.y;
                float intensity = _Flow.y;
                float along = input.positionOS.x;
                float edge = input.positionOS.y;
                float cycle = _Flow.x * (0.78 + 0.45 * frac(id * 0.47)) + id * 0.618034;
                float age = frac(cycle);
                float seed = id * 0.75488 + floor(cycle) * 0.38197;
                float4 noise = frac(seed * float4(1.0, 5.83, 13.02, 2.91));
                float angle = id * 2.39996 + noise.x * 0.93;
                float2 ray;
                sincos(angle, ray.y, ray.x);
                ray /= max(abs(ray.x), abs(ray.y));
                float2 tangent = normalize(float2(-ray.y, ray.x));

                float reach = (0.18 + 0.28 * noise.y) * (0.7 + 0.45 * intensity);
                float start = 0.68 - 0.24 * intensity + 0.18 * noise.z;
                float radius = lerp(start, 1.08 + reach, age * (0.65 + age * 0.35));
                radius += (along - 0.65 - split * 0.13) * reach;
                float curl = max(0.0, radius - 0.58);
                float arc = (noise.w - 0.5) * 0.7 * curl * curl;
                float fork = split * (0.009 + 0.061 * along * along) * age;
                float taper = 4.0 * along * (1.0 - along);
                float width = (0.0025 + 0.012 * noise.z * noise.z) * lerp(1.0, 0.32, split);
                float2 wind = ray * radius + _Flow.zw * (1.0 - radius);
                wind += tangent * (arc + fork + edge * width * taper);
                wind.y *= _ProjectionParams.x;
                float entry = smoothstep(0.0, 0.28, age);
                float fade = smoothstep(0.42, 0.78, radius) * (1.0 - smoothstep(0.85, 1.0, age));

                Varyings output;
                output.positionCS = float4(wind, 0.5, 1.0);
                output.edgeOpacity = half2(edge, intensity * entry * fade * taper * (0.20 + noise.y * 0.52));
                output.tint = lerp(half3(0.57, 0.91, 1.0), half3(1.0, 0.995, 0.86), noise.w);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half coverage = saturate(1.0h - input.edgeOpacity.x * input.edgeOpacity.x);
                return half4(input.tint, coverage * input.edgeOpacity.y);
            }
            ENDHLSL
        }
    }
}
