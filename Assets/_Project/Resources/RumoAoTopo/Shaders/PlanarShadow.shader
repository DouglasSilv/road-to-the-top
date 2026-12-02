// Sombra projetada no gramado (técnica clássica de jogos mobile): a malha é "achatada" no chão na direção do sol.
// Stencil evita que sombras sobrepostas fiquem mais escuras. Não depende do pipeline.
Shader "RumoAoTopo/PlanarShadow"
{
    Properties
    {
        _Height ("Altura do chão", Float) = 0.012
    }
    SubShader
    {
        Tags { "Queue"="Geometry+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            Stencil
            {
                Ref 2
                Comp NotEqual
                Pass Replace
            }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Height;
            float4 _RatSunDir;
            float4 _RatShadowColor;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float fade : TEXCOORD0; };

            v2f vert (appdata i)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, i.vertex).xyz;
                float3 L = normalize(_RatSunDir.xyz);
                float h = max(wp.y - _Height, 0.0);
                wp.xz -= L.xz * (h / max(L.y, 0.2));
                wp.y = _Height;
                o.pos = UnityWorldToClipPos(wp);
                o.fade = saturate(1.0 - h / 6.0);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return fixed4(_RatShadowColor.rgb, _RatShadowColor.a * (0.6 + 0.4 * i.fade));
            }
            ENDCG
        }
    }
}
