Shader "WarmFront/Paper Fold"
{
    Properties
    {
        _BaseColor ("Paper", Color) = (0.95, 0.53, 0.32, 1)
        _ShadeColor ("Indented colour", Color) = (0.62, 0.24, 0.17, 1)
        [ToggleUI] _Stripe ("Wing markings", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Paper Fold"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadeColor;
                half _Stripe;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                half3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half2 paper : TEXCOORD0;
                half light : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.paper = input.positionOS.xz;
                half3 normal = TransformObjectToWorldNormal(input.normalOS);
                output.light = dot(normal, half3(-0.45, 0.35, -0.82));
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half light = 0.52h + 0.48h * saturate(input.light * 0.5h + 0.5h);
                half3 paper = lerp(_ShadeColor.rgb, _BaseColor.rgb, light);
                half crease = 1.0h - smoothstep(0.018h, 0.18h, abs(input.paper.x));
                paper *= 1.0h - crease * 0.11h;
                paper *= 0.97h + 0.06h * saturate(input.paper.y + 0.7h);
                if (_Stripe < 0.5h)
                {
                    return half4(paper, 1.0h);
                }

                half flap = smoothstep(-0.02h, 0.02h, input.paper.x);
                half3 folded = lerp(paper, _ShadeColor.rgb, flap * 0.72h);
                half span = abs(input.paper.x);
                half ribbon = span + input.paper.y * 0.12h;
                half distance = min(abs(ribbon - 0.573h) - 0.057h, abs(ribbon - 0.704h) - 0.018h);
                half edge = max(fwidth(ribbon) * 0.64h, 0.001h);
                half marking = 1.0h - smoothstep(-edge, edge, distance);
                half3 ivory = lerp(half3(1, 0.95h, 0.78h), half3(0.76h, 0.64h, 0.48h), flap);
                return half4(lerp(folded, ivory, marking), 1.0h);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Paper Depth"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            ZWrite On

            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadeColor;
                half _Stripe;
            CBUFFER_END

            float4 DepthVertex(float3 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS);
            }

            half4 DepthFragment() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
