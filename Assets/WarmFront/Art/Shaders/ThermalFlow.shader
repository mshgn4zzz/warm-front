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
                half4 pigment : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 brush : TEXCOORD0;
                half4 air : TEXCOORD1;
            };

            Varyings SourceVertex(Attributes input)
            {
                float3 local = input.baseOS;
                half strength = input.stroke.w;
                half dye = 1.0;
                if (input.orbit.z == 0.0)
                {
                    float wave = input.orbit.x - 0.49 * _FlowTime + input.orbit.y;
                    half sweep = 0.5 + 0.5 * sin(TWO_PI * wave);
                    local.y += 0.42 * sweep;
                    strength *= 0.33 + 1.12 * sweep;
                }
                else
                {
                    float2 radial;
                    float turn = input.orbit.y + _FlowTime * input.orbit.w;
                    sincos(TWO_PI * frac(turn), radial.y, radial.x);
                    float radius = -input.orbit.z;
                    local.y += input.stroke.x;
                    if (input.stroke.w < 0.0)
                    {
                        float age = frac(input.orbit.x + _FlowTime * 0.36);
                        radius *= 1.0 - 0.62 * age;
                        local.y += 1.4 + age * 32.0;
                        local.xz += float2(-radial.y, radial.x) * input.stroke.y;
                        strength = saturate(age * (1.0 - age) * 7.0);
                    }
                    else
                    {
                        float sweep = input.orbit.x * 2.6 - _FlowTime * 0.38 + radius * 0.021;
                        half pulse = smoothstep(-0.74, 0.78, sin(TWO_PI * sweep));
                        float width = input.stroke.y * (0.3 + pulse);
                        local.y += 0.82 * width;
                        radius += 0.63 * width;
                        strength *= 0.17 + 0.91 * pulse;
                        dye -= smoothstep(0.06, 0.76, input.orbit.x);
                    }

                    local.xz += radial * radius;
                }

                VertexPositionInputs position = GetVertexPositionInputs(local);
                float depth = -position.positionVS.z;
                half visible = smoothstep(12.0, 40.0, depth) * (1.0 - smoothstep(204.0, 336.0, depth));
                Varyings output;
                output.positionCS = position.positionCS;
                output.brush = half4(input.stroke.z, visible * strength, 1.0, ComputeFogFactor(position.positionCS.z));
                output.air = half4(lerp(_AirColor.rgb, input.pigment.rgb, dye), dye);
                return output;
            }

            Varyings Vertex(Attributes input)
            {
                if (input.orbit.z <= 0.0)
                {
                    return SourceVertex(input);
                }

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
                half distanceFade = smoothstep(24, 84, depth) * (1.0 - smoothstep(147, 302, depth));
                half ends = smoothstep(0.0, 0.22, level) * (1.0 - smoothstep(0.54, 0.94, level));
                float2 view = (_WorldSpaceCameraPos.xz - position.positionWS.xz) / _FlowSize.xy;
                float facing = dot(radial, view) * rsqrt(max(dot(view, view), 0.001));
                half front = 0.72 + 0.28 * facing;
                half skim = 0.38 + 0.62 * smoothstep(0, 0.52, abs(facing));
                half opacity = ends * distanceFade * front * skim * saturate(input.stroke.w * 1.75);
                opacity *= 1.0 - 0.23 * smoothstep(0.28, 0.64, level);

                Varyings output;
                output.positionCS = position.positionCS;
                output.brush = half4(input.stroke.z, opacity, front, ComputeFogFactor(position.positionCS.z));
                output.air = half4(_AirColor.rgb, 0.0);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half side = input.brush.x;
                half aa = clamp(fwidth(side), 0.04, 0.48);
                half border = smoothstep(-1.0, -0.5, side) * (1.0 - smoothstep(1.0 - aa, 1.0, side));
                half glint = smoothstep(0.36 - aa, 0.36 + aa, side);
                half mist = smoothstep(-0.88, 0.04, side);
                half3 shade = lerp(_ShadeColor.rgb, input.air.rgb * 0.45, input.air.w);
                half3 tint = lerp(shade, input.air.rgb, mist);
                half light = glint * (0.62 + 0.38 * input.brush.z) * (1.0 - 0.39 * input.air.w);
                tint = lerp(tint, _FoamColor.rgb, light);
                tint = lerp(tint, MixFog(tint, input.brush.w), 0.35);
                half alpha = (0.30 + 0.14 * mist + 0.55 * glint) * border * input.brush.y;
                return half4(tint, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
