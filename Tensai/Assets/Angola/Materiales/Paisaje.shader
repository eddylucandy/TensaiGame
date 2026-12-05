Shader "Tensai/Paisaje de Angola"
{
    Properties
    {
        _Mapa ("Vista superior", 2D) = "white" {}
        _Sombra ("Sombra de contacto del perímetro", 2D) = "black" {}
        _Panorama ("Cielo y Atlántico", 2D) = "white" {}
        _Tierra ("Relieve terrestre", 2D) = "black" {}
        _Costa ("Distancia a la costa del atlas", 2D) = "gray" {}
        _Tamano ("Extensión geográfica", Vector) = (49.23,27.691875,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Mapa); SAMPLER(sampler_Mapa);
            TEXTURE2D(_Sombra); SAMPLER(sampler_Sombra);
            TEXTURE2D(_Panorama); SAMPLER(sampler_Panorama);
            TEXTURE2D(_Tierra); SAMPLER(sampler_Tierra);
            TEXTURE2D(_Costa); SAMPLER(sampler_Costa);
            CBUFFER_START(UnityPerMaterial)
            float4 _Tamano;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                o.world = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(o.world);
                return o;
            }

            half3 ColorDelAtlas(float2 uv, float2 uvSombra)
            {
                half3 suelo = SAMPLE_TEXTURE2D(_Mapa, sampler_Mapa, uv).rgb;
                return suelo * (1 - .35 * SAMPLE_TEXTURE2D(_Sombra, sampler_Sombra, saturate(uvSombra)).r);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                const float nivelSuelo = .085;
                if (unity_OrthoParams.w > .5)
                {
                    float3 ray = -UNITY_MATRIX_V[2].xyz;
                    float2 sobreSuelo = i.world.xz + ray.xz * ((nivelSuelo - i.world.y) / ray.y);
                    float2 uv = .5 + sobreSuelo / _Tamano.xy;
                    float2 margen = float2(.36, .38);
                    float2 delta = uv - .5;
                    float2 resto = max(abs(delta) - margen, 0);
                    float2 prolongacion = .5 + sign(delta) * (min(abs(delta), margen) + resto / (1 + resto / (.5 - margen)));
                    return half4(ColorDelAtlas(prolongacion, uv), 1);
                }

                float3 ray = normalize(i.world - _WorldSpaceCameraPos);
                float azimut = atan2(ray.x, ray.z);
                float elevacion = asin(clamp(ray.y, -.99999, .99999));
                float2 uvCielo = float2(.25 + azimut * .1591549431, saturate(.51171875 + elevacion * .63662));
                // Derivadas continuas para los mipmaps al cruzar el meridiano de la textura.
                float2 gradAzimut = float2(ray.z, -ray.x) * (.1591549431 / max(.00001, dot(ray.xz, ray.xz)));
                float duX = dot(gradAzimut, ddx(ray.xz));
                float duY = dot(gradAzimut, ddy(ray.xz));
                half3 marYCielo = SAMPLE_TEXTURE2D_GRAD(_Panorama, sampler_Panorama, uvCielo,
                    float2(duX, ddx(uvCielo.y)), float2(duY, ddy(uvCielo.y))).rgb;

                // Proyectar en coordenadas del tablero también para los rayos rasantes.
                // El plano distante limita la vista al entorno regional de la ficha.
                float alcance = .48 * _Tamano.y;
                float horizontal = length(ray.xz);
                float altura = max(.001, _WorldSpaceCameraPos.y - nivelSuelo);
                float distancia = ray.y < -.0001 ? min(alcance, altura * horizontal / -ray.y) : alcance;
                float2 punto = _WorldSpaceCameraPos.xz + (ray.xz / max(horizontal, .00001)) * distancia;
                float2 uvMapa = .5 + punto / _Tamano.xy;
                // La máscara abarca doble latitud para incluir las costas vecinas. Los valores positivos son tierra.
                float2 uvCosta = .5 + punto / float2(_Tamano.x, 2 * _Tamano.y);
                float orilla = 8 * (SAMPLE_TEXTURE2D_LOD(_Costa, sampler_Costa, uvCosta, 0).r - .5);
                float tierra = smoothstep(0, max(.06, fwidth(orilla)), orilla);

                // Las siluetas se elevan al entrar en tierra y llegan a la cota del agua en la orilla.
                float alturaRelieve = lerp(.045, 1., smoothstep(0, 1.4, orilla));
                float vRelieve = saturate(.51171875 + (.63662 * elevacion) / (elevacion > 0 ? alturaRelieve : 1.));
                half4 relieve = SAMPLE_TEXTURE2D_GRAD(_Tierra, sampler_Tierra, float2(uvCielo.x, vRelieve),
                    float2(duX, ddx(vRelieve)), float2(duY, ddy(vRelieve)));
                half3 fondo = lerp(marYCielo, relieve.rgb, relieve.a * tierra);

                float2 borde = abs(uvMapa - .5);
                float bruma = max(smoothstep(.30 * alcance, alcance, distancia), smoothstep(.45, .5, max(borde.x, borde.y)));
                return half4(lerp(ColorDelAtlas(uvMapa, uvMapa), fondo, bruma), 1);
            }
            ENDHLSL
        }
    }
}
