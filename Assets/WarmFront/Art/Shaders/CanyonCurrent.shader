Shader "WarmFront/Canyon Current"
{
    Properties
    {
        _RibbonColor ("Ribbon", Color) = (0.87, 1, 0.78, 1)
        _Strength ("Strength", Range(0, 1)) = 0.85
        _Rate ("Rise rate", Float) = 1.4
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }

        Pass
        {
            Name "Rising ribbons"
            Tags { "LightMode"="UniversalForward" }

            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _RibbonColor;
                half _Strength;
                float _Rate;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half phase : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 position = input.positionOS;
                position.x += sin(input.uv.y * 6.28 + _Time.y * 1.25 + input.color.r * 6.28) * 0.85;
                position.z += cos(input.uv.y * 8.28 + _Time.y * 1.15 + input.color.r * 6.28) * 0.85;
                VertexPositionInputs positions = GetVertexPositionInputs(position);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.uv = input.uv;
                output.phase = input.color.r;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float timePhase = input.uv.y * 3.8 - _Time.y * _Rate + input.phase * 4.0;
                half packet = smoothstep(0.11, 0.28, frac(timePhase));
                packet *= 1 - smoothstep(0.54, 0.98, frac(timePhase));
                half edge = smoothstep(0.02, 0.32, input.uv.x) * (1 - smoothstep(0.68, 0.98, input.uv.x));
                half ends = smoothstep(0.015, 0.16, input.uv.y) * (1 - smoothstep(0.84, 0.995, input.uv.y));
                float distanceToEye = length(input.positionWS - _WorldSpaceCameraPos);
                half depth = smoothstep(13, 61, distanceToEye) * (1 - smoothstep(650, 1440, distanceToEye));
                half alpha = (0.12 + packet * 0.88) * edge * ends * depth * _Strength;
                return half4(_RibbonColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
