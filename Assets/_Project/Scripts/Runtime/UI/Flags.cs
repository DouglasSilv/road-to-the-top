using System;
using System.Collections.Generic;
using UnityEngine;

namespace RumoAoTopo.UI
{
    /// <summary>
    /// Bandeiras desenhadas por código (96x64), simplificadas no estilo do jogo: faixas, cruzes, círculos, estrelas.
    /// Sem arquivos de imagem. Cache por código do país.
    /// </summary>
    public static class Flags
    {
        const int W = 96, H = 64;
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        static Color C(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        public static Sprite Get(string code)
        {
            if (Cache.TryGetValue(code, out var s) && s != null) return s;
            // bandeira real (domínio público) em Resources/RumoAoTopo/Flags; senão, desenho por código
            var real = Resources.Load<Texture2D>("RumoAoTopo/Flags/" + code);
            if (real != null)
            {
                s = Sprite.Create(real, new Rect(0, 0, real.width, real.height), new Vector2(0.5f, 0.5f), 100f);
                Cache[code] = s;
                return s;
            }
            var px = new Color[W * H];
            Paint(code, px);
            // borda arredondada + contorno escuro fino
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, 8f, W - 8f), cy = Mathf.Clamp(y + 0.5f, 8f, H - 8f);
                float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                var c = px[y * W + x];
                if (d > 6.5f) c = Color.Lerp(c, new Color(0.05f, 0.04f, 0.12f), Mathf.Clamp01((d - 6.5f) / 1.2f));
                c.a = Mathf.Clamp01(8.5f - d);
                // leve brilho em cima (aspecto de botão)
                if (y > H * 0.6f) c = Color.Lerp(c, Color.white, 0.08f);
                px[y * W + x] = c;
            }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels(px);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
            Cache[code] = s;
            return s;
        }

        // ======================= Desenho =======================

        static void Paint(string code, Color[] px)
        {
            Func<float, float, Color> f; // (u, v) em 0..1, v = 0 embaixo
            switch (code)
            {
                case "br":
                    f = (u, v) =>
                    {
                        float du = Mathf.Abs(u - 0.5f) / 0.42f, dv = Mathf.Abs(v - 0.5f) / 0.4f;
                        if (Circ(u, v, 0.5f, 0.5f, 0.17f)) return C("#1E3E9A");
                        return du + dv <= 1f ? C("#FFD200") : C("#14A04A");
                    };
                    break;
                case "ar": f = (u, v) => Circ(u, v, 0.5f, 0.5f, 0.09f) ? C("#F6B40E") : H3(v, C("#74ACDF"), Color.white, C("#74ACDF")); break;
                case "pt": f = (u, v) => Circ(u, v, 0.4f, 0.5f, 0.15f) ? C("#FFD200") : (u < 0.4f ? C("#046A38") : C("#DA291C")); break;
                case "es": f = (u, v) => v > 0.25f && v < 0.75f ? C("#F1BF00") : C("#AA151B"); break;
                case "fr": f = (u, v) => V3(u, C("#0055A4"), Color.white, C("#EF4135")); break;
                case "it": f = (u, v) => V3(u, C("#009246"), Color.white, C("#CE2B37")); break;
                case "de": f = (u, v) => H3(v, C("#000000"), C("#DD0000"), C("#FFCE00")); break;
                case "en": f = (u, v) => Mathf.Abs(u - 0.5f) < 0.07f || Mathf.Abs(v - 0.5f) < 0.1f ? C("#CE1124") : Color.white; break;
                case "nl": f = (u, v) => H3(v, C("#AE1C28"), Color.white, C("#21468B")); break;
                case "be": f = (u, v) => V3(u, C("#000000"), C("#FDDA24"), C("#EF3340")); break;
                case "uy":
                    f = (u, v) =>
                    {
                        if (u < 0.38f && v > 0.5f) return Circ(u, v, 0.19f, 0.75f, 0.12f) ? C("#FCD116") : Color.white;
                        return (int)(v * 9f) % 2 == 1 ? C("#0038A8") : Color.white;
                    };
                    break;
                case "co": f = (u, v) => v > 0.5f ? C("#FCD116") : v > 0.25f ? C("#003893") : C("#CE1126"); break;
                case "mx": f = (u, v) => Circ(u, v, 0.5f, 0.5f, 0.1f) ? C("#8C5A2B") : V3(u, C("#006847"), Color.white, C("#CE1126")); break;
                case "us":
                    f = (u, v) =>
                    {
                        if (u < 0.42f && v > 0.46f)
                        {
                            bool dot = (Mathf.Repeat(u * 22f, 2f) < 0.7f) && (Mathf.Repeat(v * 22f, 2f) < 0.7f);
                            return dot ? Color.white : C("#3C3B6E");
                        }
                        return (int)(v * 13f) % 2 == 0 ? C("#B22234") : Color.white;
                    };
                    break;
                case "cl":
                    f = (u, v) =>
                    {
                        if (v < 0.5f) return C("#D52B1E");
                        if (u < 0.33f) return Star(u, v, 0.165f, 0.75f, 0.12f) ? Color.white : C("#0039A6");
                        return Color.white;
                    };
                    break;
                case "py": f = (u, v) => Circ(u, v, 0.5f, 0.5f, 0.09f) ? C("#FCD116") : H3(v, C("#D52B1E"), Color.white, C("#0038A8")); break;
                case "pe": f = (u, v) => V3(u, C("#D91023"), Color.white, C("#D91023")); break;
                case "ec": f = (u, v) => Circ(u, v, 0.5f, 0.55f, 0.1f) ? C("#7A5230") : v > 0.5f ? C("#FFDD00") : v > 0.25f ? C("#034EA2") : C("#ED1C24"); break;
                case "jp": f = (u, v) => Circ(u, v, 0.5f, 0.5f, 0.2f) ? C("#BC002D") : Color.white; break;
                case "kr":
                    f = (u, v) =>
                    {
                        if (Circ(u, v, 0.5f, 0.5f, 0.17f)) return v > 0.5f + (u - 0.5f) * 0.3f ? C("#CD2E3A") : C("#0047A0");
                        float du = Mathf.Abs(u - 0.5f), dv = Mathf.Abs(v - 0.5f);
                        bool bar = du > 0.28f && du < 0.4f && dv > 0.22f && dv < 0.4f && (int)((du + dv) * 30f) % 2 == 0;
                        return bar ? Color.black : Color.white;
                    };
                    break;
                case "ng": f = (u, v) => V3(u, C("#008751"), Color.white, C("#008751")); break;
                case "sn": f = (u, v) => Star(u, v, 0.5f, 0.5f, 0.14f) ? C("#00853F") : V3(u, C("#00853F"), C("#FDEF42"), C("#E31B23")); break;
                case "cm": f = (u, v) => Star(u, v, 0.5f, 0.5f, 0.12f) ? C("#FCD116") : V3(u, C("#007A5E"), C("#CE1126"), C("#FCD116")); break;
                case "gh": f = (u, v) => Star(u, v, 0.5f, 0.5f, 0.12f) ? Color.black : H3(v, C("#CE1126"), C("#FCD116"), C("#006B3F")); break;
                case "ma":
                    f = (u, v) => Star(u, v, 0.5f, 0.5f, 0.2f) && !Star(u, v, 0.5f, 0.5f, 0.13f) ? C("#006233") : C("#C1272D");
                    break;
                case "eg": f = (u, v) => Circ(u, v, 0.5f, 0.5f, 0.08f) ? C("#C09300") : H3(v, C("#CE1126"), Color.white, Color.black); break;
                case "tr":
                    f = (u, v) =>
                    {
                        bool crescent = Circ(u, v, 0.4f, 0.5f, 0.2f) && !Circ(u, v, 0.45f, 0.5f, 0.16f);
                        return crescent || Star(u, v, 0.6f, 0.5f, 0.08f) ? Color.white : C("#E30A17");
                    };
                    break;
                case "sa":
                    f = (u, v) =>
                    {
                        bool sword = v > 0.28f && v < 0.33f && u > 0.25f && u < 0.75f;
                        bool text = v > 0.48f && v < 0.68f && u > 0.25f && u < 0.75f && (int)(u * 40f) % 3 == 0;
                        return sword || text ? Color.white : C("#006C35");
                    };
                    break;
                case "hr":
                    f = (u, v) =>
                    {
                        if (u > 0.4f && u < 0.6f && v > 0.32f && v < 0.68f)
                            return ((int)(u * 30f) + (int)(v * 20f)) % 2 == 0 ? C("#FF0000") : Color.white;
                        return H3(v, C("#FF0000"), Color.white, C("#171796"));
                    };
                    break;
                case "pl": f = (u, v) => v > 0.5f ? Color.white : C("#DC143C"); break;
                case "ch":
                    f = (u, v) =>
                    {
                        float du = Mathf.Abs(u - 0.5f), dv = Mathf.Abs(v - 0.5f);
                        bool cross = (du < 0.06f && dv < 0.28f) || (dv < 0.09f && du < 0.19f);
                        return cross ? Color.white : C("#DA291C");
                    };
                    break;
                case "dk": f = (u, v) => Nordic(u, v, C("#C8102E"), Color.white, Color.white); break;
                case "se": f = (u, v) => Nordic(u, v, C("#006AA7"), C("#FECC00"), C("#FECC00")); break;
                case "no": f = (u, v) => Nordic(u, v, C("#BA0C2F"), Color.white, C("#00205B")); break;
                case "ie": f = (u, v) => V3(u, C("#169B62"), Color.white, C("#FF883E")); break;
                case "ca":
                    f = (u, v) =>
                    {
                        if (u < 0.25f || u > 0.75f) return C("#D80621");
                        return Star(u, v, 0.5f, 0.48f, 0.16f) ? C("#D80621") : Color.white;
                    };
                    break;
                default: f = (u, v) => H3(v, Color.gray, Color.white, Color.gray); break;
            }
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                // supersampling 2x2 para bordas suaves
                var acc = Color.clear;
                for (int sy = 0; sy < 2; sy++)
                for (int sx = 0; sx < 2; sx++)
                    acc += f((x + 0.25f + sx * 0.5f) / W, (y + 0.25f + sy * 0.5f) / H);
                acc /= 4f;
                acc.a = 1f;
                px[y * W + x] = acc;
            }
        }

        static Color H3(float v, Color top, Color mid, Color bottom) => v > 2f / 3f ? top : v > 1f / 3f ? mid : bottom;
        static Color V3(float u, Color left, Color mid, Color right) => u < 1f / 3f ? left : u < 2f / 3f ? mid : right;

        static bool Circ(float u, float v, float cx, float cy, float r)
        {
            float dx = (u - cx) * 1.5f, dy = v - cy; // compensa a proporção 3:2
            return dx * dx + dy * dy <= r * r;
        }

        static Color Nordic(float u, float v, Color bg, Color cross, Color inner)
        {
            float du = Mathf.Abs(u - 0.36f), dv = Mathf.Abs(v - 0.5f);
            if (du < 0.045f || dv < 0.07f) return inner;
            if (du < 0.08f || dv < 0.12f) return cross;
            return bg;
        }

        static bool Star(float u, float v, float cx, float cy, float r)
        {
            float x = (u - cx) * 1.5f, y = v - cy;
            float a = Mathf.Atan2(y, x) - Mathf.PI / 2f;
            float d = Mathf.Sqrt(x * x + y * y);
            float k = Mathf.Repeat(a, 2f * Mathf.PI / 5f) / (2f * Mathf.PI / 5f); // 0..1 dentro de cada ponta
            float edge = Mathf.Lerp(r * 0.42f, r, Mathf.Abs(k - 0.5f) * 2f); // pontas em k=0/1, vales em k=0,5
            return d <= edge;
        }
    }
}
