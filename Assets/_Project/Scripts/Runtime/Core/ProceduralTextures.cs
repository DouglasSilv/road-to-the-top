using RumoAoTopo.Data;
using UnityEngine;

namespace RumoAoTopo.Core
{
    /// <summary>Texturas geradas por código (gramado, bola, placas, rede, sombras, anéis, uniformes, torcida).</summary>
    public static class ProceduralTextures
    {
        static Texture2D New(int w, int h, bool smooth = false, bool mips = false, bool clamp = false)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, mips)
            {
                filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point,
                wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat,
                anisoLevel = smooth && mips ? 4 : 1
            };
        }

        static Texture2D Finish(Texture2D t, Color[] px)
        {
            t.SetPixels(px);
            t.Apply(t.mipmapCount > 1, true); // libera a cópia na CPU
            return t;
        }

        static Texture2D Finish(Texture2D t, Color32[] px)
        {
            t.SetPixels32(px);
            t.Apply(t.mipmapCount > 1, true);
            return t;
        }

        public static Texture2D Stripes(Color a, Color b) => Finish(New(1, 2), new[] { a, b });

        /// <summary>Faixas de corte do gramado (metade A, metade B) com um ruído leve. Repetir a cada 2 faixas.</summary>
        public static Texture2D Grass(Color a, Color b)
        {
            const int S = 32;
            var rnd = new System.Random(11);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                var c = y < S / 2 ? a : b;
                float n = 1f + ((float)rnd.NextDouble() - 0.5f) * 0.025f;
                px[y * S + x] = new Color(c.r * n, c.g * n, c.b * n, 1f);
            }
            return Finish(New(S, S, true, true), px);
        }

        public static Texture2D Kit(KitDef k)
        {
            const int S = 16;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
                px[y * S + x] = KitPatternAt(k, x, y, S) ? k.secondary : k.primary;
            for (int x = 5; x < 11; x++) px[(S - 1) * S + x] = k.secondary; // gola
            return Finish(New(S, S), px);
        }

        /// <summary>true = cor secundária no pixel (x, y) de um quadro SxS do padrão do uniforme.</summary>
        public static bool KitPatternAt(KitDef k, int x, int y, int s)
        {
            float fx = x / (float)s, fy = y / (float)s;
            switch (k.pattern)
            {
                case KitPattern.Stripes: return (int)(fx * 8f) % 2 == 1;
                case KitPattern.Hoops: return (int)(fy * 6f) % 2 == 1;
                case KitPattern.Halves: return fx >= 0.5f;
                case KitPattern.Sash: return Mathf.Abs(fx - (1f - fy)) <= 0.13f;
                case KitPattern.Band: return fy >= 0.42f && fy <= 0.6f;
                default: return false;
            }
        }

        public static Texture2D Crowd(int seed)
        {
            const int W = 128, H = 32;
            var rnd = new System.Random(seed);
            Color[] palette =
            {
                new Color(0.85f, 0.15f, 0.15f), new Color(0.15f, 0.3f, 0.8f), new Color(0.95f, 0.95f, 0.95f),
                new Color(0.95f, 0.8f, 0.15f), new Color(0.1f, 0.55f, 0.3f), new Color(0.2f, 0.2f, 0.22f),
                new Color(0.9f, 0.55f, 0.4f)
            };
            var seat = new Color(0.32f, 0.34f, 0.38f);
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Color c;
                if (y % 4 == 0) c = seat;
                else
                {
                    var p = palette[rnd.Next(palette.Length)];
                    float shade = 0.6f + (float)rnd.NextDouble() * 0.4f;
                    c = new Color(p.r * shade, p.g * shade, p.b * shade, 1f);
                }
                px[y * W + x] = c;
            }
            return Finish(New(W, H), px);
        }

        /// <summary>Bola clássica (icosaedro truncado): 12 pentágonos pretos, 20 hexágonos brancos, costuras cinza.</summary>
        public static Texture2D Ball()
        {
            const int W = 1024, H = 512; // nítida também no close da cena da batida
            float phi = (1f + Mathf.Sqrt(5f)) * 0.5f, iphi = 1f / phi;
            var pent = new[]
            {
                new Vector3(0, 1, phi), new Vector3(0, -1, phi), new Vector3(0, 1, -phi), new Vector3(0, -1, -phi),
                new Vector3(1, phi, 0), new Vector3(-1, phi, 0), new Vector3(1, -phi, 0), new Vector3(-1, -phi, 0),
                new Vector3(phi, 0, 1), new Vector3(-phi, 0, 1), new Vector3(phi, 0, -1), new Vector3(-phi, 0, -1)
            };
            var hex = new Vector3[20];
            int h = 0;
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                hex[h++] = new Vector3(sx, sy, sz);
            for (int a = -1; a <= 1; a += 2)
            for (int b = -1; b <= 1; b += 2)
            {
                hex[h++] = new Vector3(0, a * iphi, b * phi);
                hex[h++] = new Vector3(a * iphi, b * phi, 0);
                hex[h++] = new Vector3(a * phi, 0, b * iphi);
            }
            for (int i = 0; i < pent.Length; i++) pent[i].Normalize();
            for (int i = 0; i < hex.Length; i++) hex[i].Normalize();

            var black = new Color(0.08f, 0.08f, 0.1f);
            var white = new Color(0.97f, 0.97f, 0.97f);
            var seam = new Color(0.62f, 0.64f, 0.68f);
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
            {
                float lat = ((y + 0.5f) / H - 0.5f) * Mathf.PI;
                for (int x = 0; x < W; x++)
                {
                    float lon = (x + 0.5f) / W * Mathf.PI * 2f;
                    var d = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
                    float best = -2f, second = -2f;
                    bool bestIsPent = false;
                    foreach (var p in pent) Consider(Vector3.Dot(d, p) - 0.01f, true, ref best, ref second, ref bestIsPent);
                    foreach (var q in hex) Consider(Vector3.Dot(d, q), false, ref best, ref second, ref bestIsPent);
                    var c = bestIsPent ? black : white;
                    if (best - second < 0.004f) c = bestIsPent ? black : seam;
                    px[y * W + x] = c;
                }
            }
            return Finish(New(W, H, true, true), px);
        }

        static void Consider(float v, bool isPent, ref float best, ref float second, ref bool bestIsPent)
        {
            if (v > best)
            {
                second = best;
                best = v;
                bestIsPent = isPent;
            }
            else if (v > second) second = v;
        }

        /// <summary>
        /// Placas de publicidade com marcas fictícias do próprio jogo. 4 painéis de 256x64 (cada um = 4 m x 1 m).
        /// </summary>
        public static Texture2D AdBoards()
        {
            const int W = 1024, H = 64, P = 256;
            var panels = new (Color32 bg, Color32 fg, Color32 stripe, string text)[]
            {
                (new Color32(22, 86, 214, 255), new Color32(255, 214, 30, 255), new Color32(255, 255, 255, 255), "RUMO AO TOPO"),
                (new Color32(226, 40, 46, 255), new Color32(255, 255, 255, 255), new Color32(255, 214, 30, 255), "GOL DE PLACA"),
                (new Color32(255, 204, 0, 255), new Color32(20, 40, 110, 255), new Color32(20, 40, 110, 255), "CRAQUE 10"),
                (new Color32(16, 150, 84, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), "BOLA NA REDE"),
            };
            var px = new Color32[W * H];
            for (int i = 0; i < panels.Length; i++)
            {
                var p = panels[i];
                for (int y = 0; y < H; y++)
                for (int x = i * P; x < (i + 1) * P; x++)
                {
                    bool border = y < 4 || y >= H - 4;
                    bool sep = x - i * P < 2;
                    px[y * W + x] = sep ? new Color32(30, 30, 36, 255) : border ? p.stripe : p.bg;
                }
                // bola estilizada antes do texto
                int cx = i * P + 22, cy = H / 2;
                for (int y = cy - 11; y <= cy + 11; y++)
                for (int x = cx - 11; x <= cx + 11; x++)
                {
                    int dx = x - cx, dy = y - cy, r2 = dx * dx + dy * dy;
                    if (r2 > 121) continue;
                    px[y * W + x] = r2 < 20 ? new Color32(25, 25, 30, 255) : p.fg;
                }
                PixelFont.DrawCentered(px, W, H, p.text, i * P + 36, P - 40, (H - PixelFont.GlyphH * 3) / 2, 3, p.fg, true);
            }
            return Finish(New(W, H, true, true), px);
        }

        /// <summary>Sombra suave e redonda (alpha radial).</summary>
        public static Texture2D Blob()
        {
            const int S = 64;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r);
                px[y * S + x] = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, a * 1.6f));
            }
            return Finish(New(S, S, true, false, true), px);
        }

        /// <summary>Anel brilhante com preenchimento leve (marcador do jogador e alvo da mira).</summary>
        public static Texture2D Ring()
        {
            const int S = 128;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.84f) / 0.1f);
                float fill = r < 0.84f ? 0.18f + 0.12f * r : 0f;
                float a = Mathf.Max(ring * ring * (3f - 2f * ring), fill);
                if (r > 0.97f) a = 0f;
                px[y * S + x] = new Color(1f, 1f, 1f, a);
            }
            return Finish(New(S, S, true, true, true), px);
        }

        /// <summary>Ponto redondo com borda suave (trajetória pontilhada).</summary>
        public static Texture2D Dot()
        {
            const int S = 32;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((1f - r) / 0.18f);
                float edge = Mathf.Clamp01((r - 0.62f) / 0.2f);
                float v = 1f - edge * 0.35f; // borda levemente mais escura
                px[y * S + x] = new Color(v, v, v, a);
            }
            return Finish(New(S, S, true, true, true), px);
        }

        /// <summary>Malha da rede: linhas brancas, buracos transparentes. Repetir a cada 0,2 m.</summary>
        public static Texture2D Net()
        {
            const int S = 32;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                bool line = x < 3 || y < 3;
                px[y * S + x] = new Color(1f, 1f, 1f, line ? 0.95f : 0f);
            }
            return Finish(New(S, S, true, true), px);
        }
    }
}
