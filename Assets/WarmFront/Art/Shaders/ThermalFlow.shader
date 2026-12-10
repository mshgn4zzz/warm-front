Shader "WarmFront/Thermal Flow"
{
    Properties
    {
        _RibbonColor ("Ribbon", Color) = (0.25, 0.88, 0.79, 1)
        _ArrowColor ("Chevrons", Color) = (0.83, 1.0, 0.70, 1)
        _InkColor ("Outline", Color) = (0.021, 0.077, 0.085, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }

        Pass
        {
            Name "Thermal Flow"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _RibbonColor;
                half4 _ArrowColor;
                half4 _InkColor;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 flow : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 flow : TEXCOORD0;
                half fogFactor : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.flow = input.flow;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float across = abs(input.flow.x * 2.0 - 1.0);
                float rise = frac(input.flow.y * 5.0 - _Time.y * 0.49 + input.flow.z);
                float arrowDistance = abs(rise - 0.56 + across * 0.25);
                float antialias = clamp(fwidth(arrowDistance), 0.012, 0.15);
                float feather = max(fwidth(across), 0.025);
                half chevron = (1.0 - smoothstep(0.055, 0.055 + antialias, arrowDistance)) *
                    (1.0 - smoothstep(0.69, 0.69 + feather, across));
                half outline = (1.0 - smoothstep(0.095, 0.095 + antialias, arrowDistance)) *
                    (1.0 - smoothstep(0.85, 0.85 + feather, across));
                half ribbon = (1.0 - smoothstep(0.12, 0.89, across)) * (0.14 + 0.13 * rise * rise);
                half strength = smoothstep(0.0, 0.74, input.flow.w);
                half3 color = lerp(_RibbonColor.rgb, _InkColor.rgb, outline);
                color = lerp(color, _ArrowColor.rgb, chevron);
                color = lerp(color, MixFog(color, input.fogFactor), 0.7);
                return half4(color, max(ribbon, outline * 0.91) * strength);
            }
            ENDHLSL
        }
    }
}
