Shader "WarmFront/Flight Gold"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-35" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "FlightGold"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha, Zero One

            HLSLPROGRAM
            #pragma vertex GoldVertex
            #pragma fragment GoldFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            float4 _WFMailFocus;

            struct Attributes
            {
                float3 positionOS : POSITION;
                half3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 surface : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 tint : COLOR;
                half3 light : TEXCOORD0;
            };

            Varyings GoldVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                float3 center = TransformObjectToWorld(float3(0, 0, 0));
                float depth = -TransformWorldToView(center).z;
                half fade = smoothstep(13.5, 26.0, depth) * (1.0 - smoothstep(289.0, 344.0, depth));
                if (_WFMailFocus.w > 0.0 && depth < 75.0)
                {
                    float3 focus = _WFMailFocus.xyz - GetCameraPositionWS();
                    float3 token = center - GetCameraPositionWS();
                    float t = saturate(dot(token, focus) / max(1.0, dot(focus, focus)));
                    float3 separation = token - t * focus;
                    half clear = smoothstep(13.0, 60.0, dot(separation, separation));
                    fade *= lerp(1.0h, 0.22h + 0.78h * clear, (half)_WFMailFocus.w);
                }
                half3 normal = TransformObjectToWorldNormal(input.normalOS);
                half3 gold = SRGBToLinear(input.color.rgb);
                half reflection = dot(normal, half3(-0.49h, 0.64h, -0.59h));
                half facet = smoothstep(-0.1h, 0.58h, reflection);
                half isFace = step(0.5h, input.surface.x) * (1.0h - step(1.5h, input.surface.x));
                half height = saturate(input.positionOS.y * 0.245h + 0.5h);
                half3 alloy = lerp(half3(0.95h, 0.87h, 0.82h), half3(1.09h, 1.07h, 1.05h), facet);
                gold *= lerp(alloy, lerp(half3(1.0h, 0.87h, 0.50h), half3(1.17h, 1.15h, 1.19h), height), isFace);
                half sweep = input.positionOS.x * 0.39h + input.positionOS.y * 0.26h + normal.x * 2.45h;
                float3 shape = input.positionOS;
                if (input.surface.x > 3.5h)
                {
                    float stroke = clamp(1.7 * depth / _ScaledScreenParams.y, 0.038, 0.51);
                    shape.xy *= 1.0 + stroke / 2.56;
                    shape.z += sign(shape.z) * stroke;
                }
                output.positionCS = TransformObjectToHClip(shape);
                output.tint = half4(gold, fade);
                output.light = half3(sweep, isFace, input.surface.x == 3.0h);
                return output;
            }

            half4 GoldFragment(Varyings input) : SV_Target
            {
                clip(input.tint.a - 0.002h);
                half shine = 1.0h - smoothstep(0.07h, 0.26h, abs(input.light.x - 0.18h));
                half band = 1.0h - smoothstep(0.02h, 0.085h, abs(input.light.x + 0.19h));
                half3 color = input.tint.rgb;
                color += half3(0.25h, 0.24h, 0.57h) * input.light.y * (shine + 0.48h * band);
                color += half3(0.70h, 0.48h, 0.15h) * input.light.z;
                return half4(color, input.tint.a);
            }
            ENDHLSL
        }
    }
}
