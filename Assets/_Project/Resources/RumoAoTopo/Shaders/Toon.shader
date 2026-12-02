// Iluminação "casual mobile": ambiente de céu/chão + sol suave (meia-lambert) + leve brilho de borda.
// Não depende do pipeline (funciona no Built-in e no URP): luz vem de variáveis globais definidas em Look.cs.
Shader "RumoAoTopo/Toon"
{
    Properties
    {
        _Color ("Cor", Color) = (1,1,1,1)
        _MainTex ("Textura", 2D) = "white" {}
        _Rim ("Brilho de borda", Range(0,1)) = 0.12
        _GroundAO ("Escurecer perto do chão (jogadores)", Range(0,1)) = 0
        _Spec ("Brilho especular", Range(0,1)) = 0.12
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            half _Rim, _GroundAO, _Spec;

            float4 _RatSunDir;
            float4 _RatSunColor;
            float4 _RatSkyColor;
            float4 _RatGroundColor;
            float4 _RatHaze; // rgb = cor do céu no horizonte, w = intensidade
            float4 _RatRimColor; // luz de contorno (à noite, azulada como refletores)

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 n : TEXCOORD1;
                float3 v : TEXCOORD2;
                SHADOW_COORDS(3)
            };

            v2f vert (appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityWorldToClipPos(wp);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.v = _WorldSpaceCameraPos.xyz - wp;
                TRANSFER_SHADOW(o)
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * _Color;
                float3 n = normalize(i.n);
                float d = saturate(dot(n, _RatSunDir.xyz) * 0.5 + 0.5);
                d = d * d * (3.0 - 2.0 * d); // transição luz/sombra mais definida (visual "cartoon")
                float atten = SHADOW_ATTENUATION(i);
                d *= lerp(0.3, 1.0, atten); // sombra real (suave) do sol/refletor
                float3 amb = lerp(_RatGroundColor.rgb, _RatSkyColor.rgb, n.y * 0.5 + 0.5);
                float3 wpos = _WorldSpaceCameraPos.xyz - i.v;
                float ao = lerp(1.0, lerp(0.68, 1.0, saturate(wpos.y / 1.1)), _GroundAO); // perto do chão = mais escuro
                float3 col = c.rgb * (amb * ao + _RatSunColor.rgb * d);
                float dist = length(i.v);
                float3 h = normalize(_RatSunDir.xyz + i.v / max(dist, 1e-4));
                col += _RatSunColor.rgb * pow(saturate(dot(n, h)), 28.0) * _Spec * atten;
                float r = 1.0 - saturate(dot(n, i.v / max(dist, 1e-4)));
                // contorno de luz só nas laterais (chão e topo não recebem)
                col += (_RatSkyColor.rgb * _Rim + _RatRimColor.rgb * _RatRimColor.a) * (r * r * r) * saturate(1.0 - abs(n.y));
                col = lerp(col, _RatHaze.rgb, saturate((dist - 45.0) / 160.0) * _RatHaze.w);
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    // passo de sombra (projetar sombras) vem do shader legado
    Fallback "Legacy Shaders/VertexLit"
}
