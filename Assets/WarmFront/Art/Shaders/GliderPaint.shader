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
                half diffuse = 0.12h + 0.43h * smoothstep(-0.21h, -0.19h, lighting);
                diffuse += 0.45h * smoothstep(0.40h, 0.42h, lighting);
                half3 color = lerp(_ShadeColor.rgb, _BaseColor.rgb, diffuse);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half shine = smoothstep(0.91h, 0.93h, dot(normal, normalize(sun.direction + view)));
                color += (shine * 0.33h * _Sheen) * half3(0.85h, 0.93h, 1.0h);
                return half4(MixFog(color, input.fogFactor), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadeColor;
                half _Sheen;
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
