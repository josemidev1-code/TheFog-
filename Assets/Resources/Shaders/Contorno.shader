// Contorno blanco fino del objeto que Daniel tiene delante y puede usar (guía de interfaces, página 5).
// Lo pinta BosqueJuego (BosqueJuegoMundo.cs, «Lo que Daniel tiene delante») con una copia de cada malla del objeto:
// la copia se agranda desde el centro del objeto lo mismo por cada lado (_Crece) y solo se le ven las caras de dentro,
// así que asoma por detrás del objeto, alrededor de su silueta. No usa las normales: vale para mallas de cantos vivos.
// El mundo pasa después por PixelArtCamera, de modo que el contorno sale con el mismo punto que todo lo demás.
Shader "TheFog/Contorno"
{
    Properties
    {
        _Color ("Color", Color) = (0.93, 0.93, 0.90, 1)
        _Centro ("Centro del objeto (mundo)", Vector) = (0, 0, 0, 0)
        _Crece ("Cuánto crece por eje", Vector) = (1.02, 1.02, 1.02, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }

        Pass
        {
            Name "Contorno"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Centro;
                float4 _Crece;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                p = _Centro.xyz + (p - _Centro.xyz) * _Crece.xyz;
                o.positionCS = TransformWorldToHClip(p);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return half4(_Color.rgb, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
