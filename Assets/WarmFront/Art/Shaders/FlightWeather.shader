Shader "Warm Front/Flight Weather"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "Airborne particles"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex WeatherVertex
            #pragma fragment WeatherFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "FlightLight.hlsl"

            struct Attributes
            {
                float3 center : POSITION;
                half4 color : COLOR;
                float4 corner : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                half2 feather : TEXCOORD0;
            };

            Varyings IlluminateCoast(Attributes input, float3 center, float time)
            {
                float3 view = GetCameraPositionWS() - center;
                float distance = max(length(view), 0.001);
                view /= distance;
                float angle = time * 0.29 + center.z * 0.007;
                float3 ray = float3(cos(angle), -0.035, sin(angle));
                float glow = (1.0 - smoothstep(410.0, 835.0, distance)) * smoothstep(15.0, 44.0, distance);
                glow *= lerp(1.0, 0.058, _WFOrbit.z);
                float3 color = SRGBToLinear(input.color.rgb);
                Varyings output;
                if (input.corner.w > 2.5)
                {
                    float reach = input.corner.x;
                    float width = lerp(3.2, 20.0, reach);
                    float3 sampleWS = center + ray * (reach * input.corner.z);
                    sampleWS.y += input.corner.y * width;
                    output.positionCS = TransformWorldToHClip(sampleWS);
                    output.feather = half2(reach, input.corner.y);
                    output.color = half4(color * 1.53, glow * 0.43);
                    return output;
                }

                float3 corner = mul((float3x3)UNITY_MATRIX_I_V, input.corner.xyz);
                float focus = pow(saturate(dot(view, ray)), 14.0);
                float3 position = center + view * 5.9 + corner * (22.0 + focus * 7.0);
                output.positionCS = TransformWorldToHClip(position);
                output.feather = input.corner.xy * 1.415;
                output.color = half4(color * (1.76 + 1.1 * focus), glow * 0.85);
                return output;
            }

            Varyings WeatherVertex(Attributes input)
            {
                float3 center = TransformObjectToWorld(input.center);
                float time = _WFHorizon.w;
                if (input.corner.w > 1.5)
                {
                    return IlluminateCoast(input, center, time);
                }

                float phase = center.z * 0.159 + center.x * 0.111;
                float spark = input.corner.w;
                float wave = phase + time * lerp(0.85, 1.36, spark);
                center.x += 6.0 * sin(wave);
                center.z += 3.0 * cos(wave * 0.72);
                center.y += 8.0 * sin(wave * 0.53 + center.x * 0.04);
                float3 corner = input.corner.xyz;
                corner.y *= 0.73 + 0.27 * sin(wave * 3.7);
                float distance = length(center - GetCameraPositionWS());
                float near = smoothstep(13.0, 42.0, distance);
                float far = 1.0 - smoothstep(172.0 + spark * 255.0, 380.0 + spark * 305.0, distance);
                float flash = 1.0 - spark * smoothstep(0.3, 0.96, cos(wave * 3.4));
                float3 pigment = SRGBToLinear(input.color.rgb);
                float3 tint = lerp(FlightTint() * 1.25, half3(2.84, 1.66, 0.72), spark);
                Varyings output;
                output.positionCS = TransformWorldToHClip(center + corner);
                output.feather = 0.0;
                output.color = half4(pigment * tint, near * far * flash * 0.92);
                return output;
            }

            half4 WeatherFragment(Varyings input) : SV_Target
            {
                half edge = saturate(1.0h - dot(input.feather, input.feather));
                return half4(input.color.rgb, input.color.a * edge * edge);
            }
            ENDHLSL
        }
    }
}
