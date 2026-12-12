Shader "WarmFront/Alpine Morning"
{
    Properties
    {
        [NoScaleOffset] _Valley ("Valley panorama", 2D) = "black" {}
        [NoScaleOffset] _Clouds ("Cloud bank", 2D) = "black" {}
        _Zenith ("Upper sky", Color) = (0.46, 0.77, 0.84, 1)
        _Mist ("Morning haze", Color) = (0.72, 0.89, 0.87, 1)
        _Horizon ("Horizon", Color) = (1, 0.81, 0.59, 1)
        _Paper ("Paper grain", Range(0, 0.12)) = 0.048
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
                half4 _Mist;
                half4 _Horizon;
                half _Paper;
            CBUFFER_END

            TEXTURE2D(_Clouds);
            SAMPLER(sampler_Clouds);
            TEXTURE2D(_Valley);
            SAMPLER(sampler_Valley);

            float4 Vertex(float3 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS);
            }

            half3 MorningLight(float2 poster)
            {
                half3 sky = lerp(_Zenith.rgb, _Mist.rgb, saturate(poster.y / 300.0));
                sky = lerp(sky, _Horizon.rgb, smoothstep(271.0, 514.0, poster.y));
                float radius = length(poster - float2(28, 450));
                half halo = 1.0h - smoothstep(92.0, 217.0, radius);
                sky = lerp(sky, half3(1.0h, 0.86h, 0.49h), halo * 0.39h);
                half sun = 1.0h - smoothstep(94.4, 95.6, radius);
                return lerp(sky, half3(1.0h, 0.995h, 0.74h), sun);
            }

            half4 Fragment(float4 positionCS : SV_POSITION) : SV_Target
            {
                float2 screen = GetNormalizedScreenSpaceUV(positionCS);
                float aspect = _ScaledScreenParams.x / _ScaledScreenParams.y;
                float2 poster = float2((screen.x - 0.5) * min(aspect * 960.0, 972.0), (1.0 - screen.y) * 960.0);
                half3 morning = MorningLight(poster);
                float wind = 24.0 * sin(_Time.y * 0.095);
                float2 cloudUV = float2(0.5 + (poster.x + wind) / 1024.0, (538.0 - poster.y) / 384.0);
                half4 clouds = SAMPLE_TEXTURE2D(_Clouds, sampler_Clouds, cloudUV);
                morning = lerp(morning, clouds.rgb, clouds.a);
                float2 valleyUV = float2(0.5 + poster.x / 1024.0, (960.0 - poster.y) / 512.0);
                half4 valley = SAMPLE_TEXTURE2D(_Valley, sampler_Valley, valleyUV);
                half3 printColor = lerp(morning, valley.rgb, valley.a);
                float grain = frac(52.982 * frac(dot(positionCS.xy, float2(0.06711056, 0.00583715))));
                printColor += (grain - 0.5h) * _Paper * sqrt(printColor);
                return half4(printColor, 1);
            }
            ENDHLSL
        }
    }
}
