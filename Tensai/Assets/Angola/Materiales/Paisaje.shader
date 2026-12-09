Shader "Tensai/Paisaje de Angola"
{
    Properties
    {
        _Mapa ("Vista superior", 2D) = "white" {}
        _Sombra ("Sombra de contacto del perímetro", 2D) = "black" {}
        _Panorama ("Cielo y Atlántico", 2D) = "white" {}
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
            #include "Panorama.hlsl"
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
                return half4(ColorPanorama(ray), 1);
            }
            ENDHLSL
        }
    }
}
