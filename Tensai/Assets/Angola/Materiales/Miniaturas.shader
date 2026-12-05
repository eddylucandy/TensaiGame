Shader "Tensai/Miniaturas pintadas"
{
    Properties { _Relieve ("Relieve", Range(0,1)) = 0.85 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Relieve;
            CBUFFER_END
            struct Attributes { float3 positionOS : POSITION; half3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; half3 color : COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.color = SRGBToLinear(o.color);
                #endif
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                half key = saturate(dot(n, half3(-.42,.82,-.39)));
                half rim = saturate(dot(n, half3(.57,.55,.61)));
                return half4(i.color * lerp(1, .45 + .65 * key + .13 * rim, _Relieve), 1);
            }
            ENDHLSL
        }
    }
}
