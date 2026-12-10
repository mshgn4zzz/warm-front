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
                output.color = input.color;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half wave = 0.73 + 0.27 * sin(_Time.y * 5.3);
                half3 tint = _BaseColor.rgb * input.color.rgb;
                tint += _Pulse * wave * half3(0.21, 0.18, 0.09);
                return half4(MixFog(tint, input.fogFactor), 1);
            }
            ENDHLSL
        }
    }
}
