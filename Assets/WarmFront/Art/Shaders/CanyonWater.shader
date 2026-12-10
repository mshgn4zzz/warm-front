Shader "WarmFront/Canyon Water"
{
    Properties
    {
        _DeepColor ("Depth", Color) = (0.20, 0.52, 0.54, 1)
        _ShelfColor ("Shelf", Color) = (0.31, 0.68, 0.64, 1)
        _GlintColor ("Ripples", Color) = (0.73, 0.90, 0.83, 1)
        _HazeColor ("Haze", Color) = (0.71, 0.87, 0.85, 1)
        _HazeDensity ("Haze density", Float) = 0.0014
        _Water ("Water", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            Name "Basin Forward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CanyonAtmosphere.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShelfColor;
                half4 _GlintColor;
                half4 _HazeColor;
                float _HazeDensity;
                half _Water;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                return output;
            }

            float DistanceFromLaneCenter(float2 p)
            {
                float bend = abs(frac(p.y * 0.0016) - 0.5) * 69.0 - 17.25;
                return abs(p.x + bend);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 position = input.positionWS;
                float2 p = position.xz;
                float bank = DistanceFromLaneCenter(p);
                half shelf = smoothstep(37.0, 87.0, bank);
                half3 color = lerp(_DeepColor.rgb, _ShelfColor.rgb, shelf);

                if (_Water > 0.5h)
                {
                    float flow = p.y * 0.086 + _Time.y * 0.29;
                    float row = floor(flow);
                    float wobble = frac(row * 0.618034) - 0.5;
                    float crestOffset = frac(flow) - 0.5 - wobble * 0.34;
                    float width = min(0.5, max(0.012, fwidth(flow)));
                    half crest = 1.0h - smoothstep(0.011, 0.062 + width, abs(crestOffset));
                    float longitudinal = p.x * (0.023 + abs(wobble) * 0.028) + row * 0.381966;
                    float wake = frac(longitudinal);
                    half shortWake = smoothstep(0.29, 0.47, wake) * (1.0h - smoothstep(0.58, 0.79, wake));
                    half visible = 1.0h - smoothstep(0.14, 0.5, width);
                    half littoral = smoothstep(58.0, 61.0, bank) - smoothstep(64.0, 71.0, bank);
                    half ink = crest * shortWake * visible * 0.18h + littoral * 0.22h;
                    color = lerp(color, _GlintColor.rgb, ink);
                }
                else
                {
                    float bend = abs(frac(p.y * 0.0011) - 0.5) * 2.0;
                    float channels = (p.x + (bend * bend - 0.35) * 29.0) * 0.043;
                    float footprint = clamp(fwidth(channels), 0.025, 0.4);
                    half salt = 1.0h - smoothstep(0.037, 0.107 + footprint, abs(frac(channels) - 0.5));
                    half shelfWash = smoothstep(35.0, 74.0, bank);
                    color = lerp(color, _GlintColor.rgb, salt * shelfWash * 0.22h);
                }

                return half4(ApplyCanyonHaze(color, position, _HazeColor.rgb, _HazeDensity), 1.0h);
            }
            ENDHLSL
        }
    }
}
