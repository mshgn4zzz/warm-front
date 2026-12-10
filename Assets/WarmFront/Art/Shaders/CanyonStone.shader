Shader "WarmFront/Canyon Stone"
{
    Properties
    {
        _BaseColor ("Face", Color) = (0.25, 0.63, 0.61, 1)
        _ShadeColor ("Shadow", Color) = (0.12, 0.36, 0.44, 1)
        _CrestColor ("Exposed top", Color) = (0.65, 0.83, 0.69, 1)
        _SedimentColor ("Sediment", Color) = (0.91, 0.49, 0.38, 1)
        _HazeColor ("Haze", Color) = (0.71, 0.87, 0.85, 1)
        _Strata ("Sediment strength", Range(0, 1)) = 0.55
        _HazeDensity ("Haze density", Float) = 0.0014
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            Name "Canyon Forward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CanyonAtmosphere.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadeColor;
                half4 _CrestColor;
                half4 _SedimentColor;
                half4 _HazeColor;
                half _Strata;
                float _HazeDensity;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 weights : COLOR;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.weights = input.color;
                return output;
            }

            half Stratum(float height, half start, half end)
            {
                float width = clamp(fwidth(height), 0.008, 0.21);
                float band = abs(frac(height - 0.5 * (start + end) + 0.5) - 0.5);
                return 1.0h - smoothstep((end - start) * 0.5 - width, (end - start) * 0.5 + width, band);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 p = input.positionWS;
                half3 normal = input.normalWS;
                half facing = dot(normal, half3(-0.49h, 0.76h, -0.42h));
                half light = 0.39h * smoothstep(-0.16h, -0.08h, facing)
                           + 0.61h * smoothstep(0.39h, 0.48h, facing);
                half crest = smoothstep(0.65h, 0.76h, normal.y);
                half3 color = lerp(_ShadeColor.rgb, _BaseColor.rgb, light);
                color = lerp(color, _CrestColor.rgb, crest * (0.50h + 0.39h * light));

                float fold = abs(frac(dot(p.xz, float2(0.0058, 0.0023))) - 0.5);
                float courseHeight = p.y * 0.097 + p.x * 0.0071 + fold * 0.45;
                half strata = Stratum(courseHeight, 0.48h, 0.54h) * 0.29h;
                float bed = courseHeight * 0.31 + p.z * 0.0007 + 0.12;
                half terrace = Stratum(bed, 0.21h, 0.33h);
                half cut = Stratum(bed, 0.182h, 0.211h);
                half deposit = (strata + 0.68h * terrace) * (1.0h - crest * 0.80h) * _Strata;
                deposit *= lerp(0.56h, 1.08h, input.weights.g);
                color = lerp(color, _SedimentColor.rgb * (0.48h + 0.52h * light), deposit);
                color *= lerp(0.84h, 1.10h, input.weights.r) * (1.0h - cut * _Strata * 0.23h);

                return half4(ApplyCanyonHaze(color, p, _HazeColor.rgb, _HazeDensity), 1.0h);
            }
            ENDHLSL
        }
    }
}
