// La imagen de una cámara de vigilancia en la tablet de Daniel (BosqueInterfaz.DibujaTablet, con Graphics.DrawTexture).
// De madrugada y con niebla la cámara da una imagen casi negra: aquí se aclara como lo haría una cámara de baja luz
// (ganancia con hombro suave, para que las farolas no se quemen de golpe), se le quita casi todo el color y se enfría
// un poco. No lleva rayas, tinte verde ni ruido: la guía de interfaces pide la imagen limpia.
// Va en Resources para que entre en la compilación del juego sin estar puesto en ningún material de la escena.
Shader "TheFog/TabletCamara"
{
    Properties
    {
        _MainTex ("Imagen", 2D) = "black" {}
        _Ganancia ("Ganancia", Float) = 3.2
        _Suelo ("Negro que se descuenta", Float) = 0.03
        _Desaturar ("Quitar color", Range(0, 1)) = 0.7
        _Tinte ("Tinte", Color) = (0.90, 0.95, 1.0, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off ZTest Always Blend Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _Ganancia, _Suelo, _Desaturar;
            fixed4 _Tinte;
            // Lo pone el sistema de IMGUI: true cuando el destino no convierte a sRGB y hay que hacerlo a mano.
            uniform bool _ManualTex2SRGB;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata_img v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb;
                // Las cuentas, en espacio gamma (como se ve): así los números de arriba significan lo mismo en cualquier proyecto.
                #ifndef UNITY_COLORSPACE_GAMMA
                c = LinearToGammaSpace(c);
                #endif
                float gris = dot(c, float3(0.299, 0.587, 0.114));
                c = lerp(c, gris.xxx, _Desaturar);
                c = 1.0 - exp(-max(c - _Suelo, 0.0) * _Ganancia);
                c *= _Tinte.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                if (!_ManualTex2SRGB) c = GammaToLinearSpace(c);
                #endif
                return fixed4(c, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
