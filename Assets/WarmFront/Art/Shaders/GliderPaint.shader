Shader "Warm Front/Glider Paint"
{
    Properties
    {
        _BaseColor ("Paint", Color) = (0.95, 0.9, 0.72, 1)
        _ShadeColor ("Shadow", Color) = (0.40, 0.55, 0.56, 1)
        _Sheen ("Sheen", Range(0, 1)) = 0.2
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Illustrated Glider"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadeColor;
                half _Sheen;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS);
                Varyings output;
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                Light sun = GetMainLight();
                half lighting = dot(normal, sun.direction);
                half diffuse = 0.15 + 0.41 * smoothstep(-0.2, -0.12, lighting);
                diffuse += 0.44 * smoothstep(0.39, 0.46, lighting);
                half3 color = lerp(_ShadeColor.rgb, _BaseColor.rgb, diffuse);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half edge = Pow4(1.0 - saturate(dot(normal, view)));
                half shine = smoothstep(0.89, 0.97, dot(normal, normalize(sun.direction + view)));
                color += (shine * 0.42 + edge * 0.23) * _Sheen * half3(0.85, 0.93, 1.0);
                return half4(MixFog(color, input.fogFactor), 1.0);
            }
            ENDHLSL
        }
    }
}
