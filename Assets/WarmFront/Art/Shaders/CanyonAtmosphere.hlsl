#ifndef WARM_FRONT_CANYON_ATMOSPHERE_INCLUDED
#define WARM_FRONT_CANYON_ATMOSPHERE_INCLUDED

half3 ApplyCanyonHaze(half3 color, float3 positionWS, half3 horizon, float density)
{
    float3 ray = positionWS - _WorldSpaceCameraPos;
    float height = saturate((88.0 - positionWS.y) * 0.0065);
    float haze = dot(ray.xz, ray.xz) * density * density;
    haze *= lerp(0.69, 1.24, height);

    half amount = 0.89h * (1.0h - exp2(-haze));
    half3 horizonTint = horizon * lerp(half3(0.83h, 0.96h, 1.05h), half3(1.0h, 1.0h, 1.0h), height);
    return lerp(color, horizonTint, amount);
}

#endif
