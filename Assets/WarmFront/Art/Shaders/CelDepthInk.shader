Shader "Hidden/WarmFront/Cel Depth Ink"
{
    Properties
    {
        _InkColor ("Ink", Color) = (0.008, 0.017, 0.019, 1)
        _Strength ("Ink strength", Range(0, 1)) = 0.9
        _PixelWidth ("Contour width", Range(0.6, 2)) = 1.15
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Cel Depth Ink"
            Cull Off
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha, Zero One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment InkDepth
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _InkColor;
                half _Strength;
                half _PixelWidth;
            CBUFFER_END

            float ReadEyeDepth(float2 uv)
            {
                float depth = SampleSceneDepth(uv);
                if (unity_OrthoParams.w > 0.5)
                {
                    return LinearDepthToEyeDepth(depth);
                }
                return LinearEyeDepth(depth, _ZBufferParams);
            }

            half4 InkDepth(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 pixel = _PixelWidth * max(1.0, _ScaledScreenParams.y / 900.0) / _ScaledScreenParams.xy;
                float2 uv = input.texcoord;
                float right = ReadEyeDepth(uv + pixel * float2(0.94, 0.0));
                float above = ReadEyeDepth(uv + pixel * float2(-0.49, 0.86));
                float below = ReadEyeDepth(uv + pixel * float2(-0.49, -0.86));

                float nearest = min(right, min(above, below));
                float furthest = max(right, max(above, below));
                float threshold = max(0.10, nearest * 0.036);
                half contour = smoothstep(threshold, threshold * 1.75, furthest - nearest);
                half haze = 1.0h - 0.82h * smoothstep(110.0, 660.0, nearest);
                return half4(_InkColor.rgb, contour * haze * _Strength * _InkColor.a);
            }
            ENDHLSL
        }
    }
}
