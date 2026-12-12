Shader "Warm Front/Cloud Print"
{
    Properties
    {
        [PerRendererData] _MainTex ("Cloud atlas", 2D) = "white" {}
        _Tint ("Distance colour", Color) = (0.94, 0.97, 1, 0.88)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #include "FlightLight.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half fogFactor : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half4 image = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half edge = saturate(fwidth(image.a) * 2.4h) * (1.0h - smoothstep(0.76h, 0.98h, image.a));
                half3 color = lerp(image.rgb * _Tint.rgb, half3(0.012h, 0.023h, 0.026h), edge * 0.92h);
                half alpha = image.a * _Tint.a;
                half3 lit = MixFog(color * FlightTint(), input.fogFactor);
                return half4(lit * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
