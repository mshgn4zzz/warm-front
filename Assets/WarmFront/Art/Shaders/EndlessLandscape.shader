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
        Pass
        {
            Name "EndlessLandscape"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex LandscapeVertex
            #pragma fragment LandscapeFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _HazeColor;
                float _HazeDensity;
            CBUFFER_END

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
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.color = SRGBToLinear(input.color.rgb);
                output.surface = input.surface.x;
                half3 normal = TransformObjectToWorldNormal(input.normalOS);
                output.facing = dot(normal, half3(-0.49, 0.77, -0.41));
                return output;
            }

            half4 LandscapeFragment(Varyings input) : SV_Target
            {
                half3 color = input.color;
                if (input.surface < 0.5h)
                {
                    half lower = smoothstep(-0.34h, -0.30h, input.facing);
                    half upper = smoothstep(0.31h, 0.37h, input.facing);
                    color *= lerp(half3(0.48h, 0.62h, 0.81h), half3(0.79h, 0.83h, 0.91h), lower);
                    color *= lerp(1.0h, 1.28h, upper);
                }
                else if (input.surface < 1.5h)
                {
                    float2 ocean = input.positionWS.xz;
                    float time = _Time.y;
                    float phases = ocean.y * 0.124 + ocean.x * 0.038 + sin(ocean.x * 0.013 + time * 0.28);
                    float broken = sin(ocean.x * 0.069 + sin(ocean.y * 0.016) * 2.4 + time * 0.44);
                    float crest = abs(sin(phases - time * 1.4));
                    float filterWidth = max(fwidth(phases) * 0.74, 0.024);
                    half foam = (1.0 - smoothstep(0.052, 0.081 + filterWidth, crest)) * smoothstep(0.26, 0.94, broken);
                    foam *= 1.0 - smoothstep(0.12, 0.55, filterWidth);
                    color *= 0.83h + 0.19h * sin(phases * 0.32 - time * 0.53);
                    color = lerp(color, half3(0.39h, 0.69h, 0.74h), foam * 0.5h);
                }
                else if (input.surface < 2.5h)
                {
                    color *= 1.16h;
                }
                else
                {
                    color *= lerp(half3(0.65h, 0.74h, 0.91h), half3(1.12h, 1.07h, 1.01h),
                        smoothstep(-0.08h, 0.39h, input.facing));
                }

                float distanceToView = length(input.positionWS - GetCameraPositionWS());
                float haze = 1.0 - exp(-max(distanceToView - 44.0, 0.0) * _HazeDensity);
                haze *= lerp(0.92, 0.68, saturate((input.positionWS.y - 28.0) / 235.0));
                if (input.surface > 1.5h && input.surface < 2.5h)
                {
                    haze *= 0.47;
                }
                return half4(lerp(color, _HazeColor.rgb, haze), 1.0h);
            }
            ENDHLSL
        }
    }
}
