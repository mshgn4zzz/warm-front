Shader "WarmFront/Canyon Sky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.44, 0.77, 0.80, 1)
        _Horizon ("Horizon", Color) = (0.81, 0.92, 0.86, 1)
        _Apricot ("Sunlight", Color) = (1, 0.88, 0.66, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "Queue"="Background"
            "RenderType"="Background"
            "PreviewType"="Skybox"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith;
                half4 _Horizon;
                half4 _Apricot;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.direction = input.positionOS;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float rise = smoothstep(-0.07, 0.61, direction.y);
                half3 color = lerp(_Horizon.rgb, _Zenith.rgb, rise);
                float3 sunDirection = normalize(float3(-0.43, 0.34, 0.80));
                float nearSun = saturate(dot(direction, sunDirection));
                float glow = pow(nearSun, 12) * 0.62;
                float disc = smoothstep(0.9988, 0.9992, nearSun);
                color = lerp(color, _Apricot.rgb, glow * 0.47);
                color = lerp(color, lerp(_Apricot.rgb, half3(1, 1, 1), 0.37), disc);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
