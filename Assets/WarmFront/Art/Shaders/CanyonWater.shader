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

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 p = input.positionWS.xz;
                float waveringBank = abs(p.x + sin(p.y * 0.014) * 19 + cos(p.y * 0.003) * 22);
                half shelf = smoothstep(38, 94, waveringBank);
                half3 color = lerp(_DeepColor.rgb, _ShelfColor.rgb, shelf);
                float2 cell = float2(p.x * 0.066, p.y * 0.25);
                cell.x += sin(p.y * 0.051 + _Time.y * 0.4) * 0.46;
                cell.y += cos(p.x * 0.104 + p.y * 0.021) * 0.28 + _Time.y * 0.64 * _Water;
                float drift = sin(p.y * 0.048 + sin(p.x * 0.069)) * 0.78;
                half ripple = smoothstep(0.38, 0.72, sin(cell.x + drift));
                ripple *= smoothstep(0.921, 0.99, sin(cell.y + cell.x * 0.22));
                ripple *= lerp(0.11, 0.29, _Water);
                color = lerp(color, _GlintColor.rgb, ripple);
                float distanceToEye = length(input.positionWS - _WorldSpaceCameraPos);
                float density = distanceToEye * _HazeDensity;
                half aerial = 1 - exp2(-density * density);
                return half4(lerp(color, _HazeColor.rgb, aerial), 1);
            }
            ENDHLSL
        }
    }
}
