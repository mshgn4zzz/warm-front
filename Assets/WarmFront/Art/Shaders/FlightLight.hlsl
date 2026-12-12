#ifndef WARM_FRONT_FLIGHT_LIGHT
#define WARM_FRONT_FLIGHT_LIGHT

float4 _WFOrbit;
float4 _WFHorizon;

half3 FlightTint()
{
    half3 key = lerp(half3(0.48, 0.65, 1.03), half3(1.07, 1.03, 0.94), _WFOrbit.z);
    return lerp(key, half3(1.28, 0.77, 0.60), _WFOrbit.w);
}

float2 ReadSunPosition()
{
    return float2(-0.177 * _WFOrbit.x, 0.292 * _WFOrbit.y);
}

#endif
