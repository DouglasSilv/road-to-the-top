using RumoAoTopo.Core;
using RumoAoTopo.Data;
using UnityEngine;

namespace RumoAoTopo.World
{
    public enum HairStyle { Curto, Topete, Espetado, Raspado, Longo, Moicano, BlackPower, Coque, Cacheado }

    /// <summary>
    /// Aparência de um jogador em blocos e o "atlas" 128x64 que pinta o boneco inteiro com UM material:
    /// linha de amostras de cor (pele, cabelo, calção...), frente e costas da camisa (padrão, gola, escudo, número) e rosto.
    /// </summary>
    public sealed class PlayerLook
    {
        public const int AtlasW = 128, AtlasH = 64;

        public KitDef kit;
        public Color skin, hair, boots;
        public HairStyle hairStyle;
        public int brows, mouth, eyes;   // variações do rosto
        public bool beard;
        /// <summary>Pontas do cabelo de outra cor (ex.: moicano com topo loiro) e faixa na cabeça.</summary>
        public Color? hairTop;
        public bool headband;
        public int number;
        public bool keeper;

        public enum Slot { Skin = 0, Hair, Shorts, Socks, Boots, Primary, Secondary, White, Gloves, Sole, HairDark, Trim, HairTop }

        public static Rect Swatch(Slot s)
        {
            int i = (int)s;
            return new Rect((i * 8 + 2) / (float)AtlasW, 2f / AtlasH, 4f / AtlasW, 4f / AtlasH);
        }

        public static Rect Region(int x, int y, int w, int h) =>
            new Rect(x / (float)AtlasW, y / (float)AtlasH, w / (float)AtlasW, h / (float)AtlasH);

        public static readonly Rect ShirtFront = Region(0, 16, 32, 32);
        public static readonly Rect ShirtBack = Region(32, 16, 32, 32);
        public static readonly Rect Face = Region(64, 16, 32, 32);

        /// <summary>Aplica o visual escolhido no Vestiário.</summary>
        public void Apply(PlayerStyle s)
        {
            skin = s.SkinColor;
            hair = s.HairColor;
            boots = s.BootColor;
            hairStyle = (HairStyle)Mathf.Clamp(s.hairStyle, 0, PlayerStyle.HairStyleCount - 1);
            eyes = s.eyes;
            brows = s.brows;
            mouth = s.mouth;
            beard = s.beard;
        }

        /// <summary>Variação estável a partir de um nome (mesmo nome = mesma cara).</summary>
        public static PlayerLook FromSeed(string seed, KitDef kit, Color skin, Color hair, Color boots, bool keeper, int number)
        {
            uint h = 2166136261;
            foreach (char c in seed) h = (h ^ c) * 16777619;
            return new PlayerLook
            {
                kit = kit, skin = skin, hair = hair, boots = boots, keeper = keeper, number = number,
                hairStyle = (HairStyle)(h % 7),
                brows = (int)((h >> 4) % 3),
                mouth = (int)((h >> 8) % 3),
                beard = (h >> 12) % 5 == 0,
                eyes = (int)((h >> 16) % 4)
            };
        }

        static Color32 C(Color c) => c;

        static Color Contrast(Color bg) =>
            bg.r * 0.3f + bg.g * 0.59f + bg.b * 0.11f > 0.6f ? new Color(0.1f, 0.13f, 0.3f) : Color.white;

        public void Paint(Texture2D tex)
        {
            var px = new Color32[AtlasW * AtlasH];
            var hairDark = hair * 0.75f;
            hairDark.a = 1f;
            var trim = kit.pattern == KitPattern.Solid ? kit.secondary : Color.Lerp(kit.secondary, Color.black, 0.25f);
            Color[] swatches =
            {
                skin, hair, kit.shorts, kit.socks, boots, kit.primary, kit.secondary, Color.white,
                keeper ? new Color(0.95f, 0.95f, 0.95f) : kit.secondary, new Color(0.15f, 0.15f, 0.17f), hairDark, trim,
                hairTop ?? hair
            };
            for (int s = 0; s < swatches.Length; s++)
                Fill(px, s * 8, 0, 8, 8, swatches[s]);

            PaintShirt(px, 0, true);
            PaintShirt(px, 32, false);
            PaintFace(px, 64, 16);

            tex.SetPixels32(px);
            tex.Apply(false, false);
        }

        void PaintShirt(Color32[] px, int ox, bool front)
        {
            const int S = 32, oy = 16;
            var primary = kit.primary;
            var secondary = kit.secondary;
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                bool alt = ProceduralTextures.KitPatternAt(kit, x, y, S);
                Set(px, ox + x, oy + y, alt ? secondary : primary);
            }

            var trim = kit.pattern == KitPattern.Solid ? secondary : Color.Lerp(secondary, Color.black, 0.25f);
            if (front)
            {
                // gola em V
                for (int y = 24; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Mathf.Abs(x - 15.5f), w = (y - 24) * 0.75f;
                    if (d <= w + 0.5f && d >= w - 1.5f) Set(px, ox + x, oy + y, trim);
                }
                // escudo no peito esquerdo (lado direito de quem olha)
                var badge = Color.Lerp(secondary, Color.white, 0.25f);
                Fill(px, ox + 20, oy + 19, 5, 6, trim);
                Fill(px, ox + 21, oy + 20, 3, 4, badge);
                // o patrocinador é um adesivo (logo de verdade) colado no peito — ver PlayerAvatar.UpdateSponsor
            }
            else
            {
                // gola reta atrás + número
                Fill(px, ox + 9, oy + 30, 14, 2, trim);
                if (number > 0)
                {
                    string n = number.ToString();
                    var col = Contrast(primary);
                    var outline = col.r > 0.5f ? new Color(0.08f, 0.1f, 0.2f) : Color.white;
                    for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        if (dx != 0 || dy != 0)
                            PixelFont.DrawCentered(px, AtlasW, AtlasH, n, ox + dx, S, oy + 9 + dy, 2, C(outline));
                    PixelFont.DrawCentered(px, AtlasW, AtlasH, n, ox, S, oy + 9, 2, C(col));
                }
            }
        }

        void PaintFace(Color32[] px, int ox, int oy)
        {
            const int S = 32;
            Fill(px, ox, oy, S, S, skin);
            var dark = new Color(0.08f, 0.07f, 0.09f);
            var shade = skin * 0.86f;
            shade.a = 1f;
            var browC = Color.Lerp(hair, Color.black, 0.35f);

            // olhos (4 estilos)
            switch (eyes)
            {
                case 1: // grandes e brilhantes
                    Fill(px, ox + 8, oy + 11, 4, 6, dark); Fill(px, ox + 20, oy + 11, 4, 6, dark);
                    Fill(px, ox + 9, oy + 15, 2, 1, Color.white); Fill(px, ox + 21, oy + 15, 2, 1, Color.white);
                    Set(px, ox + 10, oy + 12, Color.white); Set(px, ox + 22, oy + 12, Color.white);
                    break;
                case 2: // tranquilos (meio fechados)
                    Fill(px, ox + 8, oy + 13, 5, 2, dark); Fill(px, ox + 19, oy + 13, 5, 2, dark);
                    break;
                case 3: // concentrados (com pálpebra)
                    Fill(px, ox + 9, oy + 12, 3, 4, dark); Fill(px, ox + 20, oy + 12, 3, 4, dark);
                    Fill(px, ox + 8, oy + 16, 5, 1, shade); Fill(px, ox + 19, oy + 16, 5, 1, shade);
                    Set(px, ox + 10, oy + 14, Color.white); Set(px, ox + 21, oy + 14, Color.white);
                    break;
                default:
                    Fill(px, ox + 9, oy + 12, 3, 5, dark); Fill(px, ox + 20, oy + 12, 3, 5, dark);
                    Set(px, ox + 10, oy + 15, Color.white); Set(px, ox + 21, oy + 15, Color.white);
                    break;
            }

            // sobrancelhas
            switch (brows)
            {
                case 1: // bravas
                    Fill(px, ox + 8, oy + 20, 3, 2, browC); Fill(px, ox + 11, oy + 19, 2, 2, browC);
                    Fill(px, ox + 19, oy + 19, 2, 2, browC); Fill(px, ox + 21, oy + 20, 3, 2, browC);
                    break;
                case 2: // grossas
                    Fill(px, ox + 7, oy + 19, 6, 3, browC); Fill(px, ox + 19, oy + 19, 6, 3, browC);
                    break;
                default:
                    Fill(px, ox + 8, oy + 19, 5, 2, browC); Fill(px, ox + 19, oy + 19, 5, 2, browC);
                    break;
            }

            // nariz (sombra) e boca
            Fill(px, ox + 15, oy + 9, 2, 3, shade);
            var lip = new Color(0.42f, 0.16f, 0.14f);
            switch (mouth)
            {
                case 1: // sorriso
                    Fill(px, ox + 13, oy + 5, 6, 1, lip); Set(px, ox + 12, oy + 6, lip); Set(px, ox + 19, oy + 6, lip);
                    break;
                case 2: // boca aberta
                    Fill(px, ox + 14, oy + 4, 4, 3, lip);
                    break;
                default:
                    Fill(px, ox + 13, oy + 5, 6, 2, lip);
                    break;
            }

            if (beard)
            {
                for (int y = 0; y < 8; y++)
                for (int x = 0; x < S; x++)
                {
                    bool mouthArea = x >= 12 && x <= 19 && y >= 4 && y <= 7;
                    if (!mouthArea) Set(px, ox + x, oy + y, hair);
                }
                Fill(px, ox, oy + 8, 3, 7, hair);
                Fill(px, ox + S - 3, oy + 8, 3, 7, hair);
            }

            // franja (linha do cabelo na testa)
            int fringe;
            switch (hairStyle)
            {
                case HairStyle.Raspado: fringe = 2; break;
                case HairStyle.Moicano: fringe = 0; break;
                case HairStyle.Longo: fringe = 7; break;
                case HairStyle.BlackPower: fringe = 6; break;
                case HairStyle.Topete: fringe = 4; break;
                default: fringe = 5; break;
            }
            for (int y = S - fringe; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                // franja com recorte irregular
                bool notch = y == S - fringe && (x % 7 == 3 || x % 11 == 6);
                if (!notch) Set(px, ox + x, oy + y, hair);
            }
            if (hairStyle == HairStyle.Longo || hairStyle == HairStyle.BlackPower)
            {
                Fill(px, ox, oy + 12, 3, S - 12, hair);
                Fill(px, ox + S - 3, oy + 12, 3, S - 12, hair);
            }
        }

        static void Fill(Color32[] px, int x0, int y0, int w, int h, Color c)
        {
            Color32 c32 = c;
            for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++)
                if (x >= 0 && y >= 0 && x < AtlasW && y < AtlasH) px[y * AtlasW + x] = c32;
        }

        static void Set(Color32[] px, int x, int y, Color c)
        {
            if (x >= 0 && y >= 0 && x < AtlasW && y < AtlasH) px[y * AtlasW + x] = c;
        }
    }
}
