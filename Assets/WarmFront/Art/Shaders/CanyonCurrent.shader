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
                half edgeStrength : TEXCOORD3;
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
                output.edgeStrength = input.color.g;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float phase = frac(input.uv.y * 4.25 - _Time.y * _Rate + input.phase * 4.0);
                half packet = smoothstep(0.05, 0.39, phase) * (1.0h - smoothstep(0.44, 0.78, phase));
                half filament = 1.0h - smoothstep(0.13, 0.5, abs(input.uv.x - 0.5));
                half ends = smoothstep(0.012, 0.17, input.uv.y) * (1.0h - smoothstep(0.84, 0.995, input.uv.y));

                float3 ray = input.positionWS - _WorldSpaceCameraPos;
                float distanceSquared = dot(ray, ray);
                half depth = smoothstep(44.0 * 44.0, 143.0 * 143.0, distanceSquared);
                depth *= 1.0h - smoothstep(610.0 * 610.0, 1220.0 * 1220.0, distanceSquared);
                half alpha = (0.11h + packet * 0.72h) * filament * ends * depth * _Strength;
                alpha *= max(0.65h, input.edgeStrength);

                half3 tint = lerp(_RibbonColor.rgb * half3(0.67h, 0.82h, 0.87h), _RibbonColor.rgb, packet);
                return half4(tint, alpha);
            }
            ENDHLSL
        }
    }
}
