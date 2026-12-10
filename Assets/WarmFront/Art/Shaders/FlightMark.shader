Shader "Warm Front/Flight Mark"
{
    Properties
    {
        _BaseColor ("Ink", Color) = (1, 0.89, 0.66, 1)
        _Pulse ("Navigation pulse", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Pulse;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                half fogFactor : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                half wave = 0.73h + 0.27h * sin(_Time.y * 5.3);
                half3 tint = _BaseColor.rgb * input.color.rgb;
                tint += _Pulse * wave * half3(0.24h, 0.19h, 0.10h);
                output.color = half4(tint, input.color.a);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                return half4(MixFog(input.color.rgb, input.fogFactor), 1);
            }
            ENDHLSL
        }
    }
}
