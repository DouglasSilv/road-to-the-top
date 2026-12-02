using System.Collections.Generic;
using UnityEngine;

namespace RumoAoTopo.Core
{
    /// <summary>Fonte bitmap 5x7 desenhada por código (placas de publicidade, números das camisas). Sem arquivos de fonte.</summary>
    public static class PixelFont
    {
        public const int GlyphW = 5, GlyphH = 7;

        static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
        {
            ['A'] = new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['B'] = new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." },
            ['C'] = new[] { ".####", "#....", "#....", "#....", "#....", "#....", ".####" },
            ['D'] = new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." },
            ['E'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" },
            ['F'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." },
            ['G'] = new[] { ".####", "#....", "#....", "#.###", "#...#", "#...#", ".####" },
            ['H'] = new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['I'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "#####" },
            ['J'] = new[] { "..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##.." },
            ['K'] = new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" },
            ['L'] = new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" },
            ['M'] = new[] { "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#" },
            ['N'] = new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" },
            ['O'] = new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['P'] = new[] { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." },
            ['Q'] = new[] { ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#" },
            ['R'] = new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" },
            ['S'] = new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." },
            ['T'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." },
            ['U'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['V'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.." },
            ['W'] = new[] { "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#" },
            ['X'] = new[] { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" },
            ['Y'] = new[] { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." },
            ['Z'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####" },
            ['0'] = new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['1'] = new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." },
            ['2'] = new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" },
            ['3'] = new[] { "####.", "....#", "....#", ".###.", "....#", "....#", "####." },
            ['4'] = new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." },
            ['5'] = new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." },
            ['6'] = new[] { ".###.", "#....", "#....", "####.", "#...#", "#...#", ".###." },
            ['7'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." },
            ['8'] = new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." },
            ['9'] = new[] { ".###.", "#...#", "#...#", ".####", "....#", "....#", ".###." },
            ['!'] = new[] { "..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.." },
            ['.'] = new[] { ".....", ".....", ".....", ".....", ".....", ".....", "..#.." },
            ['-'] = new[] { ".....", ".....", ".....", ".###.", ".....", ".....", "....." },
            ['+'] = new[] { ".....", "..#..", "..#..", "#####", "..#..", "..#..", "....." },
            ['*'] = new[] { ".....", "#.#.#", ".###.", "#####", ".###.", "#.#.#", "....." },
            [' '] = new[] { ".....", ".....", ".....", ".....", ".....", ".....", "....." },
        };

        /// <summary>Largura em pixels de um texto (1 pixel de espaço entre letras), já na escala.</summary>
        public static int Width(string text, int scale) => text.Length == 0 ? 0 : (text.Length * (GlyphW + 1) - 1) * scale;

        /// <summary>
        /// Desenha texto num buffer de pixels (origem embaixo à esquerda, como Texture2D).
        /// (x, y) = canto inferior esquerdo do texto.
        /// </summary>
        public static void Draw(Color32[] px, int texW, int texH, string text, int x, int y, int scale, Color32 color, bool italic = false)
        {
            text = text.ToUpperInvariant();
            int cx = x;
            foreach (char ch in text)
            {
                if (!Glyphs.TryGetValue(ch, out var rows)) rows = Glyphs[' '];
                for (int gy = 0; gy < GlyphH; gy++)
                {
                    string row = rows[gy];
                    int rowY = GlyphH - 1 - gy; // a linha 0 do desenho é a de cima
                    for (int gx = 0; gx < GlyphW; gx++)
                    {
                        if (row[gx] != '#') continue;
                        int slant = italic ? rowY * scale / 3 : 0;
                        for (int sy = 0; sy < scale; sy++)
                        for (int sx = 0; sx < scale; sx++)
                        {
                            int px0 = cx + gx * scale + sx + slant;
                            int py0 = y + rowY * scale + sy;
                            if (px0 < 0 || py0 < 0 || px0 >= texW || py0 >= texH) continue;
                            px[py0 * texW + px0] = color;
                        }
                    }
                }
                cx += (GlyphW + 1) * scale;
            }
        }

        /// <summary>Desenha centralizado horizontalmente dentro de [x0, x0+w).</summary>
        public static void DrawCentered(Color32[] px, int texW, int texH, string text, int x0, int w, int y, int scale,
            Color32 color, bool italic = false)
        {
            int tw = Width(text, scale);
            Draw(px, texW, texH, text, x0 + (w - tw) / 2, y, scale, color, italic);
        }
    }
}
