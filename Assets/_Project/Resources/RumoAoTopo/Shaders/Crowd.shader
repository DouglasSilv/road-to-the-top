// Torcida e figurantes: cor por vértice, mesma luz do Toon e animação de pulo na GPU.
// uv2.x = fase do torcedor, uv2.y = 1 se o vértice pode pular (0 = parado).
Shader "RumoAoTopo/Crowd"
{
    Properties
    {
        _Color ("Cor", Color) = (1,1,1,1)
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

            fixed4 _Color;
            float4 _RatSunDir;
            float4 _RatSunColor;
            float4 _RatSkyColor;
            float4 _RatGroundColor;
            float _RatCrowdJump;
            float4 _RatHaze;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                float2 uv2 : TEXCOORD1;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float3 n : TEXCOORD0;
                float dist : TEXCOORD1;
                SHADOW_COORDS(2)
            };

            v2f vert (appdata v)
            {
                appdata i = v;
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, i.vertex).xyz;
                float t = _Time.y;
                float idle = sin(t * 2.3 + i.uv2.x) * 0.035;
                float jump = abs(sin(t * 9.0 + i.uv2.x)) * _RatCrowdJump;
                wp.y += i.uv2.y * (idle + jump);
                o.pos = UnityWorldToClipPos(wp);
                o.color = i.color * _Color;
                o.n = UnityObjectToWorldNormal(i.normal);
                o.dist = distance(wp, _WorldSpaceCameraPos.xyz);
                TRANSFER_SHADOW(o)
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // alfa do vértice < 0,5 = superfície que emite luz (lâmpadas dos refletores)
                if (i.color.a < 0.5) return fixed4(i.color.rgb * 1.8, 1.0);
                float3 n = normalize(i.n);
                float d = saturate(dot(n, _RatSunDir.xyz) * 0.5 + 0.5);
                d = d * d * (3.0 - 2.0 * d);
                d *= lerp(0.35, 1.0, SHADOW_ATTENUATION(i));
                float3 amb = lerp(_RatGroundColor.rgb, _RatSkyColor.rgb, n.y * 0.5 + 0.5);
                float3 col = i.color.rgb * (amb + _RatSunColor.rgb * d);
                col = lerp(col, _RatHaze.rgb, saturate((i.dist - 45.0) / 160.0) * _RatHaze.w);
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback "Legacy Shaders/VertexLit"
}
