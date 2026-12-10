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

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 p = input.positionWS;
                half3 normal = normalize(input.normalWS);
                half face = dot(normal, normalize(half3(-0.49, 0.76, -0.42)));
                half illumination = smoothstep(-0.14, -0.095, face) * 0.45;
                illumination += smoothstep(0.35, 0.40, face) * 0.55;
                half3 color = lerp(_ShadeColor.rgb, _BaseColor.rgb, illumination);
                half crest = smoothstep(0.61, 0.68, normal.y);
                color = lerp(color, _CrestColor.rgb, crest * 0.82 * illumination);

                float level = p.y * 0.118 + sin(p.z * 0.017 + p.x * 0.025) * 0.17;
                float thin = frac(level);
                float terrace = frac(level * 0.32 + 0.47);
                half vein = smoothstep(0.54, 0.61, thin) * (1 - smoothstep(0.78, 0.85, thin));
                half belt = smoothstep(0.46, 0.49, terrace) * (1 - smoothstep(0.59, 0.67, terrace));
                half ochre = (vein * 0.18 + belt * 0.75) * (1 - crest * 0.72) * _Strata;
                ochre *= lerp(0.38, 1.0, input.weights.g);
                color = lerp(color, _SedimentColor.rgb * (0.58 + 0.42 * illumination), ochre);
                color *= lerp(0.9, 1.08, input.weights.r);

                float distanceToEye = length((p - _WorldSpaceCameraPos) * float3(1, 0.45, 1));
                float density = distanceToEye * _HazeDensity;
                half aerial = 1 - exp2(-density * density);
                return half4(lerp(color, _HazeColor.rgb, aerial), 1);
            }
            ENDHLSL
        }
    }
}
