Shader "Warm Front/Glider Paint"
{
    Properties
    {
        _BaseColor ("Paint", Color) = (0.95, 0.9, 0.72, 1)
        _ShadeColor ("Shadow", Color) = (0.40, 0.55, 0.56, 1)
        _Sheen ("Sheen", Range(0, 1)) = 0.2
        _Livery ("Livery", 2D) = "white" {}
        _Markings ("Airframe markings", 2D) = "black" {}
        [HideInInspector] _HasMarkings ("Has markings", Float) = 0
        [ToggleUI] _Printed ("Use livery", Float) = 0
        [ToggleUI] _Glass ("Canopy glazing", Float) = 0
        [HideInInspector] _PostalPrint ("Wing stamp and atlas", Vector) = (0, 0, 0, 0)
        [HideInInspector] _WingBend ("Wing curvature", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _ShadeColor;
            half _Sheen;
            half _HasMarkings;
            half _Printed;
            half _Glass;
            float4 _WingBend;
            float4 _PostalPrint;
        CBUFFER_END

        TEXTURE2D(_Livery);
        SAMPLER(sampler_Livery);
        TEXTURE2D(_Markings);
        SAMPLER(sampler_Markings);

        float BendWing(inout float3 positionOS)
        {
            float curvature = lerp(_WingBend.x, _WingBend.y, step(0, positionOS.x));
            float slope = curvature * positionOS.x;
            positionOS.y += slope * positionOS.x;
            return 2.0 * slope;
        }
        ENDHLSL

        Pass
        {
            Name "Illustrated Glider"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float3 paint : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                float3 paint : TEXCOORD3;
            };

            Varyings Vertex(Attributes input)
            {
                float slope = BendWing(input.positionOS);
                input.normalOS.x -= slope * input.normalOS.y;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS);
                Varyings output;
                output.positionCS = position.positionCS;
                output.paint = input.paint;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            #include "FlightLight.hlsl"

            half3 PrintInsignia(half3 pigment, float2 uv, float2 width)
            {
                half3 gold = half3(1.0, 0.61, 0.063);
                half3 ink = half3(0.008, 0.044, 0.096);
                half3 cream = half3(1.0, 0.917, 0.72);
                if (_PostalPrint.y > 0.5)
                {
                    float curve = 0.48 + 0.165 * sin(uv.x * 10.1 + 1.6) + 0.086 * cos(uv.x * 18.7);
                    float band = abs(uv.y - curve);
                    float reached = 1.0 - smoothstep(_PostalPrint.z - 0.02, _PostalPrint.z, uv.x);
                    float road = 1.0 - smoothstep(0.018, 0.027 + width.y, band);
                    float dots = abs(frac((uv.x - 0.075) * 8.6) - 0.5);
                    float mark = length(float2(dots * 0.48, band));
                    float stop = 1.0 - smoothstep(0.053, 0.066 + width.y, mark);
                    float node = 1.0 - smoothstep(0.022, 0.029 + width.y, mark);
                    half3 base = lerp(ink, half3(0.035, 0.35, 0.43), step(curve + 0.10, uv.y));
                    base = lerp(base, pigment, 0.17);
                    base = lerp(base, gold, max(road, stop) * reached);
                    pigment = lerp(base, cream, node * reached);
                }

                float2 badge = float2((uv.x - 0.764) * 4.1, uv.y - 0.46);
                float circle = length(badge);
                float border = 1.0 - smoothstep(0.222, 0.238 + width.y, circle);
                float seal = 1.0 - smoothstep(0.186, 0.193 + width.y, circle);
                float star = abs(badge.x) * 0.83 + abs(badge.y);
                float diamond = 1.0 - smoothstep(0.082, 0.095 + width.y, star);
                float stripe = abs(badge.y - abs(badge.x) * 0.56 + 0.068);
                float chevron = (1.0 - smoothstep(0.015, 0.022 + width.y, stripe)) * seal;
                pigment = lerp(pigment, ink, border);
                pigment = lerp(pigment, gold, seal);
                pigment = lerp(pigment, ink, chevron);
                return lerp(pigment, cream, diamond);
            }

            half3 PrintPanels(float3 paint, half diffuse)
            {
                half3 pigment = SAMPLE_TEXTURE2D(_Livery, sampler_Livery, paint.xy).rgb;
                half4 insignia = SAMPLE_TEXTURE2D(_Markings, sampler_Markings, paint.xy);
                pigment = lerp(pigment, insignia.rgb, insignia.a * _HasMarkings);
                float2 local = float2(paint.x, (0.984375 - paint.y) / 0.59375);
                float2 width = max(fwidth(local), 0.0001);
                float2 seam = abs(local - float2(0.39, 0.79));
                float2 lines = 1.0 - smoothstep(0.0, width + float2(0.006, 0.018), seam);
                float hinge = lines.y * step(0.20, paint.x) * step(paint.x, 0.92);
                float edge = 1.0 - smoothstep(0.018, 0.045 + width.y, local.y);
                half isWing = saturate(abs(paint.z));
                if (_PostalPrint.x > 0.5 && isWing > 0.5)
                {
                    pigment = PrintInsignia(pigment, local, width);
                }
                half cut = max(lines.x * 0.48, hinge) * saturate(0.026 / width.y) * isWing;
                pigment = lerp(pigment, half3(0.011, 0.023, 0.044), cut * 0.73);
                float trailing = smoothstep(0.943 - width.y, 0.971, local.y);
                float piping = max(edge, trailing * 0.77) * isWing;
                pigment = lerp(pigment, half3(0.97, 0.99, 1.0), piping * 0.75);
                half3 shaded = pigment * half3(0.25, 0.36, 0.55) + _ShadeColor.rgb * 0.15;
                half3 enamel = lerp(shaded, pigment, diffuse);
                half3 lamp = lerp(half3(3.2, 0.08, 0.02), half3(0.10, 2.8, 1.27), step(0, paint.z));
                half tip = smoothstep(0.965, 0.991, paint.x) * (1.0 - smoothstep(0.26, 0.45, local.y));
                return lerp(enamel, lamp, tip * isWing);
            }

            half3 Glaze(half3 normal, half3 view)
            {
                half3 reflection = reflect(-view, normal);
                half horizon = smoothstep(-0.09, -0.02, reflection.y);
                half3 glass = lerp(_ShadeColor.rgb * 0.52, _BaseColor.rgb, 0.13 + horizon * 0.68);
                half glint = smoothstep(0.93, 0.95, dot(reflection, half3(-0.40, 0.89, -0.21)));
                half stripe = 1.0 - smoothstep(0.052, 0.087, abs(reflection.y + reflection.x * 0.34 - 0.44));
                half rim = 1.0 - saturate(dot(normal, view));
                return glass + half3(0.78, 0.95, 1.0) * (0.74 * glint + 0.47 * stripe + rim * rim * 0.38);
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
                if (_Printed > 0.5)
                {
                    color = PrintPanels(input.paint, diffuse);
                }
                else if (_Glass > 0.5)
                {
                    color = Glaze(normal, view);
                }

                half shine = smoothstep(0.944h, 0.957h, dot(normal, normalize(sun.direction + view)));
                color += (shine * 0.21h * _Sheen) * half3(0.85h, 0.93h, 1.0h);
                half flight = saturate(dot(_WFOrbit.xy, _WFOrbit.xy));
                color *= lerp(1.0h, FlightTint(), 0.51h * flight);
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

            float4 DepthVertex(float3 positionOS : POSITION) : SV_POSITION
            {
                BendWing(positionOS);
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
