Shader "WarmFront/Thermal Flow"
{
    Properties
    {
        _FoamColor ("Sunlit edge", Color) = (0.95, 1, 0.96, 1)
        _AirColor ("Current", Color) = (0.22, 1, 0.85, 1)
        _ShadeColor ("Underside", Color) = (0.04, 0.42, 0.51, 1)
        _Rise ("Rise speed", Range(5, 28)) = 16
        [HideInInspector] _FlowTime ("Flight clock", Float) = 0
        [HideInInspector] _FlowSize ("Volume", Vector) = (1, 1, 1, 0)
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
                half4 _FoamColor;
                half4 _AirColor;
                half4 _ShadeColor;
                float4 _FlowSize;
                float _FlowTime;
                float _Rise;
            CBUFFER_END

            struct Attributes
            {
                float3 baseOS : POSITION;
                float4 orbit : TEXCOORD0;
                float4 stroke : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 brush : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                float height = _FlowSize.z;
                float travel = _FlowSize.w;
                float age = frac(input.orbit.x + _FlowTime * _Rise / travel);
                float y = (age - 0.5) * travel + 0.5 * height + input.stroke.x;
                float level = saturate(y / height);
                float2 radial;
                sincos(TWO_PI * frac(input.orbit.y + _FlowTime * input.orbit.w), radial.y, radial.x);
                float flare = 0.14 + 0.63 * smoothstep(0.05, 0.92, level);
                float2 drift = float2(0.075 * (level - 0.35), 0.0);
                float2 offset = (radial * (input.orbit.z * flare) + drift) * _FlowSize.xy;
                offset += radial * (0.32 * input.stroke.y);
                float3 local = input.baseOS + float3(offset.x, y + input.stroke.y, offset.y);
                VertexPositionInputs position = GetVertexPositionInputs(local);

                float depth = -position.positionVS.z;
                half distanceFade = smoothstep(24, 84, depth) * (1.0 - smoothstep(185, 335, depth));
                half ends = smoothstep(0.0, 0.22, level) * (1.0 - smoothstep(0.61, 0.98, level));
                float2 view = (_WorldSpaceCameraPos.xz - position.positionWS.xz) / _FlowSize.xy;
                float facing = dot(radial, view) * rsqrt(max(dot(view, view), 0.001));
                half front = 0.72 + 0.28 * facing;
                half skim = 0.38 + 0.62 * smoothstep(0, 0.52, abs(facing));
                half opacity = ends * distanceFade * front * skim * saturate(input.stroke.w * 1.9);

                Varyings output;
                output.positionCS = position.positionCS;
                output.brush = half4(input.stroke.z, opacity, front, ComputeFogFactor(position.positionCS.z));
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half side = input.brush.x;
                half aa = clamp(fwidth(side), 0.04, 0.48);
                half border = smoothstep(-1.0, -0.5, side) * (1.0 - smoothstep(1.0 - aa, 1.0, side));
                half glint = smoothstep(0.36 - aa, 0.36 + aa, side);
                half mist = smoothstep(-0.88, 0.04, side);
                half3 tint = lerp(_ShadeColor.rgb, _AirColor.rgb, mist);
                tint = lerp(tint, _FoamColor.rgb, glint * (0.62 + 0.38 * input.brush.z));
                tint = lerp(tint, MixFog(tint, input.brush.w), 0.35);
                half alpha = (0.30 + 0.14 * mist + 0.55 * glint) * border * input.brush.y;
                return half4(tint, alpha);
            }
            ENDHLSL
        }
    }
}
