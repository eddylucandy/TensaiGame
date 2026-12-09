#ifndef TENSAI_PANORAMA_INCLUDED
#define TENSAI_PANORAMA_INCLUDED

TEXTURE2D(_Panorama);
SAMPLER(sampler_Panorama);

float LongitudPanorama(float3 direccion)
{
    return .25 + atan2(direccion.x, direccion.z) * .1591549431;
}

half3 ColorPanorama(float3 direccion)
{
    float latitud = saturate(.51171875 + asin(clamp(direccion.y, -.99999, .99999)) * .63662);
    float2 uv = float2(LongitudPanorama(direccion), latitud);
    // La longitud envuelve la textura. Derivarla antes del salto conserva el mip al girar 360°.
    float2 gradLongitud = float2(direccion.z, -direccion.x) * (.1591549431 / max(.00001, dot(direccion.xz, direccion.xz)));
    float2 dx = float2(dot(gradLongitud, ddx(direccion.xz)), ddx(latitud));
    float2 dy = float2(dot(gradLongitud, ddy(direccion.xz)), ddy(latitud));
    return SAMPLE_TEXTURE2D_GRAD(_Panorama, sampler_Panorama, uv, dx, dy).rgb;
}

#endif
