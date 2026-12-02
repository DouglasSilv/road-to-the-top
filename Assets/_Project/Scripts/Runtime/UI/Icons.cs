using System;
using System.Collections.Generic;
using UnityEngine;

namespace RumoAoTopo.UI
{
    /// <summary>
    /// Ícones de jogo desenhados por código (sem arquivos): formas com contorno escuro grosso, preenchimento em degradê
    /// e brilho no topo — o visual "cartoon" das lojas de jogos casuais. Cada ícone vira um Sprite 128x128 em cache.
    /// </summary>
    public static class Icons
    {
        const int S = 192;
        static readonly Color Outline = new Color(0.047f, 0.169f, 0.129f); // tinta #0C2B21
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        /// <summary>Uma camada: forma (distância com sinal, negativa = dentro), cores de cima/baixo e contorno.</summary>
        struct Layer
        {
            public Func<Vector2, float> sdf;
            public Color top, bottom;
            public float outline;
            public bool gloss;
        }

        public static Sprite Get(string name)
        {
            if (Cache.TryGetValue(name, out var s) && s != null) return s;
            s = Paint(Build(name));
            Cache[name] = s;
            return s;
        }

        // ======================= Definições =======================

        static List<Layer> Build(string name)
        {
            var L = new List<Layer>();
            switch (name)
            {
                case "shield":
                    L.Add(Fill(Poly(P(0.5f, 0.92f), P(0.86f, 0.8f), P(0.82f, 0.4f), P(0.5f, 0.08f), P(0.18f, 0.4f), P(0.14f, 0.8f)),
                        C(0.35f, 0.8f, 1f), C(0.1f, 0.45f, 0.95f)));
                    L.Add(Fill(Poly(P(0.5f, 0.8f), P(0.73f, 0.72f), P(0.7f, 0.44f), P(0.5f, 0.22f), P(0.3f, 0.44f), P(0.27f, 0.72f)),
                        C(0.55f, 0.9f, 1f), C(0.25f, 0.6f, 1f), 0f));
                    break;
                case "coin":
                    L.Add(Fill(Circle(0.5f, 0.5f, 0.4f), C(1f, 0.88f, 0.25f), C(0.95f, 0.6f, 0.05f)));
                    L.Add(Fill(Circle(0.5f, 0.5f, 0.27f), C(1f, 0.72f, 0.12f), C(1f, 0.85f, 0.3f), 0.03f));
                    break;
                case "gem":
                    L.Add(Fill(Poly(P(0.5f, 0.9f), P(0.88f, 0.55f), P(0.5f, 0.1f), P(0.12f, 0.55f)), C(1f, 0.5f, 1f), C(0.75f, 0.1f, 0.85f)));
                    L.Add(Fill(Poly(P(0.5f, 0.9f), P(0.88f, 0.55f), P(0.5f, 0.55f), P(0.12f, 0.55f)), C(1f, 0.75f, 1f), C(0.95f, 0.45f, 1f), 0f));
                    break;
                case "bolt":
                    L.Add(Fill(Poly(P(0.6f, 0.94f), P(0.22f, 0.46f), P(0.48f, 0.46f), P(0.36f, 0.06f), P(0.8f, 0.58f), P(0.53f, 0.58f)),
                        C(0.6f, 1f, 0.35f), C(0.15f, 0.7f, 0.15f)));
                    break;
                case "heart":
                    L.Add(Fill(Union(Circle(0.35f, 0.62f, 0.2f), Circle(0.65f, 0.62f, 0.2f),
                        Poly(P(0.17f, 0.56f), P(0.83f, 0.56f), P(0.5f, 0.12f))), C(1f, 0.45f, 0.5f), C(0.85f, 0.1f, 0.2f)));
                    break;
                case "star":
                    L.Add(Fill(Star(0.5f, 0.52f, 0.44f, 0.2f), C(1f, 0.92f, 0.3f), C(1f, 0.65f, 0.05f)));
                    break;
                case "trophy":
                    L.Add(Fill(Union(
                            Poly(P(0.24f, 0.88f), P(0.76f, 0.88f), P(0.7f, 0.5f), P(0.56f, 0.4f), P(0.44f, 0.4f), P(0.3f, 0.5f)),
                            Ring(0.24f, 0.7f, 0.12f, 0.05f), Ring(0.76f, 0.7f, 0.12f, 0.05f),
                            Box(0.5f, 0.3f, 0.06f, 0.12f), Box(0.5f, 0.14f, 0.2f, 0.06f)),
                        C(1f, 0.88f, 0.3f), C(0.95f, 0.55f, 0.05f)));
                    break;
                case "shirt":
                    L.Add(Fill(Poly(P(0.36f, 0.88f), P(0.43f, 0.82f), P(0.57f, 0.82f), P(0.64f, 0.88f), P(0.92f, 0.72f), P(0.82f, 0.5f),
                        P(0.72f, 0.56f), P(0.72f, 0.12f), P(0.28f, 0.12f), P(0.28f, 0.56f), P(0.18f, 0.5f), P(0.08f, 0.72f)),
                        C(1f, 1f, 1f), C(0.78f, 0.82f, 0.9f)));
                    break;
                case "cone":
                    L.Add(Fill(Poly(P(0.5f, 0.92f), P(0.74f, 0.2f), P(0.26f, 0.2f)), C(1f, 0.62f, 0.2f), C(0.95f, 0.35f, 0.05f)));
                    L.Add(Fill(Poly(P(0.39f, 0.55f), P(0.61f, 0.55f), P(0.66f, 0.42f), P(0.34f, 0.42f)), C(1f, 1f, 1f), C(0.85f, 0.85f, 0.9f), 0f));
                    L.Add(Fill(Box(0.5f, 0.15f, 0.36f, 0.06f), C(1f, 0.55f, 0.15f), C(0.85f, 0.3f, 0.05f)));
                    break;
                case "ball":
                    L.Add(Fill(Circle(0.5f, 0.5f, 0.41f), C(1f, 1f, 1f), C(0.8f, 0.84f, 0.92f)));
                    L.Add(Fill(Poly(Ngon(0.5f, 0.52f, 0.14f, 5, 90f)), C(0.15f, 0.15f, 0.2f), C(0.1f, 0.1f, 0.14f), 0f));
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (90f + i * 72f) * Mathf.Deg2Rad;
                        var c = new Vector2(0.5f + Mathf.Cos(a) * 0.36f, 0.52f + Mathf.Sin(a) * 0.36f);
                        L.Add(Fill(Inter(Poly(Ngon(c.x, c.y, 0.11f, 5, 90f + i * 72f + 180f)), Circle(0.5f, 0.5f, 0.41f)),
                            C(0.15f, 0.15f, 0.2f), C(0.1f, 0.1f, 0.14f), 0f));
                    }
                    break;
                case "plus":
                    L.Add(Fill(Union(Box(0.5f, 0.5f, 0.15f, 0.38f), Box(0.5f, 0.5f, 0.38f, 0.15f)), C(1f, 0.9f, 0.3f), C(1f, 0.62f, 0.05f)));
                    break;
                case "store":
                    L.Add(Fill(Box(0.5f, 0.32f, 0.34f, 0.22f), C(0.95f, 0.95f, 1f), C(0.75f, 0.8f, 0.9f)));
                    L.Add(Fill(Box(0.5f, 0.27f, 0.1f, 0.17f), C(0.45f, 0.3f, 0.2f), C(0.3f, 0.2f, 0.12f), 0f));
                    for (int i = 0; i < 5; i++)
                    {
                        float x = 0.2f + i * 0.15f;
                        L.Add(Fill(Union(Box(x, 0.68f, 0.075f, 0.14f), Circle(x, 0.54f, 0.075f)),
                            i % 2 == 0 ? C(1f, 0.35f, 0.35f) : C(1f, 1f, 1f), i % 2 == 0 ? C(0.85f, 0.15f, 0.2f) : C(0.85f, 0.85f, 0.9f), 0.03f));
                    }
                    break;
                case "gear":
                {
                    Func<Vector2, float> teeth = Circle(0.5f, 0.5f, 0.31f);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45f * Mathf.Deg2Rad;
                        teeth = Union(teeth, Box(0.5f + Mathf.Cos(a) * 0.34f, 0.5f + Mathf.Sin(a) * 0.34f, 0.08f, 0.08f));
                    }
                    L.Add(Fill(Sub(teeth, Circle(0.5f, 0.5f, 0.12f)), C(0.85f, 0.9f, 1f), C(0.5f, 0.58f, 0.75f)));
                    break;
                }
                case "list":
                    L.Add(Fill(RoundBox(0.5f, 0.5f, 0.34f, 0.4f, 0.08f), C(1f, 1f, 1f), C(0.8f, 0.84f, 0.92f)));
                    for (int i = 0; i < 3; i++)
                        L.Add(Fill(Box(0.56f, 0.7f - i * 0.2f, 0.18f, 0.035f), C(0.3f, 0.45f, 0.9f), C(0.2f, 0.3f, 0.7f), 0f));
                    for (int i = 0; i < 3; i++)
                        L.Add(Fill(Circle(0.3f, 0.7f - i * 0.2f, 0.045f), C(1f, 0.75f, 0.1f), C(1f, 0.55f, 0.05f), 0f));
                    break;
                case "tv":
                    L.Add(Fill(Union(RoundBox(0.5f, 0.42f, 0.38f, 0.28f, 0.08f), Box(0.36f, 0.82f, 0.02f, 0.12f), Box(0.64f, 0.82f, 0.02f, 0.12f)),
                        C(0.45f, 0.85f, 1f), C(0.15f, 0.55f, 0.95f)));
                    L.Add(Fill(RoundBox(0.5f, 0.42f, 0.27f, 0.18f, 0.05f), C(0.85f, 0.97f, 1f), C(0.6f, 0.85f, 1f), 0f));
                    L.Add(Fill(Poly(P(0.44f, 0.52f), P(0.6f, 0.42f), P(0.44f, 0.32f)), C(1f, 0.3f, 0.35f), C(0.85f, 0.15f, 0.2f), 0f));
                    break;
                case "rewind":
                    L.Add(Fill(Circle(0.5f, 0.5f, 0.4f), C(0.55f, 1f, 0.4f), C(0.15f, 0.7f, 0.2f)));
                    L.Add(Fill(Union(Poly(P(0.52f, 0.68f), P(0.52f, 0.32f), P(0.26f, 0.5f)), Poly(P(0.76f, 0.68f), P(0.76f, 0.32f), P(0.5f, 0.5f))),
                        C(1f, 0.95f, 0.4f), C(1f, 0.7f, 0.1f), 0.035f));
                    break;
                case "back":
                    L.Add(Fill(Poly(P(0.18f, 0.5f), P(0.52f, 0.84f), P(0.52f, 0.62f), P(0.84f, 0.62f), P(0.84f, 0.38f), P(0.52f, 0.38f), P(0.52f, 0.16f)),
                        C(1f, 1f, 1f), C(0.8f, 0.84f, 0.92f)));
                    break;
                case "tri": // triângulo apontando para cima (marcador do seu jogador, setas de fora da tela)
                    L.Add(Fill(Poly(P(0.5f, 0.9f), P(0.9f, 0.16f), P(0.1f, 0.16f)), C(1f, 1f, 1f), C(0.82f, 0.86f, 0.9f)));
                    break;
                case "whistle":
                    L.Add(Fill(Union(Circle(0.42f, 0.42f, 0.24f), Box(0.62f, 0.58f, 0.22f, 0.08f)), C(0.95f, 0.95f, 1f), C(0.65f, 0.7f, 0.82f)));
                    L.Add(Fill(Circle(0.42f, 0.42f, 0.09f), C(0.2f, 0.2f, 0.3f), C(0.1f, 0.1f, 0.2f), 0f));
                    break;
                case "bolota_feliz":
                case "bolota_grita":
                case "bolota_pisca":
                    Bolota(L, name.Substring(7));
                    break;
                default:
                    L.Add(Fill(Circle(0.5f, 0.5f, 0.4f), Color.white, Color.gray));
                    break;
            }
            return L;
        }

        /// <summary>
        /// Mascote "Bolota": bola verde com gomos, olhões e tênis laranja. Humores: feliz, grita, pisca.
        /// </summary>
        static void Bolota(List<Layer> L, string mood)
        {
            var green = C(0.18f, 0.7f, 0.4f);
            var greenDark = C(0.1f, 0.52f, 0.28f);
            var orange = C(1f, 0.48f, 0.18f);
            // tênis (atrás do corpo)
            L.Add(Fill(Ellipse(0.33f, 0.1f, 0.13f, 0.065f), orange, C(0.85f, 0.35f, 0.1f), 0.035f));
            L.Add(Fill(Ellipse(0.67f, 0.1f, 0.13f, 0.065f), orange, C(0.85f, 0.35f, 0.1f), 0.035f));
            L.Add(Fill(Box(0.33f, 0.07f, 0.12f, 0.012f), Color.white, Color.white, 0f));
            L.Add(Fill(Box(0.67f, 0.07f, 0.12f, 0.012f), Color.white, Color.white, 0f));
            // corpo (bola)
            var body = Circle(0.5f, 0.54f, 0.37f);
            L.Add(Fill(body, C(0.3f, 0.82f, 0.5f), green, 0.04f));
            // gomos mais escuros (pentágonos nas bordas, longe do rosto)
            foreach (var c in new[] { new Vector2(0.2f, 0.72f), new Vector2(0.82f, 0.66f), new Vector2(0.5f, 0.93f), new Vector2(0.3f, 0.28f), new Vector2(0.73f, 0.27f) })
                L.Add(Fill(Inter(Poly(Ngon(c.x, c.y, 0.085f, 5, 90f)), body), greenDark, greenDark, 0f));
            // olhos
            void Eye(float x, bool closed)
            {
                if (closed)
                {
                    L.Add(Fill(Inter(Ring(x, 0.6f, 0.065f, 0.018f), Box(x, 0.55f, 0.1f, 0.05f)), C(0.05f, 0.17f, 0.13f), C(0.05f, 0.17f, 0.13f), 0f));
                    return;
                }
                L.Add(Fill(Ellipse(x, 0.6f, 0.085f, 0.1f), Color.white, C(0.9f, 0.93f, 0.92f), 0.025f));
                L.Add(Fill(Circle(x + 0.015f, 0.585f, 0.045f), C(0.05f, 0.17f, 0.13f), C(0.05f, 0.17f, 0.13f), 0f));
                L.Add(Fill(Circle(x + 0.03f, 0.605f, 0.015f), Color.white, Color.white, 0f));
            }
            Eye(0.39f, false);
            Eye(0.61f, mood == "pisca");
            // boca
            var ink = C(0.05f, 0.17f, 0.13f);
            if (mood == "grita")
            {
                L.Add(Fill(Ellipse(0.5f, 0.38f, 0.075f, 0.065f), C(0.55f, 0.12f, 0.12f), C(0.4f, 0.08f, 0.08f), 0.022f));
                L.Add(Fill(Inter(Ellipse(0.5f, 0.34f, 0.05f, 0.03f), Ellipse(0.5f, 0.38f, 0.075f, 0.065f)), C(1f, 0.5f, 0.55f), C(1f, 0.45f, 0.5f), 0f));
            }
            else
            {
                L.Add(Fill(Inter(Ring(0.5f, 0.44f, 0.09f, 0.017f), Box(0.5f, 0.38f, 0.12f, 0.06f)), ink, ink, 0f));
                L.Add(Fill(Circle(0.35f, 0.45f, 0.035f), C(1f, 0.55f, 0.5f), C(1f, 0.55f, 0.5f), 0f)); // bochechas
                L.Add(Fill(Circle(0.65f, 0.45f, 0.035f), C(1f, 0.55f, 0.5f), C(1f, 0.55f, 0.5f), 0f));
            }
        }

        static Func<Vector2, float> Ellipse(float x, float y, float rx, float ry) =>
            p => (new Vector2((p.x - x) / rx, (p.y - y) / ry).magnitude - 1f) * Mathf.Min(rx, ry);

        // ======================= Primitivas (distância com sinal, em unidades 0..1) =======================

        static Vector2 P(float x, float y) => new Vector2(x, y);
        static Color C(float r, float g, float b) => new Color(r, g, b);

        static Layer Fill(Func<Vector2, float> sdf, Color top, Color bottom, float outline = 0.045f) =>
            new Layer { sdf = sdf, top = top, bottom = bottom, outline = outline, gloss = outline > 0.04f };

        static Func<Vector2, float> Circle(float x, float y, float r) => p => Vector2.Distance(p, new Vector2(x, y)) - r;

        static Func<Vector2, float> Ring(float x, float y, float r, float w) => p => Mathf.Abs(Vector2.Distance(p, new Vector2(x, y)) - r) - w;

        static Func<Vector2, float> Box(float x, float y, float hw, float hh) => p =>
        {
            float dx = Mathf.Abs(p.x - x) - hw, dy = Mathf.Abs(p.y - y) - hh;
            return new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0f);
        };

        static Func<Vector2, float> RoundBox(float x, float y, float hw, float hh, float r)
        {
            var b = Box(x, y, hw - r, hh - r);
            return p => b(p) - r;
        }

        static Func<Vector2, float> Union(params Func<Vector2, float>[] f) => p =>
        {
            float d = float.MaxValue;
            foreach (var g in f) d = Mathf.Min(d, g(p));
            return d;
        };

        static Func<Vector2, float> Inter(Func<Vector2, float> a, Func<Vector2, float> b) => p => Mathf.Max(a(p), b(p));
        static Func<Vector2, float> Sub(Func<Vector2, float> a, Func<Vector2, float> b) => p => Mathf.Max(a(p), -b(p));

        static Vector2[] Ngon(float x, float y, float r, int n, float startDeg)
        {
            var v = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float a = (startDeg + i * 360f / n) * Mathf.Deg2Rad;
                v[i] = new Vector2(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r);
            }
            return v;
        }

        static Func<Vector2, float> Star(float x, float y, float ro, float ri)
        {
            var v = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = (90f + i * 36f) * Mathf.Deg2Rad;
                float r = i % 2 == 0 ? ro : ri;
                v[i] = new Vector2(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r);
            }
            return Poly(v);
        }

        /// <summary>Polígono qualquer (convexo ou não): distância às arestas + sinal pela regra par-ímpar.</summary>
        static Func<Vector2, float> Poly(params Vector2[] v) => p =>
        {
            float d = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
            {
                var a = v[j];
                var b = v[i];
                var e = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, e) / Mathf.Max(1e-6f, e.sqrMagnitude));
                d = Mathf.Min(d, (p - (a + e * t)).magnitude);
                if ((b.y > p.y) != (a.y > p.y) && p.x < (a.x - b.x) * (p.y - b.y) / (a.y - b.y) + b.x) inside = !inside;
            }
            return inside ? -d : d;
        };

        // ======================= Pintura =======================

        static Sprite Paint(List<Layer> layers)
        {
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[S * S];
            float aa = 1.2f / S;
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                var p = new Vector2((x + 0.5f) / S, (y + 0.5f) / S);
                var col = new Color(0f, 0f, 0f, 0f);
                foreach (var l in layers)
                {
                    float d = l.sdf(p);
                    if (l.outline > 0f)
                    {
                        float ao = Mathf.Clamp01(0.5f - (d - l.outline) / aa);
                        col = Over(col, new Color(Outline.r, Outline.g, Outline.b, ao));
                    }
                    float af = Mathf.Clamp01(0.5f - d / aa);
                    if (af <= 0f) continue;
                    var fill = Color.Lerp(l.bottom, l.top, Mathf.SmoothStep(0.1f, 0.9f, p.y));
                    if (l.gloss && d < -0.035f && p.y > 0.55f) fill = Color.Lerp(fill, Color.white, 0.22f); // brilho de cima
                    fill.a = af;
                    col = Over(col, fill);
                }
                px[y * S + x] = col;
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        }

        static Color Over(Color dst, Color src)
        {
            float a = src.a + dst.a * (1f - src.a);
            if (a <= 1e-5f) return new Color(0f, 0f, 0f, 0f);
            var c = (src * src.a + dst * dst.a * (1f - src.a)) / a;
            c.a = a;
            return c;
        }
    }
}
