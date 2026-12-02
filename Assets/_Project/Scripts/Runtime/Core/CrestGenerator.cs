using System.Collections.Generic;
using RumoAoTopo.Data;
using UnityEngine;

namespace RumoAoTopo.Core
{
    /// <summary>
    /// Escudos 100% originais gerados por código: formato + padrão nas cores do clube + símbolo geométrico.
    /// Textura de 64x64 com cache por clube (cerca de 16 KB cada).
    /// </summary>
    public static class CrestGenerator
    {
        public const int Size = 64;
        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();
        static Vector2[] _star;

        public static Texture2D Get(ClubDef club)
        {
            if (Cache.TryGetValue(club.id, out var t) && t != null) return t;
            t = Generate(club);
            Cache[club.id] = t;
            return t;
        }

        public static Texture2D Generate(ClubDef club)
        {
            var prim = Hex(club.primary);
            var sec = Hex(club.secondary);
            string shape = club.crest != null && !string.IsNullOrEmpty(club.crest.shape) ? club.crest.shape : "shield";
            string symbol = club.crest != null && !string.IsNullOrEmpty(club.crest.symbol) ? club.crest.symbol : "star";
            var pattern = club.Pattern;

            // borda: secundária, ou escura/clara se a secundária for parecida com a primária
            var border = Contrast(prim, sec) > 0.25f ? sec : (Luma(prim) > 0.5f ? new Color(0.1f, 0.1f, 0.12f) : Color.white);
            var ink = Luma(prim) > 0.6f ? new Color(0.08f, 0.08f, 0.1f) : Color.white;
            var inkOutline = Luma(ink) > 0.5f ? new Color(0.08f, 0.08f, 0.1f) : Color.white;

            var px = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = (x + 0.5f) / Size * 2f - 1f;
                float v = (y + 0.5f) / Size * 2f - 1f;
                Color c = Color.clear;
                if (InShape(shape, u, v))
                {
                    if (!InShape(shape, u * 1.14f, v * 1.14f)) c = border;
                    else
                    {
                        c = PatternAlt(pattern, u, v) ? sec : prim;
                        float su = u / 0.42f, sv = (v - 0.04f) / 0.42f;
                        if (InSymbol(symbol, su, sv)) c = ink;
                        else if (InSymbol(symbol, su / 1.18f, sv / 1.18f)) c = inkOutline;
                    }
                }
                px[y * Size + x] = c;
            }

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "Crest_" + club.id
            };
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        static bool PatternAlt(KitPattern p, float u, float v)
        {
            switch (p)
            {
                case KitPattern.Stripes: return ((int)((u + 1f) * 3.5f)) % 2 == 1;
                case KitPattern.Hoops: return ((int)((v + 1f) * 3.5f)) % 2 == 1;
                case KitPattern.Halves: return u > 0f;
                case KitPattern.Sash: return Mathf.Abs(u + v) < 0.28f;
                case KitPattern.Band: return Mathf.Abs(v + 0.05f) < 0.2f;
                default: return false;
            }
        }

        public static bool InShape(string shape, float u, float v)
        {
            switch (shape)
            {
                case "circle":
                    return u * u + v * v <= 0.9f * 0.9f;
                case "diamond":
                    return Mathf.Abs(u) + Mathf.Abs(v) <= 0.95f;
                case "roundsquare":
                {
                    float dx = Mathf.Max(Mathf.Abs(u) - 0.6f, 0f), dy = Mathf.Max(Mathf.Abs(v) - 0.6f, 0f);
                    return Mathf.Abs(u) <= 0.85f && Mathf.Abs(v) <= 0.85f && dx * dx + dy * dy <= 0.25f * 0.25f;
                }
                case "pennant":
                    return v <= 0.85f && v >= -0.95f && Mathf.Abs(u) <= 0.85f * (v + 0.95f) / 1.8f + 0.05f;
                default: // shield
                    if (v > 0.85f || Mathf.Abs(u) > 0.8f) return false;
                    if (v >= -0.2f) return true;
                    float ey = (v + 0.2f) / 0.75f, ex = u / 0.8f;
                    return ex * ex + ey * ey <= 1f;
            }
        }

        public static bool InSymbol(string symbol, float u, float v)
        {
            float au = Mathf.Abs(u);
            switch (symbol)
            {
                case "none": return false;
                case "ball":
                {
                    float r = Mathf.Sqrt(u * u + v * v);
                    return r <= 0.9f && (r >= 0.72f || PointInPolygon(Pentagon(0.32f), u, v));
                }
                case "chevron":
                    return au <= 0.9f && v <= 0.65f - au && v >= 0.15f - au
                           || au <= 0.9f && v <= 0.05f - au && v >= -0.45f - au;
                case "mountain":
                    return v >= -0.7f && v <= 0.8f - 1.6f * au && au <= 1f
                           || v >= -0.7f && v <= 0.2f - 1.6f * Mathf.Abs(u - 0.55f) && Mathf.Abs(u - 0.55f) <= 0.6f;
                case "crown":
                {
                    if (au <= 0.8f && v >= -0.6f && v <= -0.2f) return true;
                    if (v < -0.2f || v > 0.6f) return false;
                    float h = (0.6f - v) / 0.8f; // 0 no topo, 1 na base dos dentes
                    return Mathf.Abs(u + 0.6f) <= 0.3f * h || au <= 0.3f * h || Mathf.Abs(u - 0.6f) <= 0.3f * h;
                }
                case "wave":
                {
                    if (au > 0.9f) return false;
                    float s = 0.22f * Mathf.Sin(u * 4f);
                    return Mathf.Abs(v - 0.3f - s) < 0.15f || Mathf.Abs(v + 0.3f - s) < 0.15f;
                }
                default: // star
                    return PointInPolygon(Star(), u, v);
            }
        }

        static Vector2[] Star()
        {
            if (_star != null) return _star;
            _star = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? 1f : 0.42f;
                _star[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            return _star;
        }

        static Vector2[] Pentagon(float r)
        {
            var p = new Vector2[5];
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI * 2f / 5f;
                p[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            return p;
        }

        static bool PointInPolygon(Vector2[] poly, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > y) != (poly[j].y > y) &&
                    x < (poly[j].x - poly[i].x) * (y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }

        static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.magenta;
        static float Luma(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
        static float Contrast(Color a, Color b) => Mathf.Abs(Luma(a) - Luma(b)) + (Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b)) / 6f;
    }
}
