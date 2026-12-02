// Contorno escuro "cartoon" (casca invertida): desenha as faces de trás empurradas para fora em espaço de tela.
// Nas caixas geradas pelo jogo, uv3 guarda a direção do canto (contorno contínuo nas quinas); senão usa a normal.
Shader "RumoAoTopo/Outline"
{
    Properties
    {
        _OutlineColor ("Cor", Color) = (0.06, 0.05, 0.12, 1)
        _Width ("Largura (px numa tela de 1920 de altura)", Float) = 5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+5" }
        Pass
        {
            Cull Front
            ZWrite On

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _OutlineColor;
            float _Width;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float3 uv3 : TEXCOORD2;
            };

            struct v2f { float4 pos : SV_POSITION; };

            v2f vert (appdata i)
            {
                v2f o;
                float3 dir = dot(i.uv3, i.uv3) > 0.01 ? i.uv3 : i.normal;
                float4 c = UnityObjectToClipPos(i.vertex);
                float4 c2 = UnityObjectToClipPos(float4(i.vertex.xyz + dir * 0.01, 1.0));
                float2 d = c2.xy / c2.w - c.xy / c.w;
                float len = length(d);
                d = len > 1e-6 ? d / len : float2(0, 0);
                float px = _Width * (_ScreenParams.y / 1920.0);
                c.xy += d * px * 2.0 / _ScreenParams.xy * c.w;
                o.pos = c;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target { return _OutlineColor; }
            ENDCG
        }
    }
}
