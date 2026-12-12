Shader "WarmFront/Endless Landscape"
{
    Properties
    {
        _HazeColor("Haze color", Color) = (0.65, 0.79, 0.85, 1)
        _HazeDensity("Haze density", Range(0, 0.005)) = 0.00155
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "FlightLight.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _HazeColor;
            float _HazeDensity;
        CBUFFER_END

        float4 _WFImpact;

        float3 LandscapePosition(float3 positionOS, float surface)
        {
            float3 position = TransformObjectToWorld(positionOS);
            if (surface > 8.5)
            {
                float wave = positionOS.x * 0.42 - _WFHorizon.w * 5.2;
                position.z += sin(wave) * positionOS.x * 0.13;
                position.y += (cos(wave) - 0.65) * positionOS.x * 0.046;
            }
            else if (surface > 7.5)
            {
                float reach = max(0.0, abs(positionOS.x) - 0.22);
                float origin = TransformObjectToWorld(float3(0, 0, 0)).x;
                float beat = _WFHorizon.w * 10.1 + origin * 0.19;
                float flap = sin(beat - 0.21 * reach) * (0.32 + 0.18 * cos(beat * 0.27));
                position.y += reach * flap;
            }
            else if (surface > 5.5 && surface < 6.5)
            {
                float time = _WFHorizon.w;
                float phase = position.z * 0.005 + position.x * 0.003;
                position.x += 6.0 * sin(time * 0.095 + phase);
                position.y += 1.6 * cos(time * 0.16 + phase);
            }

            return position;
        }
        ENDHLSL

        Pass
        {
            Name "EndlessLandscape"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex LandscapeVertex
            #pragma fragment LandscapeFragment
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                half3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 surface : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 color : COLOR;
                half surface : TEXCOORD1;
                half facing : TEXCOORD2;
            };

            Varyings LandscapeVertex(Attributes input)
            {
                Varyings output;
                output.positionWS = LandscapePosition(input.positionOS.xyz, input.surface.x);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.color = SRGBToLinear(input.color.rgb);
                half type = input.surface.x;
                output.surface = type;
                half3 normal = TransformObjectToWorldNormal(input.normalOS);
                output.facing = dot(normal, half3(-0.55 * _WFOrbit.x, 0.76, -0.47));
                if (type > 5.5 && type < 6.5)
                {
                    output.surface = 3.0;
                }
                return output;
            }

            half4 LandscapeFragment(Varyings input) : SV_Target
            {
                half3 color = input.color;
                if (input.surface > 6.5h)
                {
                    half light = smoothstep(-0.15h, 0.18h, input.facing);
                    color *= lerp(half3(0.74h, 0.78h, 0.89h), half3(1.13h, 1.07h, 1.0h), light);
                    color *= lerp(half3(0.95h, 0.96h, 1.04h), half3(1.0h, 1.0h, 1.0h), _WFOrbit.z);
                }
                else if (input.surface < 0.5h)
                {
                    half middle = smoothstep(-0.24h, -0.22h, input.facing);
                    half light = smoothstep(0.30h, 0.32h, input.facing);
                    color *= lerp(half3(0.41h, 0.53h, 0.68h), half3(0.76h, 0.79h, 0.86h), middle);
                    color *= lerp(1.0h, 1.52h, light);
                    float2 field = input.positionWS.xz * float2(0.026, 0.031);
                    float dapple = sin(field.x + field.y * 0.32 + _WFHorizon.w * 0.12) + cos(field.y);
                    color *= 1.0 - 0.20 * smoothstep(0.84, 0.97, dapple);
                    color *= FlightTint();
                    color += (1.0 - _WFOrbit.z) * half3(0.018, 0.028, 0.079);
                }
                else if (input.surface < 1.5h)
                {
                    float2 ocean = input.positionWS.xz;
                    float time = _WFHorizon.w;
                    float phases = ocean.y * 0.124 + ocean.x * 0.038 + sin(ocean.x * 0.013 + time * 0.28);
                    float broken = sin(ocean.x * 0.069 + sin(ocean.y * 0.016) * 2.4 + time * 0.44);
                    float crest = abs(sin(phases - time * 1.4));
                    float filterWidth = max(fwidth(phases) * 0.74, 0.024);
                    half foam = (1.0 - smoothstep(0.052, 0.081 + filterWidth, crest)) * smoothstep(0.26, 0.94, broken);
                    foam *= 1.0 - smoothstep(0.12, 0.55, filterWidth);
                    color *= 0.83h + 0.12h * sin(phases * 0.32 - time * 0.53);
                    color = lerp(color, half3(0.48h, 0.81h, 0.86h), foam * 0.39h);
                    float3 view = normalize(input.positionWS - GetCameraPositionWS());
                    float2 sun = ReadSunPosition();
                    float2 reflected = view.xy / max(view.z, 0.1);
                    float2 beam = abs(reflected.x - float2(sun.x, -sun.x) + broken * 0.021);
                    float2 path = saturate(1.0 - beam / (0.067 + 0.15 * abs(view.y)));
                    path = path * path * smoothstep(-0.035, 0.042, float2(sun.y, -sun.y));
                    float eddy = sin(ocean.x * 0.192 + ocean.y * 0.08 + time * 0.63);
                    float flakes = sin(phases * 2.73 + 2.4 * broken + eddy * 1.22 - time);
                    float glitter = smoothstep(0.39, 0.97, flakes) * (0.72 + eddy * 0.28);
                    glitter = lerp(glitter, 0.16, smoothstep(0.10, 0.48, filterWidth));
                    half3 specular = path.x * half3(2.25, 1.48, 0.50) + path.y * half3(0.55, 1.0, 1.99);
                    color = color * FlightTint() + specular * (0.13 + glitter * 0.72);
                }
                else if (input.surface < 2.5h)
                {
                    color *= 1.16h;
                }
                else if (input.surface < 3.5h)
                {
                    color *= FlightTint();
                    color *= lerp(half3(0.57h, 0.78h, 0.91h), half3(1.11h, 1.07h, 1.01h),
                        smoothstep(0.18h, 0.21h, input.facing));
                }
                else if (input.surface < 4.5h)
                {
                    color = lerp(color * half3(1.9, 1.4, 0.79), color, _WFOrbit.z);
                }
                else
                {
                    float heat = sin(input.positionWS.y * 0.13 + input.positionWS.z * 0.07 + _WFHorizon.w * 1.3);
                    color = color * half3(2.54, 2.01, 1.33) + half3(0.27, 0.092, 0.02) * (1.0 + heat);
                }

                float distanceToView = length(input.positionWS - GetCameraPositionWS());
                float haze = 1.0 - exp(-max(distanceToView - 44.0, 0.0) * _HazeDensity);
                haze *= lerp(0.92, 0.68, saturate((input.positionWS.y - 28.0) / 235.0));
                if (input.surface > 1.5h && input.surface < 2.5h)
                {
                    haze *= 0.47;
                }

                if (input.surface > 4.5)
                {
                    haze *= lerp(0.52, 0.14, step(6.5, input.surface));
                }

                half3 fog = lerp(_WFHorizon.rgb, _HazeColor.rgb, _WFOrbit.z * (1.0 - _WFOrbit.w) * 0.40);
                float fade = smoothstep(525.0, 885.0, distanceToView);
                haze = lerp(haze * 0.83, 1.0, fade);
                if (input.surface > 0.5 && input.surface < 1.5)
                {
                    haze = 1.0 - exp(-distanceToView * 0.00086);
                }

                UNITY_BRANCH
                if (_WFImpact.w > 0.0)
                {
                    float3 offset = input.positionWS - _WFImpact.xyz;
                    float distanceSq = dot(offset, offset);
                    half glow = 1.0h - smoothstep(25.0, 484.0, distanceSq);
                    half bounce = 1.0h - smoothstep(38.0, 52.0, distanceSq);
                    half3 warmth = half3(1.38, 0.33, 0.056) * (glow * 0.69h + bounce * 0.46h);
                    color += (warmth - color * glow * 0.21h) * _WFImpact.w;
                }

                return half4(lerp(color, fog, haze), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment

            float4 DepthVertex(float3 positionOS : POSITION, float2 surface : TEXCOORD0) : SV_POSITION
            {
                return TransformWorldToHClip(LandscapePosition(positionOS, surface.x));
            }

            half4 DepthFragment() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
