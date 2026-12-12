Shader "Tensai/UI/Contorno"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"

            struct Attributes
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float4 local : TEXCOORD0;
                float4 shape : TEXCOORD1;
                float4 ink : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float3 local : TEXCOORD0;
                float4 shape : TEXCOORD1;
                half4 ink : TEXCOORD2;
                float4 mask : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            half4 _Color;
            float4 _ClipRect;
            float _UIMaskSoftnessX, _UIMaskSoftnessY;

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.local = v.local.xyz;
                o.shape = v.shape;
                o.ink = v.ink;
                float4 clipRect = clamp(_ClipRect, -2e10, 2e10);
                float2 pixel = o.vertex.w / abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                o.mask = float4(v.vertex.xy * 2 - clipRect.xy - clipRect.zw,
                    .25 / (.25 * float2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(pixel)));
                return o;
            }

            float distanciaFlecha(float2 p, float2 mitad, float grosor)
            {
                p.y = abs(p.y);
                float2 punta = float2(mitad.x * .54, 0);
                float2 tramo = float2(-mitad.x * 1.12, mitad.y * .7);
                float t = saturate(dot(p - punta, tramo) / max(dot(tramo, tramo), .001));
                return length(p - punta - tramo * t) - grosor * .5;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                float2 p = i.local.xy;
                float2 mitad = i.shape.xy;
                float radio = i.shape.z, grosor = i.shape.w;
                bool flecha = i.local.z > 1.5;
                float2 q = abs(p) - mitad + radio;
                float d = flecha ? distanciaFlecha(p, mitad, grosor)
                                 : length(max(q, 0)) + min(max(q.x, q.y), 0) - radio;
                float pixel = max(fwidth(d), .0001);
                float cobertura = saturate(.5 - d / pixel);
                half4 color = i.color;
                if (!flecha && grosor > 0)
                {
                    float interior = saturate(.5 - (d + grosor) / pixel);
                    float relleno = (i.local.z > .5) ? 0 : interior;
                    float linea = saturate(cobertura - interior) * i.ink.a;
                    cobertura = relleno + linea;
                    color.rgb = (i.color.rgb * relleno + i.ink.rgb * linea) / max(cobertura, .0001);
                }
                color.a *= cobertura;
                #ifdef UNITY_UI_CLIP_RECT
                    float2 mascara = saturate((_ClipRect.zw - _ClipRect.xy - abs(i.mask.xy)) * i.mask.zw);
                    color.a *= mascara.x * mascara.y;
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                    clip(color.a - .001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
