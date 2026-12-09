Shader "Tensai/Terreno de Angola"
{
    Properties
    {
        _Panorama ("Cielo y Atlántico", 2D) = "white" {}
        _Costa ("Distancia a la costa", 2D) = "gray" {}
        _TamanoCosta ("Extensión de la costa", Vector) = (49.23,55.38375,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Panorama.hlsl"
            TEXTURE2D(_Costa);
            SAMPLER(sampler_Costa);
            CBUFFER_START(UnityPerMaterial)
                float4 _TamanoCosta;
            CBUFFER_END

            struct Attributes { float3 posicion : POSITION; half3 normal : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 posicion : SV_POSITION;
                float3 mundo : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 color : COLOR;
            };

            half3 ColorPintado(half3 color)
            {
                #ifndef UNITY_COLORSPACE_GAMMA
                    return SRGBToLinear(color);
                #else
                    return color;
                #endif
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.mundo = TransformObjectToWorld(v.posicion);
                o.posicion = TransformWorldToHClip(o.mundo);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.color = half4(ColorPintado(v.color.rgb), v.color.a);
                return o;
            }

            float Semilla(float2 celda)
            {
                float3 a = frac(float3(celda.xyx) * .1031);
                a += dot(a, a.yzx + 33.33);
                return frac((a.x + a.y) * a.z);
            }

            // Un trazo curvo y ahusado por celda. Su soporte termina antes de los bordes.
            float Reflejo(float2 eje)
            {
                float2 rejilla = eje / float2(1.48, .57);
                rejilla.x += .44 * sin(eje.y * .76) + .19 * sin(eje.x * .38 + eje.y);
                rejilla.y += .28 * sin(eje.x * .72) + .13 * sin(eje.y * .54);
                float filtro = max(.007, fwidth(rejilla.y) + .23 * fwidth(rejilla.x));
                rejilla.x += Semilla(float2(floor(rejilla.y), 8.1));
                float2 celda = floor(rejilla);
                float a = Semilla(celda + 4.4), b = Semilla(celda + 19.7);
                float2 local = frac(rejilla) - .5 - (float2(a,b) - .5) * float2(.24,.43);
                float longitud = local.x / (.13 + .15 * a);
                float punta = saturate(1 - longitud * longitud);
                float curva = local.y - (.26 * b - .13) * longitud * longitud - (.15 * a - .075) * longitud;
                float ancho = (.016 + .021 * b) * punta;
                float trazo = 1 - smoothstep(ancho - filtro, ancho + filtro, abs(curva));
                return punta * trazo * smoothstep(.23, .64, Semilla(celda)) * saturate(.10 / filtro);
            }

            half3 Atlantico(float3 mundo, float3 direccion, float distancia)
            {
                float2 p = mundo.xz;
                float costa = 8 * (SAMPLE_TEXTURE2D(_Costa, sampler_Costa, .5 + p / _TamanoCosta.xy).r - .5);
                half3 color = lerp(ColorPintado(half3(.422,.627,.604)), ColorPintado(half3(.312,.502,.525)),
                    smoothstep(.03, 3.8, -costa));

                float brillo = Reflejo(float2(p.y + .13 * p.x, p.x - .13 * p.y));
                float espuma = (1 - smoothstep(.014, .073, abs(costa + .12))) *
                    smoothstep(-.35, .78, sin(p.y * 2.3) + .42 * sin(p.y * 4.7 + p.x));
                color = lerp(color, ColorPintado(half3(.73,.84,.79)), .25 * brillo + .14 * espuma);
                return lerp(color, ColorPanorama(direccion), smoothstep(4, 25, distancia));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 rayo = i.mundo - _WorldSpaceCameraPos;
                float distancia = length(rayo);
                float3 direccion = rayo / max(distancia, .00001);
                if (i.color.a < .1)
                    return half4(Atlantico(i.mundo, direccion, distancia), 1);

                half luz = saturate(dot(normalize(i.normal), half3(-.46,.79,-.40)));
                half3 color = i.color.rgb * (.78 + .28 * luz);
                if (i.color.a < .85)
                {
                    half cauce = 1 - smoothstep(.36, .85, i.color.a);
                    float brillo = Reflejo(float2(i.mundo.x, i.mundo.z) * 1.6);
                    color = lerp(color, ColorPintado(half3(.72,.80,.72)), .24 * cauce * brillo);
                }
                half3 aire = SAMPLE_TEXTURE2D_LOD(_Panorama, sampler_Panorama,
                    float2(LongitudPanorama(direccion), .55), 4).rgb;
                half bruma = .32 * smoothstep(7, 38, distancia) + .59 * smoothstep(28, 118, distancia);
                return half4(lerp(color, aire, bruma), 1);
            }
            ENDHLSL
        }
    }
}
