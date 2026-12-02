// Pós-processamento leve para celular (pipeline Built-in, OnRenderImage):
// brilho (bloom) em cadeia de reduções, desfoque de fundo (profundidade de campo "fake" usada no palco dos menus),
// vinheta e ajuste de saturação/contraste.
Shader "Hidden/RumoAoTopo/PostFx"
{
    Properties
    {
        _MainTex ("Tex", 2D) = "white" {}
    }
    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _HighTex;
    sampler2D _BloomTex;
    sampler2D _BlurTex;
    float4 _BlurTex_TexelSize;
    float _Threshold, _Knee, _Intensity, _Blur, _Vignette, _Saturation, _Contrast, _Exposure;
    float4 _BloomTint;

    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

    v2f vert (appdata_img v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.texcoord;
        return o;
    }

    half3 Box4(sampler2D t, float2 uv, float2 texel)
    {
        float4 d = texel.xyxy * float4(-1, -1, 1, 1);
        return (tex2D(t, uv + d.xy).rgb + tex2D(t, uv + d.zy).rgb + tex2D(t, uv + d.xw).rgb + tex2D(t, uv + d.zw).rgb) * 0.25;
    }

    half3 Tent9(sampler2D t, float2 uv, float2 texel)
    {
        float4 d = texel.xyxy * float4(1, 1, -1, 0);
        half3 s = tex2D(t, uv - d.xy).rgb;
        s += tex2D(t, uv - d.wy).rgb * 2;
        s += tex2D(t, uv - d.zy).rgb;
        s += tex2D(t, uv + d.zw).rgb * 2;
        s += tex2D(t, uv).rgb * 4;
        s += tex2D(t, uv + d.xw).rgb * 2;
        s += tex2D(t, uv + d.zy).rgb;
        s += tex2D(t, uv + d.wy).rgb * 2;
        s += tex2D(t, uv + d.xy).rgb;
        return s * (1.0 / 16);
    }

    // 0: filtro de brilho (só o que passa do limiar) + redução
    half4 fragPrefilter (v2f i) : SV_Target
    {
        half3 c = Box4(_MainTex, i.uv, _MainTex_TexelSize.xy);
        half br = max(c.r, max(c.g, c.b));
        half soft = clamp(br - _Threshold + _Knee, 0, 2 * _Knee);
        soft = soft * soft / (4 * _Knee + 1e-4);
        half contrib = max(soft, br - _Threshold) / max(br, 1e-4);
        return half4(c * contrib, 1);
    }

    // 1: redução simples
    half4 fragDown (v2f i) : SV_Target { return half4(Box4(_MainTex, i.uv, _MainTex_TexelSize.xy), 1); }

    // 2: ampliação (tenda) somando o nível de cima
    half4 fragUp (v2f i) : SV_Target
    {
        return half4(Tent9(_MainTex, i.uv, _MainTex_TexelSize.xy) + tex2D(_HighTex, i.uv).rgb, 1);
    }

    // 3: composição final
    half4 fragComposite (v2f i) : SV_Target
    {
        half3 c = tex2D(_MainTex, i.uv).rgb;
        if (_Blur > 0.001)
            c = lerp(c, Tent9(_BlurTex, i.uv, _BlurTex_TexelSize.xy * 1.5), _Blur);
        c += tex2D(_BloomTex, i.uv).rgb * _Intensity * _BloomTint.rgb;
        // "ombro" suave só nos realces (acima de 0,75): o branco não estoura e os meios-tons ficam intactos
        c *= _Exposure;
        half3 over = max(c - 0.75, 0);
        c = min(c, 0.75) + over / (1 + over * 2.2);
        // contraste e saturação
        c = (c - 0.5) * _Contrast + 0.5;
        half l = dot(c, half3(0.299, 0.587, 0.114));
        c = lerp(half3(l, l, l), c, _Saturation);
        // vinheta suave
        float2 d = i.uv - 0.5;
        d.x *= 0.8;
        c *= 1 - _Vignette * smoothstep(0.25, 0.8, length(d) * 1.35);
        return half4(saturate(c), 1);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragPrefilter
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragDown
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragUp
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragComposite
            ENDCG }
    }
}
