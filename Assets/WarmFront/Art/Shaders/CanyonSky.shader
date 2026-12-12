Shader "WarmFront/Canyon Sky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.44, 0.77, 0.80, 1)
        _Horizon ("Horizon", Color) = (0.81, 0.92, 0.86, 1)
        _Apricot ("Sunlight", Color) = (1, 0.88, 0.66, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "Queue"="Background"
            "RenderType"="Background"
            "PreviewType"="Skybox"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith;
                half4 _Horizon;
                half4 _Apricot;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.direction = input.positionOS;
                return output;
            }

            #include "FlightLight.hlsl"

            float GetStars(float2 sky)
            {
                float2 grid = sky * 22.0;
                float2 cell = floor(grid);
                float3 seed = frac(float3(cell.xyx) * float3(0.1031, 0.1030, 0.0973));
                seed += dot(seed, seed.yzx + 33.33);
                seed = frac((seed.xxy + seed.yzz) * seed.zyx);
                float2 local = abs(frac(grid) - 0.19 - seed.xy * 0.62);
                float width = max(fwidth(grid.y), 0.012);
                float star = 1.0 - smoothstep(0.009, 0.032 + width, length(local));
                float ray = min(local.x, local.y) * 4.0 + max(local.x, local.y);
                star += step(0.93, seed.z) * saturate(1.0 - ray * 7.0);
                return star * smoothstep(0.57, 0.99, seed.z);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.direction);
                float2 sky = dir.xy / max(dir.z, 0.12);
                float rise = smoothstep(-0.066, 0.53, dir.y);
                if (dot(_WFOrbit.xy, _WFOrbit.xy) < 0.5)
                {
                    return half4(lerp(_Horizon.rgb, _Zenith.rgb, rise), 1.0);
                }

                float day = _WFOrbit.z;
                float sunset = _WFOrbit.w;
                half3 zenith = lerp(half3(0.019, 0.038, 0.185), half3(0.018, 0.334, 0.88), day);
                zenith = lerp(zenith, half3(0.194, 0.138, 0.475), sunset);
                half3 color = lerp(_WFHorizon.rgb, zenith, rise);
                color += sunset * half3(0.29, 0.019, 0.045) * (1.0 - abs(rise * 2.0 - 1.0));
                color += GetStars(sky) * smoothstep(0.05, 0.30, dir.y) * (1.0 - day) * (1.0 - sunset * 0.7);
                float2 sun = ReadSunPosition();
                float2 delta = sky - sun;
                float radius = length(delta);
                float mask = smoothstep(-0.016, 0.022, dir.y) * smoothstep(0.4, 0.8, dir.z);
                float halo = saturate(1.0 - radius * 3.2);
                float corona = saturate(1.0 - radius * 9.0);
                float disk = 1.0 - smoothstep(0.051, 0.053, radius);
                color += _Apricot.rgb * (halo * halo * 0.32 + corona * corona * 0.46) * mask;
                float limb = smoothstep(0.035, 0.050, radius) + sunset * 0.29;
                half3 sunlight = lerp(half3(2.26, 1.84, 0.89), half3(1.39, 0.79, 0.18), saturate(limb));
                color = lerp(color, sunlight, disk * mask);
                float2 moon = sky + sun;
                float distance = length(moon);
                float glow = saturate(1.0 - distance * 5.2);
                color += half3(0.23, 0.48, 0.87) * glow * glow * mask;
                float lunar = 1.0 - smoothstep(0.042, 0.044, distance);
                float maria = smoothstep(0.040, 0.042, length(moon + float2(0.015, -0.006)));
                half3 silver = lerp(half3(1.63, 2.12, 2.50), half3(0.34, 0.58, 0.95), maria);
                color = lerp(color, silver, lunar * mask);
                float veil = sky.y * 57.0 + 1.7 * sin(sky.x * 6.0 + sky.y * 4.0 + _WFHorizon.w * 0.023);
                float silk = smoothstep(0.91, 1.0, sin(veil)) * smoothstep(0.5, 0.9, sin(veil * 0.43 + sky.x * 8.0));
                color = lerp(color, half3(1.41, 0.90, 0.52), silk * sunset * 0.24 * mask);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
